# SimBlossom end-to-end device test (`scripts/e2e`)

One Python 3 suite (standard library only) is the primary way to test SimBlossom on a device. It plays the game on an emulator or a USB phone through the real controls, from the title screen and a brand-new farm to the ending. Along the way it:

- checks that every mechanic it reaches works;
- watches for soft-locks (states where the game cannot move on);
- taps every control it can reach;
- measures what each action costs in CPU, frames (GPU) and memory.

It replaced the PowerShell phase checks (`scripts/ui/checks/*`), the JSON control sweep (`tests/ui/`) and the perf scripts (`scripts/perf/Measure-*`). The table at the end shows what each old check maps to, including the areas the new suite does **not** yet cover.

---

## 1. Run it

```bash
# the whole story on the budget emulator, Debug build (functional)
python3 scripts/e2e/run_e2e.py --build debug --device low

# performance numbers: Profile build (Release speed + test hooks), both emulators one after the other
python3 scripts/e2e/run_e2e.py --build profile --device both --budget-hours 4

# a phone or an emulator that is already running and has the app installed; carry on from its saved farm
SB_SERIAL=<serial> python3 scripts/e2e/run_e2e.py --device attached --keep-data --suites playthrough

# the suite's own unit tests (no device needed); run this before committing a change to scripts/e2e
cd scripts/e2e && python3 -m unittest discover -s tests -t .

# merge finished runs into one Markdown table (pass several runs per device for a story played in several legs)
python3 scripts/e2e/analyze.py out.md low=<run>/<build>-low high=<run>/<build>-high
```

On Windows, `.\scripts\Invoke-Tests.ps1 -E2E` runs the build, the unit tests and then this suite. Pass options through with `-E2EArgs '--device','high'`.

### Prerequisites
- Python 3.10 or later.
- The Android SDK (`ANDROID_HOME`, or `~/Android/Sdk`) with:
  - platform-tools;
  - the emulator;
  - x86_64 system images for API 28 and API 36.
- .NET 10 with the Android workload, and JDK 21. You only need these when the suite builds the app; `--apk` and `--aab` skip the build.

adb is found through `SB_ADB`, then `ANDROID_HOME`, then `~/Android/Sdk`, then `PATH`.

**Only one emulator at a time** on an 8 GB machine, and **never build while an emulator runs**: the two together run the host out of memory.

### Options
| Option | Meaning |
|---|---|
| `--build debug\|profile\|both` | Which app to build and install (see §2). |
| `--device low\|high\|both\|attached` | Which emulator profile to boot (§3). `attached` uses `SB_SERIAL` and boots nothing. |
| `--suites a,b,c` | The suites to run, in order. Default: `boot,newfarm,tutorial,playthrough,sweep`. |
| `--apk FILE` / `--aab FILE` | Use an existing apk (Debug, or a Profile apk such as the heap-snapshot build) or Profile bundle instead of building one. |
| `--keep-data` | Don't reinstall: keep the app and its save and carry on. This is how a long story is played in several legs. |
| `--budget-hours N` | Stop cleanly after N hours. Unfinished suites are recorded as `not_reached`. |
| `--heapdumps`, `--heap-every M` | Take .NET heap snapshots after each suite and every M minutes (default 30). Needs the heap-snapshot build (§7.1). |
| `--fast` / `--no-fast` | Switch on the app's **Instant move** and **Animations off** once a real walk has been checked (§4.1). Default: on for `--build debug`, off for `--build profile`, so performance numbers always come from real walking and animations. |
| `--run-id ID` | The results folder name. Default: a timestamp. |

### How long it takes
On this PC, the play-through from a new farm to the ending takes 4–6 hours per emulator. The sweep takes about 40 minutes.

Use `--budget-hours` and continue with `--keep-data`. The play-through always resumes from the saved game, and its guard flags carry over (§4).

Start long runs detached and read only the log tail or `summary.md`:

```bash
nohup python3 -I scripts/e2e/run_e2e.py ... > run.log 2>&1 &
```

---

## 2. Builds

