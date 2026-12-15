"""The economy brain: pure functions over a GameState (a dict) and the game's own content files, unit-tested without a device."""
from __future__ import annotations

import json
from functools import lru_cache
from pathlib import Path

CONTENT = Path(__file__).resolve().parents[3] / "src" / "Simblossom.App" / "Resources" / "Raw" / "content"
DAYS_PER_SEASON = 28


@lru_cache(maxsize=1)
def crops() -> dict[str, dict]:
    data = json.loads((CONTENT / "crops.json").read_text(encoding="utf-8"))
    return {c["id"]: c for c in (data["crops"] if isinstance(data, dict) else data)}


@lru_cache(maxsize=1)
def chapters() -> dict[str, dict]:
    """Objective id -> {chapter, text, predicate} from the story content."""
    data = json.loads((CONTENT / "story" / "chapters.json").read_text(encoding="utf-8"))
    out = {}
    for c in data["chapters"]:
        for o in c["objectives"]:
            out[o["id"]] = {"chapter": c["number"], "text": o["text"], "predicate": o["predicate"], "optional": o.get("optional", False)}
    return out


def value_per_day(crop_id: str) -> float:
    """What one seed earns per growing day (average yield x base price), the planner's measure of a good crop."""
    c = crops()[crop_id]
    avg = (c["yieldMin"] + c["yieldMax"]) / 2
    days = c["growthDays"] + (0 if not c["regrowDays"] else 0)
    cycles = 1 if not c["regrowDays"] else 2
    return avg * c["basePrice"] * cycles / max(1, days)


def days_left_in_season(state) -> int:
    return DAYS_PER_SEASON - state["date"]["day"]


SEASON_ORDER = ["Spring", "Summer", "Autumn", "Winter"]


def growing_days_ahead(crop_id: str, state) -> int:
    """Days this crop can grow from today: the rest of this season plus every following season it also grows in, back to back
    (an out-of-season crop rests rather than dies, but resting does not get it ready)."""
    c = crops()[crop_id]
    season = state["date"]["season"]
    if season not in c["seasons"]:
        return 0
    days = days_left_in_season(state) + 1
    i = SEASON_ORDER.index(season)
    for step in range(1, 4):
        if SEASON_ORDER[(i + step) % 4] not in c["seasons"]:
            break
        days += DAYS_PER_SEASON
    return days


def fits_season(crop_id: str, state) -> bool:
    return crops()[crop_id]["growthDays"] <= growing_days_ahead(crop_id, state)


def owned_plantable(state) -> list[str]:
    return [s["id"] for s in state.get("seeds", []) if s["count"] > 0 and s["id"] in crops() and fits_season(s["id"], state)]


def best_owned(state) -> str | None:
    c = owned_plantable(state)
    return max(c, key=lambda i: (not crops()[i]["regrowDays"], value_per_day(i))) if c else None


def best_to_buy(state, budget: int, slots: int, prefer: str | None = None) -> tuple[str, int] | None:
    """The best in-season seed on the shelf we can afford: (crop id, how many), keeping within budget and the free plots."""
    shelf = [i for i in state.get("shelf", []) if i["seed"] and i["id"] in crops() and fits_season(i["id"], state) and i["price"] <= budget]
    if not shelf or slots <= 0:
        return None
    pick = next((i for i in shelf if i["id"] == prefer), None) or max(shelf, key=lambda i: (not crops()[i["id"]]["regrowDays"], value_per_day(i["id"]), -i["price"]))
    return pick["id"], max(1, min(slots, budget // pick["price"]))


def reserve_for(state) -> int:
    """Coins to hold back for the next objective's known cost (lease, tools, upgrades)."""
    reserve = {"c1g": 400}
    return max((reserve.get(o["id"], 0) for o in state.get("objectives", []) if not o["done"]), default=0)


def free_plots(state) -> list[dict]:
    return [p for p in state["plots"] if p["status"] == "Empty" and not p["indoor"]]


def ready_plots(state) -> list[dict]:
    return [p for p in state["plots"] if p["status"] == "Ready"]


def unwatered(state) -> list[dict]:
    return [p for p in state["plots"] if p["status"] == "Growing" and not p["watered"]]


def overgrown(state) -> list[dict]:
    return [p for p in state["plots"] if p["status"] == "Overgrown" and not p["indoor"]]


def keep_for_orders(state) -> dict[str, int]:
    """Items to hold back from the counter: what open slips and kitchen requests still need."""
    need: dict[str, int] = {}
    for slip in state.get("slips", []):
        for line in slip["lines"]:
            need[line["item"]] = need.get(line["item"], 0) + line["need"]
    for r in state.get("requests", []):
        if r.get("item"):
            need[r["item"]] = need.get(r["item"], 0) + 1
    return need


def seed_count(state, crop: str) -> int:
    return next((s["count"] for s in state.get("seeds", []) if s["id"] == crop), 0)


def sellable(state) -> bool:
    """Something the counter would buy: harvested produce, kept clear of what open slips and requests still need."""
    keep = keep_for_orders(state)
    for key in ("satchel", "storage", "crops"):
        for s in state.get(key, []):
            if s.get("kind", "").lower() in ("crop", "produce") and s["count"] > keep.get(s["id"], 0):
                return True
    return False


def order_needs(state) -> dict[str, int]:
    """Items open slips and kitchen requests still need, minus what we hold."""
    need: dict[str, int] = {}
    for slip in state.get("slips", []):
        for line in slip["lines"]:
            need[line["item"]] = need.get(line["item"], 0) + line["need"]
    for r in state.get("requests", []):
        if r.get("item"):
            need[r["item"]] = need.get(r["item"], 0) + 1
    growing = {}
    for p in state["plots"]:
        if p["status"] in ("Growing", "Ready") and p.get("crop"):
            c = crops().get(p["crop"])
            avg = (c["yieldMin"] + c["yieldMax"]) / 2 if c else 2
            growing[p["crop"]] = growing.get(p["crop"], 0) + avg
    held = lambda item: sum(s["count"] for k in ("satchel", "storage", "crops") for s in state.get(k, []) if s["id"] == item)
    return {i: int(n - held(i) - growing.get(i, 0)) for i, n in need.items() if n - held(i) - growing.get(i, 0) > 0}


def crop_for_orders(state) -> tuple[str, int] | None:
    """The crop to plant first to fill an open order: (crop id, plots to give it), when it fits the season and we have or can buy the seed."""
    owned = {s["id"] for s in state.get("seeds", []) if s["count"] > 0}
    shelf = {i["id"] for i in state.get("shelf", []) if i["seed"]}
    for item, short in order_needs(state).items():
        if item in crops() and fits_season(item, state) and (item in owned or item in shelf):
            c = crops()[item]
            return item, max(1, int(short / ((c["yieldMin"] + c["yieldMax"]) / 2)) + 1)
    return None
