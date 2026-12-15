# Simblossom performance findings

Handover for whoever investigates next. Measured 8 and 9 December 2026, on branch `development`.

**Everything here is from an Android emulator, not a phone.** Treat the absolute numbers as comparisons.

Every claim carries one of these tags:

| Tag | Meaning |
|---|---|
| **[M]** | Measured. The method is in section 2 and the raw data in `data/`. |
| **[C]** | Read from the source code. |
| **[I]** | Inference: a likely explanation that has not been proved. |
| **[?]** | Not measured. |

## 1. Summary

| # | Finding | Size | State |
|---|---|---|---|
| 1 | App start-up is slow | 6.5 to 9.2 s to the first screen **[M]** | Open |
| 2 | Memory is over the 300 MB budget | 241 MB at the title, 421 MB after a session **[M]** | Open |
| 2a | Screens are kept once opened | about 43 MB of pictures, 50 MB in all, after six screens **[M]** | Open |
| 2b | Pictures dropped from the cache stay in memory until a garbage collection | about 40 MB seen **[M]** | Open |
| 2c | Loading the SoundFont allocates three times its size | 97 MB for a 31 MB file **[M, on a PC]** | Open |
| 3 | Dragging and walking are the biggest processor users | 52 to 63% of one core **[M]** | Open |
| 4 | Sound costs processor time even when nothing can be heard | 6% of a core plus 2% in Android's audio service **[M]** | Open |
| 5 | Zooming stutters | 95th percentile frame 133 ms **[M]** | Changed, not yet measured: see §6 |
| 6 | Going to the background empties the whole picture cache, against the code's own comment | **[M] [C]** | Open |
| 7 | Switched-off sound cost more than sound on | audio service 7 to 8% instead of 2% **[M]** | Fixed, `afb8bbe` |
| 8 | The ground could stay half painted on an untouched farm | visible bug **[M]** | Fixed, `ba97652` |


> **Dec 2026:** the `scripts/perf/Measure-*`, `New-MeasureFarm`, `Get-PerfReport` and `Start-Profiling` scripts below were replaced by the end-to-end suite (`python3 scripts/e2e/run_e2e.py --build profile`, see `docs/testing/E2E.md`). `Run-Benchmarks.ps1` stays. The latest device results are in `docs/performance/E2E-RESULTS-2026-12-15.md`.

## 2. Setup and method

### Test machine

| | |
|---|---|
| Host | Windows 11, Intel i7-9700KF (8 cores), NVIDIA RTX 2070. Other programs, Visual Studio among them, were open. |
| Emulator | Pixel 7 AVD, Android 16 (API 36), x86_64, 4 virtual cores, 2400 x 1080, density 2.625 |
| Emulator graphics | Host GPU through the emulator's OpenGL ES translator |
| Toolchain | .NET SDK 10.0.403, MAUI 10.0.110 |
| Release build | `RunAOTCompilation=true`, `AndroidEnableProfiledAot=true`, `PublishTrimmed=true`, `TrimMode=partial`, ABIs arm64 and x64 |
| Package measured | The Release **APK** (66,192,246 bytes), with art and SoundFont inside. The Play bundle with its asset pack was **not** measured. |

### How to repeat it

Run from the repository root, with the emulator running. `New-MeasureFarm.ps1` **deletes the saved farms** (it refuses to run on a real phone).

```powershell
. .\scripts\env.ps1
.\scripts\perf\Start-Profiling.ps1
.\scripts\perf\New-MeasureFarm.ps1
dotnet build src\Simblossom.App\Simblossom.App.csproj -c Release
& $SbAdb install -r src\Simblossom.App\bin\Release\net10.0-android\com.devcrafthouse.simblossom-Signed.apk
.\scripts\perf\Measure-Resources.ps1 -Name release
```