| `--build` | What gets installed | Use it for |
|---|---|---|
| `debug` | Debug apk (interpreted, slow) | Functional runs: every check. |
| `profile` | Release build compiled ahead of time, **plus the test hooks**. It is installed as an `.aab` with bundletool `--local-testing`, so the art and SoundFont asset pack arrives as it would from Play. | Performance numbers. |

The **test hooks** are compiled only when the symbol `SB_HOOKS` is defined, which happens in Debug builds or with `dotnet build -c Release -p:SimblossomTestHooks=true` (see `Directory.Build.props`). The hooks are:
- the `SBUI` logcat control map;
- the adb debug receiver;
- the bus commands `state`, `water`, `grow` and `item`;
- the in-app timers and their `report.json`.

**Play bundles never define the symbol.** `scripts/Build-Aab.ps1` fails if a bundle's manifest contains `DebugReceiver` or `com.devcrafthouse.simblossom.DEBUG`.

Checked on 2026-12-15:

| Bundle | Hook strings in the manifest | INTERNET permission |
|---|---|---|
| Plain Release bundle (what Play gets) | none | none |
| Profile bundle | both | not checked |

Any C# that calls a hook from code that is always compiled must itself sit inside `#if SB_HOOKS`. `MainPage.OnDebugCommand` is an example: it is always compiled, but its `water` and `item` cases call hook-only methods, so those cases are inside `#if SB_HOOKS`. If you get this wrong, Debug and Profile builds still compile, but the Play build does not. This happened once (fixed on 2026-12-15).

---

## 3. Devices

| Key | AVD | Android | Screen | Cores | RAM | Stands for |
|---|---|---|---|---|---|---|
| `low` | `e2e-low` | 9 (API 28) | 720x1600 @ 320 dpi | 2 | 2 GB | a budget phone |
| `high` | `e2e-high` | 16 (API 36) | 1344x2992 @ 480 dpi | 4 | 4 GB (host-limited) | a new flagship |

`sbtest/emulators.py` writes the AVD files itself, without avdmanager. When it boots an emulator it:
- does a cold boot with `-no-audio -no-window`;
- uses the SwiftShader GPU;
- turns animations off;
- keeps the screen awake;
- pre-confirms Android's "Viewing full screen" prompt, which on Android 16 otherwise swallows the first taps and the typing;
- kills the emulator at the end.

A real phone over USB works with `--device attached`, and gives real GPU numbers.

**Emulator caveat.** The emulator renders its "GPU" work in software on the PC's CPU. Frame and GPU figures from emulators are therefore marked `gpu_emulated`. They are useful for comparing actions with each other on the same device, but they are not phone figures (see §7).

---

## 4. The debug guard (`sbtest/guard.py`)

Every debug broadcast goes through `DebugGuard.send`. The suite may not cheat.

| Command | When it is allowed |
|---|---|
| `probe`, `state`, `where`, `perfreport`, `memory`, `heapstats`, `drawperf`, `orientation` | Always. They only read, or plumb the test. |
| `instantmove off`, `animations on` | Always: they switch a speed-up back off. |
| `instantmove on`, `animations off` | Only after `manual_walk_verified`, which is set when a tap on a world target really walked the farmer there (§4.1). |
| `water` | Only after `manual_water_verified`, which is set when a crop has been watered by hand with the can. |
| `grow` | Only after `manual_grow_verified`, which is set when a crop has been planted, watered by hand, grown by sleeping and harvested. |
| `item <id> <quality> <n>` | Only after `manual_grow_verified`. The owner allowed crops and goods once one crop has been grown by hand. |
| anything else, including **coins**, seeds, chapter, day, stamina, buildings, story and the debug menu | **Never.** Raises `ForbiddenDebugCommand`; this is unit-tested. |

Money is only ever made by playing: selling at the counter and the market, and delivering order slips.

### 4.1 Speed-ups: Instant move and Animations off
Test builds (Debug, Profile) have two switches, in the Debug menu (Player & tools → Speed-ups for testing) and as adb commands:

