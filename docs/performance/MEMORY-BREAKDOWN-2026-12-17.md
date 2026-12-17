# What uses the memory: .NET heap breakdown, 17 December 2026

Low-end emulator: Android 9, 2 cores, 2 GB. Profile build (Release plus test hooks plus Mono's diagnostics library), Mono runtime.
Every number on the .NET heap comes from a heap snapshot: every live object, its exact size and what keeps it alive. Each snapshot
runs a full collection first. How to take and read them: `docs/testing/E2E.md` §7.1.

## 1. The answer in short

**Most of the .NET heap is garbage that has not been freed yet.** It is views that the app has already let go of. Each one still has
an Android twin (a Java peer) that has to be finalized first, so it sits in the finalizer queue. Until then it keeps everything it
references alive: its labels, its borders and its property storage, and through a button's tap action, a whole old screen.

| At day 49 of the baseline play-through | MB | Share |
|---|---|---|
| Live .NET heap | 258 | 100% |
| What the app can still reach (in use) | 60 | 23% |
| Not reachable from the app: waiting for finalizers and Android's collector | 198 | 77% |

- **What the app really uses** grows slowly: 41 MB at the title screen, 60 MB at day 49, 68 MB at day 54. About 33 MB of it is the SoundFont.
- **The garbage** comes and goes: 4 MB after the tutorial, 100 MB of view objects alone at day 49 (198 MB counting their arrays and
  dictionaries), then down to 31 MB at day 54 when the finalizer thread finally caught up.
- **Proof:** `memory clean` runs both collectors and the pending finalizers. The paired snapshots in §4 show it brings the heap back
  down to what the app uses every time, for example 106 → 54 MB at day 7.
- **Fixed today** (§4, §5): with all three fixes the raw heap after character creation is 46 MB instead of 82–90 MB, without any
  clean-up by the test. With screen dropping alone, the app's peak PSS fell from 835 to 630 MB.
- On the phone this shows as "Private Other" in `dumpsys meminfo`. In the baseline it went from 128 to 454 MB, and the app's whole
  memory (PSS) from 361 to 835 MB.

## 2. What is in the memory the app uses

**At the title screen: 41.5 MB.**

| Part | MB |
|---|---|
| SoundFont samples (MeltySynth, `Int16[]`, 4,791 arrays) | 32.9 |
| MAUI views, handlers and layout | 3.1 |
| Runtime, unowned | 2.0 |
| Game state, rules and content | 1.7 |
| Art: SVG documents and draw lists | 0.8 |
| Android bindings | 0.4 |
| Audio synth buffers | 0.3 |

**As the game is played,** the in-use part grows to about 55–68 MB:

- the audio synth's buffers, music and voices: 5 → 15 MB (`Single[]`, owned by `GameAudio`);
- the art catalog's SVG documents and draw lists: about 2.5 MB;
- game state: about 2 MB;
- the farm screen: about 2 MB;
- the kept screens: up to 8 MB (seven built screens and many panels) before the screen-release fix.

The **SoundFont is the biggest single part** of the memory in use: 33 MB, half of it at all times. It is the samples
held as 16-bit arrays on the .NET heap.

## 3. The garbage, and what keeps it alive

**What it is** (baseline, day 49, objects no longer reachable from the app):

| MB | Count | Type |
|---|---|---|
| 14.3 | 267,093 | `SetterSpecificity[]` (MAUI property storage) |
| 14.3 | 267,092 | `BindablePropertyContext` |
| 10.2 | 267,092 | `SetterSpecificityList<BindingBase>` |
| 10.2 | 267,092 | `SetterSpecificityList<Object>` |
| 5.7 | 185,601 | `IdentityHashTargets` (Android peer table entries) |
| 4.4 | 5,496 | `Label` |
| 2.0 | 2,511 | `Border` |
| 1.8 | 2,183 | `VerticalStackLayout` |

Every MAUI view carries one property record per property that was set. A screen with a few hundred views therefore leaves tens of
thousands of small objects behind.

**What keeps it alive** (the path from the root for each of the 5,496 detached labels):

| Labels | Path |
|---|---|
| 3,385 | the finalizer queue, directly |
| 1,482 | a focus listener MAUI attached to the label's handler (a Java peer) |
| 160 | an accessibility helper (a Java peer) |
| 101 | finalizer queue → a `UiButton` → its tap action → `UpgradesScreen` → everything on that screen |

The same shows per screen. In the baseline at day 49, these screens existed in several copies, all but one of them dropped long ago:

| Screen | Copies alive | MB on its own |
|---|---|---|
| Upgrades | 7 | 8.2 |
| Store counter | 7 | 5.9 |
| Village map | 6 | 5.6 |
| Conversation | 7 | 3.1 |
| Morning summary | 5 | 1.7 |

**Where the garbage comes from:**
1. **Screens and panels**, rebuilt every visit. Before today, two full screens and every panel ever opened also stayed built.
2. **Screens that redraw**: 60 places empty a layout with `Children.Clear()` and build new views. The old views keep their handlers,
   so their Android twins and listeners stay.
3. **Character creation** alone leaves about 45 MB behind (88.8 MB live, 43.8 MB after `memory clean`).

## 4. Before and after

Two full play-throughs on the low emulator (tutorial, then days 1 to 54): **before** is the code as it was this morning; **after** is
`4d04537` (screens and panels dropped when left). The after run passed all 144 checks (0 fail, 7 skipped). It also took a second
snapshot straight after each one, following `memory clean` (both collectors plus the pending finalizers): that pair shows what is
in use and what is only waiting to be freed.

**Raw heap, and the same moment after `memory clean`** (after run, MB):

| Snapshot | Raw live heap | After `memory clean` | Garbage freed |
|---|---|---|---|
| title screen | 41.5 | 41.5 | 0 |
| after character creation | 90.4 | 43.8 | 46.6 |
| after tutorial | 61.1 | 46.7 | 14.4 |
| day 7 | 105.7 | 53.8 | 51.9 |
| day 15 | 97.1 | 57.4 | 39.7 |
| day 21 | 123.9 | 57.4 | 66.5 |
| day 26 | 141.8 | 60.7 | 81.1 |
| day 31 | 136.1 | 60.9 | 75.2 |
| day 39 | 111.6 | 60.9 | 50.7 |
| day 44 | 118.9 | 66.2 | 52.7 |
| end (day 54) | 177.1 | 66.3 | 110.8 |

After every clean, the detached views and peers were 0.3 MB. **Every MB of view garbage can be freed**, and nothing in the app
holds on to it.

**What the app really uses, before and after:**

| | Before | After `4d04537` |
|---|---|---|
| Reachable from the app, end of play-through | 68.1 MB | 58.3 MB |
| Reachable from the app, after the sweep (separate legs) | 51.4 MB | 43.6 MB |
| App screens and panels at the end, after clean | 4.0 MB | 0.1 MB |
| Copies of Upgrades, Store counter, Village map, Conversation (raw) | 7, 7, 6, 7 | 4, 4, 4, 4 (0 after clean) |

**Parts at the end of the play-through:**

| Part | Before, raw (MB) | After, raw (MB) | After `memory clean` (MB) |
|---|---|---|---|
| MAUI views, handlers and layout | 79.2 | 105.4 | 5.2 |
| SoundFont (MeltySynth) | 32.9 | 32.9 | 32.9 |
| Audio synth, music and voices | 22.3 | 16.7 | 16.7 |
| Android Java bindings and peers | 22.2 | 10.2 | 4.7 |
| App screens and panels | 4.0 | 4.9 | 0.1 |
| Art: SVG documents and draw lists | 2.5 | 2.4 | 2.4 |
| Game state, rules and content | 2.2 | 2.1 | 2.1 |
| Runtime, unowned | 2.8 | 2.2 | 2.0 |
| **Total** | **168.4** | **177.1** | **66.3** |

**The whole app on the phone** (`dumpsys meminfo`, sampled each night):

| | Samples | PSS start | PSS max | PSS end | Private Other max (.NET heap) | Native max |
|---|---|---|---|---|---|---|
| Before | 58 | 361 MB | 835 MB | 779 MB | 454 MB | 368 MB |
| After | 46 | 326 MB | **630 MB** | **571 MB** | **297 MB** | 291 MB |

**Read this with care.** The after run cleaned up after every snapshot (about every 15 minutes of play), and the baseline did not.
The lower peak is therefore partly from dropping screens and partly from those regular cleans, which is exactly what fix 3 below
does in the app itself. The raw heap at the same day (for example day 21: 198.6 before, 123.9 after) is affected the same way,
and the finalizer thread's timing makes any single raw number noisy: the baseline fell from 258 to 137 MB between day 49 and
day 54 on its own.

## 5. What was changed today

| Commit | What | Effect |
|---|---|---|
| `4d04537` | **Screens and panels are dropped when left** (only the open screen, its panels and the back stack stay built), with their handlers disconnected. Tabs and picks are remembered by the host. | What the app keeps reachable after the sweep: 51.4 → 43.6 MB. With only the farm showing, no other screen is built (`memory.screens_released` passes; 233 dropped in one sweep). It does not lower the garbage by itself: dropped screens join the finalizer queue like everything else. |
| `fd35b81` + `fbd15c3` | **`ClearAndRelease`**: layouts that redraw also disconnect the handlers of the views they remove. | Fewer views wait in the finalizer queue: the removed views lose their Android twins and listeners straight away. Measured on a short run (below): character creation 90 → 46 MB raw. |
| `fbd15c3` | **Collect after leaving screens**: back on the farm with nothing on top, after screens or panels were dropped, run both collectors and the pending finalizers on a worker thread, at most every 30 s. | Does in the app what `memory clean` does in the tests above: those pairs show it brings the heap back to 54–66 MB. Measured together with fix 2 (below). |

`fd35b81` as first committed crashed on opening character creation: a find-and-replace also rewrote the line inside
`ClearAndRelease` itself, so it called itself until the stack overflowed. Fixed: the helper now clears the layout itself. Fixes 2 and 3 pass the build and all unit tests; the full play-through has not been run with them yet (it takes 2.5 hours).

**First measurement with all three fixes** (`fbd15c3`, run `heap-after3-sweep`, boot, character creation, tutorial and the sweep, with
no `memory clean` from the test, so this is what a player gets):

| Snapshot, raw live heap (MB) | Before | `4d04537` only | All three fixes |
|---|---|---|---|
| Title screen | 41.5 | 41.5 | 41.5 |
| After character creation | 81.8 | 90.4 | **46.3** |
| After the tutorial | 71.3 | 61.1 | **47.6** |
| After the sweep (every screen and panel; separate legs) | 95.6 | 113.2 | **49.9** |

The run passed all 91 checks (0 fail, 8 skipped). After the sweep no screen besides the farm was built (112 dropped).
Character creation no longer crashes, and the garbage it used to leave behind (about 45 MB) is gone. The heap now stays within
about 6 MB of what the app really uses. A full play-through with these fixes is the next step (§6, item 1).

## 6. What to do next, biggest first

1. **Measure fixes 2 and 3 on a full play-through** (`--heap-clean` off, so the numbers show what players get). Expected: the raw heap
   stays near 55–70 MB instead of 100–260 MB, and PSS well under 600 MB. If the 30-second collect causes a stutter on the farm,
   collect only at night or when a screen opens.
2. **Stop rebuilding views on redraw.** Reuse rows and labels in the screens that redraw often (Store counter, Upgrades, Village map,
   Conversation, Morning summary). That makes less garbage in the first place; fixes 2 and 3 only clean it up faster.
3. **The SoundFont, 33 MB at all times,** half of what the app uses. Keep only the instruments and samples the music plays, or load
   them on demand.
4. **The synth buffers grow from 5 to 17 MB** over the play-through (`Single[]` owned by `GameAudio`). Check for voices or tracks
   that are kept after they stop.
5. **Character creation leaves about 47 MB of garbage**, the most of any single screen. Fix 2 should cover most of it; check it in the
   step 1 run.

## 7. Data

- The profile runs take no screenshots (performance builds skip them), so there are none to check for these legs.

- Runs: `artifacts/e2e/heap-before`, `heap-before-sweep`, `heap-after-sweep`, `heap-after`, `heap-after3-sweep` (each has `heap/heap.json`, the `.gcdump`
  files, and the reader's JSON per snapshot). Any `.gcdump` opens in PerfView or Visual Studio.
- Tables: `python3 scripts/e2e/heap_report.py out.md before=... after=...`.
