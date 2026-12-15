#!/usr/bin/env python3
"""Merge E2E runs per device and write a Markdown report.

usage: analyze.py <out.md> low=<run>/<dir> [low=...] high=<run>/<dir> [...]   (dirs under artifacts/e2e)
"""
import json, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / "artifacts" / "e2e"


def load(spec):
    d = ROOT / spec
    r = json.load(open(d / "results.json"))
    p = d / "perf-app.json"
    r["_perf"] = json.load(open(p)) if p.exists() else {}
    return r


def med(r, group, name, metric):
    return ((r.get(group, {}).get(name) or {}).get(metric) or {}).get("median")


def f(v, nd=1):
    return "–" if v is None else (f"{v:.{nd}f}" if isinstance(v, float) else str(v))


def main():
    out = Path(sys.argv[1])
    runs = {}
    for a in sys.argv[2:]:
        dev, spec = a.split("=", 1)
        runs.setdefault(dev, []).append(load(spec))
    L = ["# SimBlossom E2E results", ""]
    L += ["Emulator numbers: compare actions and the two devices with each other; absolute GPU/frame figures are software-rendered and are not phone figures.", ""]
    for dev, rs in runs.items():
        c = rs[0]["calibration"]
        L += [f"## Device: {dev}", f"{c.get('model')} · API {c.get('api')} · {c.get('cores')} cores · {c.get('ram_mb')} MB · {c.get('screen')} · calibration {c.get('calibration_ms')} ms (factor {c.get('factor')})", ""]
        tot = {"pass": 0, "fail": 0, "softlock": 0, "not_reached": 0, "skipped": 0}
        for r in rs:
            for k in tot:
                tot[k] += r["counts"].get(k, 0)
        L += [f"Checks: {tot}  (runs: {', '.join(r['meta']['run_id'] for r in rs)})", ""]
        fails = [x for r in rs for x in r["checks"] if x["status"] not in ("pass", "skipped")]
        if fails:
            L += ["### Failures and soft-locks", ""] + [f"- **{x['status']}** `{x['id']}` — {x['detail']}" for x in fails] + [""]
    mech = sorted({m for rs in runs.values() for r in rs for m in r["perf_by_mechanic"]})
    L += ["## By game mechanic (median per action)", "",
          "| mechanic | device | actions | latency ms | CPU % of all cores | CPU ms | frame p95 ms | GPU p95 ms (emulated) | PSS Δ MB |", "|---|---|---|---|---|---|---|---|---|"]
    for m in mech:
        for dev, rs in runs.items():
            n = sum(r["perf_by_mechanic"].get(m, {}).get("actions", 0) for r in rs)
            if not n:
                continue
            r = max(rs, key=lambda r: r["perf_by_mechanic"].get(m, {}).get("actions", 0))
            g = lambda k: med(r["perf_by_mechanic"], m, "", k) if False else (r["perf_by_mechanic"][m].get(k) or {}).get("median")
            L.append(f"| {m} | {dev} | {n} | {f(g('latency_ms'))} | {f(g('cpu_pct_all'))} | {f(g('net_cpu_ms'), 0)} | {f(g('frame_p95_ms'))} | {f(g('gpu_p95_ms'))} | {f(g('pss_delta_mb'))} |")
    L += ["", "## By technical area (in-app counters, whole run)", "",
          "| area | device | count | avg ms | p95 ms | worst ms | budget ms | over budget | over per 1000 |", "|---|---|---|---|---|---|---|---|---|"]
    areas = {}
    for dev, rs in runs.items():
        # The app's counters cover one app process. A run that started a fresh process has app seconds close to its own duration: add those.
        # Runs that reused a running app (--device attached --keep-data) report the earlier legs too: take only the longest of that chain.
        fresh = [r for r in rs if r["_perf"] and r["_perf"].get("seconds", 0) <= r["duration_s"] * 1.15]
        chain = [r for r in rs if r["_perf"] and r not in fresh]
        use = fresh + ([max(chain, key=lambda r: r["_perf"].get("seconds", 0))] if chain else [])
        for r in use:
            for a in r["_perf"].get("areas", []):
                d = areas.setdefault((a["name"], dev), {"count": 0, "total": 0.0, "p95": 0, "worst": 0, "budget": a["budgetMs"], "over": 0})
                d["count"] += a["count"]; d["total"] += a["totalMs"]; d["p95"] = max(d["p95"], a["p95Ms"]); d["worst"] = max(d["worst"], a["worstMs"]); d["over"] += a["overBudget"]
        L.append(f"- {dev}: app counters from {', '.join(r['meta']['run_id'] for r in use)} (p95 shown is the highest of those runs)")
    L.append("")
    for (name, dev), d in sorted(areas.items(), key=lambda kv: (-kv[1]["total"], kv[0])):
        rate = f"{1000 * d['over'] / d['count']:.0f}" if d["count"] and d["budget"] else "–"
        L.append(f"| {name} | {dev} | {d['count']} | {f(d['total'] / max(d['count'], 1), 2)} | {f(d['p95'], 2)} | {f(d['worst'], 1)} | {f(d['budget'])} | {d['over']} | {rate} |")
    L += ["", "## Start-up (cold start ms)", ""]
    for dev, rs in runs.items():
        v = [m["latency_ms"] for r in rs for m in r["measurements"] if m.get("area") == "startup" and "latency_ms" in m]
        L.append(f"- {dev}: {v}")
    L += ["", "## Slowest single actions (latency)", ""]
    for dev, rs in runs.items():
        ms = sorted((m for r in rs for m in r["measurements"] if m.get("latency_ms")), key=lambda m: -m["latency_ms"])[:8]
        L += [f"**{dev}**", ""] + [f"- {m['name']} ({m['mechanic']}): {m['latency_ms']} ms" for m in ms] + [""]
    L += ["## Coverage", ""]
    for dev, rs in runs.items():
        for r in rs:
            cv = r["coverage"]
            L.append(f"- {dev} {r['meta']['run_id']}: inventory {cv['inventory_count']}, seen {cv['seen_count']}, tapped {cv['tapped_count']}")
    out.write_text("\n".join(L) + "\n")
    print(out)


main()
