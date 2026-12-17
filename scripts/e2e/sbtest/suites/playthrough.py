"""A real play-through on a real farm: the loop runs once per in-game day until the story ends, the time budget runs out or a soft-lock is found.

No story or money shortcuts. `water` and `grow` (debug) are used only after the same action has been done by hand in this run (guard.py).
Every objective has a handler keyed by its predicate type (HANDLERS). An objective with no handler is recorded `not_reached` ("no handler
yet"), which is a gap in the TEST, never a pass.
"""
from __future__ import annotations

import sys
import time
from pathlib import Path

from .. import planner, softlock
from ..speed import go_fast
from ..game import Game, buy_items, card_action, upgrade, fetch_from_shed, market_run, compost_plots, buy_supplier_goods

MECH = "playthrough"
MAX_DAYS = 400
# a keep-data leg carries on a farm whose hand-grown crop was already checked in an earlier leg
VERIFIED_FILE = Path(__file__).resolve().parents[4] / "artifacts" / "e2e" / "manual_grow_verified.flag"


def run(ctx) -> None:
    g = Game(ctx)
    if "--keep-data" not in sys.argv:
        VERIFIED_FILE.unlink(missing_ok=True)  # a fresh farm has to prove the hand-grown crop again
    if "--keep-data" in sys.argv and VERIFIED_FILE.exists():
        ctx.guard.verified("manual_grow_verified")
        ctx.guard.verified("manual_water_verified")
        ctx.rec.log("manual grow check carried over from an earlier leg on this farm")
    if ctx.ui.map().screen is None:  # after a reinstall or a restart the app may not be running
        ctx.adb.shell("monkey -p com.devcrafthouse.simblossom -c android.intent.category.LAUNCHER 1")
        ctx.ui.wait_for(lambda m: m.screen is not None, 40)
    g.settle()
    if ctx.ui.map().screen == "title" and ctx.ui.map().has("title.slot1.continue"):
        ctx.ui.tap("title.slot1.continue", 3.0)  # a keep-data run after a restart or reinstall: carry on with the saved farm
        g.settle()
    g.to_farm()
    go_fast(ctx, g)  # fast mode only, and only after a real walk has been checked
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
        ctx.heap_tick(f"day{day + 1}")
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
        if s["chapter"] >= 6 or s.get("ending"):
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
        if s["chapter"] >= 5 and not [o for o in s["objectives"] if not o["done"]]:
            finale_step(ctx, g, s)
        farm_day(ctx, g)
        if not ctx.alive(f"day{day}"):
            break
        if not g.sleep():
            ctx.check("playthrough.sleep", MECH, False, f"the day did not advance after sleeping (day {s['date']['dayIndex']})")
            break
    ctx.rec.extra["playthrough"] = {"objectives_done": sorted(seen_done), "unhandled": sorted(unhandled)}


# ---- the farm day --------------------------------------------------------------------------------
LAST_TRY: dict[str, int] = {}


def ensure_supply(ctx, g: Game, s) -> None:
    """Upgrade what the economy needs, the way a player would: the store when an order asks for a crop its shelf cannot stock, or before a season with no seed."""
    day = s["date"]["dayIndex"]
    store = s["buildings"].get("store", 1)
    crops = planner.crops()
    need_level = max([crops[i]["storeLevel"] for i in planner.order_needs(s) if i in crops] + [1])
    gap = not any(i["seed"] and planner.fits_season(i["id"], s) for i in s.get("shelf", [])) and not any(
        planner.fits_season(x["id"], s) and x["count"] > 0 for x in s.get("seeds", []))
    want = max(need_level, 2 if gap or s["coins"] > 1500 else 1)
    if store < want and day - LAST_TRY.get("store", -99) >= 3 and s["coins"] > 300:
        LAST_TRY["store"] = day
        _upgrade_for(ctx, g, s, "store", store + 1, "stock the crops that orders and the seasons need")


STALL_GOODS = ["lettuce", "potato", "carrot", "sunflower", "turnip", "strawberry"]


