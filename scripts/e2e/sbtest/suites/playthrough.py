"""A real play-through on a real farm: the loop runs once per in-game day until the story ends, the time budget runs out or a soft-lock is found.

No story or money shortcuts. `water` and `grow` (debug) are used only after the same action has been done by hand in this run (guard.py).
Every objective has a handler keyed by its predicate type (HANDLERS). An objective with no handler is recorded `not_reached` ("no handler
yet"), which is a gap in the TEST, never a pass.
"""
from __future__ import annotations

import time

from .. import planner, softlock
from ..game import Game, card_action, upgrade

MECH = "playthrough"
MAX_DAYS = 400


def run(ctx) -> None:
    g = Game(ctx)
    g.settle()
    g.to_farm()
    s = ctx.state()
    if not s:
        ctx.check("playthrough.start", MECH, False, "no game state: is a farm open?")
        return
    if s.get("practice"):
        ctx.check("playthrough.start", MECH, False, "still on the practice farm")
        return
    wd = softlock.Watchdog()
    seen_done: set[str] = set()
    unhandled: set[str] = set()
    gap_days: dict = {}
    for day in range(MAX_DAYS):
        if ctx.out_of_time():
            break
        s = ctx.state()
        if s is None:
            ctx.check("playthrough.state", MECH, False, "state unreadable")
            break
        wd.note(s)
        for o in s["objectives"]:
            if o["done"] and o["id"] not in seen_done:
                seen_done.add(o["id"])
                ctx.check(f"story.{o['id']}", "story", True, f"{o['text']} (day {s['date']['dayIndex']})", shot_on_fail=False)
        findings = softlock.check(s) + ([f] if (f := wd.stalled()) else [])
        halt = False
        for f in findings:
            if f.rule == "empty-seed-shelf":
                # a gap, not yet a dead end: sleeping reaches the next season. Record it once per season; halt if it lasts longer than a season.
                key = (s["date"]["year"], s["date"]["season"])
                gap_days[key] = gap_days.get(key, 0) + 1
                if gap_days[key] == 1:
                    ctx.rec.softlock(f.rule, f.detail + " (temporary: the season will end)", state=s, screenshot=ctx.shot("empty-shelf"))
                if sum(gap_days.values()) > 60:
                    halt = True
            else:
                ctx.rec.softlock(f.rule, f.detail, state=s, screenshot=ctx.shot("softlock"))
                halt = True
        if halt:
            break
        if s["chapter"] >= 6:
            ctx.check("story.finished", "story", True, f"chapter {s['chapter']} reached on day {s['date']['dayIndex']}")
            break
        ctx.rec.log(f"day {s['date']['dayIndex']} {s['date']['season']} {s['date']['day']} ch{s['chapter']} coins {s['coins']} stamina {s['stamina']} "
                    f"open {[o['id'] for o in s['objectives'] if not o['done']]}")
        for o in [o for o in s["objectives"] if not o["done"] and not o.get("optional")]:
            pred = planner.chapters().get(o["id"], {}).get("predicate", {})
            handler = HANDLERS.get(pred.get("type"))
            if handler is None:
                if o["id"] not in unhandled:
                    unhandled.add(o["id"])
                    ctx.rec.check(f"story.{o['id']}", "story", "not_reached", f"no handler yet for {pred.get('type')}: {o['text']}")
                continue
            try:
                handler(ctx, g, s, o, pred)
            except Exception as e:  # one broken handler must not end the play-through
                ctx.rec.log(f"handler {pred.get('type')} failed: {type(e).__name__}: {e}")
        farm_day(ctx, g)
        if not ctx.alive(f"day{day}"):
            break
        if not g.sleep():
            ctx.check("playthrough.sleep", MECH, False, f"the day did not advance after sleeping (day {s['date']['dayIndex']})")
            break
    ctx.rec.extra["playthrough"] = {"objectives_done": sorted(seen_done), "unhandled": sorted(unhandled)}


