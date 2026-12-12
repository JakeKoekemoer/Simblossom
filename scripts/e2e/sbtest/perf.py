"""Per-action performance measurement: CPU per thread group, frame/GPU timings, memory, latency; baseline and device calibration.

Every figure is a DELTA over an idle baseline taken on the same screen, so the cost of the action is separated from the cost of
simply showing that screen. Emulator GPU is software (SwiftShader): GPU figures are labelled emulated and are only comparable
between actions on the same device, never with a real phone.
"""
from __future__ import annotations

import os
import re
import time
from contextlib import contextmanager

CLK_TCK = 100
REFERENCE_CAL_MS = 500.0  # calibration time that counts as "factor 1.0"

THREAD_GROUPS = [
    ("render", re.compile(r"RenderThread|hwuiTask|GPU completion")),
    ("audio", re.compile(r"AudioTrack|AudioOut|audio", re.I)),
    ("gc", re.compile(r"HeapTaskDaemon|FinalizerDaemon|ReferenceQueue|Finalizer|GC|mono-gc|jit", re.I)),
    ("pool", re.compile(r"\.NET|ThreadPool|Worker|pool|Timer", re.I)),
]


def group_of(name: str, tid: int, pid: int) -> str:
    if tid == pid:
        return "main"
    for group, rx in THREAD_GROUPS:
        if rx.search(name):
            return group
    return "other"


def parse_thread_stats(text: str, pid: int) -> dict[str, int]:
    """Sum of utime+stime ticks per thread group from the concatenated /proc/<pid>/task/*/stat files."""
    totals: dict[str, int] = {}
    for line in text.splitlines():
        m = re.match(r"^(\d+) \((.*)\) (.*)$", line.strip())
        if not m:
            continue
        tid, name, rest = int(m[1]), m[2], m[3].split()
        try:
            ticks = int(rest[11]) + int(rest[12])  # fields 14 and 15 overall: utime, stime (rest starts at field 3)
        except (IndexError, ValueError):
            continue
        g = group_of(name, tid, pid)
        totals[g] = totals.get(g, 0) + ticks
    return totals


def parse_framestats(text: str) -> dict:
    """Frames, jank and percentile timings from `dumpsys gfxinfo <pkg> framestats`, including the per-frame CSV."""
    out: dict = {}
    for key, rx in (("frames", r"Total frames rendered:\s*(\d+)"), ("janky", r"Janky frames:\s*(\d+)"),
                    ("p50", r"50th percentile:\s*(\d+)ms"), ("p90", r"90th percentile:\s*(\d+)ms"),
                    ("p95", r"95th percentile:\s*(\d+)ms"), ("p99", r"99th percentile:\s*(\d+)ms"),
                    ("gpu_p50", r"50th gpu percentile:\s*(\d+)ms"), ("gpu_p95", r"95th gpu percentile:\s*(\d+)ms")):
        m = re.search(rx, text)
        if m:
            out[key] = int(m[1])
    block = re.search(r"---PROFILEDATA---\s*(.*?)\s*---PROFILEDATA---", text, re.S)
    totals, gpus = [], []
    if block:
        rows = [r for r in block.group(1).splitlines() if r.strip()]
        if rows:
            head = [h.strip() for h in rows[0].split(",")]
            ix = {h: i for i, h in enumerate(head)}
            for r in rows[1:]:
                cols = r.split(",")
                try:
                    if int(cols[ix["Flags"]]) & 1:  # window layout changed: not a real frame
                        continue
                    start, done = int(cols[ix["IntendedVsync"]]), int(cols[ix["FrameCompleted"]])
                    totals.append((done - start) / 1e6)
                    issue = int(cols[ix["IssueDrawCommandsStart"]])
                    end = int(cols[ix["GpuCompleted"]]) if "GpuCompleted" in ix and int(cols[ix["GpuCompleted"]]) > 0 else done
                    gpus.append((end - issue) / 1e6)
                except (KeyError, ValueError, IndexError):
                    continue
    def pct(vals, q):
        if not vals:
            return None
        v = sorted(vals)
        return round(v[min(len(v) - 1, int(round(q * (len(v) - 1))))], 2)
    out["frame_median_ms"], out["frame_p95_ms"], out["frame_max_ms"] = pct(totals, .5), pct(totals, .95), pct(totals, 1.0)
    out["gpu_p95_ms"], out["gpu_median_ms"] = pct(gpus, .95), pct(gpus, .5)
    out["frames_sampled"] = len(totals)
    return out


