"""Thin adb wrapper: one Adb object per device serial. Everything the suite does to a phone goes through here."""
from __future__ import annotations

import os
import re
import shutil
import subprocess
import time
from dataclasses import dataclass
from pathlib import Path

PACKAGE = "com.devcrafthouse.simblossom"
ACTIVITY = f"{PACKAGE}/crc64f3a1ec6dc2b2d4c0.MainActivity"  # resolved at runtime by Adb.launch(); this is only a fallback
DEBUG_ACTION = f"{PACKAGE}.DEBUG"

LOG_LINE = re.compile(r"^\s*(?P<ts>\d+\.\d+)\s+\d+\s+\d+\s+[VDIWEF]\s+(?P<tag>[^:]*?)\s*:\s?(?P<msg>.*)$")


def find_adb() -> str:
    """adb from $SB_ADB, $ANDROID_HOME/platform-tools, ~/Android/Sdk or PATH."""
    candidates = [os.environ.get("SB_ADB")]
    for home in (os.environ.get("ANDROID_HOME"), os.environ.get("ANDROID_SDK_ROOT"), str(Path.home() / "Android" / "Sdk"),
                 str(Path.home() / "AppData" / "Local" / "Android" / "Sdk")):
        if home:
            candidates += [str(Path(home) / "platform-tools" / "adb"), str(Path(home) / "platform-tools" / "adb.exe")]
    candidates.append(shutil.which("adb"))
    for c in candidates:
        if c and Path(c).exists():
            return c
    raise RuntimeError("adb not found: set SB_ADB or ANDROID_HOME")


@dataclass
class LogLine:
    ts: float  # epoch seconds from the device clock (0 when the line carried none)
    msg: str