| Switch | What it does | What it does not change |
|---|---|---|
| `instantmove on` | Every walk lands at once (farm, forest, quarry, mine) and the job it was for runs in the same step; the camera jumps to the farmer. | Paths are still found, so an unreachable spot is still refused. Stamina and rules are unchanged. |
| `animations off` | No effects (puffs, sparkles, plops), no fades, no village token walk, no coach pulses, no pause before scenes, the market crowd scene goes straight to the results, and the fishing cast and wait take no time. | Toasts still show, so the probe still sees them. The bite window, the reel and every rule are unchanged. |

Neither is saved: both last until the app restarts, and every new or loaded game takes them over.

In a fast run (`--fast`, the default for Debug runs) the play-through and the sweep call `speed.go_fast` at the start. It first checks a real walk (`movement.walk`: tap the cottage, the farmer must move more than 20 units and its card must open), and only then switches both on (`debug.fastmode`). The tutorial always plays with real walking.

**Carrying the flags across legs.** When the first hand-grown crop is harvested, the play-through writes `artifacts/e2e/manual_grow_verified.flag`. A `--keep-data` leg on the same farm reads it, so it doesn't have to grow another crop by hand. A run without `--keep-data` deletes the flag first.

---

## 5. The suites

| Suite | File | What it does |
|---|---|---|
| `boot` | `suites/boot.py` | Three cold starts (latency from launch to the title screen), checks the title controls, and on a Profile build the asset pack arriving the way Play delivers it. |
| `newfarm` | `suites/newfarm.py` | The New farm screen: name typing, Suggest, both paces, every look category and tile, farmer kinds, then Begin. |
| `tutorial` | `suites/tutorial.py` | All 62 practice-farm steps through the real controls (§5.1). |
| `playthrough` | `suites/playthrough.py` | The real farm, one in-game day per loop, until the ending (§5.2). |
| `sweep` | `suites/sweep.py` | "Tap everything": a breadth-first walk over every screen it can reach (§5.3). |

### 5.1 Tutorial
Each step's `wait` comes from the game's own `Resources/Raw/content/tutorial.json`. The follower tries these in order:

1. Taps **Next** on read-only steps.
2. Taps the control inside the lit ring (`tutorial.ring`), nearest the ring's centre first.
3. Uses the step's known answer when no ring is lit (the `NO_RING` table).
4. Pans, zooms or waits for steps that need that (`pan`, `zoom.in`, `bite`).

Two big-screen cases:
- A building near the top edge can sit under the HUD chips. The follower then drags the farm down first.
- The kitchen and upgrades steps need the **cottage's own card**. If another card is open, the follower opens the cottage card first.

Steps that pass faster than the follower can observe them are recorded as `skipped`, with the wait they passed.

### 5.2 Play-through: the daily loop
The loop runs once per in-game day:

1. **Read `state`.** This is JSON from `Simblossom.Engine.TestStateBuilder`, covering:
   - coins, date, chapter and objectives;
   - plots, stock and the store's shelf;
   - open slips and kitchen requests;
   - buildings, tools, the café and inn, and the ending.
2. **Record** every objective that has just been completed as `story.<id>`.
3. **Soft-lock watchdog** (`sbtest/softlock.py`; pure and unit-tested):
   - `empty-seed-shelf`: no seed owned for this season, nothing growing, and the shelf has none. This was the old "no seeds in summer" bug.
     - It is recorded once per season as *temporary*, because the next season ends it.
     - It halts the run after 60 such days.
   - `no-money-no-seed`: no coins for the cheapest seed, and nothing growing or sellable. Halts the run.
   - `no-progress`: no objective progress for 21 in-game days. Halts the run.
4. **Farm day** (`farm_day`):
   1. Fetch goods from the shed when needed (`ensure_supply`).
   2. **Top up with `item`** once `manual_grow_verified` is set (`top_up`). This adds exactly the shortfall for every open slip, and on market days one of each stall good in the **satchel**.
   3. **Deliver every ready slip before selling anything** (`deliver_ready_slips`).
   4. Harvest; the first hand harvest sets the guard flags.
   5. Sell at the counter on weekdays, or run the market stall on Saturday and Sunday (stall goods come from the satchel).
   6. Buy the best in-season seed the money allows, keeping a reserve for the next objective (lease, upgrades, tools).
   7. Clear, plant and water within the stamina available.
