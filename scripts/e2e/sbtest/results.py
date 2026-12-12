"""The results recorder: events.jsonl as the run goes (survives a crash of the suite), results.json and summary.md at the end."""
from __future__ import annotations

import json
import statistics
import time
from collections import defaultdict
from pathlib import Path

STATUSES = ("pass", "fail", "softlock", "not_reached", "skipped")


class Recorder:
    def __init__(self, folder: Path, meta: dict):
        self.folder = folder
        folder.mkdir(parents=True, exist_ok=True)
        (folder / "screens").mkdir(exist_ok=True)
        self.meta = meta
        self.checks: list[dict] = []
        self.measurements: list[dict] = []
        self.softlocks: list[dict] = []
        self.coverage: dict = {}
        self.extra: dict = {}
        self._events = open(folder / "events.jsonl", "a", encoding="utf-8")
        self.started = time.time()

    def event(self, kind: str, **data) -> None:
        self._events.write(json.dumps({"t": round(time.time() - self.started, 2), "kind": kind, **data}, ensure_ascii=False) + "\n")
        self._events.flush()

    def log(self, text: str) -> None:
        print(text, flush=True)
        self.event("log", text=text)

    def check(self, check_id: str, mechanic: str, ok: bool | str, detail: str = "", screenshot: str | None = None) -> dict:
        status = ok if isinstance(ok, str) else ("pass" if ok else "fail")
        row = {"id": check_id, "mechanic": mechanic, "status": status, "detail": detail, "screenshot": screenshot}
        self.checks.append(row)
        self.event("check", **row)
        print(f"{status.upper():11} [{mechanic}] {check_id} {detail}", flush=True)
        return row

    def measurement(self, row: dict) -> None:
        self.measurements.append(row)
        self.event("measurement", **row)

    def softlock(self, rule: str, detail: str, state: dict | None = None, screenshot: str | None = None) -> None:
        row = {"rule": rule, "detail": detail, "screenshot": screenshot, "state": state}
        self.softlocks.append(row)
        self.event("softlock", rule=rule, detail=detail, screenshot=screenshot)
        self.check(f"softlock.{rule}", "soft-lock", "softlock", detail, screenshot)

    # ---- summaries -----------------------------------------------------------------------
    @staticmethod
    def _stats(values: list[float]) -> dict:
        if not values:
            return {}
        v = sorted(values)
        p95 = v[min(len(v) - 1, int(round(0.95 * (len(v) - 1))))]
        return {"n": len(v), "median": round(statistics.median(v), 2), "p95": round(p95, 2), "max": round(v[-1], 2), "mean": round(statistics.fmean(v), 2)}

    def by_group(self, key: str) -> dict:
        groups: dict[str, list[dict]] = defaultdict(list)
        for m in self.measurements:
            groups[m.get(key) or "other"].append(m)
        out = {}
        for name, rows in sorted(groups.items()):
            entry = {"actions": len(rows)}
            for field in ("latency_ms", "cpu_pct_all", "cpu_pct_core", "frame_p95_ms", "jank_pct", "gpu_p95_ms", "pss_delta_mb", "cpu_ms_delta", "net_cpu_ms"):
                vals = [r[field] for r in rows if isinstance(r.get(field), (int, float))]
                if vals:
                    entry[field] = self._stats(vals)
            out[name] = entry
        return out

    def finish(self) -> dict:
        counts = {s: sum(1 for c in self.checks if c["status"] == s) for s in STATUSES}
        by_mechanic: dict[str, dict] = defaultdict(lambda: {s: 0 for s in STATUSES})
        for c in self.checks:
            by_mechanic[c["mechanic"]][c["status"]] += 1
        result = {
            "meta": self.meta,
            "duration_s": round(time.time() - self.started, 1),
            "counts": counts,
            "checks": self.checks,
            "by_mechanic_checks": dict(by_mechanic),
            "measurements": self.measurements,
            "perf_by_mechanic": self.by_group("mechanic"),
            "perf_by_area": self.by_group("area"),
            "softlocks": self.softlocks,
            "coverage": self.coverage,
            **self.extra,
        }
        (self.folder / "results.json").write_text(json.dumps(result, indent=1, ensure_ascii=False), encoding="utf-8")
        (self.folder / "summary.md").write_text(self.summary(result), encoding="utf-8")
        self._events.close()
        return result

    def summary(self, r: dict) -> str:
        c = r["counts"]
        lines = [f"# E2E {self.meta.get('build')} on {self.meta.get('device')}", "",
                 f"Checks: {c['pass']} pass, {c['fail']} fail, {c['softlock']} soft-lock, {c['not_reached']} not reached, {c['skipped']} skipped. "
                 f"Duration {r['duration_s']} s.", ""]
        bad = [x for x in r["checks"] if x["status"] in ("fail", "softlock")]
        if bad:
            lines += ["## Failures", ""] + [f"- **{x['status']}** [{x['mechanic']}] {x['id']}: {x['detail']}" for x in bad] + [""]
        cov = r.get("coverage") or {}
        if cov:
            lines += [f"## Coverage", "", f"Controls in source: {cov.get('inventory_count')}, seen: {cov.get('seen_count')}, tapped: {cov.get('tapped_count')}, never seen: {len(cov.get('never_seen', []))}", ""]
        return "\n".join(lines)
