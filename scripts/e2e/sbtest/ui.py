"""The SBUI control map: parse logcat, find and tap controls, wait for screens, toasts and notes."""
from __future__ import annotations

import re
import time
from dataclasses import dataclass, field

from .adb import Adb, LogLine

SCREEN = re.compile(r"^screen=(\S+)(?:\s+panels=(\S*))?")
CTRL = re.compile(r'^ctrl id=(\S+) x=(-?\d+) y=(-?\d+) w=(\d+) h=(\d+) enabled=(\w+) label="(.*)"$')
TOAST = re.compile(r'^toast="(.*)"$')
VIEW = re.compile(r"^note view w=(\d+) h=(\d+)")


@dataclass
class Ctrl:
    id: str
    x: int
    y: int
    w: int
    h: int
    enabled: bool
    label: str

    @property
    def px(self) -> int:
        return self.cx

    @property
    def py(self) -> int:
        """Where to tap: the middle, except for buildings, whose hit area is the lower body (a tap in the roof does nothing)."""
        if self.id.startswith("farm.world.building:"):
            return self.y + int(self.h * 0.70)
        if self.id.startswith("deliver.pack."):  # the last crate's button sits against the Set off button, whose hit area reaches up into its middle
            return self.y + int(self.h * 0.25)
        return self.cy

    @property
    def cx(self) -> int:
        return self.x + self.w // 2

    @property
    def cy(self) -> int:
        return self.y + self.h // 2


@dataclass
class UiMap:
    screen: str | None = None
    panels: list[str] = field(default_factory=list)
    controls: dict[str, Ctrl] = field(default_factory=dict)
    toasts: list[str] = field(default_factory=list)
    notes: list[str] = field(default_factory=list)
    view_w: int = 0
    view_h: int = 0
    stamp: float = 0.0  # device time of the screen line

    def has(self, cid: str) -> bool:
        return cid in self.controls

    def find(self, pattern: str) -> list[Ctrl]:
        rx = re.compile(pattern)
        return [c for c in self.controls.values() if rx.search(c.id)]

    def labels(self) -> str:
        return " | ".join(c.label for c in self.controls.values() if c.label)

    def top(self) -> str:
        return self.panels[-1] if self.panels else (self.screen or "")


def parse(lines: list[LogLine]) -> UiMap:
    """The latest layout pass: a screen= line starts a new pass and replaces the control list; toasts and notes accumulate."""
    m = UiMap()
    for line in lines:
        text = line.msg
        if (s := SCREEN.match(text)):
            m.screen = s[1]
            m.panels = [p for p in (s[2] or "").split(",") if p]
            m.controls = {}
            m.stamp = line.ts
        elif (c := CTRL.match(text)):
            m.controls[c[1]] = Ctrl(c[1], int(c[2]), int(c[3]), int(c[4]), int(c[5]), c[6] == "true", c[7])
        elif (t := TOAST.match(text)):
            m.toasts.append(t[1])
        elif (v := VIEW.match(text)):
            m.view_w, m.view_h = int(v[1]), int(v[2])
        elif text.startswith("note "):
            m.notes.append(text[5:])
    return m