5. **Objective handler.** Each objective's predicate type picks a handler (`HANDLERS`):

| Predicate | What the handler does |
|---|---|
| `ArriveAt` | Walks there. |
| `ClutterCleared` | Clears clutter. |
| `OpenChat` | Chats with the resident (residents move by weekday). |
| `SellToStore` | Sells at the counter. |
| `BuildingLevel` | Opens the building's Upgrades. Buys the materials at the counter only if the whole upgrade is affordable, then books it. |
| `Flag` | For example `contract.seen`: opens it through the journal's Go button. |
| `PayLease` | Pays the lease. |
| `DeliverSlip` | Fetches from the shed, packs every crate (labels "Pack crate" / "Packed"), then "Set off". It checks that the slip has really left the state. |
| `RecurringSlipsDelivered` | Delivers recurring slips. |
| `MarketRun` | Fills the stall with N different items, scrolling to the spaces below the fold. |
| `CompostUses` | Buys compost if none is held. Checks the objective's counter, not just the tap. |
| `SupplierGoodSold` | Buys at the supplier board, sells at the market. |
| `OpinionsHeard` | Asks residents who haven't given an opinion yet. |
| `SceneSeen` | Plays the scene: depot driver, journal layout, depot meeting. |
| `AllOf` | Runs each part. |
| `ClearPlots`, `PlantCount`, `WaterCount`, `DayEnded`, `HarvestAny` | Covered by the farm day. |

6. **Finale** (`finale_step`), once chapter 5 has no open objectives:
   1. The big market on the next market day.
   2. `journal.decision`.
   3. Choose cooperative (`finale.coop.choose`).
   4. The ending screen, then credits. Checks `finale.screen` and `finale.ending` (ending 2).
7. **Sleep** through the real UI: moon, Sleep, morning summary.

The run finishes when the ending is set (`story.finished`).

### 5.3 Sweep
The sweep is breadth-first over screens.
- From each screen it taps each control it has not tapped before, records where it lands, and replays the tap path to get back.
- It starts from the village places, the building cards and the settings tabs.
- A deny list (`DENY`) keeps it off anything destructive or that leaves the app: delete, restore, quit, Save & quit, exit.
- If the title screen loses its controls, the app is force-stopped and relaunched.

The output goes in `results.json` under `extra.sweep` (screens, taps, off-screen controls).

### 5.4 Coverage
`sbtest/coverage.py` reads every AutomationId from the C# source. Templated ids such as `farm.world.{id}` become patterns. Each run's `coverage` block records:
- what was **seen** and what was **tapped**;
- `never_seen`, the controls no run reached;
- a breakdown per screen.

After the 2026-12 runs, 58 of 208 control patterns had never been seen in any run. They are listed in §8.

---

## 6. Output

Each run writes to `artifacts/e2e/<run-id>/<build>-<device>/`. The folder is git-ignored.

| File | Contents |
|---|---|
| `results.json` | Everything; the schema is below. |
| `events.jsonl` | Each check and measurement, written as it happens, so a crash still leaves data. |
| `summary.md` | A short human summary. |
| `perf-app.json` | The app's own timers (§7). |
| `logcat-app.txt` | The app's logcat, filtered. |
| `screens/` | A screenshot for every failed check and soft-lock. |

`results.json` fields:
- `meta`: run_id, build, device, started, suites.
- `duration_s`.
- `counts`: pass / fail / softlock / not_reached / skipped.
- `checks[]`: `{id, mechanic, status, detail, screenshot}`.
- `by_mechanic_checks`.
- `measurements[]`: one per measured action (§7).
- `perf_by_mechanic`, `perf_by_area`: count, median, p95, max and mean for every metric.
- `softlocks[]`: each with the state snapshot.
- `coverage`.
- `calibration`: calibration_ms, factor, cores, ram_mb, api, model, screen, host_load.
- `playthrough`: objectives done, unhandled predicate types.
- `debug_commands_used`.

