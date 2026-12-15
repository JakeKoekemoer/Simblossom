"""The practice-farm walkthrough (62 steps) played through the real controls.

A ring (`tutorial.ring`) lights what the step asks for. The follower taps "Next" on read-only steps, otherwise taps the control inside the
ring, otherwise tries the usual alternatives (drag the farm, zoom, the round action button, the moon). Every step is a check, so a step
that cannot be completed shows up by number and title. Skip is only used as a last resort, and is itself recorded as a failure.
"""
from __future__ import annotations

import re
import time

import json
from pathlib import Path

MECH = "tutorial"
CONTENT = Path(__file__).resolve().parents[4] / "src" / "Simblossom.App" / "Resources" / "Raw" / "content" / "tutorial.json"


# Steps that light no ring: the panel's own button is the answer.
NO_RING = {"slept": "endofday.sleep", "panel.endofday": "farm.moon", "market.opened": "marketstall.open", "counter.added": "counter.add", "bought": "counter.buy",
           "sold": "counter.sell", "upgrade.booked": "upgrades.book", "fish.kept": "catch.keep", "stall.fish": "marketstall.fish"}


def waits() -> list[str]:
    """What each step waits for, in order, straight from the game's own tutorial content."""
    data = json.loads(CONTENT.read_text(encoding="utf-8"))
    return [s["wait"] for s in (data["steps"] if isinstance(data, dict) else data)]

STEP = re.compile(r"STEP (\d+) OF (\d+)", re.I)


def _step(m):
    c = m.controls.get("tutorial.step")
    if c:
        s = STEP.search(c.label)
        if s:
            return int(s[1]), int(s[2])
    pill = m.controls.get("tutorial.expand")
    if pill:
        s = STEP.search(pill.label)
        if s:
            return int(s[1]), int(s[2])
    return None


def _title(m) -> str:
    c = m.controls.get("tutorial.title") or m.controls.get("tutorial.expand")
    return c.label if c else ""


def _inside(c, ring, pad=40) -> bool:
    return ring.x - pad <= c.cx <= ring.x + ring.w + pad and ring.y - pad <= c.cy <= ring.y + ring.h + pad


def run(ctx) -> None:
    ui = ctx.ui
    ever_seen = False
    waits_by_step = waits()
    done_steps: dict[int, str] = {}
    stuck = 0
    quiet = 0
    last = None
    for loop in range(2500):
        if ctx.out_of_time():
            break
        m = ctx.map()
        if not (m.has("tutorial.card") or m.has("tutorial.expand") or m.has("tutorial.ring")):
            quiet += 1
            if m.panels and quiet <= 6:  # the card hides behind an open panel: close it, the next step expects it closed
                close = next((c.id for c in m.controls.values() if c.id.endswith(".close") and c.enabled), None)
                if close:
                    ctx.tap(close, MECH, name="tutorial close panel")
                else:
                    ui.back(0.8)
                continue
            if quiet >= 4:
                break
            time.sleep(1.0)
            continue
        quiet = 0
        ever_seen = True
        step = _step(m)
        title = _title(m)
        if step and step != last:
            if last is not None:
                done_steps[last[0]] = done_steps.get(last[0], "")
                ctx.check(f"tutorial.step.{last[0]:02d}", MECH, True, done_steps[last[0]], shot_on_fail=False)
            last = step
            done_steps[step[0]] = title
            stuck = 0
            ctx.rec.log(f"tutorial step {step[0]}/{step[1]}: {title}")
        else:
            stuck += 1
        if loop % 12 == 11 and ctx.alive("tutorial") is False:
            return
        wait = waits_by_step[step[0] - 1] if step and step[0] - 1 < len(waits_by_step) else ""
        if _advance(ctx, m, stuck, wait):
            continue
        if stuck > 14:
            ctx.check(f"tutorial.step.{last[0] if last else 0:02d}", MECH, False, f"stuck on '{title}' after {stuck} tries; labels: {m.labels()[:300]}")
            # last resort: skip, so the rest of the suites can run
            for _ in range(2):
                ui.tap("tutorial.skip", 1.5)
            break
    else:
        ctx.check("tutorial.finished", MECH, False, "did not finish within the loop limit")
    if last is not None and last[0] in done_steps and not any(c["id"] == f"tutorial.step.{last[0]:02d}" for c in ctx.rec.checks):
        ctx.check(f"tutorial.step.{last[0]:02d}", MECH, True, done_steps[last[0]], shot_on_fail=False)
    seen = {int(c["id"].rsplit(".", 1)[1]) for c in ctx.rec.checks if c["id"].startswith("tutorial.step.")}
    for n in range(1, len(waits_by_step) + 1):
        if n not in seen:
            ctx.rec.check(f"tutorial.step.{n:02d}", MECH, "skipped", f"passed too quickly to be observed ({waits_by_step[n - 1]})")
    ctx.check("tutorial.present", MECH, ever_seen, "the walkthrough card was shown after Begin")
    m = ctx.map()
    ctx.check("tutorial.completed", MECH, not (m.has("tutorial.card") or m.has("tutorial.ring")), f"on {m.top()} after {len(done_steps)} steps seen")