class Ui:
    """Drives the app. `guard` is the DebugGuard (probe/state only here); `on_tap` lets the recorder keep a coverage ledger."""

    def __init__(self, adb: Adb, guard, on_tap=None, on_map=None):
        self.adb = adb
        self.guard = guard
        self.on_tap = on_tap
        self.on_map = on_map
        self.view = (2400, 1080)
        self.last: UiMap = UiMap()
        self.taps = 0

    # ---- reading --------------------------------------------------------------------------
    def map(self, settle: float = 0.45, timeout: float = 6.0, fresh: bool = True) -> UiMap:
        """Asks the app to report again and returns the new map. Clears logcat first so only the new pass is read."""
        if fresh:
            self.adb.logcat_clear()
            self.guard.send("probe")
        end = time.time() + timeout
        m = UiMap()
        while time.time() < end:
            time.sleep(settle)
            m = parse(self.adb.logcat("SBUI"))
            if m.screen:
                break
        size = self.adb.display_size()
        if size:
            self.view = size
        elif m.view_w:
            self.view = (m.view_w, m.view_h)
        self.last = m
        if self.on_map:
            self.on_map(m)
        return m

    def wait_for(self, predicate, timeout: float = 10.0, poll: float = 0.6, what: str = "condition") -> UiMap | None:
        """Polls fresh maps until predicate(map) is true. Returns the map, or None on timeout."""
        end = time.time() + timeout
        while True:
            m = self.map()
            try:
                if predicate(m):
                    return m
            except Exception:
                pass
            if time.time() >= end:
                return None
            time.sleep(poll)

    def wait_screen(self, screen: str, timeout: float = 10.0) -> UiMap | None:
        return self.wait_for(lambda m: m.screen == screen, timeout, what=f"screen {screen}")

    def wait_ctrl(self, cid: str, timeout: float = 10.0) -> UiMap | None:
        return self.wait_for(lambda m: m.has(cid), timeout, what=f"control {cid}")

    # ---- acting ---------------------------------------------------------------------------
    def on_screen(self, c: Ctrl, m: "UiMap | None" = None) -> bool:
        """Inside the view and not under a HUD control (date, charm chip, buttons, dock): a tap there would hit the HUD instead."""
        w, h = self.view
        x, y = c.px, c.py
        top = 130 if c.id.startswith('farm.world') else 40  # the date and task chips sit along the top of the farm
        if not (40 <= x < w - 40 and top <= y < h - 40):
            return False
        m = m or self.last
        if m is not None and c.id.startswith("farm.world"):
            for o in m.controls.values():
                if o.id.startswith(("farm.hud.", "farm.dock", "farm.action", "farm.moon")) and o.w > 0 and o.x - 12 <= x <= o.x + o.w + 12 and o.y - 12 <= y <= o.y + o.h + 12:
                    return False
        return True

    def tap_xy(self, x: int, y: int) -> None:
        w, h = self.view
        self.adb.tap(min(w - 10, max(10, x)), min(h - 10, max(10, y)))
        self.taps += 1

    def tap(self, cid: str, wait: float = 0.7, m: UiMap | None = None) -> bool:
        """Taps a control by AutomationId (re-reading the map first unless given one). False when it is not there or disabled."""
        m = m or self.map()
        c = m.controls.get(cid)
        if c is None or not c.enabled or not self.on_screen(c):
            return False
        if self.on_tap:
            self.on_tap(cid, m)
        self.tap_xy(c.px, c.py)
        time.sleep(wait)
        return True

    def tap_measured(self, cid: str, perf=None, name: str | None = None, mechanic: str = "ui", area: str = "input", wait: float = 0.7,
                     screen: str = "", memory: bool = False) -> tuple[bool, float | None]:
        """Taps a control; records CPU/frames/latency for the action. Latency = device time from the tap to the app's next layout report."""
        m = self.map()
        c = m.controls.get(cid)
        if c is None or not c.enabled or not self.on_screen(c):
            return False, None
        if self.on_tap:
            self.on_tap(cid, m)
        latency: list[float | None] = [None]

        def act():
            w, h = self.view
            t0 = self.adb.tap_timed(min(w - 10, max(10, c.px)), min(h - 10, max(10, c.py)))
            self.taps += 1
            end = time.time() + 1.6
            while time.time() < end and t0:
                time.sleep(0.15)
                lines = [l for l in self.adb.logcat("SBUI") if l.ts > t0 and l.msg.startswith("screen=")]
                if lines:
                    latency[0] = round((lines[0].ts - t0) * 1000, 1)
                    break

        if perf is not None:
            with perf.measure(name or f"tap.{cid}", mechanic, area=area, screen=screen or (m.screen or ""), settle=wait, memory=memory) as box:
                act()
                if latency[0] is not None:
                    box.set_latency(latency[0])
        else:
            act()
            time.sleep(wait)
        return True, latency[0]

    def tap_first(self, pattern: str, wait: float = 0.7) -> str | None:
        m = self.map()
        for c in m.find(pattern):
            if c.enabled and self.tap(c.id, wait, m):
                return c.id
        return None

    def back(self, wait: float = 0.7) -> None:
        self.adb.back()
        time.sleep(wait)

    def toasts_since_clear(self) -> list[str]:
        return parse(self.adb.logcat("SBUI")).toasts