**Mislabelled meta.** A run with `--device attached` records `device: attached` and `build: debug` in `meta`, whatever is actually installed. Write down which device and build it really was. The 2026-12 bundle's `README.md` does this.

---

## 7. Performance method (`sbtest/perf.py`)

`with ctx.perf.measure(name, mechanic, area, screen)` wraps one user-level action (a tap, a screen open, a sleep, a market run). It records the following over the action and a short settle time.

| Metric | Source | Fields |
|---|---|---|
| CPU | `/proc/<pid>/task/*/stat` utime+stime, per thread group: `main` (UI), `render` (RenderThread), `audio`, `gc`, `pool`, `other` | `cpu_ms`, `cpu_ms_by_group`, `cpu_pct_core`, `cpu_pct_all` |
| Baseline | 1.5 s idle on the same screen, cached per screen | `net_cpu_ms` / `cpu_ms_delta`: the cost above idle |
| Frames / GPU | `dumpsys gfxinfo <pkg> reset`, then `framestats` | `frames`, `frame_p95_ms`, `frame_max_ms`, `jank_pct`, `gpu_p95_ms`, `gpu_emulated` |
| Memory | `dumpsys meminfo` App Summary before and after (night, building and other heavy actions) | `pss_before_mb`, `pss_after_mb`, `pss_delta_mb`, `mem_after{java,native,code,graphics,private_other,stack,system,total_pss}` |
| Latency | Device time from the tap to the app's next layout report | `latency_ms` (null when the tap changes nothing) |
| Calibration | A fixed shell loop timed at the start | `calibration_ms`, `factor`; `*_normalised_ms` = value ÷ (calibration_ms / 500) |
| Host load | `/proc/loadavg` on the PC | `host_load`. Emulators share the PC, so treat rows with a high host load with care. |

**The app's own timers** (`perf-app.json`, pulled from `/sdcard/Android/data/<pkg>/files/perf/`) give count, average, p95, worst and over-budget per area. The areas include:
- `farm: draw a frame` and its parts;
- `farm: update before a frame`;
- `ui: late frame`;
- `audio: one block of sound`;
- `save: write the farm`;
- `open screen: <x>`;
- `startup: …`;
- `game: sleep until morning`.

The file covers **one app process**:
- A run that starts the app fresh reports only itself.
- A `--keep-data` leg that reuses the running app also reports the earlier legs.

`analyze.py` handles both: it adds fresh runs and takes only the longest file of a reused chain.

**What the numbers mean on an emulator:**
- `render` CPU and `gpu_*` are mostly the emulator doing the GPU's work in software. On a phone with a real GPU this cost moves off the CPU. A real phone over USB (`--device attached`) gives true numbers.
- `main` CPU (the UI thread: game rules, layout, recording draw commands) is the part that translates most directly to phones.
- `latency_ms` includes about 250–350 ms of harness overhead (the logcat round trip). Compare actions with each other, not against a "100 ms feels instant" target.
- `debug only: describing the screen for UI checks` is the probe itself (about 3–4 ms each). It doesn't exist in Play builds; leave it out of comparisons.

### 7.1 What is in the .NET heap: heap snapshots (`sbtest/heapdump.py`)
`dumpsys meminfo` says how big the .NET heap is ("Private Other"). A **heap snapshot** says what is in it: every live object, its exact size, its type and which object keeps it alive.

**One-time setup on the PC** (developer tools, never part of the app):
```bash
dotnet tool install -g dotnet-gcdump
dotnet tool install -g dotnet-dsrouter
```
On a PC that only has OpenSSL 4, set `DOTNET_OPENSSL_VERSION_OVERRIDE=4` for every `dotnet` command.

**The heap-snapshot build** is the Profile build plus Mono's diagnostics library:
```bash
dotnet build src/Simblossom.App/Simblossom.App.csproj -c Release -p:SimblossomTestHooks=true -p:AndroidEnableProfiler=true
```
- `AndroidEnableProfiler` defines `SB_DIAGNOSTICS` (`Directory.Build.props`), which also gives the app the INTERNET permission (`Platforms/Android/DiagnosticsPermission.cs`): the app connects out to `dotnet-dsrouter` on the PC.
- It can never reach Play: `Build-Aab.ps1` refuses a bundle that requests INTERNET or carries `libmono-component-diagnostics_tracing.so`.

