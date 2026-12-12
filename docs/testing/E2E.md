# SimBlossom end-to-end device test (`scripts/e2e`)

One Python 3 suite (standard library only) that plays the game on a real phone or an emulator through the real controls, checks that every
mechanic works, finds soft-locks, and measures what each action costs in CPU, frames/GPU and memory. It replaces the old PowerShell phase
checks (`scripts/ui/checks/*`) and the perf scripts (`scripts/perf/*`).

## Run it

```bash
python3 scripts/e2e/run_e2e.py --build debug   --device low  --suites boot,newfarm,tutorial   # a quick functional run on the budget emulator
python3 scripts/e2e/run_e2e.py --build both    --device both                                  # the full matrix (one emulator at a time)
SB_SERIAL=<serial> python3 scripts/e2e/run_e2e.py --device attached --keep-data --suites ...  # a phone or emulator that is already connected
python3 -I -m unittest discover -s scripts/e2e/tests -t scripts/e2e                          # the suite's own unit tests (no device)
```

Prerequisites: Python 3.10+, the Android SDK (`ANDROID_HOME`, platform-tools, emulator, system images for API 28 and API 36 x86_64), .NET 10 with
the Android workload, a JDK 21. adb is found through `SB_ADB`, `ANDROID_HOME`, `~/Android/Sdk` or PATH. Only ONE emulator can run on a 8 GB host.
Run long jobs detached and read only `summary.md` (see "Reading results").

Options: `--build debug|profile|both`, `--device low|high|both|attached`, `--suites a,b,c`, `--apk`/`--aab` (skip the build), `--keep-data` (do not
reinstall; continue from the saved game and screen), `--budget-hours N` (stop cleanly; suites not reached are marked `not_reached`), `--run-id`.

## Builds

| Build | What | Used for |
|---|---|---|
| `debug` | Debug APK, interpreter | the full functional run (every check) |
| `profile` | Release speed (AOT) + test hooks, installed as an `.aab` through bundletool `--local-testing` (the asset pack arrives as on Play) | the performance numbers |

The test hooks (the `SBUI` logcat control map, the adb debug receiver, the `state` and `water` commands, the in-app timers and `report.json`) are
compiled when the symbol `SB_HOOKS` is defined: in Debug builds, or with `dotnet build -c Release -p:SimblossomTestHooks=true` (`Directory.Build.props`).
**Play bundles never define it**; `scripts/Build-Aab.ps1` fails when a bundle contains `DebugReceiver`.

## Devices

| Key | AVD | Android | Screen | Cores | RAM |
|---|---|---|---|---|---|
| `high` | `e2e-high` | 16 (API 36) | 1344x2992 @ 480 | 4 | 4 GB (host-limited) |
| `low` | `e2e-low` | 9 (API 28) | 720x1600 @ 320 | 2 | 2 GB |

`sbtest/emulators.py` writes the AVD definitions itself (no avdmanager), boots cold with animations off, and kills the emulator afterwards.
Emulator GPU is software (SwiftShader): GPU figures are labelled `gpu_emulated` and are only comparable between actions on the same device.

## The debug guard (`sbtest/guard.py`)

All debug broadcasts go through `DebugGuard`. Always allowed: `probe`, `state`, `perfreport`, `memory`, `drawperf`, `orientation` (read or plumb only).
`water` is refused until `manual_water_verified` is set, `grow` until `manual_grow_verified`: a suite sets them only after the same action has worked by hand in
this run (a crop planted, hand-watered and grown by sleeping). **Coins, items, seeds, chapter, day, stamina, storage, building and story commands are
refused** (`ForbiddenDebugCommand`, unit-tested). Money is only made by playing.

## How it plays (`suites/playthrough.py`)