def parse_meminfo(text: str) -> dict[str, float]:
    """App Summary from `dumpsys meminfo <pkg>`, in MB."""
    out: dict[str, float] = {}
    for key, rx in (("java", r"Java Heap:\s+(\d+)"), ("native", r"Native Heap:\s+(\d+)"), ("code", r"Code:\s+(\d+)"),
                    ("graphics", r"Graphics:\s+(\d+)"), ("private_other", r"Private Other:\s+(\d+)"), ("stack", r"Stack:\s+(\d+)"),
                    ("system", r"System:\s+(\d+)"), ("total_pss", r"TOTAL PSS:\s+(\d+)")):
        m = re.search(rx, text)
        if m:
            out[key] = round(int(m[1]) / 1024, 1)
    if "total_pss" not in out:
        m = re.search(r"^\s*TOTAL\s+(\d+)", text, re.M)
        if m:
            out["total_pss"] = round(int(m[1]) / 1024, 1)
    return out


class Perf:
    def __init__(self, adb, recorder, device_name: str, build: str, ncores: int):
        self.adb = adb
        self.rec = recorder
        self.device = device_name
        self.build = build
        self.ncores = max(1, ncores)
        self.cal_ms = REFERENCE_CAL_MS
        self.baselines: dict[str, dict] = {}
        self.enabled = True

    # ---- device calibration ------------------------------------------------------------
    def calibrate(self) -> dict:
        """A fixed shell workload, best of three: the device's single-thread speed. Also core count, memory and the screen."""
        best = None
        for _ in range(3):
            t = time.perf_counter()
            self.adb.shell("i=0; while [ $i -lt 30000 ]; do i=$((i+1)); done")
            ms = (time.perf_counter() - t) * 1000
            best = ms if best is None else min(best, ms)
        mem = re.search(r"MemTotal:\s+(\d+)", self.adb.shell("cat /proc/meminfo"))
        info = {"calibration_ms": round(best, 1), "factor": round(best / REFERENCE_CAL_MS, 3), "cores": self.ncores,
                "ram_mb": int(mem[1]) // 1024 if mem else None, "api": self.adb.prop("ro.build.version.sdk"),
                "model": self.adb.prop("ro.product.model"), "hardware": self.adb.prop("ro.hardware"),
                "emulator": self.adb.prop("ro.hardware") in ("ranchu", "goldfish"), "screen": self.adb.screen_size(),
                "host_load": os.getloadavg()[0] if hasattr(os, "getloadavg") else None}
        self.cal_ms = best
        return info

    # ---- raw samples -------------------------------------------------------------------
    def _threads(self, pid: int) -> dict[str, int]:
        return parse_thread_stats(self.adb.shell(f"for f in /proc/{pid}/task/*/stat; do cat $f; echo; done"), pid)

    def _mem(self) -> dict[str, float]:
        return parse_meminfo(self.adb.shell("dumpsys meminfo com.devcrafthouse.simblossom", timeout=60))

    def _gfx_reset(self) -> None:
        self.adb.shell("dumpsys gfxinfo com.devcrafthouse.simblossom reset")

    def _gfx(self) -> dict:
        return parse_framestats(self.adb.shell("dumpsys gfxinfo com.devcrafthouse.simblossom framestats", timeout=60))

    def sample_window(self, seconds: float, action=None, with_memory: bool = False) -> dict:
        """Runs `action` (or idles) and returns CPU/frame/memory figures for exactly that window."""
        pid = self.adb.pid()
        if pid is None:
            return {"error": "app not running"}
        mem0 = self._mem() if with_memory else {}
        self._gfx_reset()
        t0_threads = self._threads(pid)
        t0 = time.perf_counter()
        result = action() if action else time.sleep(seconds)
        wall = time.perf_counter() - t0
        if action and wall < seconds:
            time.sleep(seconds - wall)
            wall = time.perf_counter() - t0
        t1_threads = self._threads(pid)
        gfx = self._gfx()
        mem1 = self._mem() if with_memory else {}
        cpu = {g: (t1_threads.get(g, 0) - t0_threads.get(g, 0)) * 1000 // CLK_TCK for g in set(t0_threads) | set(t1_threads)}
        total_ms = sum(cpu.values())
        out = {"wall_s": round(wall, 3), "cpu_ms_by_thread": cpu, "cpu_ms": total_ms,
               "cpu_pct_core": round(total_ms / (wall * 1000) * 100, 1), "cpu_pct_all": round(total_ms / (wall * 1000 * self.ncores) * 100, 1),
               "gfx": gfx, "result": result}
        if with_memory:
            out["mem_before"], out["mem_after"] = mem0, mem1
        return out

    def baseline(self, screen: str, seconds: float = 1.5) -> dict:
        """Idle cost of just showing `screen`, cached per screen."""
        if screen not in self.baselines:
            self.baselines[screen] = self.sample_window(seconds)
        return self.baselines[screen]

    # ---- the public wrapper ------------------------------------------------------------
    @contextmanager
    def measure(self, name: str, mechanic: str, area: str = "ui", screen: str = "", settle: float = 0.8, memory: bool = False, repeat: int = 1):
        """Wraps one user-level action.

            with perf.measure("farm.plant", "farming", area="input", screen="farm") as m:
                ui.tap("farm.action")
                m.latency_to(lambda: ...)   # optional: sets latency_ms from a condition

        Records CPU, frames and (optionally) memory over the action plus `settle` seconds, minus the idle baseline of `screen`.
        """
        box = _Box()
        if not self.enabled:
            yield box
            return
        base = self.baseline(screen) if screen else None
        pid = self.adb.pid()
        mem0 = self._mem() if memory and pid else {}
        if pid:
            self._gfx_reset()
        t0_threads = self._threads(pid) if pid else {}
        t0 = time.perf_counter()
        yield box
        elapsed = time.perf_counter() - t0
        if elapsed < settle:
            time.sleep(settle - elapsed)
        wall = time.perf_counter() - t0
        pid2 = self.adb.pid()
        if not pid or not pid2:
            self.rec.check(f"perf.alive.{name}", "stability", "fail", "the app was not running after the action")
            return
        t1_threads = self._threads(pid2)
        gfx = self._gfx()
        mem1 = self._mem() if memory else {}
        cpu_ms = sum((t1_threads.get(g, 0) - t0_threads.get(g, 0)) for g in set(t0_threads) | set(t1_threads)) * 1000 // CLK_TCK
        base_rate = (base["cpu_ms"] / base["wall_s"]) if base and base.get("wall_s") else 0.0  # idle CPU ms per second
        net_cpu = max(0.0, cpu_ms - base_rate * wall)
        factor = max(0.05, self.cal_ms / REFERENCE_CAL_MS)
        row = {
            "name": name, "mechanic": mechanic, "area": area, "screen": screen, "device": self.device, "build": self.build,
            "wall_ms": round(wall * 1000), "latency_ms": box.latency_ms,
            "cpu_ms": cpu_ms, "cpu_ms_delta": round(cpu_ms - base_rate * wall), "net_cpu_ms": round(net_cpu),
            "cpu_pct_core": round(cpu_ms / (wall * 1000) * 100, 1), "cpu_pct_all": round(cpu_ms / (wall * 1000 * self.ncores) * 100, 1),
            "net_cpu_normalised_ms": round(net_cpu / factor), "latency_normalised_ms": round(box.latency_ms / factor) if box.latency_ms is not None else None,
            "frames": gfx.get("frames_sampled"), "frame_p95_ms": gfx.get("frame_p95_ms"), "frame_max_ms": gfx.get("frame_max_ms"),
            "jank_pct": round(100 * gfx["janky"] / gfx["frames"], 1) if gfx.get("frames") else None,
            "gpu_p95_ms": gfx.get("gpu_p95_ms"), "gpu_emulated": self.adb.prop("ro.hardware") in ("ranchu", "goldfish"),
            "cpu_ms_by_group": {g: (t1_threads.get(g, 0) - t0_threads.get(g, 0)) * 1000 // CLK_TCK for g in set(t0_threads) | set(t1_threads)},
            "host_load": os.getloadavg()[0] if hasattr(os, "getloadavg") else None, "repeat": repeat,
        }
        if memory:
            row["pss_before_mb"], row["pss_after_mb"] = mem0.get("total_pss"), mem1.get("total_pss")
            if mem0.get("total_pss") is not None and mem1.get("total_pss") is not None:
                row["pss_delta_mb"] = round(mem1["total_pss"] - mem0["total_pss"], 1)
            row["mem_after"] = mem1
        if base:
            row["baseline_cpu_pct_core"] = round(base["cpu_ms"] / (base["wall_s"] * 1000) * 100, 1)
            row["baseline_frame_p95_ms"] = base["gfx"].get("frame_p95_ms")
        self.rec.measurement(row)


class _Box:
    latency_ms: float | None = None

    def set_latency(self, ms: float) -> None:
        self.latency_ms = ms