**Run it:**
```bash
python3 scripts/e2e/run_e2e.py --build profile --apk <the Signed.apk from bin/Release> --heapdumps --heap-every 15 --suites boot,newfarm,tutorial,sweep,playthrough
```
- `--heapdumps` starts `dotnet-dsrouter android-emu` and sets `debug.mono.profile` to `10.0.2.2:9000,nosuspend,connect` before the app starts.
- A snapshot is taken after every suite, and every `--heap-every` minutes inside the sweep and the play-through.
- Each snapshot runs a full collection first, so it lists **live objects only**. On the low emulator it pauses the app for a few seconds; don't use the timing numbers from a snapshot run.

**How it is read: `tools/HeapParts`.** `dotnet-gcdump report` cannot be used for sizes: for most types it prints one object's size, not the total (17,597 strings shown as 24 bytes). `tools/HeapParts` is a small reader, outside `Simblossom.sln`, built against the DLLs that come with the `dotnet-gcdump` tool (no NuGet package). `heapdump.py` builds it on first use into `~/.cache/sb-tooling/heapparts`. It writes:

| Field | Meaning |
|---|---|
| `types` | Every type: its exact bytes and count. |
| `owners` | Each object charged to the nearest game, MeltySynth, MAUI or Android object on its path from the roots (the path PerfView uses), so a string inside the art catalog counts as the art catalog. |
| `game_owners` | The same, but only game and MeltySynth objects count as owners, so MAUI views are charged to the game object that built them. |
| `screen_owners` | The same, charged to the screen, panel, page or overlay that holds it. For MAUI views the shortest path to a root usually runs through Android's peer tables, not the screen, so this under-counts screens; use `screen_reach`. |
| `screen_reach` | What each built screen or panel holds **on its own**: every object reached from it by following references (never into another screen, the screen host or the main page). An object reached from two screens counts as `[shared by several screens]`. `instances` is how many copies of that screen are built. |
| `reachable_from_app_bytes` | Everything reached from the app's `App` and `MainPage` objects. |
| `detached_bytes`, `detached` | MAUI, Android and app objects that are live but **no longer reachable from the app**: views that were taken off the screen while their handlers stayed connected, kept alive only by their Java side until Android's collector frees it. This is garbage the app should have let go of. |

