#!/usr/bin/env python3
"""Before/after memory report from heap-snapshot runs (run_e2e.py --heapdumps). See docs/testing/E2E.md §7.1.

  python3 scripts/e2e/heap_report.py out.md before=artifacts/e2e/heap-before/profile-low [before=<leg2>] after=artifacts/e2e/heap-after/profile-low ...

Several folders with the same name are legs of one run (for example a play-through leg and a sweep leg); their snapshots are listed
in order. For each side: every snapshot (when, live .NET heap, biggest parts), the parts at the last and at the biggest snapshot,
the top types, the screens that hold most, and the app's own memory (PSS, .NET heap, native) from the night-time samples.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

MB = 1048576


def load(folder: Path) -> dict:
    heap = json.loads((folder / "heap" / "heap.json").read_text()) if (folder / "heap" / "heap.json").exists() else []
    times = {}
    mem = []
    for line in (folder / "events.jsonl").read_text().splitlines():
        e = json.loads(line)
        if e.get("kind") == "log" and str(e.get("text", "")).startswith("heapdump "):
            times[e["text"].split(":")[0][9:]] = e["t"]
        if e.get("kind") == "measurement" and e.get("mem_after"):
            mem.append((e["t"], e["mem_after"]))
    for h in heap:
        h["minute"] = round(times.get(h["label"], 0) / 60, 1)
        h["leg"] = folder.parent.name
    results = json.loads((folder / "results.json").read_text()) if (folder / "results.json").exists() else {}
    if not mem:
        for m in results.get("measurements", []):
            if m.get("mem_after"):
                mem.append((0, m["mem_after"]))
    checks = [c for c in results.get("checks", []) if str(c.get("id", "")).startswith("memory.")]
    return {"heap": heap, "mem": mem, "checks": checks}


def merge(folders: list[Path]) -> dict:
    out = {"heap": [], "mem": [], "checks": []}
    for f in folders:
        d = load(f)
        for k in out:
            out[k] += d[k]
    return out


def part_mb(entry: dict, part: str, key: str = "by_owner") -> float:
    return next((p["bytes"] / MB for p in entry[key] if p["part"] == part), 0.0)


def write(out: Path, sides: dict[str, dict]) -> None:
    L: list[str] = ["# .NET heap: before and after", ""]
    for name, d in sides.items():
        L += [f"## {name}: every snapshot", "", "| Leg | Snapshot | Minute | Live .NET heap MB | Reachable from the app MB | Detached views and peers MB | Biggest parts (MB) |",
              "|---|---|---|---|---|---|---|"]
        for h in d["heap"]:
            parts = ", ".join(f"{p['part']} {p['bytes'] / MB:.1f}" for p in h["by_owner"][:4])
            L.append(f"| {h['leg']} | {h['label']} | {h['minute']} | {h['total_mb']} | {h.get('from_app_mb', '-')} | {h.get('detached_mb', '-')} | {parts} |")
        L.append("")
    # the same snapshot label on every side (after-sweep, day7, day15, ...): total and the parts that move
    if len(sides) > 1:
        labels = [h["label"] for h in next(iter(sides.values()))["heap"]]
        common = [lb for lb in labels if all(any(h["label"] == lb for h in d["heap"]) for d in sides.values())]
        if common:
            moving = ["MAUI: views, handlers and layout", "Android: Java bindings and peers", "App: screens and panels",
                      "Audio: synth, music and voices", "Audio: SoundFont (MeltySynth)"]
            L += ["## Same point in the run, side by side (live .NET heap, MB)", "",
                  "| Snapshot | " + " | ".join(f"{n} total" for n in sides) + " | " + " | ".join(f"{n}: {m.split(':')[0]} {m.split(': ')[1].split(',')[0]}" for m in moving[:2] for n in sides) + " |",
                  "|---|" + "---|" * (len(sides) * 3)]
            for lb in common:
                hs = {n: next(h for h in d["heap"] if h["label"] == lb) for n, d in sides.items()}
                L.append(f"| {lb} | " + " | ".join(f"{hs[n]['total_mb']}" for n in sides) + " | " +
                         " | ".join(f"{part_mb(hs[n], m):.1f}" for m in moving[:2] for n in sides) + " |")
            L.append("")
    # parts side by side at the biggest snapshot and at the last
    names = list(sides)
    pick = {n: {"peak": max(d["heap"], key=lambda h: h["total_mb"]) if d["heap"] else None,
                "last": d["heap"][-1] if d["heap"] else None} for n, d in sides.items()}
    for which in ("peak", "last"):
        L += [f"## Parts at the {'biggest' if which == 'peak' else 'last'} snapshot (charged to the owning object)", ""]
        L.append("| Part | " + " | ".join(f"{n} ({pick[n][which]['label'] if pick[n][which] else '-'}) MB" for n in names) + " |")
        L.append("|---|" + "---|" * len(names))
        all_parts = []
        for n in names:
            if pick[n][which]:
                all_parts += [p["part"] for p in pick[n][which]["by_owner"] if p["part"] not in all_parts]
        for part in all_parts:
            L.append(f"| {part} | " + " | ".join(f"{part_mb(pick[n][which], part):.1f}" if pick[n][which] else "-" for n in names) + " |")
        L.append("| **Total live** | " + " | ".join(f"**{pick[n][which]['total_mb']}**" if pick[n][which] else "-" for n in names) + " |")
        L.append("")
    for n in names:
        e = pick[n]["peak"]
        if not e:
            continue
        L += [f"## {n}: top types at the biggest snapshot ({e['label']})", "", "| MB | Count | Type |", "|---|---|---|"]
        L += [f"| {t['bytes'] / MB:.2f} | {t['count']} | `{t['type'][:110]}` |" for t in e["top_types"][:25]]
        if e.get("detached"):
            L += ["", f"## {n}: detached objects, no longer reachable from the app ({e['label']}: {e.get('detached_mb')} MB)", "",
                  "| MB | Count | Type |", "|---|---|---|"]
            L += [f"| {t['bytes'] / MB:.2f} | {t['count']} | `{t['type'][:110]}` |" for t in e["detached"][:15]]
        if e.get("screen_reach"):
            L += ["", f"## {n}: what each built screen or panel holds on its own ({e['label']})", "",
                  "| MB | Objects | Built copies | Screen |", "|---|---|---|---|"]
            L += [f"| {t['bytes'] / MB:.2f} | {t['count']} | {t.get('instances', '')} | `{t['type']}` |" for t in e["screen_reach"][:20]]
        else:
            L += ["", f"## {n}: screens and panels holding most, by shortest path ({e['label']})", "", "| MB | Objects | Screen |", "|---|---|---|"]
            L += [f"| {t['bytes'] / MB:.2f} | {t['count']} | `{t['type']}` |" for t in e.get("by_screen", [])[:15]]
        L.append("")
    L += ["## The app's memory at night (dumpsys meminfo, MB)", "", "| Side | Samples | PSS start | PSS max | PSS end | .NET heap (Private Other) max | Native max |", "|---|---|---|---|---|---|---|"]
    for n, d in sides.items():
        m = [x[1] for x in d["mem"]]
        if m:
            L.append(f"| {n} | {len(m)} | {m[0]['total_pss']:.0f} | {max(x['total_pss'] for x in m):.0f} | {m[-1]['total_pss']:.0f} | "
                     f"{max(x.get('private_other', 0) for x in m):.0f} | {max(x.get('native', 0) for x in m):.0f} |")
    L.append("")
    for n, d in sides.items():
        for c in d["checks"]:
            L.append(f"- {n}: `{c['id']}` **{c['status']}**: {c.get('detail', '')}")
    out.write_text("\n".join(L) + "\n", encoding="utf-8")


def main() -> int:
    if len(sys.argv) < 3:
        print(__doc__)
        return 2
    groups: dict[str, list[Path]] = {}
    for arg in sys.argv[2:]:
        name, _, folder = arg.partition("=")
        groups.setdefault(name, []).append(Path(folder))
    write(Path(sys.argv[1]), {n: merge(f) for n, f in groups.items()})
    print(f"wrote {sys.argv[1]}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
