"""Tap every button: from the farm, tap each control on each screen reached (depth-first), record what opened, and come back.

Runs after the play-through, on whatever farm is left. Destructive or state-ruining controls are never tapped (DENY): deleting saves, quitting,
restoring a backup, and the debug menu (which would break the no-cheating rule). Every tap is a coverage entry; every screen reached is a check.
"""
from __future__ import annotations

import re

from ..game import Game

MECH = "sweep"
DENY = re.compile(r"(delete|erase|wipe|restore\.(confirm|apply|go)|quit\.quit|reset|farm\.hud\.debug|^debug\.|slot\d\.new|crash|newfarm\.next|tutorial\.skip|"
                  r"endofday\.sleep|counter\.buy$|counter\.sell|\.sellall|sellchosen|upgrades\.book|kitchen\.cook|kitchen\.send|slips\.send|confirm)", re.I)
SKIP_WORLD = re.compile(r"^farm\.world\.(decor|clutter|debris|plot)")
MAX_DEPTH = 3
MAX_TAPS = 700


class Sweep:
    def __init__(self, ctx):
        self.ctx = ctx
        self.g = Game(ctx)
        self.ui = ctx.ui
        self.tapped: set[tuple[str, str]] = set()  # (screen/panel, control id)
        self.reached: set[str] = set()
        self.taps = 0

    def where(self, m) -> str:
        return f"{m.screen}/{m.panels[-1]}" if m.panels else (m.screen or "?")

    def visit(self, depth: int) -> None:
        m = self.ui.map()
        here = self.where(m)
        if here not in self.reached:
            self.reached.add(here)
            self.ctx.rec.event("sweep.screen", screen=here, depth=depth, controls=len(m.controls))
        for cid in [c.id for c in m.controls.values() if c.enabled]:
            if self.taps >= MAX_TAPS or self.ctx.out_of_time():
                return
            key = (here, cid)
            if key in self.tapped or DENY.search(cid) or SKIP_WORLD.match(cid) or cid.endswith((".scrim", ".canvas", ".panel", ".card")):
                continue
            self.tapped.add(key)
            m = self.ui.map()  # positions may have moved
            if self.where(m) != here or cid not in m.controls:
                self.g.to_farm()
                if depth == 0:
                    continue
                return
            self.taps += 1
            self.ui.tap(cid, 0.9, m)
            m2 = self.ui.map()
            if self.where(m2) != here and depth < MAX_DEPTH:
                self.visit(depth + 1)
            if self.where(self.ui.map()) != here:
                self.g.to_farm()
                if depth > 0:
                    return
            if not self.ctx.alive(cid):
                self.ctx.check(f"sweep.crash.{cid}", MECH, False, f"the app died or logged a crash after tapping {cid} on {here}")
                raise RuntimeError("app crashed during sweep")


def run(ctx) -> None:
    sw = Sweep(ctx)
    sw.g.settle()
    sw.g.to_farm()
    sw.g.zoom_out()
    try:
        sw.visit(0)
    except RuntimeError:
        pass
    ctx.check("sweep.screens", MECH, len(sw.reached) > 5, f"{len(sw.reached)} screens/panels reached, {sw.taps} taps")
    ctx.rec.extra["sweep"] = {"screens": sorted(sw.reached), "taps": sw.taps}