class Adb:
    def __init__(self, serial: str | None = None, adb: str | None = None):
        self.adb = adb or find_adb()
        self.serial = serial

    # ---- raw commands -------------------------------------------------------------------
    def _base(self) -> list[str]:
        return [self.adb] + (["-s", self.serial] if self.serial else [])

    def run(self, *args: str, timeout: float = 60, check: bool = False) -> str:
        p = subprocess.run(self._base() + list(args), capture_output=True, text=True, timeout=timeout, errors="replace")
        if check and p.returncode != 0:
            raise RuntimeError(f"adb {' '.join(args)} failed: {p.stderr.strip() or p.stdout.strip()}")
        return p.stdout

    def shell(self, command: str, timeout: float = 60) -> str:
        return self.run("shell", command, timeout=timeout)

    # ---- device -------------------------------------------------------------------------
    def wait_boot(self, timeout: float = 240) -> None:
        end = time.time() + timeout
        self.run("wait-for-device", timeout=timeout)
        while time.time() < end:
            if self.shell("getprop sys.boot_completed").strip() == "1":
                return
            time.sleep(2)
        raise TimeoutError("device did not finish booting")

    def prop(self, name: str) -> str:
        return self.shell(f"getprop {name}").strip()

    def screen_size(self) -> tuple[int, int]:
        m = re.search(r"(\d+)x(\d+)", self.shell("wm size"))
        return (int(m.group(1)), int(m.group(2))) if m else (1080, 2400)

    def display_size(self) -> tuple[int, int] | None:
        """The current (rotated) display size in pixels, as taps are measured."""
        m = re.search(r"cur=(\d+)x(\d+)", self.shell("dumpsys window displays | grep -m1 'cur='"))
        return (int(m[1]), int(m[2])) if m else None

    # ---- app ----------------------------------------------------------------------------
    def installed(self) -> bool:
        return PACKAGE in self.shell(f"pm list packages {PACKAGE}")

    def uninstall(self) -> None:
        self.run("uninstall", PACKAGE)

    def install_apk(self, apk: str) -> None:
        out = self.run("install", "-r", "-g", apk, timeout=300)
        if "Success" not in out:
            raise RuntimeError(f"install failed: {out.strip()}")

    def force_stop(self) -> None:
        self.shell(f"am force-stop {PACKAGE}")

    def launch(self) -> float:
        """Starts the app with am start -W and returns its TotalTime in ms (the cold-start figure Android reports)."""
        out = self.shell(f"monkey -p {PACKAGE} -c android.intent.category.LAUNCHER 1")
        return 0.0 if "No activities" in out else 1.0

    def start_timed(self) -> int:
        """Cold start through the launcher intent with am start -W; returns TotalTime ms (-1 when unknown)."""
        comp = self.run("shell", "cmd", "package", "resolve-activity", "--brief", PACKAGE).strip().splitlines()
        target = comp[-1].strip() if comp else ""
        out = self.shell(f"am start -W -n {target}", timeout=90)
        m = re.search(r"TotalTime:\s*(\d+)", out)
        return int(m.group(1)) if m else -1

    def pid(self) -> int | None:
        out = self.shell(f"pidof {PACKAGE}").strip().split()
        return int(out[0]) if out else None

    def alive(self) -> bool:
        return self.pid() is not None

    # ---- input --------------------------------------------------------------------------
    def tap(self, x: int, y: int) -> None:
        self.shell(f"input tap {x} {y}")

    def tap_timed(self, x: int, y: int) -> float:
        """Taps and returns the device clock (epoch seconds) at the moment of the tap, for latency against logcat timestamps."""
        out = self.shell(f"date +%s.%N; input tap {x} {y}").strip().splitlines()
        try:
            return float(out[0])
        except (ValueError, IndexError):
            return 0.0

    def swipe(self, x1: int, y1: int, x2: int, y2: int, ms: int = 300) -> None:
        self.shell(f"input swipe {x1} {y1} {x2} {y2} {ms}")

    def key(self, name: str) -> None:
        self.shell(f"input keyevent {name}")

    def back(self) -> None:
        self.key("KEYCODE_BACK")

    # ---- debug bus ----------------------------------------------------------------------
    def broadcast(self, command: str) -> None:
        """Sends one debug command. Only sbtest.guard.DebugGuard should call this."""
        self.shell(f"am broadcast -a {DEBUG_ACTION} -p {PACKAGE} --es cmd '{command}'")

    # ---- logcat -------------------------------------------------------------------------
    def logcat_clear(self) -> None:
        self.run("logcat", "-c")

    def logcat(self, *tags: str) -> list[LogLine]:
        spec = [f"{t}:V" for t in tags] + ["*:S"]
        out = self.run("logcat", "-d", "-v", "threadtime", "-v", "epoch", *spec, timeout=60)
        lines: list[LogLine] = []
        for raw in out.splitlines():
            m = LOG_LINE.match(raw)
            if m:
                lines.append(LogLine(float(m["ts"]), m["msg"]))
            elif raw and not raw.startswith("-----"):
                lines.append(LogLine(0.0, raw))
        return lines

    def crash_lines(self) -> list[str]:
        """Fatal exceptions and ANRs for the app since the log was cleared."""
        out = self.run("logcat", "-d", "-v", "brief", "-b", "crash,main,system", "*:E", timeout=60)
        hits = []
        for line in out.splitlines():
            if "FATAL EXCEPTION" in line or "ANR in " + PACKAGE in line or ("Process: " + PACKAGE) in line or "am_crash" in line and PACKAGE in line:
                hits.append(line.strip())
        return hits

    # ---- files --------------------------------------------------------------------------
    def screenshot(self, path: Path) -> None:
        path.parent.mkdir(parents=True, exist_ok=True)
        p = subprocess.run(self._base() + ["exec-out", "screencap", "-p"], capture_output=True, timeout=60)
        path.write_bytes(p.stdout)

    def pull(self, remote: str, local: Path) -> bool:
        local.parent.mkdir(parents=True, exist_ok=True)
        out = self.run("pull", remote, str(local), timeout=120)
        return local.exists() and "error" not in out.lower()
