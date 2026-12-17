"""One object a suite receives: the device, the UI driver, the debug guard, the recorder, perf, the coverage ledger and helpers."""
from __future__ import annotations

import time
from dataclasses import dataclass, field
from pathlib import Path

from .adb import Adb
from .coverage import Ledger
from .guard import DebugGuard
from .perf import Perf
from .results import Recorder
from .state import GameState, read_state
from .ui import Ui, UiMap


@dataclass
class Context:
    adb: Adb
    rec: Recorder
    repo: Path
    build: str
    device: str
    ncores: int
    ledger: Ledger
    deadline: float = 0.0  # epoch seconds after which suites should stop cleanly (0 = none)
    heap: object = None  # a sbtest.heapdump.HeapDumper when the run takes heap snapshots (--heapdumps), else None
    fast: bool = False  # switch on the app's Instant move and Animations off once a real walk has been checked (sbtest/speed.py)
    guard: DebugGuard = field(init=False)
    ui: Ui = field(init=False)
    perf: Perf = field(init=False)
    shots: int = 0

    def __post_init__(self):
        self.guard = DebugGuard(self.adb, self.rec.log)
        self.ui = Ui(self.adb, self.guard, on_tap=self.ledger.on_tap, on_map=self.ledger.on_map)
        self.perf = Perf(self.adb, self.rec, self.device, self.build, self.ncores)

    # ---- time budget ------------------------------------------------------------------
    def out_of_time(self) -> bool:
        return bool(self.deadline) and time.time() > self.deadline

    # ---- recording helpers --------------------------------------------------------------
    def shot(self, name: str) -> str:
        self.shots += 1
        rel = f"screens/{self.shots:04d}-{name}.png"
        self.adb.screenshot(self.rec.folder / rel)
        return rel

    def check(self, check_id: str, mechanic: str, ok: bool | str, detail: str = "", shot_on_fail: bool = True) -> bool:
        failed = ok in (False, "fail", "softlock")
        shot = self.shot(check_id.replace(".", "-")[:40]) if failed and shot_on_fail else None
        self.rec.check(check_id, mechanic, ok, detail, shot)
        return ok is True or ok == "pass"

    def alive(self, where: str) -> bool:
        """The app is still running and has logged no crash."""
        crashes = self.adb.crash_lines()
        ok = self.adb.alive() and not crashes
        if not ok:
            self.rec.check(f"stability.alive.{where}", "stability", "fail", "; ".join(crashes[:3]) or "the app is not running")
        return ok

    def state(self) -> GameState | None:
        return read_state(self.adb, self.guard)

    def map(self) -> UiMap:
        return self.ui.map()

    def tap(self, cid: str, mechanic: str, name: str | None = None, wait: float = 0.7, measured: bool = True, memory: bool = False) -> bool:
        if measured:
            ok, _ = self.ui.tap_measured(cid, self.perf, name or f"tap {cid}", mechanic, wait=wait, memory=memory)
            return ok
        return self.ui.tap(cid, wait)

    def tap_check(self, cid: str, mechanic: str, expect=None, wait: float = 0.8, measured: bool = True, name: str | None = None) -> bool:
        """Taps a control and records a check: it existed, was tapped, and (if given) the next map satisfies expect(map)."""
        ok = self.tap(cid, mechanic, name=name, wait=wait, measured=measured)
        if not ok:
            return self.check(f"{mechanic}.tap.{cid}", mechanic, False, f"control {cid} not on screen or disabled")
        if expect is None:
            return self.check(f"{mechanic}.tap.{cid}", mechanic, self.alive(cid))
        m = self.ui.wait_for(expect, timeout=6, what=cid)
        return self.check(f"{mechanic}.tap.{cid}", mechanic, m is not None, "" if m else f"expected result not seen after tapping {cid}; now on {self.ui.last.top()}")

    def restart_app(self, timeout: float = 90) -> float:
        """Force-stop and cold start; returns the TotalTime am start -W reports. Waits for the first screen."""
        self.adb.force_stop()
        self.adb.logcat_clear()
        t = self.adb.start_timed()
        m = self.ui.wait_for(lambda m: bool(m.screen), timeout=timeout)
        return t if m else -1

    def heap_tick(self, label: str) -> None:
        """A heap snapshot when --heapdumps is on and the interval has passed since the last one."""
        if self.heap is not None:
            self.heap.tick(label)
