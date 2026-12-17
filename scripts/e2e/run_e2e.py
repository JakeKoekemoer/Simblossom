#!/usr/bin/env python3
"""SimBlossom end-to-end suite. See docs/testing/E2E.md.

  python3 scripts/e2e/run_e2e.py --build debug --device low --suites boot,newfarm
  python3 scripts/e2e/run_e2e.py --build both --device both            # the full matrix, one emulator at a time
  SB_SERIAL=<serial> python3 scripts/e2e/run_e2e.py --device attached  # an already-connected phone or emulator
"""
from __future__ import annotations

import argparse
import importlib
import json
import sys
import time
import traceback
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from sbtest import build as builder, emulators  # noqa: E402
from sbtest.adb import Adb, find_adb  # noqa: E402
from sbtest.context import Context  # noqa: E402
from sbtest.coverage import Ledger  # noqa: E402
from sbtest.results import Recorder  # noqa: E402

REPO = Path(__file__).resolve().parents[2]
ALL_SUITES = ["boot", "newfarm", "tutorial", "playthrough", "sweep"]


def run_one(args, build: str, device_key: str, run_id: str) -> dict:
    adb_path = find_adb()
    proc = None
    work = REPO / "artifacts" / "e2e" / run_id
    work.mkdir(parents=True, exist_ok=True)
    if device_key == "attached":
        import os
        adb = Adb(os.environ.get("SB_SERIAL"), adb_path)
        profile_note, ncores = "attached device", 4
    else:
        profile = emulators.PROFILES[device_key]
        print(f"== booting {profile.avd}: {profile.note}", flush=True)
        proc, adb = emulators.boot(profile, work / f"emulator-{device_key}.log", adb_path)
        profile_note, ncores = profile.note, profile.cores
    try:
        folder = work / f"{build}-{device_key}"
        rec = Recorder(folder, {"run_id": run_id, "build": build, "device": device_key, "device_note": profile_note,
                                "started": time.strftime("%Y-%m-%d %H:%M:%S"), "suites": args.suites})
        if args.keep_data:
            pass
        elif build == "debug" or args.apk:  # --apk also installs a ready Profile apk (the heap-snapshot build, E2E.md §7.1)
            apk = Path(args.apk) if args.apk else builder.build_debug_apk(REPO, work / "build-debug.log")
            adb.uninstall()
            adb.install_apk(str(apk))
        else:
            aab = Path(args.aab) if args.aab else builder.build_profile_aab(REPO, work / "build-profile.log")
            adb.uninstall()
            builder.install_bundle(adb, aab, work, REPO)
        ctx = Context(adb=adb, rec=rec, repo=REPO, build=build, device=device_key, ncores=ncores, ledger=Ledger(REPO),
                      deadline=time.time() + args.budget_hours * 3600 if args.budget_hours else 0,
                      fast=args.fast if args.fast is not None else build == "debug")
        if args.heapdumps:
            from sbtest.heapdump import HeapDumper
            ctx.heap = HeapDumper(adb, folder, rec.log, every_min=args.heap_every,
                                  clean=(lambda: ctx.guard.send("memory clean")) if args.heap_clean else None)
            if not ctx.heap.start():
                ctx.heap = None
        rec.extra["calibration"] = ctx.perf.calibrate()
        rec.log(f"calibration: {rec.extra['calibration']}")
        adb.logcat_clear()
        for name in args.suites:
            if ctx.out_of_time():
                rec.check(f"suite.{name}", "run", "not_reached", "time budget used up")
                continue
            rec.log(f"== suite {name}")
            try:
                importlib.import_module(f"sbtest.suites.{name}").run(ctx)
            except Exception as e:  # a suite bug must not lose the other suites' results
                ctx.check(f"suite.{name}.error", "run", False, f"{type(e).__name__}: {e}")
                rec.event("traceback", suite=name, text=traceback.format_exc())
            if ctx.heap is not None:
                ctx.heap.snapshot(f"after-{name}")
        # pull the app's own timing report
        ctx.guard.send("perfreport")
        time.sleep(1.5)
        if build == "profile" or True:
            adb.pull(f"/sdcard/Android/data/{__import__('sbtest.adb', fromlist=['PACKAGE']).PACKAGE}/files/perf/report.json", folder / "perf-app.json")
        if ctx.heap is not None:
            rec.extra["heap"] = [{k: v for k, v in e.items() if k in ("n", "label", "total_mb", "by_owner")} for e in ctx.heap.index]
            ctx.heap.stop()
        rec.coverage = ctx.ledger.report()
        rec.extra["debug_commands_used"] = sorted(set(ctx.guard.used))
        (folder / "logcat-app.txt").write_text("\n".join(l.msg for l in adb.logcat("Simblossom", "SBUI", "mono-rt", "DOTNET"))[:5_000_000], encoding="utf-8")
        return rec.finish()
    finally:
        if proc is not None:
            emulators.stop_all(adb_path)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--build", default="debug", choices=["debug", "profile", "both"])
    ap.add_argument("--device", default="low", choices=["low", "high", "both", "attached"])
    ap.add_argument("--suites", default=",".join(ALL_SUITES))
    ap.add_argument("--apk", help="use this debug apk instead of building")
    ap.add_argument("--aab", help="use this profile bundle instead of building")
    ap.add_argument("--keep-data", action="store_true", help="do not reinstall: keep the app and its saves as they are (developing a suite)")
    ap.add_argument("--fast", dest="fast", action="store_true", default=None,
                    help="switch on the app's Instant move and Animations off after the walk check (default for debug runs)")
    ap.add_argument("--no-fast", dest="fast", action="store_false", help="real walking and animations (default for profile runs)")
    ap.add_argument("--heapdumps", action="store_true",
                    help="take .NET heap snapshots after each suite and every --heap-every minutes (needs the heap-snapshot build, E2E.md §7.1)")
    ap.add_argument("--heap-clean", action="store_true",
                    help="after each heap snapshot, run both collectors and the finalizers (`memory clean`) and take a second one")
    ap.add_argument("--heap-every", type=float, default=30, help="minutes between heap snapshots during a suite (default 30)")
    ap.add_argument("--budget-hours", type=float, default=0)
    ap.add_argument("--run-id", default=time.strftime("%Y%m%d-%H%M%S"))
    args = ap.parse_args()
    args.suites = [s for s in args.suites.split(",") if s]
    builds = ["debug", "profile"] if args.build == "both" else [args.build]
    devices = ["low", "high"] if args.device == "both" else [args.device]
    worst = 0
    for b in builds:
        for d in devices:
            r = run_one(args, b, d, args.run_id)
            c = r["counts"]
            print(f"\n== {b}/{d}: {c}")
            worst = max(worst, 1 if c["fail"] or c["softlock"] else 0)
    return worst


if __name__ == "__main__":
    sys.exit(main())