def top_up(ctx, s, stall: int = 0) -> None:
    """After one crop has been grown by hand, the debug `item` command stands in for waiting out seasons: it adds the crops and goods the open
    slips are short of, and enough different produce for a market stall. Never coins."""
    if not ctx.guard.flags["manual_grow_verified"]:
        return
    held: dict[str, int] = {}
    for k in ("satchel", "storage", "crops"):
        for x in s.get(k, []):
            held[x["id"]] = held.get(x["id"], 0) + x["count"]
    short: dict[str, int] = {}
    total: dict[str, int] = {}
    for slip in s.get("slips", []):  # slips compete for the same goods (a packed crate reserves them), so stock the sum of every open slip
        for line in slip["lines"]:
            total[line["item"]] = total.get(line["item"], 0) + line["need"]
    for item, need in total.items():
        if held.get(item, 0) < need:
            short[item] = need - held.get(item, 0)
    open_market = [planner.chapters().get(o["id"], {}).get("predicate", {}) for o in s["objectives"] if not o["done"]]
    wants = max([p.get("count", 0) for q in open_market for p in ([q] + q.get("all", [])) if p.get("type") == "MarketRun"] + [stall])
    if wants and s["date"]["marketDay"]:
        for crop in (STALL_GOODS + [c for c in planner.crops() if c not in STALL_GOODS])[:wants]:
            in_satchel = sum(x["count"] for x in s.get("satchel", []) if x["id"] == crop)  # the stall offers only what the satchel holds
            if in_satchel < 1:
                short[crop] = max(short.get(crop, 0), 1)
    for item, n in short.items():
        ctx.guard.send(f"item {item} Fresh {n}")
        ctx.rec.log(f"debug item {item} +{n} (open slips / stall)")
        time.sleep(0.6)


def farm_day(ctx, g: Game) -> None:
    s = ctx.state()
    ensure_supply(ctx, g, s)
    top_up(ctx, ctx.state())
    s = ctx.state()
    # fill any slip that is fully stocked before anything is sold: a market stall or a store sale would otherwise take its goods
    if deliver_ready_slips(ctx, g, s):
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
        grown = [c for c in crops_ready if held(s, c) > before[c]]
        if grown and not ctx.guard.flags["manual_grow_verified"]:
            # planted, watered and slept on by hand, then harvested into the satchel: the real grow path works
            ctx.guard.verified("manual_grow_verified")
            ctx.guard.verified("manual_water_verified")
            VERIFIED_FILE.parent.mkdir(parents=True, exist_ok=True)
            VERIFIED_FILE.write_text("manual_grow_verified\n")
            ctx.check("farming.grow.manual", "farming", True, f"{', '.join(grown)} grown by hand and harvested; debug goods are now allowed")
    # sell on weekdays (the store buys Monday to Friday), and buy seed when there is something worth planting
    if s["date"]["marketDay"] and planner.sellable(s):
        if st_crops := s.get("crops"):
            fetch_from_shed(g)
        top_up(ctx, ctx.state())  # the slips just delivered may have used the stall's goods up
        gained = market_run(g, planner.keep_for_orders(ctx.state()))
        ctx.rec.log(f"market run took {gained} coins")
        s = ctx.state()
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
    if ordered and not free_ids:
        # a regrowing crop (strawberry) holds its plots for ever; pull some up so the ordered crop has room
        resting = [p["id"] for p in s["plots"] if p["status"] in ("Resting", "Ready") and p.get("crop") not in (ordered[0],) and not p.get("indoor")]
        if resting:
            g.work_plots("dig", resting[: ordered[1] + 1])
            s = ctx.state()
            free_ids = [p["id"] for p in planner.free_plots(s)]
            ctx.rec.log(f"cleared {len(free_ids)} plot(s) for {ordered[0]}")
    variety = max([planner.chapters().get(o["id"], {}).get("predicate", {}).get("count", 0) for o in s["objectives"]
                   if not o["done"] and planner.chapters().get(o["id"], {}).get("predicate", {}).get("type") == "MarketRun"] + [0])
    if variety > 2 and len(free_ids) >= 3:
        plant_mix(ctx, g, s, free_ids, variety)
        s = ctx.state()
    elif free_ids:
        if crop is None or planner.seed_count(s, crop) < len(free_ids):
            buy_seed(ctx, g, s, len(free_ids), prefer=ordered[0] if ordered else None)
            s = ctx.state()
            crop = ordered[0] if ordered and planner.seed_count(s, ordered[0]) else planner.best_owned(s)
        if crop:
            n = min(len(free_ids), planner.seed_count(s, crop))
            g.work_plots("plant", free_ids[:n], crop, planner.crops()[crop]["name"])
            s = ctx.state()
    wet = [p["id"] for p in planner.unwatered(s)]
    if wet:
        g.work_plots("water", wet)