def _advance(ctx, m, stuck: int, wait: str) -> bool:
    """One try at the current step. Returns True when it did something."""
    ui = ctx.ui
    w, h = ui.view
    nxt = m.controls.get("tutorial.next")
    if wait == "next" or (nxt and nxt.enabled and stuck > 3):
        return ctx.tap("tutorial.next", MECH, name="tutorial next", wait=0.9)
    if m.has("tutorial.expand") and not m.has("tutorial.card") and stuck > 6:
        return ui.tap("tutorial.expand", 0.8)
    if wait == "pan":
        ui.adb.swipe(w // 2, h // 2, w // 2 - 300, h // 2 + 120, 400)
        time.sleep(0.8)
        ui.adb.swipe(w // 2, h // 2, w // 2 + 300, h // 2 - 120, 400)
        time.sleep(0.8)
        return True
    if wait == "zoom.in":
        return ctx.tap("farm.hud.zoomin", MECH, name="zoom in")
    if wait == "zoom.out":
        return ctx.tap("farm.hud.zoomout", MECH, name="zoom out")
    if wait == "bite":  # fishing: nothing to press, the float has to be watched
        time.sleep(2.5)
        return True
    if wait in ("panel.kitchen", "panel.upgrades") and not m.controls.get("tutorial.ring"):
        # the building card with its Kitchen button is not open (another card is): open the cottage's own card, panning it clear of the HUD chips first
        btn = "farm.card.kitchen" if wait == "panel.kitchen" else "farm.card.upgrades"
        if m.has(btn):
            return ctx.tap(btn, MECH, name=f"tutorial {btn}", wait=1.2)
        cot = m.controls.get("farm.world.building:cottage")
        if cot is not None and ui.on_screen(cot, m):
            return ctx.tap(cot.id, MECH, name="tutorial tap cottage", wait=1.2)
        ui.adb.swipe(w // 2, h // 2, w // 2, min(h - 60, h // 2 + 420), 450)
        time.sleep(0.9)
        return True
    ring = m.controls.get("tutorial.ring")
    if ring:
        cands = [c for c in m.controls.values() if not c.id.startswith("tutorial.") and c.enabled and _inside(c, ring)]
        cands.sort(key=lambda c: (abs(c.cx - (ring.x + ring.w / 2)) + abs(c.cy - (ring.y + ring.h / 2))))
        hidden = [c for c in cands if c.id.startswith("farm.world") and not ui.on_screen(c, m)]
        if hidden and not any(ui.on_screen(c, m) for c in cands):
            # a building near the top edge sits under the date/charm chips on a big screen: drag the farm down until it is clear of them
            ui.adb.swipe(w // 2, h // 2, w // 2, min(h - 60, h // 2 + 420), 450)
            time.sleep(0.9)
            return True
        for c in cands[: 1 + stuck // 4]:
            if ctx.tap(c.id, MECH, name=f"tutorial tap {c.id.split(':')[0]}", wait=1.0):
                if wait.startswith("arrived"):
                    time.sleep(2.5)  # the farmer walks there
                return True
        ui.tap_xy(ring.cx, ring.cy)
        time.sleep(0.8)
        return True
    primary = NO_RING.get(wait)
    if primary and ctx.tap(primary, MECH, name=f"tutorial {wait}", wait=1.2):
        return True
    time.sleep(1.0)  # nothing lit and nothing to press: the game is busy (a walk, an animation, a night)
    return True
