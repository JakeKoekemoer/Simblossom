"""The debug-command gate. The suite may NOT cheat: no coins, items, seeds, story or building changes.

Allowed always: commands that only read, or only plumb the test (probe, state, perfreport, memory, drawperf, orientation).
Allowed after the manual action has passed in this run: `water` (needs the hand-watering check) and `grow` and `item <id> <quality> <n>`
(both need the hand-growing check: a crop grown only by sleeping and watering by hand; the owner allowed crops and goods once
that has passed). Never coins. Anything else raises ForbiddenDebugCommand.
"""
from __future__ import annotations

ALWAYS = {"probe", "state", "perfreport", "memory", "drawperf", "orientation"}
GATED = {"water": "manual_water_verified", "grow": "manual_grow_verified", "item": "manual_grow_verified"}


class ForbiddenDebugCommand(Exception):
    pass


class DebugGuard:
    def __init__(self, adb, log=None):
        self.adb = adb
        self.flags: dict[str, bool] = {"manual_water_verified": False, "manual_grow_verified": False}
        self.used: list[str] = []
        self.log = log

    def verified(self, flag: str) -> None:
        if flag not in self.flags:
            raise KeyError(flag)
        self.flags[flag] = True

    def check(self, command: str) -> str:
        word = command.strip().split()[0] if command.strip() else ""
        if word in ALWAYS:
            return word
        if word in GATED:
            if not self.flags[GATED[word]]:
                raise ForbiddenDebugCommand(f"'{word}' is only allowed after {GATED[word]}: the manual action must pass first")
            return word
        raise ForbiddenDebugCommand(f"debug command '{word}' is not allowed in the end-to-end suite (only {sorted(ALWAYS | set(GATED))})")

    def send(self, command: str) -> None:
        word = self.check(command)
        self.used.append(word)
        if self.log and word not in ("probe", "state"):
            self.log(f"debug {command}")
        self.adb.broadcast(command)
