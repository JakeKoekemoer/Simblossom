"""Control coverage: every AutomationId in the source (literal, or templated like "farm.world.{id}") against what the run saw and tapped."""
from __future__ import annotations

import json
import re
from pathlib import Path

ID_LITERAL = re.compile(r'AutomationId\s*=\s*\$?"([^"]+)"')
ID_CALL = re.compile(r'(?:Id|AutomationId|Automation)\(\s*\$?"([^"]+)"')
CTRL_IDS = re.compile(r'"((?:[a-z]+)\.(?:[a-z0-9_]+\.?)+(?:\{[^}"]*\}[a-z0-9_.]*)*)"')


def _pattern(template: str) -> str:
    """'farm.world.{plot}' -> regex ^farm\\.world\\..+$ ; literal ids match exactly."""
    parts = re.split(r"\{[^}]*\}", template)
    return "^" + ".+".join(re.escape(p) for p in parts) + "$"


def inventory(repo: Path) -> list[dict]:
    src = repo / "src" / "Simblossom.App"
    found: dict[str, str] = {}
    for path in src.rglob("*.cs"):
        text = path.read_text(encoding="utf-8", errors="replace")
        for rx in (ID_LITERAL, ID_CALL):
            for m in rx.finditer(text):
                tpl = m[1]
                if "." in tpl and " " not in tpl and not tpl.startswith("."):
                    found.setdefault(tpl, str(path.relative_to(repo)))
    return [{"template": t, "pattern": _pattern(t), "file": f, "templated": "{" in t} for t, f in sorted(found.items())]


class Ledger:
    def __init__(self, repo: Path):
        self.items = inventory(repo)
        self.rx = [(re.compile(i["pattern"]), i["template"]) for i in self.items]
        self.seen: set[str] = set()
        self.tapped: set[str] = set()
        self.unknown_seen: set[str] = set()
        self.screens: dict[str, set[str]] = {}

    def _match(self, cid: str) -> str | None:
        for rx, tpl in self.rx:
            if rx.match(cid):
                return tpl
        return None

    def on_map(self, m) -> None:
        for cid in m.controls:
            tpl = self._match(cid)
            if tpl:
                self.seen.add(tpl)
                self.screens.setdefault(m.screen or "?", set()).add(tpl)
            else:
                self.unknown_seen.add(cid)

    def on_tap(self, cid: str, m) -> None:
        tpl = self._match(cid)
        if tpl:
            self.tapped.add(tpl)

    def report(self) -> dict:
        all_t = {i["template"] for i in self.items}
        return {"inventory_count": len(all_t), "seen_count": len(self.seen), "tapped_count": len(self.tapped),
                "never_seen": sorted(all_t - self.seen), "seen_not_tapped": sorted(self.seen - self.tapped),
                "ids_not_in_source": sorted(self.unknown_seen)[:200],
                "by_screen": {k: sorted(v) for k, v in sorted(self.screens.items())}}