| Script | Build | What it does |
|---|---|---|
| `scripts/perf/New-MeasureFarm.ps1 [-Quiet]` | Debug | Makes the test farm. `-Quiet` turns music, sound and voices off. |
| `scripts/perf/Measure-Resources.ps1` | Either | Plays by taps alone. Records start-up, per-thread processor time (`/proc/<pid>/task/*/stat`), frames (`dumpsys gfxinfo`), memory (`dumpsys meminfo`) and a screenshot per stretch. |
| `scripts/perf/Measure-FarmOpen.ps1` | Either | Time from tapping Continue to the farm being on screen. |
| `scripts/perf/Measure-Holders.ps1` | Debug | Drops the kept screens and the picture cache one at a time and shows what each gives back. |
| `scripts/perf/Measure-Session.ps1`, then `Get-PerfReport.ps1` | Debug | Timings per area of the code, inside the app. |
| `scripts/perf/Run-Benchmarks.ps1` | PC | BenchmarkDotNet for rules, audio and music writing. |

The tap positions in these scripts fit a 2400 x 1080 screen only.

Debug commands used (see `src/Simblossom.App/Shell/MainPage.cs`): `memory`, `memory clean` (run both garbage collectors), `memory empty` (also empty the picture cache), `memory screens` (also forget the kept screens).

## 3. Start-up

### Times, Release build **[M]**

| Set | First screen (`am start -W` TotalTime) | Title picture visible (screenshot polling, about 1 s resolution) |
|---|---|---|
| Run A | 7.8, 7.1, 7.1 s | 11.9, 10.5, 10.1 s |
| Run B | 8.2, 6.5, 6.7 s | 11.6, 8.9, 9.5 s |
| Later launches | 7.0, 8.9, 9.2, 8.4 s | not timed |

The spread between sets is large. Why the later launches were slower is not known.

### One launch, from logcat **[M]**

| Seconds | Event |
|---|---|
| 0.00 | Process starts |
| 0.66 | `libmonodroid.so` loads |
| 0.74 | .NET runtime initialising |
| 2.63 | A Java garbage collection |
| 5.19 | `[GameServices] Content loaded` |
| 6.90 | `[MainPage] MainPage loaded (first frame)` |

- In three more launches, content loaded to first frame took 1.86, 1.78 and 1.73 s **[M]**.
- The SoundFont loads on a background thread after the first frame, in 940, 964 and 580 ms **[M]**.
- Loading the game content takes 6 ms in the PC benchmark **[M]**. So the 2.6 s before "Content loaded" is probably not mainly content parsing **[I]**. What fills it is not known **[?]**.
- Profiled AOT compiles only what is in its profile, and this project supplies none of its own, so much of the game's code may be compiled at run time **[I]**.

### Opening the farm **[M]**

`docs/spec/F-morning-checklist.md` asks for "First open of the farm after launch: under 3 s on the phone". Read as the time from tapping Continue, the emulator shows the farm, fully painted, within 2.3 to 3.3 s (six launches, half-second resolution). Read as the time from launching the app, it is far from met.

### Suggested next steps
1. Add timestamped log lines at the `App` constructor, `MauiProgram.CreateMauiApp`, `MainActivity.OnCreate` and `CreateWindow` to split the 2.6 s gap.
2. Take a method trace of a Release start.
3. Compare profiled AOT with full AOT, or with a recorded custom profile (package size will grow).

## 4. Processor time

### Per stretch, Release build, sound on **[M]**

Percent of **one** core. "Draw" is Android's `RenderThread`, "Game" is the main thread, "Sound" is the thread `Simblossom.AudioOut`.

| Stretch | App total | Draw | Game | Sound | surfaceflinger | audioserver | Frames/s | Frame 95th |
|---|---|---|---|---|---|---|---|---|
| Title, untouched | 5.2 | | | 5.1 | 0.7 | 2.3 | 0 | |
| Farm, untouched | 6.0 | | | 6.0 | 0.7 | 2.4 | 0 | |
| Fishing (see note) | 28.9 | 16.1 | 6.1 | 6.2 | 4.9 | 2.3 | 16.1 | 22 ms |
| Walking | 51.5 | 27.1 | 17.5 | 5.7 | 8.8 | 2.0 | 31.8 | 17 ms |
| Dragging the view | 63.3 | 36.1 | 19.3 | 5.5 | 15.0 | 1.8 | 50.8 | 24 ms |
| Zooming | 34.2 | 3.5 | 22.5 | 7.1 | 2.5 | 2.3 | 4.9 | 133 ms |
| Satchel open | 10.8 | 1.8 | 1.9 | 6.9 | 1.1 | 2.5 | 1.8 | 97 ms |
| Village map | 9.7 | | 3.0 | 6.1 | 0.7 | 2.3 | 0.2 | 350 ms |
| Sleep and morning | 14.8 | 2.2 | 5.2 | 6.5 | 1.5 | 2.3 | 2.4 | 97 ms |
| Opening and closing screens | 19 | 4.7 | 7.0 | 7.2 | 3.0 | 2.3 | 7 | 65 ms |
| Another app in front | 0.4 | | | | 0.7 | 0.0 | 0 | |

