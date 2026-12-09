# Performance — emulator numbers

Budgets (SPEC §3.4): 60 fps target (16.6 ms a frame), never under 30 fps, PSS under 300 MB. Real-phone numbers are a morning check (Appendix F4).

Emulator: Pixel 7 API 36 AVD, 2400 × 1080, density 2.625, Debug build (slower than Release).

## How to measure (Phase 28)
- **While playing:** `scripts/perf/Start-Profiling.ps1`, play on the emulator or a plugged-in phone, then `scripts/perf/Get-PerfReport.ps1`. The report lists what cost the most altogether, the slowest single moments and memory. Debug builds only; nothing is recorded in Release.
- **One piece of code on the PC:** `scripts/perf/Run-Benchmarks.ps1` (BenchmarkDotNet). Add `-Filter *Audio*` or `-Quick`. Reports go to `artifacts/benchmarks/results`. PC speeds, so compare rather than trust the absolute numbers.

## P29.6 - memory and processor use of a Release build, end to end (8 Dec 2026)
The full write-up, with tags for what is measured and what is inferred, is `docs/performance/FINDINGS.md`.

`scripts/perf/New-MeasureFarm.ps1` (Debug build makes the farm), install the Release APK over it, then `scripts/perf/Measure-Resources.ps1`. Taps only, so it works on Release. No crashes. Emulator, not a phone; battery was not measured, processor time stands in for it.

**Start-up** (3 launches): first screen 6.5 to 8.2 s, title picture 8.9 to 11.6 s. One launch from the log: 2.6 s starting .NET and MAUI, 2.6 s more until the content is loaded, 1.7 s to the first screen.

**Processor** (% of one of the 4 cores; "app" is the game, the last column Android drawing and playing it):

| Doing what | App | Of which | Screen + audio services |
|---|---|---|---|
| Title or farm, sitting still | 5 to 6 | all sound | 3 |
| The same, sound switched off | 8 to 9 | all sound | 8 |
| Line out | 29 | drawing 16, sound 6, game 6 | 7 |
| Walking | 52 | drawing 27, game 18, sound 6 | 11 |
| Dragging the view | 63 | drawing 36, game 19, sound 6 | 17 |
| Zooming | 34 | game 23, sound 7 | 5 |
| Menus and panels | 10 to 19 | sound 7 | 3 to 5 |
| In the background | 0.4 | | 1 |

**Memory:** 241 MB at the title, 291 on the farm, 375 after zooming, 410 after a night, 421 after thirty rounds of the screens (3 MB more over rounds 6 to 15 and again over 16 to 30), 413 in the background. Budget 300.

