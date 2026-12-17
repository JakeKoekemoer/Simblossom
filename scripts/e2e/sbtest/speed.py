"""Speed-ups for functional runs: the app's Debug "Instant move" and "Animations off" switches.

They are only switched on after a real tap-to-walk has been checked in this run (`manual_walk_verified`), and only when the run is
in fast mode (functional runs by default; performance runs keep real walking and animations so their numbers stay honest).
"""
from __future__ import annotations

import math
import re
import time

WHERE = re.compile(r"farmer x=(?P<x>-?[\d.]+) y=(?P<y>-?[\d.]+)")


def read_note(adb, guard, command: str, prefix: str, timeout: float = 6.0) -> str | None:
    """Sends a read-only debug command and returns the first probe note that starts with `prefix` (without the 'note ' word)."""
    adb.logcat_clear()
    guard.send(command)
    end = time.time() + timeout
    while time.time() < end:
        time.sleep(0.4)
        for line in adb.logcat("SBUI"):
            i = line.msg.find("note " + prefix)
            if i >= 0:
                return line.msg[i + 5:]
    return None


def farmer_at(adb, guard) -> tuple[float, float] | None:
    note = read_note(adb, guard, "where", "farmer ")
    m = WHERE.search(note or "")
    return (float(m["x"]), float(m["y"])) if m else None


def verify_walk(ctx, game, target: str = "building:cottage") -> bool:
    """Taps a world target and checks the farmer really walked there (position moved, its card opened). Sets manual_walk_verified."""
    if ctx.guard.flags.get("manual_walk_verified"):
        return True
    game.to_farm()
    before = farmer_at(ctx.adb, ctx.guard)
    if game.reveal(f"farm.world.{target}") is None or before is None:
        ctx.check("movement.walk", "farming", False, f"could not start the walk check (target on screen: {before is not None})")
        return False
    ctx.ui.tap(f"farm.world.{target}", 0.8)
    # arriving opens the target's card; on the first visit a story scene may open on top of it ("You think...")
    card = ctx.ui.wait_for(lambda m: any(p.startswith("farm.card") or p == "scene" for p in m.panels) or m.screen == "scene", 30, poll=1.0)
    after = farmer_at(ctx.adb, ctx.guard)
    moved = math.dist(before, after) if after else 0.0
    ok = card is not None and moved > 20
    what = "nothing opened" if card is None else f"{', '.join(card.panels) or card.screen} opened"
    ctx.check("movement.walk", "farming", ok, f"tapped {target}: the farmer walked {moved:.0f} units and {what}")
    game.to_farm()
    if ok:
        ctx.guard.verified("manual_walk_verified")
    return ok


def go_fast(ctx, game) -> bool:
    """In fast mode, after the walk check: instant move on, animations off. Returns True when both were switched on."""
    if not ctx.fast or not verify_walk(ctx, game):
        return False
    if ctx.guard.flags.get("fast_on"):
        return True
    a = read_note(ctx.adb, ctx.guard, "instantmove on", "instantmove ")
    b = read_note(ctx.adb, ctx.guard, "animations off", "animations ")
    ok = a == "instantmove on" and b == "animations off"
    ctx.check("debug.fastmode", "debug", ok, f"instant move: {a!r}, animations: {b!r}")
    ctx.guard.flags["fast_on"] = ok
    return ok