Blank means under 0.5%. The frame figure for stretches with almost no frames says little.

Cautions:
- Each stretch was measured **once** in this table.
- Fishing: the screenshot at the end shows the Fish button again, so the line was out for only part of the 20 s.
- Walking varies: a later run with the same script gave 16.5 frames/s instead of 31.8, with similar processor time (49.7%).
- Draw time depends on the graphics path, which on an emulator is translated. It is the figure least likely to hold on a phone **[I]**.
- **Battery was not measured [?].** Processor time is only a stand-in, and the screen itself usually uses more than any of this.

### Sound **[M] [C]**

- Idle, the sound thread is the only thing running.
- `AndroidAudioOutput.Run()` (`src/Simblossom.App/Platforms/Android/AndroidAudioOutput.cs:175`) renders blocks without pause while the app is in front, whether or not anything can be heard **[C]**. With everything switched off it still costs the same as with sound on (after the fix below).
- It stops completely in the background **[M]**.
- On the PC one 512-frame block (11.6 ms of sound) takes 0.14 to 0.21 ms with sampled instruments and 0.23 to 0.37 ms with the built-in synthesiser (`data/Simblossom.Benchmarks.AudioBlockBenchmarks-report-github.md`).
- **Next step:** when every bus and the voice are at zero, stop or pause the output instead of rendering silence. Saving would be about 8% of one core on this emulator **[I]**.

### Fixed: muted sound cost more than sound on

The volume fader `AudioEngine.Smooth` approached zero by a fraction each sample and never arrived. The gain stayed a denormal number, so the muted output was mostly denormals **[C]**.

| | Before | After |
|---|---|---|
| PC: time per block, sound off (sound on: 0.18 to 0.19 ms) **[M]** | 0.49 ms | 0.17 ms |
| PC: denormal output samples, sound off **[M]** | 77% | 0% |
| Emulator: sound thread, title / farm / walking **[M]** | 7.9 / 9.0 / 8.8% | 5.5 / 6.5 / 6.1% |
| Emulator: `audioserver`, title / farm / walking **[M]** | 7.1 / 7.8 / 7.3% | 2.3 / 2.4 / 1.9% |

Test: `tests/Simblossom.Audio.Tests/MutedSoundTests.cs`. An ARM phone may have suffered less than the x86 emulator **[I]**.

## 5. Memory

### Through one session, Release build **[M]**

| Stretch | Total PSS MB | Bitmaps | Bitmap MB | Native heap MB | "Unknown" MB | Views |
|---|---|---|---|---|---|---|
| Title | 241 | 9 | 22 | 77 | 120 | 264 |
| Farm | 291 | 88 | 48 | 105 | 105 | 303 |
| Fishing | 306 | 97 | 54 | 114 | 113 | 339 |
| Walking | 317 | 120 | 74 | 131 | 91 | 356 |
| Dragging | 345 | 126 | 77 | 142 | 107 | 311 |
| Zooming | 375 | 230 | 101 | 172 | 103 | 311 |
| Satchel | 362 | 210 | 88 | 157 | 104 | 341 |
| Village | 376 | 235 | 107 | 166 | 109 | 421 |
| Sleep and morning | 410 | 241 | 137 | 199 | 113 | 476 |
| Screens, 5 rounds | 415 | 289 | 170 | 205 | 114 | 544 |
| Screens, 30 rounds | 421 | 248 | 143 | 207 | 120 | 544 |
| Farm again | 420 | 248 | 143 | 206 | 120 | 544 |
| Background | 413 | 239 | 140 | 153 | 80 | 544 |