| At the end of the session | MB |
|---|---|
| Pictures (Android's bitmap count) | 143 |
| Unclassified memory (the .NET heap is part of it) | 120 |
| Other native memory | 63 |
| Android's shared share, code, Java | 87 |

- Of the pictures, the game's own cache is at most 64 MB (full by then). The rest is held outside it. Screens are never let go once opened, and three of them use a 2880 x 1800 painting (up to 20 MB each); how much of the rest those are was not traced.
- .NET memory in a Debug build: 79 MB after start-up, 54 MB after a forced clean-up (`memory clean`), part of which is left over from loading the SoundFont.
- **Sound off costs more than sound on.** The volume fader (`AudioEngine.Smooth`) nears zero in ever smaller steps and never arrives, so the muted mix is made of denormal numbers: 77% of samples on the PC, 0.49 ms a block against 0.19. Fixed in 29.7: muted on the Release build is now 5.5 to 6.5% (sound) and 2% (Android's audio service), as with sound on. A phone's processor may have suffered less than the emulator's.
- Found and fixed while measuring (29.5): the ground could stay half painted on a farm nobody touched.

## P29.E - after baking the border into the ground (8 Dec 2026)
The same `Measure-Session.ps1` play, one run before and one after, 2.8 to 2.9 minutes, emulator, Debug without the interpreter.

| What | Before | After |
|---|---|---|
| Farm frame, average / 95th | 14.6 / 34 ms | 3.9 / 3.8 ms |
| Farm frames over 16.6 ms | 287 of 1421 (20%) | 77 of 3343 (2%) |
| Sprites (before: and border trees) | 11.4 ms average | 1.5 ms average |
| Late frames (over 33 ms) | 1552 | 229 |
| Sprite pictures drawn for the cache | 1883 | 215 |
| Ground tiles drawn | counted with the above | 194, 17 ms average, 42 ms 95th, 92 ms worst |
| Memory, highest | 530 MB | 504 MB (budget 300 MB) |

- The slowest farm frames left (up to 273 ms) are the first ones on the farm and frames that make new ground tiles.
- The drop in cached pictures suggests the border trees were being drawn again and again as the cache filled.

## P28.E - first report, before the border change (8 Dec 2026)
`Measure-Session.ps1`, 2.9 minutes, emulator, Debug without the interpreter. Emulator numbers: compare, do not trust them as a phone's.

| What | Measured |
|---|---|
| Farm frame (our drawing code) | 14.6 ms average, 34 ms 95th, 287 of 1421 over 16.6 ms |
| of which "sprites and trees" | 11.4 ms average (78% of the drawing) |
| of which map tiles | 1.7 ms average |
| Game tick while walking | 4.1 ms average, 20 ms 95th |
| Late frames (over 33 ms) | 1552, 52 ms average |
| Pictures drawn for the cache | 1883, 3 ms average: more than expected, not yet explained |
| Saving | first 455 ms, later about 35 ms |
| Opening a screen | first time up to 0.85 s, mostly under 50 ms after |
| Start-up | 18 s in this build; a release build has not been timed |
| Memory | rose from 280 to 530 MB (budget 300 MB) |
| Sound | 0.8 ms of 11.6 ms; the speaker never ran dry |

## P2.7 — farm map from cached tiles (11 Nov 2026)
`Send-Debug.ps1 "mapperf"`: the base map drawn full-screen (914 × 411 dp) from 512 px tiles at each zoom step, 60 frames per step while panning across the map. "Draw" is the time our `Draw` method takes to issue the frame.

| Zoom step | Zoom | Tiles in view | First fill (tiles) | Draw avg | Draw p95 | Draw max | Cache after |
|---|---|---|---|---|---|---|---|
| 1 | 0.5 | 8 | 502 ms (8, includes parsing the map once) | 1.12 ms | 3.79 ms | 8.86 ms | 6.8 MB |
| 2 | 0.65 | 15 | 345 ms (15) | 1.65 ms | 5.75 ms | 7.32 ms | 18.3 MB |
| 3 | 0.8 | 18 | 203 ms (15) | 1.67 ms | 1.75 ms | 32.1 ms | 35.8 MB |
| 4 | 1.0 | 18 | 148 ms (15) | 2.79 ms | 22.0 ms | 40.6 ms | 61.8 MB |
| 5 | 1.25 | 18 | 119 ms (15) | 3.81 ms | 26.0 ms | 40.8 ms | 95.9 MB |

- **Gate (§3.13):** a full-screen redraw from cache must stay under 8 ms. Averages are 1.1–3.8 ms → **passes; the half-resolution fallback is not applied.**
- The p95 and max values at steps 3–5 are frames that panned onto tiles not yet rendered (10–30 ms per new tile). The farm screen will render at most a couple of new tiles per frame and warm the tiles around the view.
- All five zoom levels were kept at once here, which fills the 96 MB budget (3 evictions). The farm screen keeps one zoom level's tiles and drops the others when the zoom settles.
- `dumpsys gfxinfo` over the run (306 frames): 50th percentile 17 ms, 90th 30 ms, 95th 38 ms; 7.8% janky. These include the cache fills.
- `dumpsys meminfo`: total PSS 240 MB with every zoom level cached (worst case) — under the 300 MB budget.
- Tile rendering culls shapes outside the tile, so a tile costs about 10–30 ms instead of the whole map each time.

## P12.3 — farm screen while walking (12 Nov 2026)
`scripts/ui/Measure-Performance.ps1`: new farm, each of the five zoom steps, the farmer walking between the shed, cottage, plot A1, coop and plot D4 for 12 s, Debug build on the emulator (software-rendered, slower than a phone and than Release). `dumpsys gfxinfo` frame times and `dumpsys meminfo` total PSS. Raw numbers: `docs/overnight/perf-P12.json`.

| Zoom step | Zoom | Frames | p50 | p90 | p95 | Total PSS |
|---|---|---|---|---|---|---|
| 1 | 0.5 | 286 | 17 ms | 65 ms | 113 ms | 258 MB |
| 2 | 0.65 | 303 | 17 ms | 48 ms | 65 ms | 283 MB |
| 3 | 0.8 | 311 | 17 ms | 48 ms | 65 ms | 294 MB |
| 4 | 1.0 | 300 | 17 ms | 48 ms | 65 ms | 303 MB |
| 5 | 1.25 | 323 | 16 ms | 48 ms | 65 ms | 302 MB |

- **Our own drawing** (the `drawperf` debug command, 240 frames while walking): average 4.4 to 5.0 ms, 95th percentile 5.7 to 7.4 ms, the worst frame (a cache fill) 15 to 55 ms. That is well inside the 16.6 ms frame, and the 8 ms redraw gate.
- **Frame times**: the median frame is 16 to 17 ms (60 fps). The slow tail (90th percentile 48 ms) and the janky-frame share (40 to 55 percent) come from the emulator: its software compositor, the Debug runtime, and the `adb` broadcasts the script sends while walking (`Number Slow UI thread` is about 20 percent of frames, GPU time is 7 ms median). A real phone and a Release build are the morning check (Appendix F4).
- **Memory**: the bitmap cache budget went from 96 MB to 64 MB. With 96 MB the same run measured 258 MB, 289 MB, 309 MB, 318 MB and 330 MB, over the 300 MB budget from zoom step 3; with 64 MB it measures 258 MB to 303 MB in a Debug build, at the budget at the closest zoom. A Release build carries less runtime overhead.
- **Allocations**: not profiled separately. The draw time (4 to 7 ms with no growth in the worst frames beyond cache fills) is the evidence that nothing heavy happens per frame; a proper allocation trace is a job for a real phone.

## Pond fishing re-run (14.3h, 14 Nov 2026; Debug build on the emulator, after SB-12)
| Step | Zoom | Frames | p50 | p90 | p95 | PSS |
|---|---|---|---|---|---|---|
| 1 | 0.5 | 268 | 17 ms | 69 ms | 150 ms | 283 MB |
| 2 | 0.65 | 408 | 16 ms | 48 ms | 65 ms | 299 MB |
| 3 | 0.8 | 366 | 17 ms | 48 ms | 85 ms | 325 MB |
| 4 | 1.0 | 425 | 16 ms | 32 ms | 48 ms | 335 MB |
| 5 | 1.25 | 420 | 17 ms | 38 ms | 48 ms | 363 MB |

The median frame is still 16 to 17 ms. The bitmap cache budget in the app is still 64 MB; the tinted fish are only drawn on cards, slots and the almanac, never on the farm, and a colour bucket costs one bitmap (at most 384 x 3 per asset and scale). Memory is 25 to 60 MB above the Phase 12 run at the higher zoom steps (two more runs gave 284 to 378 MB, so the emulator's run-to-run spread is about 40 MB); the growth since Phase 12 comes from the farm's new props (clutter, decorations) and cannot be pinned on the fish art with this script. Recorded in docs/BLOCKERS.md with a fallback.

## P30 final measurement (9 Dec 2026, emulator, Release APK)
Walking 26% of a core (was 51.5), dragging 62.6% (63.3), memory peak 344 MB (421), title 216 MB (241), farm open 2.0 to 2.7 s, first screen 6.5 to 7.9 s. Full table and caveats: `docs/performance/FINDINGS.md` §9. P30.25's folded measurement is the "walking" and "memory" rows there.