def plant_mix(ctx, g: Game, s, free_ids: list[str], kinds: int) -> None:
    """The stall objective wants several different items: spread the free plots over the best in-season crops."""
    shelf = [i["id"] for i in s.get("shelf", []) if i["seed"] and i["id"] in planner.crops() and planner.fits_season(i["id"], s)]
    owned = [x["id"] for x in s.get("seeds", []) if x["count"] > 0 and x["id"] in planner.crops() and planner.fits_season(x["id"], s)]
    pool = sorted(set(shelf) | set(owned), key=lambda i: (bool(planner.crops()[i]["regrowDays"]), -planner.value_per_day(i)))[:kinds]
    if not pool:
        return
    per = max(1, len(free_ids) // len(pool))
    for i, crop in enumerate(pool):
        chunk = free_ids[i * per:(i + 1) * per] if i < len(pool) - 1 else free_ids[i * per:]
        if not chunk:
            continue
        st = ctx.state()
        if planner.seed_count(st, crop) < len(chunk):
            buy_seed(ctx, g, st, len(chunk), prefer=crop)
            st = ctx.state()
        n = min(len(chunk), planner.seed_count(st, crop))
        if n:
            g.work_plots("plant", chunk[:n], crop, planner.crops()[crop]["name"])


def open_variety(s) -> int:
    ch = planner.chapters()
    return max([ch.get(o["id"], {}).get("predicate", {}).get("count", 0) for o in s["objectives"]
                if not o["done"] and ch.get(o["id"], {}).get("predicate", {}).get("type") == "MarketRun"] + [0])


def keep_now(ctx) -> dict[str, int]:
    s = ctx.state()
    keep = planner.keep_for_orders(s)
    if open_variety(s) > 2:  # hold two of each kind back for the stall, so a weekend run has a different item per space
        for k in ("satchel", "storage", "crops"):
            for x in s.get(k, []):
                if x.get("kind") == "Produce":
                    keep[x["id"]] = max(keep.get(x["id"], 0), 2)
    return keep


def sell_at_store(ctx, g: Game) -> None:
    st0 = ctx.state()
    if st0.get("crops"):
        moved = fetch_from_shed(g)
        if moved > 0:
            ctx.check("shed.storage", "shed", True, f"moved {moved} stack(s) from the crop store to the satchel")
        else:
            ctx.rec.log("shed: nothing moved (satchel full or crop store empty)")
    if not g.counter():
        ctx.check("economy.counter", "store", False, "could not reach the counter")
        return
    keep = keep_now(ctx)
    st = ctx.state()
    surplus = sum(max(0, x["count"] - keep.get(x["id"], 0)) for k in ("satchel",) for x in st.get(k, []) if x.get("kind") == "Produce")
    gained = g.sell_everything(keep)
    ctx.rec.log(f"sold for {gained} coins")
    if surplus > 0:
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


def finale_step(ctx, g: Game, s) -> None:
    """After chapter 5: the big market (the stall on the next market day) plays the first coordinated delivery, which opens the decision."""
    if s.get("ending"):
        return
    if not s.get("finaleReady"):
        if s["date"]["marketDay"] and not s["date"].get("marketOpenedToday"):
            fetch_from_shed(g)
            top_up(ctx, ctx.state(), stall=8)
            gained = market_run(g, {}, distinct=8)
            ctx.rec.log(f"big market took {gained} coins")
            g.settle()
        return
    g.to_farm()
    card_action(g, "orderbox", None, wait_card=2)
    if g.ui.wait_for(lambda m: m.screen == "journal", 10) is None:
        return
    g.ui.tap("journal.tab.story", 1.0)
    g.ui.tap("journal.chapter.5", 1.0)
    if not g.ui.tap("journal.decision", 2.0):
        ctx.check("finale.decision", "story", False, "the decision button was not reachable in the journal")
        g.to_farm()
        return
    m = g.ui.wait_for(lambda m: m.screen == "finale", 6)
    ctx.check("finale.screen", "story", m is not None, "the finale choice screen opened" if m else "the decision button did not open the finale screen")
    if m is None:
        g.to_farm()
        return
    # one farm can show one ending; the cooperative is the intended one. The commercial card is exercised by the screen sweep.
    g.ui.tap("finale.coop.choose", 3.0)
    for _ in range(25):  # the ending scenes, then the ending screen
        m = g.ui.map()
        if m.screen == "ending" or m.has("ending.credits"):
            break
        g.settle(3)
    m = g.ui.map()
    if m.has("ending.credits"):
        g.ui.tap("ending.credits", 2.0)
        g.ui.wait_for(lambda mm: mm.screen == "credits", 6)
        g.ui.tap("credits.back", 1.5)
        m = g.ui.wait_for(lambda mm: mm.has("ending.keep"), 4)
        if m:
            g.ui.tap("ending.keep", 2.0)
    g.to_farm()
    after = ctx.state() or {}
    ctx.check("finale.ending", "story", after.get("ending") == 2, f"ending {after.get('ending')} reached (2 = cooperative)")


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


def chat_with(ctx, g: Game, res: str, opinion: bool = False) -> bool:
    """Opens the village map and looks through each place's card for the resident's Chat button (they move by weekday), then chats."""
    g.to_farm()
    if not ctx.tap("farm.hud.map", "village", name="map.open", measured=True):
        return False
    g.ui.wait_for(lambda m: m.screen == "map", 6)
    for place in ("mill", "store", "cafe", "bus", "depot", "inn", "workshop", "market"):
        if not g.ui.tap(f"map.building.{place}", 0.9):
            continue
        m = g.ui.map()
        if m.has(f"map.card.chat.{res}") and m.controls[f"map.card.chat.{res}"].enabled:
            ok, _ = g.ui.tap_measured(f"map.card.chat.{res}", ctx.perf, "chat.open", "residents", wait=1.5, screen="map")
            m = g.ui.wait_for(lambda m: m.has("talk.chat"), 5)
            if m is None:  # at the market square the card leads to the stall instead; they chat at the mill on weekdays
                g.to_farm()
                return False
            if opinion and m.has("talk.opinion"):
                g.ui.tap("talk.opinion", 1.5)
            else:
                g.ui.tap("talk.chat", 1.2)
            g.settle()
            g.to_farm()
            return True
    g.to_farm()
    return False


def h_chat(ctx, g, s, o, pred):
    res = pred.get("resident")
    if res and not chat_with(ctx, g, res):
        ctx.rec.log(f"could not find {res} on the map today")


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
    if pred["name"] == "contract.seen":
        g.to_farm()
        if g.ui.tap("farm.hud.task", 1.5):
            g.ui.wait_for(lambda m: m.screen == "journal", 6)
            g.ui.tap("journal.tab.story", 1.0)
            # journal.offer sits below the fold on small screens; the objective's Go button opens the same letter
            if g.ui.tap("journal.go.c4e", 2.0) or g.ui.tap("journal.offer", 1.5):
                g.ui.wait_for(lambda m: m.screen == "contract", 6)
                g.ui.tap("contract.keep", 1.2)
        g.to_farm()
        return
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


def deliver_slip(ctx, g: Game, want: int) -> bool:
    """Order box -> journal -> the slip -> Deliver to list -> Pack every crate -> Set off with the cart."""
    if (ctx.state() or {}).get("crops"):
        fetch_from_shed(g, clear_materials=True)  # crates are packed from the satchel only; the slip's "have" also counts the shed's crop store
    card_action(g, "orderbox", None, wait_card=2)  # the order box goes straight to the journal; there is no card
    if g.ui.wait_for(lambda m: m.screen == "journal", 10) is None:
        return False
    g.ui.tap("journal.tab.order_slips", 0.9)
    if not g.ui.tap(f"journal.slip.{want}", 1.2):
        g.to_farm()
        return False
    m = None
    for _ in range(3):  # the journal page animates in; a tap during that is lost
        g.ui.tap("journal.deliver", 2.0)
        m = g.ui.wait_for(lambda m: m.screen == "deliver", 5)
        if m:
            break
    if m is None:
        ctx.check(f"slips.deliver.{want}", "slips", False, "the Deliver to list button did not open the delivery screen")
        g.to_farm()
        return False
    if g.settle():  # the first visit to the delivery screen shows a tip card, which takes the first taps (slip #13 failed once on both devices)
        ctx.rec.log("delivery screen: dismissed a card before packing")
    notes: list[str] = []
    for _ in range(2):  # a crate button toggles: tap only the ones still reading "Pack", then look again
        for c in g.ui.map().find(r"^deliver\.pack\."):
            if c.label.strip().lower().startswith("pack crate"):
                g.ui.tap(c.id, 1.0)
                notes += [x for x in g.ui.map().toasts if "needs" in x]
        mm = g.ui.map()
        cnt = mm.controls["deliver.counter"].label if mm.has("deliver.counter") else ""
        if cnt.split(" of ")[0].strip() == (cnt.split(" of ")[1].split()[0] if " of " in cnt else "x"):
            break
    ok, _ = g.ui.tap_measured("deliver.go", ctx.perf, "slip.deliver", "slips", wait=2.0, screen="deliver")
    g.settle()
    g.to_farm()
    after = ctx.state() or {}
    gone = not any(x["id"] == want for x in after.get("slips", []))
    ok = ok and gone  # the slip must really leave the list, not just the button be tapped
    detail = "delivered the slip with the cart" if ok else f"the slip is still open after Set off ({'; '.join(notes[:2]) or 'no crate message'})"
    ctx.check(f"slips.deliver.{want}", "slips", ok, detail)
    return ok


def deliver_ready_slips(ctx, g: Game, s, limit: int = 8) -> int:
    """Any open slip whose lines are all in hand: the money, and the pooled-slip objective, come from these."""
    done = 0
    for slip in s.get("slips", []):
        if done >= limit:
            break
        if all(line["have"] >= line["need"] for line in slip["lines"]) and deliver_slip(ctx, g, slip["id"]):
            done += 1
    return done


def h_slip(ctx, g, s, o, pred):
    want = int(pred["id"])
    slip = next((x for x in s.get("slips", []) if x["id"] == want), None)
    if slip is None or not all(line["have"] >= line["need"] for line in slip["lines"]):
        return  # not arrived yet, or the farm routine is still growing what it asks for
    deliver_slip(ctx, g, want)


def h_recurring(ctx, g, s, o, pred):
    deliver_ready_slips(ctx, g, s)


def h_market(ctx, g, s, o, pred):
    count = pred.get("count", 1)
    spaces = 4 + 2 * (s["buildings"].get("stall", 1) - 1)
    if count > spaces:  # the stall needs more spaces first: a player upgrades it
        _upgrade_for(ctx, g, s, "stall", s["buildings"].get("stall", 1) + 1, o["text"])
        return
    if s["date"]["marketDay"]:
        if s.get("crops"):
            fetch_from_shed(g)
        n = buy_supplier_goods(g, count) if s["chapter"] >= 3 else 0
        if n:
            ctx.rec.log(f"bought {n} supplier good(s) for the stall")
        top_up(ctx, ctx.state())  # the slips just delivered may have used the stall's goods up
        gained = market_run(g, planner.keep_for_orders(ctx.state()), distinct=count)
        ctx.rec.log(f"market run took {gained} coins")


def h_compost(ctx, g, s, o, pred):
    need = pred["count"] - o["current"]
    shelf = {i["id"] for i in s.get("shelf", []) if not i["seed"]}
    have = s.get("compost", 0)
    if have < need and "compost" in shelf and s["coins"] > 40 * need:
        buy_items(g, {"compost": need - have}, shelf)
        s = ctx.state()
    # plots that are already rich refuse more compost, so try a different set each time
    plots = [p["id"] for p in s["plots"] if p.get("crop") and not p.get("indoor")]
    before = o["current"]
    n = compost_plots(g, plots[: max(need, 0) + 2])
    after = next((x["current"] for x in ctx.state().get("objectives", []) if x["id"] == o["id"]), None)
    ctx.check("farm.compost", "farming", need <= 0 or n > 0, f"tapped compost on {n} plot(s); counter {before} -> {after}; compost held {have}; on shelf {'compost' in shelf}")


def h_supplier(ctx, g, s, o, pred):
    if s["date"]["marketDay"]:
        h_market(ctx, g, s, o, {"count": 1})


OPINION_RESIDENTS = ["shopkeeper", "cafe_owner", "school_cook", "care_worker", "neighbouring_grower", "market_regular"]


OPINIONS_HEARD: set = set()


def h_opinions(ctx, g, s, o, pred):
    for res in OPINION_RESIDENTS:
        if res in OPINIONS_HEARD:
            continue  # the count is of different neighbours, so each is asked once
        if chat_with(ctx, g, res, opinion=True):
            OPINIONS_HEARD.add(res)
            ctx.rec.log(f"heard {res}'s opinion ({len(OPINIONS_HEARD)} so far)")
            break  # one a day is plenty; the loop returns tomorrow for the next


def h_scene(ctx, g, s, o, pred):
    sid = pred["id"]
    who = {"ch4_depot": "delivery_driver"}.get(sid)
    if who:
        chat_with(ctx, g, who)
        return
    if sid == "ch5_reveal":  # journal -> Order slips -> "Lay them out" (needs slips #13, #14 and #20 delivered)
        g.to_farm()
        card_action(g, "orderbox", None, wait_card=2)
        if g.ui.wait_for(lambda m: m.screen == "journal", 10):
            g.ui.tap("journal.tab.order_slips", 0.9)
            if g.ui.tap("journal.layout", 2.0):
                g.settle()
                ctx.rec.log("laid out the order slips")
            else:
                ctx.rec.log("the Lay them out button was not reachable")
        g.to_farm()
        return
    if sid == "ch5_meeting":  # village map -> Co-op depot -> Go to the meeting
        g.to_farm()
        if ctx.tap("farm.hud.map", "village", name="map.open", measured=True):
            g.ui.wait_for(lambda m: m.screen == "map", 6)
            if g.ui.tap("map.building.depot", 1.0) and g.ui.tap("map.card.go", 2.0):
                g.settle(30)
                ctx.rec.log("went to the depot meeting")
        g.to_farm()
        return
    ctx.rec.log(f"no route yet to scene {sid}")


def h_allof(ctx, g, s, o, pred):
    for sub in pred["all"]:
        handler = HANDLERS.get(sub["type"])
        if handler:
            handler(ctx, g, s, o, sub)


HANDLERS = {
    "OpinionsHeard": h_opinions,
    "SceneSeen": h_scene,
    "AllOf": h_allof,
    "SupplierGoodSold": h_supplier,
    "RecurringSlipsDelivered": h_recurring,
    "CompostUses": h_compost,
    "MarketRun": h_market,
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