- Total rose 3 MB over rounds 6 to 15 and 3 MB more over rounds 16 to 30, with the view count unchanged. Too short a run to say whether that is a leak **[?]**.
- Runs differ by up to about 35 MB at the same point.
- The emulator reports **Graphics: 0**. A phone may count GPU memory on top **[I]**.

### What the 420 MB is, at "Farm again" **[M]**

| Part (`dumpsys meminfo`, PSS column) | MB |
|---|---|
| Native heap | 206 (of which bitmaps 143) |
| "Unknown" (unclassified anonymous memory) | 120 |
| Swapped out (SwapPss) | 47 |
| Mapped code and files (.so, .jar, .art and so on) | 31 |
| Java heap and related | 15 |
| Other | 1 |

The .NET heap is part of "Unknown" **[I]**. In Debug builds it was 68 to 126 MB during play and 54 MB after a forced collection **[M]**. The rest of "Unknown" has not been identified **[?]**.

### What gives memory back, Debug build **[M]**

After opening satchel, map, journal, market stall, counter and calendar. Two runs, shown as run 1 / run 2.

| Step | Total MB | Bitmap MB | Views | Picture cache MB | .NET heap MB |
|---|---|---|---|---|---|
| On the farm | 332 / 329 | 49 / 48 | 313 | 21 / 21 | 83 / 83 |
| After the six screens | 395 / 397 | 115 / 105 | 771 | 56 / 46 | 95 / 95 |
| Forced collection | 358 / 365 | 115 / 105 | 768 | 56 / 46 | 54 / 54 |
| Kept screens dropped | 308 / 313 | 72 / 62 | 265 | 56 / 46 | 48 / 48 |
| Picture cache emptied | 278 / 294 | 16 / 16 | 265 | 0 / 0 | 48 / 48 |

Going to the background instead:

| Step | Total MB | Bitmap MB | Picture cache MB |
|---|---|---|---|
| Before leaving | 353 / 343 | 105 / 105 | 46 / 46 |
| 45 s in the background | 337 / 342 | 97 / 100 | **0** / **0** |
| Forced collection | 300 / 304 | **57** / **57** | 0 / 0 |

### Finding 2a: screens are kept **[C] [M]**

- `ScreenHost._instances` (`src/Simblossom.App/Shell/ScreenHost.cs:205`) holds every screen once opened. Only `RebuildScreens()` (line 666) clears it, when a display setting changes.
- Dropping them gave back 43 MB of bitmaps, 6 MB of .NET heap and about 500 views.
- Some of these screens show a 2880 x 1800 painting, 19.8 MB each if decoded at full size: `TitleScreen.cs:20`, `MarketScreens.cs:280` and `:416`, `DayScreens.cs:68`, `FinaleScreens.cs:72` and `:120`. How much of the 43 MB is paintings was not measured **[?]**.
- **Next step:** release the paintings, or whole rarely used screens, when they close. Check what MAUI's image loader (Glide) still holds afterwards **[?]**.

### Finding 2b: dropping a picture does not free it **[M] [C]**

- `BitmapCache` is limited to 64 MB (`src/Simblossom.App/MauiProgram.cs:57`) and calls `IImage.Dispose()` on eviction (`src/Simblossom.Rendering/Cache/BitmapCache.cs`, `Remove`).
- After the cache had been emptied on backgrounding, bitmap memory fell by only 5 to 8 MB. A forced collection then freed 40 to 43 MB more.
- So disposing releases the pixels only at a later collection. The likely reason is that `Bitmap.Recycle()` is never called **[I]**.
- The 64 MB limit therefore understates what pictures can occupy while scrolling and zooming.
- **Next step:** recycle on eviction, or collect after large evictions. Take care: recycling a bitmap that a pending frame still draws crashes the app.

### Finding 2c: the SoundFont **[M] [C]**