# ---- the farm day --------------------------------------------------------------------------------
def farm_day(ctx, g: Game) -> None:
    s = ctx.state()
    # harvest what is ready
    ready = [p["id"] for p in planner.ready_plots(s)]
    if ready:
        held = lambda st, i: sum(x["count"] for k in ("satchel", "storage", "crops") for x in st.get(k, []) if x["id"] == i)
        crops_ready = sorted({p["crop"] for p in planner.ready_plots(s)})
        before = {c: held(s, c) for c in crops_ready}
        g.work_plots("harvest", ready)
        s = ctx.state()
        ctx.rec.log("harvest " + ", ".join(f"{c} {before[c]}->{held(s, c)}" for c in crops_ready) + f" from {len(ready)} plots")
    # sell on weekdays (the store buys Monday to Friday), and buy seed when there is something worth planting
    if s["date"]["storeBuying"] and planner.sellable(s):
        sell_at_store(ctx, g)
        s = ctx.state()
    # clear overgrown plots (needed for the first fields), then plant, then water
    free = len(planner.free_plots(s))
    wild = [p["id"] for p in planner.overgrown(s)]
    want_plots = max(0, 8 - free - len(planner.unwatered(s)))
    if wild and s["stamina"] > 20 and free < 8:
        g.work_plots("clear", wild[: min(len(wild), max(0, (s["stamina"] - 15) // 2, 1), 8)])
        s = ctx.state()
    crop = planner.best_owned(s)
    ordered = planner.crop_for_orders(s)
    if ordered:
        crop = ordered[0]
    free_ids = [p["id"] for p in planner.free_plots(s)]
    if (crop is None or planner.seed_count(s, crop) < len(free_ids)) and free_ids:
        buy_seed(ctx, g, s, len(free_ids), prefer=ordered[0] if ordered else None)
        s = ctx.state()
        crop = ordered[0] if ordered and planner.seed_count(s, ordered[0]) else planner.best_owned(s)
    if crop and free_ids:
        n = min(len(free_ids), planner.seed_count(s, crop))
        g.work_plots("plant", free_ids[:n], crop, planner.crops()[crop]["name"])
        s = ctx.state()
    wet = [p["id"] for p in planner.unwatered(s)]
    if wet:
        g.work_plots("water", wet)


def keep_now(ctx) -> dict[str, int]:
    s = ctx.state()
    return planner.keep_for_orders(s)


def sell_at_store(ctx, g: Game) -> None:
    if not g.counter():
        ctx.check("economy.counter", "store", False, "could not reach the counter")
        return
    gained = g.sell_everything(keep_now(ctx))
    ctx.rec.log(f"sold for {gained} coins")
    ctx.check("economy.sell", "store", gained > 0, f"sold, +{gained} coins")
    g.to_farm()


def buy_seed(ctx, g: Game, s, slots: int, prefer: str | None = None) -> None:
    budget = max(0, s["coins"] - planner.reserve_for(s))
    pick = planner.best_to_buy(s, budget, slots, prefer)
    if not pick:
        return
    crop, n = pick
    if not g.counter():
        return
    g.ui.tap("counter.tab.buy", 0.8)
    for _ in range(n):
        g.ui.tap(f"counter.item.seed.{crop}", 0.35)
    g.ui.tap("counter.buy", 1.0)
    ctx.rec.log(f"bought {n} {crop} seed")
    g.to_farm()


# ---- objective handlers ----------------------------------------------------------------------------
def h_arrive(ctx, g, s, o, pred):
    target = pred["target"]  # e.g. building:cottage
    if g.reveal(f"farm.world.{target}") is None:
        ctx.check(f"world.{target}", "farming", False, f"{target} could not be brought on screen")
        return
    if g.ui.tap_measured(f"farm.world.{target}", ctx.perf, f"arrive.{target}", "farming", wait=3.0, screen="farm")[0]:
        g.to_farm()


def h_clutter(ctx, g, s, o, pred):
    g.to_farm()
    g.zoom_out()
    m = g.ui.map()
    for c in [c for c in m.controls.values() if c.id.startswith(("farm.world.clutter:", "farm.world.debris:"))][:6]:
        if g.ui.tap(c.id, 1.2):
            g.ui.wait_for(lambda m: m.has("farm.action"), 6)
            g.ui.tap("farm.action", 0.8)


def h_chat(ctx, g, s, o, pred):
    res = pred.get("resident")
    place = {"shopkeeper": "store"}.get(res)
    if not place or not g.go_place(place):
        return
    g.ui.wait_for(lambda m: m.has("talk.chat"), 6)
    g.ui.tap("talk.chat", 1.2)
    g.settle()
    g.to_farm()


def h_sell(ctx, g, s, o, pred):
    if s["date"]["storeBuying"] and planner.sellable(s):
        sell_at_store(ctx, g)


def _upgrade_for(ctx, g, s, building: str, level: int, why: str) -> None:
    if s["buildings"].get(building, 1) >= level:
        return
    # keep the money for it: the farm routine only spends what is above the reserve
    r = upgrade(g, building)
    ctx.rec.log(f"upgrade {building} -> {r.status}: {r.detail}")
    ctx.rec.event("upgrade", building=building, status=r.status, detail=r.detail, why=why)
    if r.status == "no_source" and (building, level) not in BLOCKED:
        BLOCKED.add((building, level))
        ctx.rec.check(f"upgrade.{building}.{level}", "building", "not_reached", f"blocked: {why}: {r.detail}")
    UPGRADE_WAIT[building] = r.status


UPGRADE_WAIT: dict[str, str] = {}
BLOCKED: set = set()


def h_building(ctx, g, s, o, pred):
    _upgrade_for(ctx, g, s, pred["building"], pred["level"], o["text"])


def h_flag(ctx, g, s, o, pred):
    if pred["name"] == "greenhouse.open":  # visiting the greenhouse patches the polytunnel (DoVisitGreenhouse)
        card_action(g, "building:greenhouse", None, wait_card=60)
        g.to_farm()


def h_lease(ctx, g, s, o, pred):
    if s["coins"] < pred["amount"]:
        return
    if not g.go_place("store"):
        return
    g.ui.wait_for(lambda m: m.has("store.lease"), 6)
    ok = g.ui.tap("store.lease", 1.2)
    ctx.check("story.lease.pay", "story", ok, "paid the lease through the shopkeeper" if ok else "no Pay the lease button on the store screen")
    g.to_farm()


def h_slip(ctx, g, s, o, pred):
    want = int(pred["id"])
    slip = next((x for x in s.get("slips", []) if x["id"] == want), None)
    if slip is None:
        return  # the slip has not arrived yet
    if not all(line["have"] >= line["need"] for line in slip["lines"]):
        return  # the farm routine grows and keeps what it needs (planner.crop_for_orders, keep_for_orders)
    if card_action(g, "orderbox", None) is None:
        return
    g.ui.wait_for(lambda m: m.screen == "journal", 10)
    g.ui.tap("journal.tab.order_slips", 0.9)
    g.ui.tap(f"journal.slip.{want}", 1.2)
    m = None
    for _ in range(3):  # the journal page animates in; a tap during that is lost
        g.ui.tap("journal.deliver", 2.0)
        m = g.ui.wait_for(lambda m: m.screen == "deliver", 5)
        if m:
            break
    if m is None:
        ctx.check(f"slips.deliver.{want}", "slips", False, "the Deliver to list button did not open the delivery screen")
        return
    for c in m.find(r"^deliver\.pack\."):
        g.ui.tap(c.id, 0.8)
    ok, _ = g.ui.tap_measured("deliver.go", ctx.perf, "slip.deliver", "slips", wait=2.0, screen="deliver")
    g.settle()
    ctx.check(f"slips.deliver.{want}", "slips", ok, "delivered the slip with the cart" if ok else "the Set off button was not available")
    g.to_farm()


HANDLERS = {
    "ArriveAt": h_arrive,
    "ClutterCleared": h_clutter,
    "OpenChat": h_chat,
    "SellToStore": h_sell,
    "BuildingLevel": h_building,
    "Flag": h_flag,
    "PayLease": h_lease,
    "DeliverSlip": h_slip,
    # handled by the daily farm routine itself:
    "ClearPlots": lambda *a: None,
    "PlantCount": lambda *a: None,
    "WaterCount": lambda *a: None,
    "DayEnded": lambda *a: None,
    "HarvestAny": lambda *a: None,
}
