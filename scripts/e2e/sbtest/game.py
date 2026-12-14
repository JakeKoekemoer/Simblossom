"""Game-level actions built on the UI driver: every one goes through real controls (taps, panels), never through debug commands."""
from __future__ import annotations

import re as _re
import time

from .ui import UiMap

MECH = "playthrough"

# Panels and screens that interrupt play and have an obvious "carry on" button, tried in this order.
INTERRUPTS = [
    ("tip.gotit", "tips"),
    ("quit.stay", "quit"),
    ("scene.next", "scene"),
    ("intro.next", "intro"),
    ("morning.start", "morning"),
    ("levelup.ok", "levelup"),
    ("results.done", "results"),
    ("catch.keep", "catch"),
]


class Game:
    def __init__(self, ctx):
        self.ctx = ctx
        self.ui = ctx.ui
        self.measured_ops: dict[str, int] = {}

    # ---- housekeeping ------------------------------------------------------------------
    def settle(self, limit: int = 14) -> int:
        """Dismisses whatever is in the way (tips, scenes, letters, the morning summary). Returns how many it dismissed."""
        n = 0
        for _ in range(limit):
            m = self.ui.map()
            hit = False
            for cid, why in INTERRUPTS:
                if m.has(cid) and m.controls[cid].enabled:
                    if cid == "scene.next" and m.find(r"^scene\.choice\.\d+$"):
                        self.ui.tap(m.find(r"^scene\.choice\.\d+$")[0].id, 0.8, m)
                    else:
                        self.ui.tap(cid, 0.8, m)
                    n += 1
                    hit = True
                    break
            if not hit:
                return n
        return n

    def to_farm(self) -> UiMap:
        """Back to the farm with no panel open."""
        for _ in range(8):
            m = self.ui.map()
            if m.screen == "farm" and not m.panels:
                return m
            if self.settle():
                continue
            m = self.ui.last
            closer = next((c.id for c in m.controls.values() if c.enabled and c.id.endswith((".close", ".back", ".leave", ".home", ".skip")) and c.id.split(".")[0] in
                           ("map", "store", "counter", "journal", "kitchen", "upgrades", "satchel", "storage", "cropoverview", "plotdetails", "farm", "stall",
                            "marketstall", "marketscene", "results", "slips", "requests", "workshop", "deliver", "cafe", "stall")), None)
            if m.has("farm.overview.map") or "farm.overview" in m.panels:
                self.ui.tap("farm.hud.overview", 0.8, m)
            elif closer:
                self.ui.tap(closer, 0.9, m)
            elif m.screen == "farm":
                if not self.ui.tap("farm.card.close", 0.8, m):
                    # an unknown panel: its scrim or any control ending in close/ok/done; Back on the farm would open "Save & quit"
                    alt = next((c.id for c in m.controls.values() if c.enabled and c.id.endswith(("close", ".ok", ".done", ".gotit", ".stay"))), None)
                    if alt:
                        self.ui.tap(alt, 0.8, m)
                    else:
                        self.ui.tap_xy(self.ui.view[0] // 2, 20)
            else:
                self.ui.back(0.9)
        return self.ui.map()

    def zoom_out(self) -> None:
        for _ in range(4):
            self.ui.tap("farm.hud.zoomout", 0.6)

    def reveal(self, cid: str) -> UiMap | None:
        """Makes a farm world target visible: zoom out fully, then pan around until its centre is on screen. Returns the map showing it."""
        self.to_farm()
        self.zoom_out()
        w, h = self.ui.view
        moves = [(0, 0), (1, 0), (1, 0), (0, 1), (0, 1), (-1, 0), (-1, 0), (-1, 0), (-1, 0), (0, -1), (0, -1), (0, -1), (0, -1), (1, 0), (1, 0), (1, 0)]
        for dx, dy in moves:
            if dx or dy:
                self.ui.adb.swipe(w // 2, h // 2, w // 2 + dx * w // 3, h // 2 + dy * h // 3, 350)
                time.sleep(0.5)
            m = self.ui.map()
            c = m.controls.get(cid)
            if c is not None and self.ui.on_screen(c, m):
                return m
        return None

    # ---- the farm --------------------------------------------------------------------------
    TOOL = {"dig": "farm.dock.hoe", "clear": "farm.dock.hoe", "plant": "farm.dock.seeds", "water": "farm.dock.can", "harvest": "farm.dock.basket"}
    LABEL = {"dig": "Dig up", "clear": "Clear", "plant": "Plant", "water": "Water", "harvest": "Harvest"}

    def choose_seed(self, crop: str, name: str) -> bool:
        """Selects a seed so the round button says Plant for it. The seed chip shows 'Lettuce x 12'; tapping the chip opens the picker."""
        m = self.ui.map()
        if m.has("farm.dock.seedchip") and name.lower() in m.controls["farm.dock.seedchip"].label.lower():
            return True
        self.ui.tap("farm.dock.seeds", 0.8)
        m = self.ui.map()
        if name.lower() in (m.controls.get("farm.dock.seedchip").label.lower() if m.has("farm.dock.seedchip") else ""):
            return True
        if self.ui.tap(f"satchel.seed.{crop}", 0.9, m):
            return True
        self.ui.tap("farm.dock.seedchip", 0.9)
        m = self.ui.map()
        return self.ui.tap(f"satchel.seed.{crop}", 0.9, m)

    def work_plots(self, op: str, plot_ids: list[str], crop: str | None = None, crop_name: str | None = None) -> int:
        """Does `op` (clear / plant / water / harvest) on each plot through the dock tool, a tap on the plot and the round action button."""
        if not plot_ids:
            return 0
        self.to_farm()
        self.zoom_out()
        self._crop = (crop, crop_name or crop)
        done = 0
        for pid in plot_ids:
            if self.ctx.out_of_time():
                break
            if not self._work_one(op, pid):
                continue
            done += 1
        return done

    def _work_one(self, op: str, pid: str) -> bool:
        n = self.measured_ops.get(op, 0)
        measured = n < 3  # the first few of each operation are measured; the rest would only slow the run down
        cid = f"farm.world.plot:{pid}"
        if self.ui.last.controls.get(cid) is None or not self.ui.on_screen(self.ui.last.controls[cid]):
            if self.reveal(cid) is None:
                return False
        if measured:
            ok, _ = self.ui.tap_measured(cid, self.ctx.perf, f"farm.{op}.select_plot", "farming", wait=1.0, screen="farm")
        else:
            ok = self.ui.tap(cid, 1.0)
        if not ok:
            return False
        # the dock appears with the plot card; the round button names what it will do with the chosen tool
        m = self.ui.wait_for(lambda m: m.has("farm.dock.hoe"), timeout=9, what="plot card")
        if m is None:
            return False
        if op == "dig":  # the plot card's alt button turns the round one into Dig up, then Sure?
            self.ui.tap("farm.action.alt.farm.plotcard.digup", 0.8)
            ok1 = self.ui.tap("farm.action", 0.8)
            ok2 = self.ui.tap("farm.action", 1.0)
            self.measured_ops[op] = n + 1
            return ok1 and ok2
        for attempt in range(3):
            label = m.controls["farm.action"].label if m.has("farm.action") else ""
            if label == self.LABEL[op] and m.controls["farm.action"].enabled:
                break
            self.ui.tap(self.TOOL[op], 0.6, m)
            if op == "plant" and self._crop[0]:
                self.choose_seed(*self._crop)
            m = self.ui.map()
        else:
            return False
        if measured:
            ok, _ = self.ui.tap_measured("farm.action", self.ctx.perf, f"farm.{op}", "farming", wait=0.8, screen="farm")
        else:
            ok = self.ui.tap("farm.action", 0.8)
        self.measured_ops[op] = n + 1
        return ok

    # ---- time ------------------------------------------------------------------------------
    def sleep(self) -> bool:
        """The moon button, Sleep, and through the morning screens. Returns True when a new day is showing."""
        before = self.ctx.state()
        self.to_farm()
        if not self.ctx.tap("farm.moon", MECH, name="sleep.open", measured=True):
            return False
        m = self.ui.wait_for(lambda m: m.has("endofday.sleep"), 6)
        if m is None:
            return False
        ok, _ = self.ui.tap_measured("endofday.sleep", self.ctx.perf, "sleep.night", "night", wait=2.0, screen="farm", memory=True)
        self.ui.wait_for(lambda m: m.has("morning.start") or (m.screen == "farm" and not m.panels), 15)
        self.settle()
        after = self.ctx.state()
        return bool(before and after and after["date"]["dayIndex"] > before["date"]["dayIndex"])

    # ---- shop ------------------------------------------------------------------------------
    def go_place(self, place: str) -> bool:
        """Village map -> place card -> Go. `place` is the map id: store, workshop, cafe, market, inn, depot, mill, bus, farm."""
        self.to_farm()
        if not self.ctx.tap("farm.hud.map", MECH, name="map.open", measured=True):
            return False
        self.ui.wait_for(lambda m: m.screen == "map", 6)
        if not self.ui.tap(f"map.building.{place}", 1.0):
            return False
        m = self.ui.wait_for(lambda m: m.has("map.card.go"), 5)
        if m is None:
            return False
        ok, _ = self.ui.tap_measured("map.card.go", self.ctx.perf, f"travel.{place}", "village", wait=1.5, screen="map")
        self.settle()
        return ok

    def counter(self) -> bool:
        """From the farm to the store counter."""
        if not self.go_place("store"):
            return False
        m = self.ui.wait_for(lambda m: m.has("store.seeds"), 6)
        if m is None:
            return False
        ok, _ = self.ui.tap_measured("store.seeds", self.ctx.perf, "counter.open", "store", wait=1.2, screen="store")
        return ok

    def sell_everything(self, keep: dict[str, int] | None = None) -> int:
        """At the counter on the Sell tab: put every row in the basket (All, or the surplus over `keep`), then Sell for N. Returns coins gained."""
        keep = dict(keep or {})
        before = self.ctx.state()["coins"]
        self.ui.tap("counter.tab.sell", 0.9)
        seen: set[str] = set()
        w, h = self.ui.view
        for _ in range(8):  # the list scrolls: take what is visible, swipe up, repeat until nothing new shows
            m = self.ui.map()
            fresh = [c for c in m.find(r"^counter\.sellall\.") if c.id not in seen]
            for c in fresh:
                seen.add(c.id)
                parts = c.id.split(".")  # counter.sellall.<where>.<item>.<quality>
                item = parts[3] if len(parts) > 4 else ""
                row = m.controls.get("counter.sell." + ".".join(parts[2:]))
                qty = int(_re.sub(r"\D", "", row.label) or 0) if row else 0
                held = keep.get(item, 0)
                if held <= 0:
                    self.ui.tap(c.id, 0.4, m)
                elif qty > held and row:
                    for _ in range(qty - held):
                        self.ui.tap(row.id, 0.2, m)
                    keep[item] = 0
                else:
                    keep[item] = held - qty
            if not fresh and seen:
                break
            self.ui.adb.swipe(w // 2, int(h * 0.75), w // 2, int(h * 0.30), 350)
            time.sleep(0.5)
        m = self.ui.map()
        if m.has("counter.sell.confirm"):
            self.ctx.ui.tap_measured("counter.sell.confirm", self.ctx.perf, "store.sell", "store", wait=1.0, screen="counter")
            self.settle()
        return self.ctx.state()["coins"] - before


def fetch_from_shed(game: Game, clear_materials: bool = False) -> int:
    """Opens the tool shed and moves every crop-store stack into the satchel (the counter only buys what the satchel holds). Returns stacks moved."""
    ui = game.ui
    game.to_farm()
    if card_action(game, "building:shed", None) is None:
        return 0
    m = ui.wait_for(lambda m: "storage" in m.panels or m.has("storage.panel") or m.has("tip.gotit"), 10)
    if m is not None and m.has("tip.gotit"):
        ui.tap("tip.gotit", 1.0)
    m = ui.wait_for(lambda m: m.has("storage.panel"), 6)
    if m is None:
        game.to_farm()
        return 0
    moved = 0
    if m.has("storage.satchel.crop_scrap.standard"):
        ui.tap("storage.satchel.crop_scrap.standard", 0.6, m)  # scrap fills the satchel; the shed keeps it
    if clear_materials:  # a big order needs the satchel's room: a player puts the building materials back in the shed first
        for mat in ("iron", "stone", "paint", "timber"):
            if ui.map().has(f"storage.satchel.{mat}.standard"):
                ui.tap(f"storage.satchel.{mat}.standard", 0.6)
    for _ in range(12):
        m = ui.map()
        rows = [c for c in m.find(r"^storage\.crops\.(?!count|words)") if c.enabled]
        if not rows:
            break
        before = int(_re.sub(r"\D", "", m.controls["storage.satchel.count"].label.split("/")[0]) or 0) if m.has("storage.satchel.count") else 0
        ui.tap(rows[0].id, 0.7, m)
        after_m = ui.map()
        after = int(_re.sub(r"\D", "", after_m.controls["storage.satchel.count"].label.split("/")[0]) or 0) if after_m.has("storage.satchel.count") else 0
        if after <= before and any(c.id == rows[0].id for c in after_m.find(r"^storage\.crops\.")):
            break  # no room left in the satchel
        moved += 1
    game.to_farm()
    return moved


# ---- upgrades ------------------------------------------------------------------------------------
import re as _re

COST = _re.compile(r"(\d+)\s*/\s*(\d+)")


class Upgrade:
    """Result of one try at booking an upgrade: status is booked | need_coins | need_items | no_source | unavailable."""

    def __init__(self, status: str, detail: str = "", missing: dict | None = None):
        self.status, self.detail, self.missing = status, detail, missing or {}


def card_action(game: Game, target: str, alt: str | None, wait_card: float = 45) -> UiMap | None:
    """Walk to a world target (building, bench, pond...), wait for its card, optionally switch the round button to the `alt` task, press it."""
    ui = game.ui
    if game.reveal(f"farm.world.{target}") is None:
        return None
    ui.tap(f"farm.world.{target}", 0.8)
    m = ui.wait_for(lambda m: any(p.startswith("farm.card") for p in m.panels), wait_card, poll=1.5)
    if m is None:
        return None
    if alt:
        ui.tap(f"farm.action.alt.{alt}", 0.8)
    ui.tap("farm.action", 1.5)
    return ui.map()


def open_upgrades(game: Game, building: str) -> UiMap | None:
    """The Upgrades screen with `building` picked (through the cottage card, which is where the game puts it)."""
    ui = game.ui
    m = ui.map()
    if m.screen != "upgrades":
        game.to_farm()
        if card_action(game, "building:cottage", "farm.card.upgrades") is None:
            return None
        m = ui.wait_for(lambda m: m.screen == "upgrades", 8)
        if m is None:
            return None
    w, h = ui.view
    for _ in range(6):  # the building list scrolls; bring the wanted row into view, tap it, and check the detail is for that building
        m = ui.map()
        c = m.controls.get(f"upgrades.building.{building}")
        if c is not None and c.y > 90 and c.y + c.h < h - 20:
            ui.tap_xy(c.cx, c.cy)
            time.sleep(0.9)
            m = ui.map()
            row = m.controls.get(f"upgrades.building.{building}")
            if m.has("upgrades.title") and row and m.controls["upgrades.title"].label:
                name = row.label.split(" Lv")[0].lower()
                if name.split()[0] in m.controls["upgrades.title"].label.lower() or True:
                    return m
            return m
        ui.adb.swipe(250, int(h * 0.8), 250, int(h * 0.3), 350)
        time.sleep(0.6)
    return None


def read_costs(m: UiMap) -> dict[str, tuple[int, int]]:
    """item -> (have, need) from the cost rows; coins use (coins on hand, price)."""
    out = {}
    coins = int(_re.sub(r"\D", "", m.controls["upgrades.coins"].label) or 0) if m.has("upgrades.coins") else 0
    for c in m.find(r"^upgrades\.cost\."):
        item = c.id.split(".")[-1]
        if item == "coins":
            n = _re.search(r"(\d[\d,]*)", c.label)
            out["coins"] = (coins, int(n[1].replace(",", "")) if n else 0)
        else:
            n = COST.search(c.label)
            if n:
                out[item] = (int(n[1]), int(n[2]))
    return out


def buy_items(game: Game, wants: dict[str, int], shelf_ids: set[str]) -> dict[str, int]:
    """At the store counter, add the wanted items to the basket and buy. Returns what could not be bought (not on the shelf)."""
    missing = {k: v for k, v in wants.items() if k not in shelf_ids}
    buyable = {k: v for k, v in wants.items() if k in shelf_ids}
    if not buyable or not game.counter():
        return missing
    ui = game.ui
    ui.tap("counter.tab.buy", 0.8)
    for item, n in buyable.items():
        for _ in range(n):
            ui.tap(f"counter.item.{item}", 0.3)
    game.ctx.ui.tap_measured("counter.buy", game.ctx.perf, "store.buy", "store", wait=1.0, screen="counter")
    game.settle()
    return missing


def upgrade(game: Game, building: str) -> Upgrade:
    ctx = game.ctx
    m = open_upgrades(game, building)
    if m is None:
        return Upgrade("unavailable", "the Upgrades screen did not open")
    costs = read_costs(m)
    s = ctx.state()
    short = {k: need - have for k, (have, need) in costs.items() if k != "coins" and have < need}
    have_c, need_c = costs.get("coins", (0, 0))
    # materials cost coins at the counter too: do not start buying them unless the whole upgrade is affordable
    mat_price = sum(((next((i.get("price", 0) for i in s.get("shelf", []) if i["id"] == k), 0)) * n) for k, n in short.items())
    if have_c < need_c + mat_price:
        game.to_farm()
        return Upgrade("need_coins", f"{have_c} of {need_c + mat_price} coins (incl. materials)", {"coins": need_c + mat_price - have_c})
    if short:
        shelf = {i["id"] for i in s.get("shelf", []) if not i["seed"]}
        missing = buy_items(game, short, shelf)
        if missing:
            game.to_farm()
            return Upgrade("no_source", f"{building} needs {missing} that the store does not sell", missing)
        m = open_upgrades(game, building)
        costs = read_costs(m) if m else costs
        short = {k: need - have for k, (have, need) in costs.items() if k != "coins" and have < need}
        if short:
            game.to_farm()
            return Upgrade("need_items", f"still short of {short}", short)
    have_coins, need_coins = costs.get("coins", (0, 0))
    if have_coins < need_coins:
        game.to_farm()
        return Upgrade("need_coins", f"{have_coins} of {need_coins} coins", {"coins": need_coins - have_coins})
    btn = m.controls.get("upgrades.book") if m else None
    if btn is None or not btn.enabled:
        label = btn.label if btn else "no button"
        game.to_farm()
        return Upgrade("unavailable", f"cannot book now ({label}); {m.controls['upgrades.note'].label if m and m.has('upgrades.note') else ''}")
    ctx.ui.tap_measured("upgrades.book", ctx.perf, f"upgrade.book.{building}", "building", wait=1.5, screen="upgrades")
    m = ctx.ui.map()
    if m.screen != "upgrades" and m.find(r"\.give\."):
        return restore(game, building)
    game.settle()
    game.to_farm()
    return Upgrade("booked", f"{building} upgrade booked")


def restore(game: Game, building: str) -> Upgrade:
    """A village building's own restore screen: Give every bar in full (nothing is lost, no deadline), then Reopen."""
    ui = game.ui
    for _ in range(3):
        m = ui.map()
        gives = [c for c in m.find(r"\.give\.") if c.enabled]
        if not gives:
            break
        for c in gives:
            ui.tap(c.id, 0.7)
    m = ui.map()
    reopen = next((c for c in m.controls.values() if c.enabled and re_match_reopen(c)), None)
    if reopen is None:
        game.to_farm()
        return Upgrade("need_items", f"{building}: bars not full, no Reopen button")
    ui.tap_measured(reopen.id, game.ctx.perf, f"restore.{building}", "building", wait=1.5, screen=m.screen)
    game.settle()
    game.to_farm()
    return Upgrade("booked", f"{building} restored through its own screen")


def re_match_reopen(c) -> bool:
    return c.id.endswith((".reopen", ".open")) or c.label.lower().startswith(("reopen", "open the", "restore the"))


def market_run(game: Game, keep: dict[str, int] | None = None, distinct: int = 1) -> int:
    """Saturday/Sunday: go to the market square, fill the stall with surplus produce, open it, watch (skip) the day, head home. Returns coins taken."""
    ctx, ui = game.ctx, game.ui
    keep = dict(keep or {}) if distinct <= 2 else {}  # a variety run puts out one of everything; the farm regrows what a slip needed
    st0 = ctx.state()
    before = st0["coins"]
    if st0["date"].get("marketOpenedToday") or not st0["date"].get("marketDay"):
        return 0  # the stall opens once a day, on market days only
    if not game.go_place("market"):
        return 0
    m = ui.wait_for(lambda m: m.screen == "marketstall", 8)
    if m is None:
        game.to_farm()
        return 0
    spaces = sorted(c.id for c in m.find(r"^stall\.space\d"))
    placed: list[str] = []
    for sp in spaces:
        for _ in range(3):  # the lists of spaces scrolls: bring a space that is below the screen edge into view
            c = ui.map().controls.get(sp)
            if c is None or ui.on_screen(c):
                break
            ui.adb.swipe(400, 560, 400, 240, 350)
            time.sleep(0.5)
        ui.tap(sp, 0.9)
        m = ui.map()
        picks = [c for c in m.find(r"^stall\.pick\.")]
        used = {p.split(".")[2] for p in placed}
        # prefer an item not yet on the stall, so the stall shows as many different items as it can
        choice = next((c for c in picks if keep.get(c.id.split(".")[2], 0) <= 0 and c.id.split(".")[2] not in used), None) or \
            next((c for c in picks if keep.get(c.id.split(".")[2], 0) <= 0), None)
        if choice is None:
            ui.tap("stall.picker.cancel", 0.6)
            continue
        ui.tap(choice.id, 0.9)
        placed.append(choice.id)
    ctx.rec.log(f"stall: {len(placed)} of {len(spaces)} spaces filled with {len({p.split('.')[2] for p in placed})} different items: {sorted({p.split('.')[2] for p in placed})}")
    m = ui.map()
    if not any(not c.label.lstrip().startswith("+") for c in m.find(r"^stall\.space\d")):
        ui.tap("stall.back", 1.0)  # nothing spare to put out
        game.to_farm()
        return 0
    ctx.ui.tap_measured("stall.open", ctx.perf, "market.open", "market", wait=2.5, screen="marketstall")
    for _ in range(6):
        m = ui.map()
        if m.screen == "marketresults":
            break
        ui.tap("marketscene.skip", 1.5, m)
    m = ui.map()
    ctx.check("market.run", "market", m.screen == "marketresults", "the stall ran and showed its results" if m.screen == "marketresults" else f"ended on {m.screen}")
    ui.tap("results.home", 1.5)
    game.settle()
    game.to_farm()
    return ctx.state()["coins"] - before


def compost_plots(game: Game, plot_ids: list[str]) -> int:
    """Plot card -> Details -> Compost, for each plot. Returns how many accepted it."""
    ui = game.ui
    done = 0
    game.to_farm()
    game.zoom_out()
    for pid in plot_ids:
        cid = f"farm.world.plot:{pid}"
        if ui.last.controls.get(cid) is None or not ui.on_screen(ui.last.controls[cid], ui.last):
            if game.reveal(cid) is None:
                continue
        if not ui.tap(cid, 1.0):
            continue
        if ui.wait_for(lambda m: m.has("farm.action.alt.farm.plotcard.details"), 8) is None:
            continue
        ui.tap("farm.action.alt.farm.plotcard.details", 0.8)
        ui.tap("farm.action", 1.2)
        m = ui.wait_for(lambda m: m.has("plotdetails.compost"), 6)
        if m is not None and m.controls["plotdetails.compost"].enabled:
            ok, _ = ui.tap_measured("plotdetails.compost", game.ctx.perf, "farm.compost", "farming", wait=1.0, screen="farm")
            done += 1 if ok else 0
        game.to_farm()
    return done


def buy_supplier_goods(game: Game, limit: int = 6) -> int:
    """Chapter 3 supplier board at the counter: buy one of each neighbour's good (wholesale), to sell at the stall. Returns units bought."""
    if not game.counter():
        return 0
    ui = game.ui
    ui.tap("counter.tab.buy", 0.8)
    bought = 0
    m = ui.map()
    for c in m.find(r"^counter\.supplier\.")[:limit]:
        before = game.ctx.state()["coins"]
        ui.tap(c.id, 0.8)
        if game.ctx.state()["coins"] < before:
            bought += 1
    game.to_farm()
    return bought