| Loading `GeneralUser-GS.sf2` (30.8 MiB) on a PC | Allocated | On the heap straight after | Kept after a collection |
|---|---|---|---|
| Through a `MemoryStream` copy of unknown length | 97.3 MB | 81.5 MB | 32.9 MB |
| From a seekable file | 33.3 MB | 32.8 MB | 32.8 MB |

- On Android the copy is made in `PackageAssetSource.Open` (`src/Simblossom.App/Platforms/Android/PackageAssetSource.cs:25-28`): a `MemoryStream` with no starting size, so it doubles as it grows. `GameAudio.UseSoundFont` has a similar copy, which does not run on Android because the stream it receives can already seek.
- With the Play asset pack, line 21 uses `File.ReadAllBytes` instead, which should allocate less. Not measured **[?]**.
- Android uses the Mono runtime, so the PC figures show the pattern, not the exact phone cost. In a Debug build on the emulator the .NET heap was 79 MB at the title and 54 MB after a later forced collection **[M]**. How much of that difference is loading leftovers is not known **[?]**.
- The method: read the file through a wrapper whose `CanSeek` is false, call `GameAudio.UseSoundFont`, and compare `GC.GetTotalAllocatedBytes` and `GC.GetTotalMemory` before and after.
- **Next steps:** give the copy its length up front, or hand the reader a file. A SoundFont cut down to the instruments the game uses would shrink the 33 MB that stays (saving not measured **[?]**).

An older note in `docs/BLOCKERS.md` puts the instruments at about 60 MB. That was a before-and-after difference that included the loading leftovers.

### Finding 6: the cache is emptied on every trip to the background **[C] [M]**

`MainActivity.OnTrimMemory` (`src/Simblossom.App/Platforms/Android/MainActivity.cs:45`):

```csharp
long keep = level >= TrimMemory.RunningLow ? 0 : level >= TrimMemory.UiHidden ? cache.BudgetBytes / 4 : cache.Bytes;
```

`UiHidden` (20) is greater than `RunningLow` (10), so the middle branch can never run. The comment says a hidden app keeps a quarter; the measurement shows an empty cache. Coming back, the pictures are drawn again. The time that costs was not measured **[?]**.

## 6. Frames

### Debug build, timed from inside the app **[M]**

A 2.8-minute scripted session (`data/debug-session-report.html`). Debug is slower than Release, start-up especially.

| Area | Times | Average ms | 95th ms | Worst ms |
|---|---|---|---|---|
| Farm: draw a frame | 3343 | 3.9 | 3.8 | 273 |
| Farm draw: map tiles | 3343 | 1.6 | 1 | 179 |
| Farm draw: sprites | 3343 | 1.5 | 2 | 135 |
| Farm: game tick | 3314 | 1.1 | 7.5 | 82 |
| Draw a ground tile | 194 | 16.9 | 42 | 92 |
| Draw a sprite for the cache | 215 | 3.3 | 11 | 168 |
| One block of sound (budget 11.6) | 14100 | 0.7 | 1 | 92 |
| Save the farm | 3 | 168 | 437 | 437 |
| Sleep until morning | 2 | 145 | 267 | 267 |
| Open the satchel | 2 | 207 | 408 | 408 |
| Late frames (over 33 ms) | 229 | 78 | 185 | 1017 |

- 77 of 3343 farm frames (2%) were over 16.6 ms. Before the border trees were baked into the ground tiles it was 20% (`docs/overnight/PERFORMANCE.md`).
- The speaker never ran dry.
- There were 81 garbage collections between seconds 8 and 158, so something allocates steadily. Allocations have not been profiled **[?]**.

### Zooming and first views **[M] [I]**

Each zoom step has its own 512-pixel ground tiles (`MapTileGrid.cs:21`), at most three drawn per frame (`FarmDrawable.cs:89`), on the main thread. A tile averages 17 ms in a Debug build, so a frame that draws three misses 16.6 ms several times over. This is the likely cause of the zoom stutter **[I]**.
**Changed (P29.9):** a frame now renders at most one new tile (was three), and until a new zoom step is complete the last finished step's cached tiles are drawn under it, scaled (`MapTileRenderer.DrawStandIns`, tests in `MapTileRendererTests`). Not yet measured on the emulator. **Still open:** drawing tiles off the main thread.

