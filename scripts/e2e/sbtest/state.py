"""The `state` debug command: the game as JSON, reassembled from numbered logcat pieces."""
from __future__ import annotations

import json
import re
import time

from .adb import Adb

PART = re.compile(r"^note state\.part (\d+)/(\d+) (.*)$")


class GameState(dict):
    """The report as a dict with the few lookups every suite needs."""

    @property
    def coins(self) -> int:
        return self["coins"]

    @property
    def season(self) -> str:
        return self["date"]["season"]

    def seeds_of(self, crop: str) -> int:
        return next((s["count"] for s in self.get("seeds", []) if s["id"] == crop), 0)

    def have(self, item: str) -> int:
        """Count of an item in satchel + storage + crop store (quality ignored)."""
        return sum(s["count"] for key in ("satchel", "storage", "crops") for s in self.get(key, []) if s["id"] == item)

    def plots_with(self, status: str) -> list[dict]:
        return [p for p in self["plots"] if p["status"] == status]

    def open_objectives(self) -> list[dict]:
        return [o for o in self["objectives"] if not o["done"] and not o.get("optional")]

    def level(self, building: str) -> int:
        return self["buildings"].get(building, 1)

    def shelf_seeds(self) -> list[dict]:
        return [i for i in self.get("shelf", []) if i["seed"]]


def assemble(lines) -> dict | None:
    parts: dict[int, str] = {}
    total = 0
    for line in lines:
        m = PART.match(line.msg)
        if m:
            parts[int(m[1])] = m[3]
            total = int(m[2])
    if total and len(parts) == total:
        return json.loads("".join(parts[i] for i in range(1, total + 1)))
    return None


def read_state(adb: Adb, guard, timeout: float = 8.0) -> GameState | None:
    adb.logcat_clear()
    guard.send("state")
    end = time.time() + timeout
    while time.time() < end:
        time.sleep(0.4)
        data = assemble(adb.logcat("SBUI"))
        if data is not None:
            return GameState(data)
    return None
