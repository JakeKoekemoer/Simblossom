"""Tap every button: from the farm, tap each control on each screen reached (depth-first), record what opened, and come back.

Runs after the play-through, on whatever farm is left. Destructive or state-ruining controls are never tapped (DENY): deleting saves, quitting,
restoring a backup, and the debug menu (which would break the no-cheating rule). Every tap is a coverage entry; every screen reached is a check.
"""
from __future__ import annotations

import re
import time

from ..game import Game
from ..speed import go_fast
from ..heapdump import check_screens_released

MECH = "sweep"
DENY = re.compile(r"(delete|erase|wipe|restore\.(confirm|apply|go)|quit\.quit|reset|farm\.hud\.debug|^debug\.|slot\d\.new|crash|newfarm\.next|tutorial\.skip|"
                  r"endofday\.sleep|counter\.buy$|counter\.sell|\.sellall|sellchosen|upgrades\.book|kitchen\.cook|kitchen\.send|slips\.send|confirm|savequit|menu\.quit|exit)", re.I)
SKIP_WORLD = re.compile(r"^farm\.world\.(decor|clutter|debris|plot)")
MAX_DEPTH = 5
MAX_TAPS = 1500


class Sweep:
    """Breadth-first: every screen found is remembered with the taps that reach it from the farm. Each screen is then visited by replaying
    those taps, and every control on it is tapped once; a tap that opens a new screen queues that screen. Nothing needs to be remembered
    about the game, only the way in."""

    def __init__(self, ctx):
        self.ctx = ctx
        self.g = Game(ctx)
        self.ui = ctx.ui
        self.tapped: set[tuple[str, str]] = set()  # (screen/panel, control id)
        self.paths: dict[str, list[str]] = {}  # screen key -> control ids that reach it from the farm
        self.offscreen: set[tuple[str, str]] = set()
        self.taps = 0

    def where(self, m) -> str:
        return f"{m.screen}/{m.panels[-1]}" if m.panels else (m.screen or "?")

    def replay(self, path: list[str]) -> bool:
        self.g.to_farm()
        for cid in path:
            m = self.ui.map()
            if cid not in m.controls or not self.ui.tap(cid, 1.1, m):
                return False
        return True

    def explore(self, key: str) -> None:
        path = self.paths[key]
        if not self.replay(path) or self.where(self.ui.map()) != key:
            return
        m = self.ui.map()
        self.ctx.rec.event("sweep.screen", screen=key, depth=len(path), controls=len(m.controls))
        while True:  # the controls are read again after every tap: a tab or a toggle on the same screen can show new ones
            if self.taps >= MAX_TAPS or self.ctx.out_of_time():
                return
            m = self.ui.map()
            if self.where(m) != key:
                if not self.replay(path) or self.where(self.ui.map()) != key:
                    return
                m = self.ui.map()
            cid = next((c.id for c in m.controls.values() if c.enabled and (key, c.id) not in self.tapped and not DENY.search(c.id)
                        and not SKIP_WORLD.match(c.id) and not c.id.endswith((".scrim", ".canvas", ".panel", ".card"))), None)
            if cid is None:
                break
            c = m.controls[cid]
            if cid.startswith("farm.world.") and not self.ui.on_screen(c, m):
                self.g.reveal(cid)  # pans the farm so the building or lot is in view
                m = self.ui.map()
                c = m.controls.get(cid, c)
            if not self.ui.on_screen(c, m):
                self.offscreen.add((key, cid))
                self.tapped.add((key, cid))
                continue
            self.tapped.add((key, cid))
            self.taps += 1
            self.ui.tap(cid, 1.0, m)
            m2 = self.ui.map()
            there = self.where(m2)
            if there != key and there not in self.paths and len(path) < MAX_DEPTH and there != "?":
                self.paths[there] = path + [cid]
            if not self.ctx.alive(cid):
                self.ctx.check(f"sweep.crash.{cid}", MECH, False, f"the app died or logged a crash after tapping {cid} on {key}")
                raise RuntimeError("app crashed during sweep")
        self.done.add(key)

    def seed_routes(self) -> None:
        """Ways in that a blind search over the farm would not find: every village place by the map's Go button, every building card (and its
        alternative actions), and the settings tabs."""
        seeds: list[list[str]] = []
        for place in ("mill", "store", "cafe", "bus", "depot", "inn", "workshop", "market", "school", "care", "toolshop", "pond", "forest", "quarry", "mine"):
            seeds.append(["farm.hud.map", f"map.building.{place}"])
            seeds.append(["farm.hud.map", f"map.building.{place}", "map.card.go"])
        s = self.ctx.state() or {}
        for b in sorted(s.get("buildings", {})):
            seeds.append([f"farm.world.building:{b}"])
            for alt in ("upgrades", "kitchen", "bed", "details", "digup"):
                seeds.append([f"farm.world.building:{b}", f"farm.action.alt.farm.card.{alt}"])
        for tab in ("sound", "display", "play", "access", "data", "about"):
            seeds.append(["farm.hud.menu", "menu.settings", f"settings.tab.{tab}"])
        for seed in seeds:
            key = None
            if self.replay(seed):
                m = self.ui.map()
                key = self.where(m)
            if key and key not in self.paths and key != "?":
                self.paths[key] = seed
            if self.ctx.out_of_time():
                return

    def run(self) -> None:
        self.done: set[str] = set()
        self.g.to_farm()
        go_fast(self.ctx, self.g)  # fast mode only, after a real walk has been checked
        first = self.where(self.ui.map())
        self.paths[first] = []
        self.seed_routes()
        while True:
            todo = [k for k in self.paths if k not in self.done]
            if not todo or self.taps >= MAX_TAPS or self.ctx.out_of_time():
                break
            self.explore(todo[0])
            self.done.add(todo[0])
            self.ctx.heap_tick(f"sweep-{self.taps}taps")
        check_screens_released(self.ctx, self.g, "after-sweep")


def run(ctx) -> None:
    sw = Sweep(ctx)
    m0 = ctx.ui.map()
    if m0.screen is None or (m0.screen == "title" and not m0.has("title.slot1.continue")):  # not running, or a title screen that lost its controls
        ctx.adb.shell("am force-stop com.devcrafthouse.simblossom")
        time.sleep(2)
        ctx.adb.shell("monkey -p com.devcrafthouse.simblossom -c android.intent.category.LAUNCHER 1")
        ctx.ui.wait_for(lambda m: m.screen is not None, 40)
    if ctx.ui.map().screen == "title" and ctx.ui.map().has("title.slot1.continue"):
        ctx.ui.tap("title.slot1.continue", 3.0)
    sw.g.settle()
    sw.g.to_farm()
    sw.g.zoom_out()
    try:
        sw.run()
    except RuntimeError:
        pass
    ctx.check("sweep.screens", MECH, len(sw.paths) > 5, f"{len(sw.paths)} screens/panels reached, {sw.taps} taps, {len(sw.offscreen)} controls below the fold")
    ctx.rec.extra["sweep"] = {"screens": {k: v for k, v in sorted(sw.paths.items())}, "taps": sw.taps,
                              "offscreen": sorted(f"{a}:{b}" for a, b in sw.offscreen)}
