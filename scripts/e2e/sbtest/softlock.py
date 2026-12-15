"""Soft-lock rules: pure functions over a GameState (and a short history) so they can be unit-tested with fixtures.

A soft-lock is a state the player cannot leave by playing: no money for seed and nothing to sell, no seed on the shelf this season
while the plan needs seed, an objective that needs something nothing can supply, or no progress for many days.
"""
from __future__ import annotations

from dataclasses import dataclass, field

CHEAPEST_SEED = 8  # turnip (docs/spec/B-rules-and-balance.md)


@dataclass
class Finding:
    rule: str
    detail: str


@dataclass
class Watchdog:
    stall_days: int = 120
    history: list[tuple[int, int, int]] = field(default_factory=list)  # (dayIndex, objectives done, coins)

    def note(self, state) -> None:
        done = sum(1 for o in state["objectives"] if o["done"])
        self.history.append((state["date"]["dayIndex"], done + 100 * state["chapter"], state["coins"]))

    def stalled(self) -> Finding | None:
        if len(self.history) < 2:
            return None
        last_day, last_progress, _ = self.history[-1]
        for day, progress, _ in reversed(self.history[:-1]):
            if progress != last_progress:
                return None
            if last_day - day >= self.stall_days:
                return Finding("no-progress", f"no objective progress for {last_day - day} in-game days (chapter/objectives unchanged since day {day})")
        return None


def growing_or_ready(state) -> int:
    return sum(1 for p in state["plots"] if p["status"] in ("Growing", "Ready"))


def sellable_count(state) -> int:
    kinds = ("crop", "produce", "good", "fish", "material")
    return sum(s["count"] for key in ("satchel", "storage", "crops") for s in state.get(key, []) if s.get("kind", "").lower() in kinds or s.get("value", 0) > 0)


def check(state) -> list[Finding]:
    """Findings for this one state. Empty list means the player can still move on."""
    from . import planner
    out: list[Finding] = []
    season = state["date"]["season"]
    crops = planner.crops()
    plantable_owned = sum(s["count"] for s in state.get("seeds", []) if s["id"] in crops and planner.fits_season(s["id"], state))
    # Any in-season seed on the shelf is a way on: crops never die, out of season they only rest (GrowthService), so "too late in the
    # season to finish" is a planner preference, not a dead end.
    shelf = [i for i in state.get("shelf", []) if i["seed"] and (i["id"] not in crops or season in crops[i["id"]]["seasons"])]
    cheapest = min((i["price"] for i in shelf), default=None)
    income_possible = growing_or_ready(state) > 0 or sellable_count(state) > 0
    greenhouse_beds = [p for p in state["plots"] if p.get("indoor")]

    if plantable_owned == 0 and growing_or_ready(state) == 0:
        if not shelf:
            out.append(Finding("empty-seed-shelf", f"nothing can be planted in {season}: no seed owned that grows in {season}, nothing growing, and the store shelf has no {season} seed "
                                                  f"(store level {state['buildings'].get('store', 1)}, cottage level {state['buildings'].get('cottage', 1)}, "
                                                  f"{len(greenhouse_beds)} greenhouse beds, {state['coins']} coins)"))
        elif state["coins"] < cheapest and not income_possible:
            out.append(Finding("no-money-no-seed", f"{state['coins']} coins, cheapest seed costs {cheapest}, nothing growing or sellable"))
    return out