## 7. Not measured

- Any real phone, and so battery drain, heat, throttling and GPU memory.
- The Play bundle with its asset pack, including the first run's download.
- A long session (over about ten minutes), later seasons, a fully built farm.
- Rain, winter, festivals, story scenes, the market day and the finale.
- Allocation profiling, method traces, GPU overdraw.
- Voices (speech is calculated while the game runs).

## 8. Where things are

| What | Where |
|---|---|
| Raw results of each run (JSON and `meminfo` text) | `docs/performance/data/release`, `quiet`, `quiet-fixed` (`quiet` is before the fader fix) |
| Debug timing report | `docs/performance/data/debug-session-report.html` |
| PC benchmarks | `docs/performance/data/*-report-github.md` |
| History of measurements | `docs/overnight/PERFORMANCE.md` |
| Budgets | `docs/spec/SPEC.md` §3.4: 60 fps, never under 30, under 300 MB |
| Related commits | `50b3f58` ground tiles, `ba97652` painting fix, `eaa1167` first end-to-end run, `afb8bbe` muted sound fix |

## 9. After the P30 work (9 December 2026, Release APK, same emulator and method) **[M]**

Data: `docs/performance/data/p30-final`. Changes since sections 3 to 6: crop bars, building view, ground tiles painted on a worker thread with the still dressing baked in, fewer kept screens, shared paintings, trimmed memory, Choreographer frame loop, stacking and a crop store, records and reports, gathering.

| Measure | Before | After |
|---|---|---|
| First screen (`TotalTime`-style, 3 starts) | 6.5 to 9.2 s | 6.5 to 7.9 s (no real change) |
| Tap Continue to the farm on screen | 2.3 to 3.3 s | 2.0 to 2.7 s |
| Memory, title | 241 MB | 216 MB |
| Memory, farm idle | not listed | 261 MB |
| Memory, most screens open | 421 MB | 344 MB peak (341 / 344 / 314 over three screen stretches) |
| Memory after returning to the farm | not listed | 314 MB |
| Walking, app CPU (one core) | 51.5% | 26% (RenderThread 17%, game thread 3%) |
| Dragging the view | 63.3% | 62.6% (RenderThread 54%, game thread 3%) |
| Fishing | 28.9% | 24.6% |
| Sound thread, idle | about 6% | 3.7 to 4.3% |
| Zoom | 4.9 frames/s, 95th percentile 133 ms | 0 frames/s in this stretch: the taps did not register as a zoom. **Not re-measured [?]** |
| Crashes | | 0 |

- **Better:** walking is about half, the game thread dropped from 17-22% to 3%, memory peak fell by 77 MB, the sound thread idles lower.
- **Not fixed:** start-up; memory is still over the 300 MB budget at its peak (344 MB); dragging the view is as costly as before and now sits entirely in Android's RenderThread, which suggests drawing cost per frame, not game logic **[I]**.
- **Not measured:** zoom (above), the Debug per-area session report (`Measure-Session.ps1`; the Release figures above cover the same stretches), a real phone.

### Start-up: profiled AOT against full AOT (P30.35) **[M]**

Same emulator, Release APK, `am start -W` TotalTime, force-stopped between launches, three launches each, 9 December 2026.

| Build | Launches (ms) | Mean | APK size |
|---|---|---|---|
| Profiled AOT (`AndroidEnableProfiledAot=true`, the project setting) | 6068, 5759, 5822 | 5.88 s | 69,084,420 bytes |
| Full AOT (`-p:AndroidEnableProfiledAot=false`) | 6581, 5777, 4655 | 5.67 s | 84,878,397 bytes |

Full AOT is about 0.2 s faster on average, inside the launch-to-launch spread (4.7 to 6.6 s), for 15.8 MB more package. **Not worth switching on this evidence [I].** Three launches each is a small sample, and the project setting was not changed. The start-up crumbs (`MainApplication ctor`, `CreateMauiApp`, `MainActivity.OnCreate`, `App ctor`, `App.CreateWindow`) were already in the code, so a logcat run splits the 2.6 s gap; that analysis is still **[?]**.