**Output:** `<results>/heap/NN-<label>.gcdump`, `NN-<label>.json` (the reader's output), and `heap.json`. For each snapshot, `heap.json` holds:
- the total;
- `by_owner` and `by_type`: tables of parts (SoundFont, synth, art, farm view, screens and panels, game state, MAUI, Android, strings, runtime);
- `by_game_owner` and `by_screen`;
- the top 40 types.

`results.json` carries a short copy under `extra.heap`. Open a `.gcdump` in PerfView or Visual Studio to follow any object's path to its root.

**After changing the reader**, delete `~/.cache/sb-tooling/heapparts` (it is built once and then reused) and read the saved snapshots again:
```bash
cd scripts/e2e && python3 -m sbtest.heapdump reread ../../artifacts/e2e/<run>/<build>-<device>/heap
```
Never rebuild it while an emulator is running.

**Before/after report:** `heap_report.py` writes the tables for one or more runs. Folders with the same name are legs of one side:
```bash
python3 scripts/e2e/heap_report.py out.md before=artifacts/e2e/heap-before/profile-low before=artifacts/e2e/heap-before-sweep/profile-low after=artifacts/e2e/heap-after/profile-low
```
It lists every snapshot (total, reachable from the app, detached), the same snapshots side by side, the parts at the biggest and the last snapshot, the top types, the detached types, what each screen holds, and the `dumpsys meminfo` samples.

**The `heapstats` probe line** (any hooks build): `liveMB`, the GC's heap, fragmented and committed bytes, `pssMB`, `nativeMB`, the picture cache, the art catalog's draw lists and SVG documents, `screens` (built screens and panels besides the farm) with their `ids`, `released` (screens and panels dropped so far) and `viewsReleased` (views let go by `ClearAndRelease`). The sweep checks `memory.screens_released.after-sweep`: with only the farm showing, no other screen or panel may still be built.

---

## 8. What is covered, and what isn't

### Mechanics reached by the 2026-12 runs, on both devices to the ending
- New farm and look editor.
- All 62 tutorial steps, including cooking, decor, bench rest, fishing, the store, upgrades and the market.
- Clearing, planting, hand watering, growing by sleep, harvest and compost.
- Selling at the counter and running the market stall with 6 or more different items.
- Order slips: shed fetch, crate packing, delivery and recurring slips.
- The lease, building upgrades with bought materials, and the mill, depot, inn and café restorations as far as the story needs them.
- Residents' chats and opinions, the supplier board, and every story scene.
- All 33 objectives, the finale and the cooperative ending.
- 29 screens reached; each sweep made 350–375 taps (about 1,080 in total).

### Not covered, or barely touched
| Area | Notes |
|---|---|
| Audio | Emulators run with `-no-audio`. Only the app's underrun counter is measured; nothing checks that music, voices or SFX play. |
| Kitchen **requests** and inn **dish requests** | `kitchen.request.*` and `inn.*` were never seen; only tutorial cooking ran. |
| Gathering | Forest, quarry and mine, axe and pickaxe, the Foreman's tool shop (`toolshop.*`, `space.action` never seen). |
| Fishing beyond the tutorial | Rare and very rare catches, `farm.catch.special`, pond tips. |
| Crash reports screen | Needs the Debug-only `crash` command, which the guard forbids. |
| Backup and restore | Denied in the sweep (destructive). |
| Old-save migration (0.1.x) | — |
| Portrait / orientation | — |
| Tuning search, dials, "words on labels" | — |
| Sprinklers, building perks, greenhouse bed states | — |
| Overlap and z-order checks | The old P14-overlap and P15-zorder pictures. |
| The commercial ending | The play-through always picks cooperative. One farm can make only one choice; run a second farm to cover the other. |

All 58 control patterns never seen in any run are in `results.json → coverage.never_seen`.

### Parity with the deleted scripts
The old scripts were removed on 2026-12-15. To read or run one again:

```bash
git show 3302b5d:scripts/ui/checks/<name>.ps1
```

| Old check | Status in the new suite |
|---|---|
| P5-farm, P26-farm-hud, P31-hud | **Covered**: farm routine, HUD and action button used every day |
| P6-shell (title, new farm, end of day, morning, calendar, satchel, storage) | **Covered** (boot, newfarm, playthrough, sweep) |
| P7-village (map, store, counter, chat, stall, market scene, results) | **Covered** |
| P9-story, P10-late-story, P25-driver | **Covered**: every objective, scene, contract, opinions, depot driver |
| P13/P14/P17-tutorial & walkthrough, P19-grandpa | **Covered**: tutorial suite, 62 steps |
| P15-creator | **Covered** (newfarm) |
| P28-perf | **Covered and extended** (perf.py, perf-app.json) |
| P30-buildview, P30-report, P30-storage | **Covered**: screens used in play |
| tests/ui/controls.json + Invoke-UiSweep, New-SweepReport | **Covered**: sweep plus coverage ledger |
| scripts/perf Measure-*, Get-PerfReport, New-MeasureFarm, Start-Profiling | **Covered and extended** (Profile build plus perf.py) |
| P8-build (workshop, build menu, café) | Partly: upgrades yes; build menu only the tutorial's decor |
| P13 tip cards, P14-bench, P14-charm, P17-selection | Partly: reached in the tutorial and the farm routine, not asserted in detail |
| P14-fishing, P29-border-fishing | Partly: tutorial catch only |
| P20/P22-playtest fixes, P30-quick | Partly: the flows run, but the specific regressions are not asserted |
| P23-inn, P23-kitchen | Partly: restoration and tutorial cooking; requests not reached |
| P23-produce, P23-land, P30-crops, P30-records | Partly: screens reached, details not asserted |
| P23-tuning | Partly: settings tabs tapped; search and dials not |
| P11-audio, P16-voices, P27-music | **Not covered** |
| P12-system (backup/restore, large text) | **Not covered** |
| P14-crashes | **Not covered** (forbidden debug command) |
| P14-icons, P14-overlap, P15-zorder | **Not covered** |
| P18-portrait | **Not covered** |
| P23-oldsave | **Not covered** |
| P23-sprinkler, P24-perks | **Not covered** |
| P32-spaces (forest, quarry, mine, gathering, tools) | **Not covered** |
| P33-debug (the Debug menu as a QA tool) | Not covered **by design** (the guard forbids the debug menu) |

To close a gap, add a handler or a small suite (§9) and move its row up.

---

## 9. Adding or changing a check

- **A new suite** is `sbtest/suites/<name>.py` with `run(ctx)`. Add its name to `ALL_SUITES` in `run_e2e.py`.
- **A new mechanic in the play-through.**
  - If it has its own objective type, add a handler `h_<thing>(ctx, g, s, o, pred)` and register it in `HANDLERS`.
  - If it is part of every day, add it to `farm_day`.
  - Put UI walking helpers (open a building, buy, deliver) in `sbtest/game.py`, so the sweep and other suites can reuse them.
- **Recording.**
  - `ctx.tap_check(id, mechanic, expect=lambda m: …)` taps, measures and records a check.
  - `ctx.check(id, mechanic, ok, detail)` records any assertion.
  - `ctx.state()` reads the game.
  - Always check the **game's** answer (the state or the objective counter), not just that a tap happened. Two bugs in this suite came from counting taps.
- **Finding ids.** Run `python3 scripts/e2e/explore.py map` against a running device; `explore.py tap <id>` taps one, and `explore.py state` prints the state.
- **Debug commands.** Never broadcast them yourself: use `ctx.guard.send`. Adding a command to the guard needs a reason written in `guard.py` and a unit test in `tests/test_core.py`.
- **New state fields.** Add them in `TestStateBuilder` with an xunit test first (TDD, CLAUDE.md rule 5).
- **Tap points.** These are in `ui.py` → `Ctrl.py`:
  - buildings are tapped at 70% of their height, because the roof doesn't respond;
  - delivery crate buttons at 25%, because the Set off button's hit area overlaps them.

  `ui.on_screen` refuses world targets that sit under the HUD.

## 10. Files

| File | Purpose |
|---|---|
| `run_e2e.py` | The runner: build, emulator, install, suites, results. |
| `analyze.py` | Merges runs per device into Markdown tables. |
| `explore.py` | Hand tool for poking a running device. |
| `sbtest/adb.py` | adb, logcat, install (apk, or bundletool local-testing). |
| `sbtest/ui.py` | SBUI map parser, tapping, waiting. |
| `sbtest/game.py` | Walking helpers: farm, shed, counter, market, upgrades, delivery. |
| `sbtest/state.py` | Reads the `state` command. |
| `sbtest/guard.py` | The debug guard. |
| `sbtest/speed.py` | The walk check and the fast-mode switches. |
| `sbtest/heapdump.py` | Heap snapshots through dsrouter and gcdump, grouped into parts (§7.1). |
| `heap_report.py` | Before/after tables from one or more heap-snapshot runs (§7.1). |
| `tools/HeapParts/` | The `.gcdump` reader: exact bytes per type and per owner (§7.1). |
| `sbtest/planner.py` | The economy: what to keep, sell and buy. |
| `sbtest/softlock.py` | The soft-lock rules. |
| `sbtest/perf.py` | Measurement. |
| `sbtest/results.py` | The Recorder and the output files. |
| `sbtest/coverage.py` | The control ledger. |
| `sbtest/emulators.py` | AVD profiles. |
| `sbtest/build.py` | dotnet builds. |
| `sbtest/context.py` | What every suite gets. |
| `sbtest/suites/*` | The suites. |
| `tests/` | Unit tests. |