Starts a real farm through the New Farm screen (prologue, not a chapter jump), then loops once per in-game day:
1. read `state` (JSON from `TestStateBuilder`: coins, date, chapter and objectives, plots, stock, store shelf, slips, requests, buildings, gather stock, tools, cafe/inn);
2. settle morning items (summary, scenes, letters);
3. work out what the current objective needs (handler per predicate type: `ClearPlots`, `PlantCount`, `WaterCount`, `DayEnded`, `HarvestAny`, `OpenChat`,
   `SellToStore`, `BuildingLevel`, `Flag`, `DeliverSlip`, `PayLease`, `CompostUses`, `MarketRun`, `SceneSeen`, `OpinionsHeard`, `AllOf`, ...);
4. economy planner: harvest; keep what slips, requests, cafe/inn and the stall need; sell the rest at the counter on weekdays or at the Saturday/Sunday market;
   buy the best in-season seed the money allows, keeping a reserve for the next objective's cost; clear, plant and water every free plot within stamina; rest on the bench;
5. sleep through the real UI.

### Soft-lock rules (`sbtest/softlock.py`, pure functions, unit-tested)
`empty-seed-shelf` (no seed owned, nothing growing, shelf has no seed this season: the summer bug), `no-money-no-seed`, `no-progress` (no objective progress for
21 in-game days). A finding becomes a `softlock` check with a screenshot and the state, and ends the playthrough.

## Performance method (`sbtest/perf.py`)

`perf.measure(name, mechanic, area, screen)` wraps one user-level action and records, over the action plus a settle time:
- **CPU**: `/proc/<pid>/task/*/stat` utime+stime deltas per thread group (main, render, audio, gc, pool, other); `cpu_pct_core`, `cpu_pct_all`;
- **Frames/GPU**: `dumpsys gfxinfo <pkg> framestats` after a reset: frame p95/max, janky %, GPU p95 (`GpuCompleted` or `FrameCompleted - IssueDrawCommandsStart`);
- **Memory**: `dumpsys meminfo` App Summary before/after (when `memory=True`): PSS, Java, native, graphics deltas;
- **Latency**: device time from the tap to the app's next layout report (only when the tap changes the screen; otherwise `null`);
- **Baseline**: an idle 1.5 s sample on the same screen, cached; `net_cpu_ms` and `cpu_ms_delta` are the action's cost above it;
- **Calibration**: a fixed shell loop timed at start (`calibration_ms`); `*_normalised` figures divide by `calibration_ms / 500`;
- the host load average is stored with each row (emulators share the PC). The app's own `Perf` areas arrive as `perf-app.json`.

## Output (`artifacts/e2e/<run-id>/<build>-<device>/`)

- `results.json`: `meta`, `calibration`, `counts`, `checks[]` (`id, mechanic, status pass|fail|softlock|not_reached|skipped, detail, screenshot`),
  `by_mechanic_checks`, `measurements[]` (fields above), `perf_by_mechanic`, `perf_by_area`, `softlocks[]`, `coverage` (`inventory_count, seen, tapped,
  never_seen, seen_not_tapped, by_screen`), `debug_commands_used`, `cold_start_ms`.
- `events.jsonl` (written live, survives a crash), `summary.md`, `perf-app.json`, `logcat-app.txt`, `screens/`.

### Reading results
Open `summary.md` first. For analysis load `results.json` and group `measurements` by `mechanic` (game feature) or `area` (technical area: `startup`, `input`, ...).

## Adding or changing a check
- A suite is `sbtest/suites/<name>.py` with `run(ctx)`; add its name to `ALL_SUITES` in `run_e2e.py`.
- `ctx.tap_check(id, mechanic, expect=lambda m: ...)` taps, measures and records; `ctx.check(...)` records any assertion; `ctx.state()` reads the game.
- Find control ids with `python3 scripts/e2e/explore.py map` against a running device; `explore.py tap <id>` taps one.
- Never send debug commands directly: use `ctx.guard.send`. Do not add commands to the allow-list without a reason written in `guard.py`.
- New AutomationIds are picked up by `coverage.py` from the C# source; `never_seen` lists those no run reached.

## Files
`run_e2e.py` runner · `explore.py` hand tool · `sbtest/{adb,ui,state,guard,perf,results,coverage,softlock,emulators,build,context}.py` · `sbtest/suites/*` · `tests/` unit tests.
