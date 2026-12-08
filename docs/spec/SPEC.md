# Simblossom — Technical specification for the unattended build

**Version:** 1.0 · 10 November 2026
**Repo:** `E:\Simblossom` · branch `development` (never touch `live`, never push)
**Audience:** a Claude Code session that builds the game overnight, alone, committing as it goes.
**Owner decisions** are recorded in §6.2. **What wins** when sources disagree: Appendix A.

This document has six sections: 1 Goal · 2 What the end product delivers · 3 Technical detail, stack and considerations · 4 Architecture · 5 Phases · 6 Findings and evidence. The appendices hold the detail you will need while building:

| Appendix | Use it when |
|---|---|
| A — `A-precedence.md` | The v2 spec, the design and this spec seem to disagree |
| B — `B-rules-and-balance.md` | Writing any game rule, number, formula or content JSON |
| C — `C-story.md` | Writing chapters, objectives, dialogue, order slips, endings |
| D — `D-screens-and-controls.md` | Building any screen or control; running the UI sweep |
| E — `E-assets.md` | Loading, drawing or placing any art; fonts; missing assets |
| F — `F-morning-checklist.md` | End of run: fill in F6 |
| G — `G-run-guide.md` | (For the owner) how this run is started |

The original v2 spec is kept at `docs/reference/Countryside_Farming_Game_Technical_Specification_v2.md`. The approved design is in `design/exports/` (open the HTML files in a browser; they run offline).

---

# 1. Goal

Build **Simblossom**, a cozy, offline, single-player farming and community game for Android, in C# / .NET 10 / .NET MAUI, in one unattended overnight session.

The result must look and behave like the approved "Hedgerow Tales" design (22 screens, the asset atlases, the style tile). It must play the whole story from the city intro to both endings, with the rules and numbers in Appendix B. The code must be clean, layered and tested, following the architecture and principles of the original v2 spec.

The session runs without a person. It never stops to ask. It commits after every step, never pushes, writes down every blocker with the fallback it took, and leaves the owner a morning checklist.

# 2. What the end product delivers

- An Android app (`com.devcrafthouse.simblossom`, landscape) that installs and runs on the emulator and on a phone, with no internet permission, no accounts, no ads and no purchases.
- A storybook intro, then a farm you pan and zoom. A walking farmer goes wherever you tap and does the work: clearing, planting, watering, harvesting. Stamina comes back with a short sit on a bench.
- Ten crops with seasons, water, soil, quality and pace settings (Relaxed and Classic). Player-ended days with a morning summary and a calendar.
- Selling at the village store on weekdays and at a weekend market stall with prices and crowd preferences. Order slips and cart deliveries.
- Buildings with levels (farmhouse 10, the rest 5), field fences, build lots, land to buy, a workshop, a kitchen, a mill, animals, bees and an orchard.
- Seven residents with hearts, schedules and dialogue. A journal of story tasks, order slips and neighbours.
- The full story: the Prologue, Chapters 1–5, the finale, two endings and post-game play.
- A paper-doll character creator and wardrobe. Music on sampled instruments and made-as-you-play sound (§3.9). Accessibility settings. Local saves, plus backup and restore through the share sheet and file picker.
- Tested domain and engine code, a UI sweep of every control on the emulator, and the docs `PROGRESS.md`, `BLOCKERS.md`, `DECISIONS.md` and a ticked morning checklist.

# 3. Technical detail, stack and considerations

## 3.1 Machine and tools (verify in Phase 0, don't assume)
- Windows 11 x64 PC (`desktop-4g73sld`). The owner confirms the .NET 10 SDK with the MAUI workload, the Android SDK and an emulator are installed (OWN E19). The owner's PopBlocks project was built and run on this machine on a Pixel 7 API 36 AVD.
- `adb` lives in the Android SDK's `platform-tools` (look under `%ANDROID_HOME%`, `%ANDROID_SDK_ROOT%`, `%LOCALAPPDATA%\Android\Sdk`, `C:\Program Files (x86)\Android\android-sdk`). The emulator is in `emulator\emulator.exe` beside it. Write the discovered paths into `scripts/env.ps1`.
- The session runs in the Claude desktop app's Code tab on Windows, in Auto mode (Appendix G). Computer use is a Desktop-app feature on Windows; the CLI only has it on macOS. App access is approved per session, so Phase 0 requests access to the emulator window while the owner is still there. **adb is the primary way to drive and check the app**; computer use is only for visual checks that adb screenshots can't do.
- Keep the session's context small: read appendices when a phase needs them, not all at once. After any context compaction, re-read `CLAUDE.md`, §5.0 and `docs/overnight/PROGRESS.md`, then continue at the first unfinished step.

## 3.2 Stack

| Concern | Choice |
|---|---|
| Language / runtime | C# (latest), .NET 10 (`global.json` pins the installed 10.0.x SDK with `rollForward: latestFeature`) |
| App | .NET MAUI, single project, `TargetFrameworks` = `net10.0-android` only |
| Target / min Android | API 36 (the .NET 10 default for `net10.0-android`); `SupportedOSPlatformVersion` 24.0 (same as PopBlocks; see §6.3 R2) |
| World drawing | `GraphicsView` + `Microsoft.Maui.Graphics` (`ICanvas`, `PathF`, paints), our own SVG-subset renderer, bitmap cache |
| UI | MAUI controls in XAML/C# for panels, HUD and menus; hand-written view models (`INotifyPropertyChanged`), no MVVM toolkit |
| Rules | Plain `net10.0` class libraries (Domain, Engine) |
| Content and saves | `System.Text.Json` (source-generated `JsonSerializerContext`), JSON files |
| DI and logging | `Microsoft.Extensions.DependencyInjection` (built into MAUI), `Microsoft.Extensions.Logging` to logcat |
| Audio | `MeltySynth` (SoundFont synthesiser, pure C#) for music and tonal effects; the procedural synthesiser ported from PopBlocks for noise effects, ambience, voices and as the fallback; Android `AudioTrack` output |
| Tests | xUnit (dev-only) |

**Approved NuGet packages (the only ones allowed, OWN F27):**
| Package | Where | Why |
|---|---|---|
| MAUI implicit packages (`Microsoft.Maui.Controls`, `Microsoft.Maui.Graphics`, …) | App | Framework |
| `Microsoft.Maui.Graphics` (same version as the MAUI workload) | Rendering | `ICanvas`/`PathF` types in a plain library, so rendering code is testable |
| `Microsoft.Extensions.Logging.Debug` | App (Debug only) | MAUI template default |
| `MeltySynth` 2.4.1 | Audio | SoundFont synthesiser for the soundtrack (owner, 8 Dec) |
| `Xamarin.Google.Android.Play.Asset.Delivery` 2.3.0.4 | App | Google Play downloads the art and SoundFont after install (owner, 8 Dec) |
| `Microsoft.NET.Test.Sdk` 17.12.0, `xunit` 2.9.3, `xunit.runner.visualstudio` 3.0.0 | tests only | Same versions PopBlocks uses on this machine |
| `BenchmarkDotNet` 0.15.8 | `tools/Simblossom.Benchmarks` only, never the app | Timing the game's own code on the PC (owner, 8 Dec) |

Use Central Package Management (`Directory.Packages.props`). Adding anything else is forbidden: if something seems to need a package, write the code, or take the fallback and log a blocker. Banned outright (V2 §10.2): Unity/Unreal/Godot/Stride/MonoGame, SkiaSharp, EF Core, SQLite, Newtonsoft.Json, CommunityToolkit, animation frameworks, analytics, ads, cloud SDKs.

## 3.3 App identity and Android settings
- `ApplicationTitle` Simblossom, `ApplicationId` `com.devcrafthouse.simblossom`, `ApplicationDisplayVersion` 0.1.0, `ApplicationVersion` 1.
- App icon (`MauiIcon`): `assets/brand/app_icon_background.svg` + foreground `app_icon_foreground.svg` (adaptive icon, DES). Splash: logo on Parchment `#F7EEDB`.
- Main activity: starts `ScreenOrientation = FullSensor`; the app asks for `SensorLandscape` whenever a farm is open and for free rotation again when none is (owner, 13 Nov: see 3.13), `ConfigurationChanges` including orientation and screen size, a fixed `Name = "com.devcrafthouse.simblossom.MainActivity"` so adb can start it (`am start -n com.devcrafthouse.simblossom/.MainActivity`).
- No `INTERNET` permission in Release (copy PopBlocks' `scripts/Check-Permissions.ps1` and run it in Phase 12). Release builds produce an `.apk` (`AndroidPackageFormat` apk).
- Edge-to-edge is enforced on Android 16: handle safe areas explicitly (D1).

## 3.4 Rendering (OWN B7)
**Pipeline:** SVG file → `SvgParser` (`System.Xml.Linq`) → `SvgDocument` (immutable model) → `DrawList` (compiled primitives: `PathF` with fill/stroke/opacity/gradient/dash, ellipse and rect shortcuts, group transforms flattened into matrices) → `SvgPainter.Draw(ICanvas, DrawList, Matrix3x2)`.
- The parser supports exactly the features in Appendix E3, plus its own path tokenizer (compact arc flags) and arc-to-Bézier conversion. Unknown elements and attributes are skipped and counted (`SvgParseReport`); tests assert zero unknowns across every asset in `assets/`.
- **Bitmap cache:** `IBitmapFactory` (interface in Rendering; Android implementation in the App using `Microsoft.Maui.Graphics.Platform.PlatformBitmapExportContext`) renders a `DrawList` at a given pixel scale into an `IImage`. Cache key = (asset key, scale bucket). Scale buckets = the five zoom steps × device density. Static art (map, buildings, props, crops, portraits, icons) is always drawn as cached images; vector drawing happens only when filling the cache.
- **Farm map:** too big for one bitmap at high zoom × density (1480 × 700 × 1.25 × ~2.75). Render it as 512 × 512 px tiles per zoom bucket and draw only the visible tiles. LRU-evict tiles and images beyond a 96 MB cache budget.
- **Frame loop:** the `GraphicsView` invalidates only when something changes. A 60 Hz `IDispatcherTimer` runs only while an animation is alive (walking, plops, toasts, rain, sitting) and stops when idle (PopBlocks pattern). No allocations in `Draw`: reuse lists and arrays; sorting uses a pre-allocated array of sprite structs.
- **Culling:** skip anything whose bounds miss the viewport plus a 64-unit margin.
- **Budgets:** 60 fps target (16.6 ms per frame), never under 30 fps on a mid-range phone, total memory (PSS) under 300 MB (OWN E25). Measure on the emulator in Phase 12 with `adb shell dumpsys gfxinfo` and `dumpsys meminfo`; record the numbers in `docs/overnight/PERFORMANCE.md`. The real-phone check is in the morning (Appendix F4).
- First farm open: warm the cache for the base-map tiles at the current zoom step plus the sprites in view; show the parchment screen with the logo until ready (target < 3 s on a phone).

## 3.5 Input, the walking farmer and pathfinding (OWN A4)
- **Hit testing:** the Engine produces, with each render snapshot, a list of tappable world targets: plots (diamond around the plot centre, half-size 18.4 × 9.2), buildings (hit boxes), lots (polygons from `farm-layout.json`), signs (tag rectangles), debris, bench, order box, sparkles. Pick the top-most by draw order.
- **Tap a world target** → command `WalkTo(target)`. The Engine finds a path, the farmer walks, and on arrival the Engine raises `ArrivedAt(target)`. The App then opens that target's card or screen. Tapping during a walk re-targets from the current position.
- **Green action button** with a selected plot: if the farmer isn't next to the plot, `WalkTo` first, then the tool action. A row tool (can Lv3, basket Lv2, hoe Lv2) acts from the selected plot's position.
- **Nav grid:** 8 × 8 world-unit cells over 1480 × 700. Blocked cells (OWN Q2): every object — building footprints (doorstep cell left open), fences of every level around each field (with one gate gap per field on the side nearest a path), trees, bushes, the pond, scarecrow, bee skep, crates, raised beds, order box, debris, and anything built on a lot. Fields and crops themselves are walkable. Starting blocker data: `design/layout/farm-nav.json` (tree footprints from the map's shadow ellipses; other props placed by eye) → copy to `content/farm-nav.json` and correct it with the **debug nav overlay** (Debug builds: draws blocked cells and the current path over the farm). A* with octile distance, then string-pulling (line-of-sight smoothing). Arrival point = the nearest free cell to the target's "approach point": for a plot, the cell just south of it; for a building, the doorstep (bottom-centre of the hit box).
- **Movement:** 180 world units per second, ease in and out over 0.1 s. Facing: the doll is mirrored horizontally when moving left. Walk cycle in code: vertical bob 2.5 units at 3.2 Hz, ±3° tilt, a small dust puff every second step (none with Reduced effects). Idle: a gentle 1% breathing scale at 0.5 Hz.
- **Camera:** user drag pans with overscroll of 80 units past every edge (DES). While the farmer walks (after a tap on a building, a plot or the ground) the camera eases to centre on the farmer, and finishes centring when they arrive (owner, 13 Nov; it used to wait until the farmer left the middle 60% of the view). It never fights a drag in progress: a drag lets go of the camera until the next walk.
- **Village map:** path graph nodes = the label points in `village-layout.json` plus a hub at the market square; edges farm–bus–market–store–café–workshop, market–depot, store–mill. The token walks along the shortest path (Dijkstra) at 220 units/s, then the card opens.
- **Android back button:** closes the top panel, else goes back a screen (‹), else on the farm asks "Save & quit to the title?"

## 3.6 Look and feel
- **Palette** (DES style tile and brand page) as `Color` resources in `Resources/Styles/Theme.xaml` and a C# `Palette` class for the renderer:
  World: Ink `#5A4334`, Meadow `#A5BF7A`, Thatch `#D9B25E`, Plaster `#EFE2C6`, Berry `#C4553F`, Shutter green `#5F7B66`, Pond `#6E9AA6`.
  Interface: Parchment `#F7EEDB`, Page `#FBF5E8`, Page shade `#EFE2C6`, Sage deep `#4F6B56`, Berry deep `#8F3F31`, Text `#4A372B`, Muted text `#6E5A49`, Dark ink `#3B2C22`, Butter `#F6E3AE`, Fresh tint `#E3ECCF`, Warning tint `#F6DDD3`.
  Brand: Blossom `#EE97A3`, Blossom deep `#D86E80`, Sage `#86A86C`, Leaf `#5E8050`, Cream `#FBF5E8`.
- **Fonts:** register `Fraunces-600/700/800`, `Fraunces-Italic-500`, `Nunito-400/600/700/800` from `assets/fonts` with aliases (`FrauncesBold` …). Headings use Fraunces; buttons and body use Nunito 800/600 (DES).
- **Controls** (DES CSS values): main button Sage deep `#4F6B56` fill, Page text, 1.5 border `#3B2C22`, radius 16, min height 44–48, Nunito 800 15; option button Page fill, 1.5 border `rgba(90,67,52,0.5)`; suggested Butter fill, border `#5A4334`; not-yet Page shade fill, Muted text, still tappable; dark info pill `rgba(74,55,43,0.86)` with Page text; panels Page fill, 1.5 border `rgba(90,67,52,0.45)`, radius 22–24, soft shadow; the parchment background is Parchment with a 1.2-unit dot grid `#E6D6B4` every 20 units.
- Make `ButtonStyles`, `PanelStyles`, `PillStyles` and `ToastView` once (Phase 6) and reuse them on every screen.

## 3.7 Simulation and determinism
- All state changes go through **commands** to `GameSession` (Engine), which validates them, calls Domain services, raises **events**, and publishes an immutable **snapshot** for rendering and view models. View models never change state directly.
- The night runs the pipeline in B2, in that order, as one method (`NightRunner.Run`) with a unit test per step and a golden-master test: a fixed seed and a fixed command script → identical save JSON.
- No `DateTime.Now`, no `Random.Shared` and no `Task.Delay` in Domain or Engine. Use real elapsed time only in the App for animation (`IAnimationClock`). The Engine's movement step takes `dt` as a parameter, so tests can drive it.
- Our own PCG32 RNG with named streams (B21).

## 3.8 Saving (V2 §15 + OWN E24)
- **Three save slots (OWN Q1):** `FileSystem.AppDataDirectory/Saves/Slot{1-3}/`: `save.json`, `save.backup.json`, `metadata.json` (farm name, player name, date, chapter, last played). The title screen reads only the metadata files.
- Schema: `{ "schemaVersion": 1, "seed", "rngStates", "calendar", "player": { look, pronouns, name, stamina, position }, "farm": { fields, plots, lots, buildings, beds, debris, animals }, "inventory": { satchel, storage, seeds, tools }, "economy": { coins, leasePaid }, "village": { buildingLevels, construction }, "story": { chapter, objectives, flags, scenesSeen, slips }, "residents": { points, lastChat, lastGift }, "settings" }`. Currency is `int`.
- Write: serialise → `save.tmp` → flush → replace `save.json` (keep the old one as `save.backup.json`). Load: validate; if invalid, try the backup and show "Your last save was damaged, so we loaded the one before it."
- Autosave: after sleeping (night step 12), after any purchase, build or upgrade, after deliveries and story steps, on Menu → Save & quit, and on app stop/pause (`Window.Stopped`/`Deactivated`).
- Migrations: `ISaveMigration` per version step, with a test loading a v1 fixture file.
- **Back up:** write `simblossom-backup-{farm}-{yyyy-MM-dd}.json` (a copy of the save with metadata) to the cache folder and open `Share.Default.RequestAsync(new ShareFileRequest(...))`. **Restore:** `FilePicker.Default.PickAsync` (JSON), validate, confirm "Replace your current farm with this backup?", replace, reload. No extra permissions.
- New farm goes into an empty slot. Deleting a farm (slot card → Delete, then a confirm) first copies it to `Saves/Backups/{farm}-{date}.json`. Backup/restore work per slot (restore asks which slot).

## 3.9 Audio (OWN E23 — port from PopBlocks)
- Source: `E:\PopBlocks` if it exists on this machine, otherwise clone `https://github.com/JakeKoekemoer/PopBlocks` (public) into a temp folder outside the repo. Same owner; reuse is allowed.
- Copy `src/PopBlocks.Engine/Audio/*.cs` (Dsp, InstrumentPatch, Voice, Synth, Reverb, AudioEngine, MusicSequencer, Score, Motifs, MusicComposer, ScoreLibrary, MusicDirector, SfxLibrary, SoundEffect, Cues, Ambience, AudioSettings, IAudioOutput, GameAudio, OfflineRenderer) into `src/Simblossom.Audio/` with the namespace changed. Copy `src/PopBlocks/Platforms/Android/AndroidAudioOutput.cs` into `src/Simblossom.App/Platforms/Android/`. Drop the PopBlocks-only pieces (RegionProfiles, RegionCues, FinaleScript, Soundtrack, ToneSynth and LazySoundPlayer — unless GameAudio needs a stub to compile). Read `docs/11-audio.md` there first.
- Replace the region profiles with **Simblossom music profiles** (data, like PopBlocks): Farm (C major pentatonic, 72 BPM, soft pluck + warm pad, light birdsong ambience), Village (F major, 80 BPM, wooden marimba), Market (G major, 92 BPM, plucks + light percussion pulse), Evening (E♭ major, 60 BPM, pad + bell) for End of day and the intro's last page, Intro city (A minor pentatonic, 66 BPM, muted), Finale (C major, 70 BPM, full arrangement).
- SFX (tuned to the current key, PopBlocks style): tap, panel open/close, plop in, plop out, dirt puff, watering, harvest pick, coins, error (soft low tone), toast chime, footsteps (very soft, every second step), door, hen cluck (filtered noise burst), page turn, sit/stand.
- **Amended 12 Nov (owner):** the music profiles above sounded exactly like PopBlocks, so the soundtrack was rewritten: written folk tunes for a countryside band (whistle, fiddle, accordion, guitar, upright bass, harp, music box, felt piano, shaker, clave, stomps), with a waltz, a jig and a lullaby among them. See docs/AUDIO.md. The profile keys and tempos in the line above no longer apply.
- Dialogue ducks music to about 62% (PopBlocks behaviour). Settings: Music on/off + volume, Sound effects on/off + volume, Character voices on/off + volume (D2). Dialogue is spoken by synthesised babble (docs/AUDIO.md). Audio failures only ever mean silence.
- Port PopBlocks' audio tests that still apply into `tests/Simblossom.Audio.Tests`.
- **Amended 8 Dec (owner): real instruments.** The music and the tonal sound effects play through `MeltySynth` from the GeneralUser GS SoundFont (`Resources/Raw/audio/`). Nine pieces: Farm in four seasons, Village, Market, Evening, Intro city, Finale. Noise effects, ambience and voices stay procedural. With no SoundFont the procedural synthesiser plays everything. See docs/AUDIO.md.
- **Amended 8 Dec (owner): delivery.** In the Play bundle the art and the SoundFont are one fast-follow asset pack (`gameassets`): Google Play downloads it right after install, and the game shows a download screen if it is opened first. APK builds carry everything inside. The app itself still makes no network calls and asks for no INTERNET permission.

## 3.10 Testing (OWN E20: TDD + emulator)
- **TDD rule:** for every rule in Appendix B and every Engine behaviour, write the failing test first, see it fail (`dotnet test --filter`), write the code, see it pass, then commit. Test names describe behaviour: `Lettuce_GrowsOneStagePerWateredNight`, `DryNight_Classic_AddsDrySpell_RelaxedDoesNot`.
- **Test projects:** `Simblossom.Domain.Tests`, `Simblossom.Engine.Tests`, `Simblossom.Rendering.Tests` (SVG parser, path tokenizer, arc conversion, DrawList, hit-testing maths, pathfinding, culling, cache keys), `Simblossom.Infrastructure.Tests` (content validation, save round-trip, atomic write, migration, damaged save recovery), `Simblossom.Audio.Tests`. All `net10.0`; none needs MAUI or an emulator.
- **Content tests:** every JSON content file loads and validates; every `asset:` reference in content resolves to a manifest entry; every story predicate is reachable; every screen and control id in `tests/ui/controls.json` exists in Appendix D.
- **Architecture test:** Domain references no other project and no MAUI assembly; Engine references only Domain and Contracts; Rendering doesn't reference Domain or Engine (checked through `Assembly.GetReferencedAssemblies()`).
- **Emulator UI checks (adb, no person):**
  - The Debug build has `UiProbe`: on every screen change and layout pass it writes logcat lines (tag `SBUI`): `screen=<ScreenId>`, `ctrl id=<id> x= y= w= h= enabled= label="…"` in device pixels for every MAUI control and world target in view, and `toast="…"` for each toast.
  - Debug-only broadcast receiver `com.devcrafthouse.simblossom.DEBUG` accepts setup commands: `newfarm`, `chapter <id>`, `coins <n>`, `item <id> <n>`, `day <n>`, `weekday <name>`, `level <building> <n>`, `screen <id>`, `teleport <target>`. Never compiled into Release.
  - Scripts in `scripts/ui/`: `Start-Emulator.ps1`, `Install-App.ps1`, `Get-UiMap.ps1` (`adb logcat -d -s SBUI`), `Tap.ps1 -Id <ctrl>` (looks up the rect, `adb shell input tap`), `Screenshot.ps1` (`adb exec-out screencap -p`), `Invoke-UiSweep.ps1` (reads `tests/ui/controls.json`: for each control → set up state with DEBUG commands → tap → assert the expected `screen=` or `toast=` line → save a screenshot to `docs/overnight/screens/`).
  - Computer use (screenshots through the Desktop app) is the second line: after each screen is built, look at the adb screenshot yourself. Use computer use only if adb fails to show something (e.g. a system dialog such as the share sheet or file picker).

## 3.11 Logging and diagnostics
`Microsoft.Extensions.Logging` → logcat tag `Simblossom`. Breadcrumbs at start-up (App ctor, CreateWindow, MainActivity.OnCreate, first frame) and every unhandled exception (`AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, Android `UnhandledExceptionRaiser`). Debug menu: Debug builds only, the 🐞 button on the farm HUD under zoom out, or Settings → Game → Debug menu (jump to chapter, add coins/items/seeds, sleep nights, store level, probe report, galleries); P22.1.

## 3.12 Accessibility (V2 §18 + DES)
Large text (×1.25 on all text), strong outlines (2.5 outline width on world targets, higher-contrast borders; also our high-contrast option), reduced effects (no bob, dust, sparkle twinkle or plop overshoot; fades only), left-handed (mirror the tool dock and action button), haptics on harvest and on errors (`HapticFeedback.Default.Perform`), volumes, 48 dp touch targets, every state in words, tutorials replayable from the Journal, safe pause at any moment (the simulation only moves when the player acts or sleeps).

## 3.13 Considerations and risks
| Risk | Mitigation |
|---|---|
| An asset fails to load | All 345 assets are present (E4); the fallback art rule stays in code as a safety net |
| SVG drawing cost on Android | Cache to bitmaps; tile the map; draw vectors only on cache fill; measure in Phase 2 with the full map (technical gate: if a full-screen redraw from cache exceeds 8 ms on the emulator, halve cache resolution at zoom steps 1–2 and log it) |
| Emulator ≠ phone | Record emulator numbers; morning checklist does the phone |
| Whole story in one night is a lot | Phases ordered by value; every phase leaves the game playable; story is data-driven so text can grow later |
| Computer-use approval expires or the desktop locks | adb-first testing; computer use optional |
| Context compaction mid-run | PROGRESS.md + re-read rules (§3.1) |
| Floating-point drift | Integers for money and stats; floats only for rendering and movement |
| `PathBuilder.Build` quirks | Own path parser (E3) |
| Safe areas and edge-to-edge on API 36 | Explicit safe-area handling (D1), checked on the emulator |

---

# 4. Architecture

## 4.1 Solution layout
```text
E:\Simblossom
├── CLAUDE.md                      rules for the run (read first)
├── README.md
├── Simblossom.sln
├── global.json  Directory.Build.props  Directory.Packages.props  .editorconfig
├── .claude/settings.json          permission rules (no push)
├── assets/                        design art (E1) + asset-manifest.json + fonts/ + authored/
├── design/exports/                three design HTML exports (reference)
├── design/layout/                 farm-layout.json, village-layout.json (from the design), farm-nav.json (starting walk blockers)
├── docs/
│   ├── spec/                      this spec + appendices A–G
│   ├── reference/                 original v2 spec
│   ├── overnight/                 PROGRESS.md, DECISIONS.md, PERFORMANCE.md, PERMISSIONS.md, screens/
│   ├── BLOCKERS.md
│   ├── ARCHITECTURE.md  GAME_DESIGN.md  STORY_BIBLE.md  ART_GUIDE.md  NAMING_REGISTER.md   (short, kept current)
├── scripts/                       env.ps1, build.ps1, test.ps1, install.ps1, Check-Permissions.ps1, ui/*.ps1
├── src/
│   ├── Simblossom.App/            MAUI app (net10.0-android)
│   │   ├── App.xaml(.cs)  MauiProgram.cs
│   │   ├── Screens/               one folder per screen: View (XAML/C#) + ViewModel
│   │   ├── Shell/                 ScreenHost, navigation, back handling, toasts, panels
│   │   ├── World/                 FarmCanvasView (GraphicsView host), FarmDrawable, VillageDrawable, AnimationClock
│   │   ├── Controls/              buttons, pills, cards, satchel slots, hearts, bars
│   │   ├── Platforms/Android/     MainActivity, AndroidBitmapFactory, AndroidAudioOutput, DebugReceiver, UiProbe sink
│   │   └── Resources/             Styles/Theme.xaml, Fonts/, Raw/assets/** (linked from /assets), Raw/content/**, AppIcon, Splash, Strings.resx
│   ├── Simblossom.Domain/         rules: Calendar, Weather, Crops, Plots, Soil, Water, Quality, Inventory, Economy,
│   │                              Buildings, Fences, Lots, Animals, Crafting, Market, Orders, Residents, Story, Stamina, Rng
│   ├── Simblossom.Engine/         GameSession, Commands, Events, NightRunner, Movement (nav grid, A*), Targets,
│   │                              Snapshots builder, Story runner, Objective evaluator
│   ├── Simblossom.Contracts/      immutable snapshots (render + UI), command and event DTOs, ids
│   ├── Simblossom.Rendering/      SvgParser, SvgDocument, DrawList, SvgPainter, Camera, Projection, BitmapCache (+ IBitmapFactory),
│   │                              MapTiles, SpriteBatch, Effects (plop, puff, rain, sparkle), DollRenderer
│   ├── Simblossom.Infrastructure/ ContentLoader + validators, SaveRepository (atomic), Migrations, BackupService (abstract file I/O)
│   └── Simblossom.Audio/          ported PopBlocks engine + Simblossom profiles
└── tests/
    ├── Simblossom.Domain.Tests/  Simblossom.Engine.Tests/  Simblossom.Rendering.Tests/
    ├── Simblossom.Infrastructure.Tests/  Simblossom.Audio.Tests/
    └── ui/controls.json           every control from Appendix D with set-up + expected result
```

## 4.2 Dependency rules
```text
App ──► Engine, Rendering, Infrastructure, Audio, Contracts
Engine ──► Domain, Contracts
Rendering ──► Contracts (+ Microsoft.Maui.Graphics package)
Infrastructure ──► Domain, Contracts
Audio ──► (nothing)
Contracts ──► (nothing)
Domain ──► (nothing)
```
Domain never references MAUI, rendering, files or platform APIs. The renderer reads snapshots only and never changes state. The App converts touches into commands. No game rule lives in a view, a view model, an event handler or a draw method (V2 §24).

## 4.3 Key types
- `GameSession` (Engine): `Execute(ICommand) → CommandResult` (ok / refused + player-facing reason), `Tick(TimeSpan dt)` (movement only), `Snapshot` property, `Events` (observable).
- Commands (examples): `WalkTo(TargetId)`, `UseTool(PlotId)`, `SelectTool(ToolKind)`, `SelectSeed(CropId)`, `DigUp(PlotId, confirmed)`, `Harvest(PlotId)`, `Compost(PlotId)`, `BuyItems(Basket)`, `SellStack(StackId)`, `SetStallSlot(i, StackId)`, `SetPrice(PriceLevel)`, `OpenStall()`, `Deliver(SlipId)`, `PackCrate(SlipId, address)`, `GiveMaterials(ProjectId, material, n)`, `BookUpgrade(BuildingId)`, `UpgradeFence(FieldId)`, `Build(LotId, BuildKind)`, `ClearLot(LotId)`, `BuyLand(LotId)`, `Craft(RecipeId)`, `CollectAnimals(BuildingId)`, `Sit(BenchId)`, `StandUp()`, `Chat(ResidentId)`, `Gift(ResidentId, StackId)`, `ChooseDialogue(SceneId, choice)`, `PayLease()`, `Sleep()`, `ChangeLook(Look)`, `SetPace(Pace)`.
- Events: `Arrived`, `Planted`, `Watered`, `Harvested`, `Sold`, `Bought`, `Toast(text)`, `StaminaChanged`, `ObjectiveProgress`, `ChapterCompleted`, `SceneStarted`, `SlipArrived`, `ConstructionFinished`, `DayEnded(MorningSummary)`.
- Snapshots: `FarmRenderSnapshot` (sprites with key, anchor, scale, layer, flags; targets; farmer pose; effects), `HudSnapshot`, per-screen view snapshots (`StoreSnapshot`, `MarketSnapshot`, …).
- Domain services are small and pure: `GrowthService`, `WaterService`, `QualityService`, `YieldService`, `SoilService`, `MarketSimulator`, `PricingService`, `InventoryService`, `ConstructionService`, `AnimalService`, `CraftingService`, `OrderService`, `FriendshipService`, `StaminaService`, `WeatherService`, `CalendarService`, `ObjectiveEvaluator`.

## 4.4 Screens and navigation
One `MainPage` hosts a `ScreenHost`: a stack of full screens (Title, New farm, Farm, Village map, General store, Store counter, Market stall, …) plus overlay panels on top (plot card, building card, build menu, field upgrades, satchel, storage, plot details, end of day, toasts). The farm `GraphicsView` stays alive under overlays, so the cache survives. Transitions: a 150 ms fade, none with Reduced effects. Every screen and control has a stable id (e.g. `farm.hud.map`, `store.counter.buy`) used by `UiProbe` and `tests/ui/controls.json`.

## 4.5 Data flow
Touch → View → command → `GameSession` → Domain services → events + new snapshot → view models update bindings; `FarmDrawable` draws the snapshot from cached bitmaps → the App reacts to events (open card on `Arrived`, toast on `Toast`, audio cue via `GameAudio`) → `SaveRepository` on autosave triggers.

## 4.6 Content files (`src/Simblossom.App/Resources/Raw/content/`)
`crops.json`, `weather.json`, `fences.json`, `buildings.json` (levels, costs, effects, construction nights), `build-menu.json`, `lots.json`, `items.json` (all items incl. materials, produce, crafted, prices, categories, space), `recipes.json`, `market.json`, `stamina.json`, `animals.json`, `store.json` (stock by level and season), `residents.json`, `story/chapters.json`, `story/scenes.json`, `story/slips.json`, `story/intro.json`, `kitchen.json`, `kitchen-requests.json` and `inn.json` (0.2.0, B24–B26), `farm-layout.json` (from `design/layout`; lots live here), `farm-nav.json` (blocked shapes, approach points, bench, debris spots, order box, compost bay, farm stand spot, spawn point), `village-layout.json` (+ path graph), `audio-profiles.json`. Loaded once at start by `ContentLoader` through an injected stream provider (`FileSystem.OpenAppPackageFileAsync`) and validated (V2 §6.2: "report a useful error if a definition is invalid").

---

# 5. Phases

## 5.0 Rules for every phase (re-read after any compaction)
1. **Never stop, never ask.** Missing detail → take the option that keeps the build green, keeps saves loading, matches the design and is easiest to change later; add one line to `docs/overnight/DECISIONS.md`. Something blocked → simplest working fallback, one entry in `docs/BLOCKERS.md` (what, why, fallback, how to fix), carry on. A feature that can't be finished ships hidden behind a flag in `content/features.json`, noted under "Unfinished" in `PROGRESS.md`.
2. **Never add a NuGet package that isn't in §3.2.** This is the one hard stop. Write the code instead, or take a fallback.
3. **Git:** work on `development`. **Commit after every numbered step** (`git add -A`, then `git commit`). **Never push**, never pull, never rebase, amend, force, reset `--hard`, delete branches, switch to or merge into `live`. Use the repo's existing git identity. Commit message:
   ```
   P<phase>.<step>: <what changed, one line>

   <why; bullets of what changed by area; content/data changes; tests added>

   Tests: <passed>/<total>   (or "not run: <reason>")

   Co-Authored-By: Claude <noreply@anthropic.com>
   ```
4. **Gate before every commit:** `dotnet build Simblossom.sln -c Debug` and `dotnet test` must pass. Never commit a red build or a failing test. A test that can't be made green → disable the feature (rule 1), never delete or weaken a test to get green.
5. **TDD** for Domain, Engine, Rendering maths, Infrastructure (§3.10).
6. **Progress:** after each commit update `docs/overnight/PROGRESS.md` (phase, step, status, commit hash, test count, notes).
7. **Emulator check** at the end of every phase from Phase 1 on: install, launch, run the phase's UI checks, store screenshots in `docs/overnight/screens/P<n>-*.png`, and look at them.
8. Keep the docs (`docs/ARCHITECTURE.md` etc.) short and current. Update them in the same commit as the change.
9. Order matters: finish phases in order; within a phase, steps in order. If a phase can't finish, mark the rest as unfinished with fallbacks and move to the next phase. Every phase must leave the game launchable.

## Phase 0 — Pre-flight and permissions (while the owner is present)
Steps:
0.1 Read `CLAUDE.md`, this file's §1–§5.0, and skim the appendix list. Create `docs/overnight/PROGRESS.md` (a table of every step below), `DECISIONS.md`, `PERFORMANCE.md`, `PERMISSIONS.md` and `docs/BLOCKERS.md`.
0.2 Check the tools: `dotnet --info` (10.0.x present), `dotnet workload list` (maui-android or maui), locate adb and the emulator, `emulator -list-avds`. Write `scripts/env.ps1` with the paths. If something is missing, tell the owner now (they are present for this phase only).
0.3 Start the emulator (`Start-Emulator.ps1`: start the first AVD, or the Pixel 7 API 36 if listed, `adb wait-for-device`, poll `getprop sys.boot_completed`). Run `adb shell input keyevent 82` to unlock it.
0.4 **Request computer use now:** take a computer-use screenshot of the Android Emulator window so the "Allow for this session" approval prompt appears while the owner is here. Record the outcome in `PERMISSIONS.md`: which apps were approved, which tool (adb or computer use) handles which check, and the reminder that approvals last only for this session.
0.5 Check git: `git branch --show-current` is `development`; `git status` shows only the hand-off files as untracked (`CLAUDE.md`, `.claude/`, `.gitignore`, `docs/`, `assets/`, `design/`). Commit them first as `P0.5: hand-off pack (spec, design exports, extracted assets, fonts)`. `.claude/settings.json` denies push. Keep `_handoff.tar.gz` ignored (it is the archive the pack arrived in).
0.6 Tell the owner Phase 0 is done and every permission is granted (or exactly what isn't). This is the last message that expects a reply. From here on, work alone.
Exit gate: the emulator boots and adb works; the permissions are recorded. Commit `P0: pre-flight, permissions and overnight docs`.

## Phase 1 — Solution skeleton and build gate
1.1 Create `global.json`, `Directory.Build.props` (Nullable enable, ImplicitUsings, LangVersion latest, TreatWarningsAsErrors for Domain/Engine/Contracts only, deterministic builds), `Directory.Packages.props` (approved list; read the MAUI workload's version for `Microsoft.Maui.Graphics` from a first `dotnet build` of the app or `dotnet workload list`), `.editorconfig`.
1.2 Create the projects and references from §4.1–4.2 and `Simblossom.sln`. The App csproj is modelled on PopBlocks': `net10.0-android`, `UseMaui`, `SingleProject`, `SkipValidateMauiImplicitPackageReferences`, `SupportedOSPlatformVersion` 24.0, Release `.apk`, app identity from §3.3, the `MauiIcon` and splash from `assets/brand`. Link `assets/**` into `Resources/Raw/assets/**` (`MauiAsset` with `LogicalName="assets/%(RecursiveDir)%(Filename)%(Extension)"`) and the fonts from `assets/fonts` (`MauiFont`).
1.3 `MainActivity` (landscape, fixed name), `MauiProgram` (DI, logging, fonts), an `App` that shows a parchment page with the logo (temporary).
1.4 Test projects with one passing test each, plus the architecture test (§3.10).
1.5 Scripts: `build.ps1`, `test.ps1`, `install.ps1`, `scripts/ui/*.ps1` (first version), `Check-Permissions.ps1` (from PopBlocks).
1.6 Copy the v2 spec into `docs/reference/`; write `README.md` (what it is, how to build, run and test).
Exit gate: `dotnet build` and `dotnet test` green; the APK installs; the logo screen shows on the emulator (screenshot). Commit after each step.

## Phase 2 — Asset pipeline and SVG renderer
2.1 TDD the path tokenizer and parser: all commands in E3, implicit repeats, compact arc flags, relative coordinates; arc → cubic conversion (tests against known points).
2.2 TDD `SvgParser` → `SvgDocument`: elements, attributes, group transforms (matrix maths), opacity inheritance, gradients (`gradientUnits` default objectBoundingBox), dasharray, paint-order, pattern fallback; a parse report test that runs over **every file in `assets/`** and asserts zero unknown elements and attributes and a non-empty draw list.
2.3 `DrawList` + `SvgPainter` against `ICanvas` (tests with a recording fake canvas: op order, colours, transforms).
2.4 `IBitmapFactory` + Android `AndroidBitmapFactory` (`PlatformBitmapExportContext`), `BitmapCache` (keys, buckets, LRU budget — the logic unit-tested with a fake factory), `MapTiles` (tile maths tested).
2.5 `AssetCatalog` reading `asset-manifest.json` (all assets present); a file that fails to load → `FallbackArt` (E4) + a BLOCKERS line the first time.
2.6 Debug-only **Asset gallery** screen: a scrollable grid of every asset key drawn through the renderer, with its key below. Screenshot it on the emulator and compare a few against `design/exports` by eye (crops, buildings, farmer layers, icons, the map).
2.7 Performance gate: draw the full farm map from cached tiles at each zoom step on the emulator; log frame times. Apply the §3.13 fallback if needed.
Exit gate: the gallery renders every present asset correctly; tests green.

## Phase 3 — Domain core (TDD, no UI)
3.1 `Pcg32` + named streams + serialisable state.
3.2 `Calendar` (seasons, weekdays with Day 1 = Sunday, Day 12 = Thursday test, store/market days), `WeatherService` (forecast 7 days, distributions, forced first days, hot flag).
3.3 Content model + JSON for crops, fences, items; `ContentValidator` with useful errors.
3.4 `Plot` state machine: overgrown → cleared → planted → ready → harvested/regrow; dig-up with confirm; planting rules (B5.3).
3.5 `WaterService` (fill to 100, watered threshold, drain, fence Lv3, hot, rain, indoor beds).
3.6 `GrowthService` (B5.1 per pace; fence Lv4; out of season resting; never destroyed — a "missed 30 days" test).
3.7 `SoilService` (B8), `QualityService` (B7), `YieldService` (B14), nibbling (B6).
3.8 `InventoryService` (satchel/storage capacities, stacks per quality, overflow to the shed, refused-when-full keeps the crop ready).
3.9 `StaminaService` (B12, Relaxed halving, bench refill rate, max by farmhouse level).
3.10 `PricingService` (wholesale, market, quality, price settings), purchase/sale transactions (integers; can't afford → refused with reason).
Exit gate: every B3–B9, B12, B14, B15 rule has tests; all green.

## Phase 4 — Engine and saving
4.1 `GameSession`, the command/result pattern, events, snapshots (Contracts).
4.2 `NightRunner` implementing B2 steps 1–12 with step tests and the golden-master determinism test.
4.3 Movement: nav grid from `farm-nav.json` + layout (all blockers, fences with gates), A* + smoothing, approach points, `Tick(dt)` walking, re-target, arrival events (tests with simple grids and the real farm grid: every target — every plot, building door, lot, debris spot, bench — reachable from spawn through the gates).
4.4 Targets and hit-testing maths (diamond, box, polygon).
4.5 Infrastructure: `ContentLoader`, `SaveRepository` (atomic write, backup, damaged-save recovery, schema v1), `ISaveMigration` scaffold with a v1 fixture.
4.6 Integration tests (V2 §19): plant → nights → harvest → sell; save → new session → load → same state; buy upgrade → save → reload; market day → recap; missed days don't destroy anything.
Exit gate: integration tests green.

## Phase 5 — The farm screen
5.1 `FarmCanvasView` + `FarmDrawable`: base map tiles, building sprites by level (placement from layout), fields with fence back/front halves, farmland lots, lot overlays and for-sale tags, plots (soil, watered tint DES: a darker diamond), crops by stage, overgrown weeds, debris, bench, order box, sparkles; y-sorted; culling.
5.2 Camera: drag with overscroll, pinch zoom snapping to the 5 steps, + / − buttons, overview map (thumbnail rendered from the map; gold dots = for sale, cream = empty lots, DES; tap to jump).
5.3 The farmer: `DollRenderer` (10 layers from the save's look), walking animation, facing, tool in hand, sitting pose (draw lowered 6 units on the bench with legs layer offset).
5.4 Tap → walk → arrive → card. Plot card (DES: dashed outline, crop, stage words, watered / needs water, Details, Dig up with confirm), building cards (Go to bed, Open storage, Water beds / Collect eggs, Upgrades), lot cards (build menu, clear lot), for-sale cards (Buy / Need N), field sign → field upgrades sheet (5 levels, plop on upgrade).
5.5 HUD (DES positions): date and weather pill → Calendar; task chip → Journal; coins pill; stamina pill (new); Map, Satchel, Menu (red dot when new); overview; zoom; tool dock (can / hoe / seeds / basket); seed chip cycling owned seeds; green action button with the tool's verb; moon button.
5.6 Effects: plop in/out, dirt puff, watering sparkle, harvest pop, toast view; Reduced effects variants.
5.7 Stamina flow: costs, the refusal message at 0, bench sit/stand overlay with fast refill.
UI checks: every Farm row in Appendix D plus D2 changes; screenshots at each zoom step; walking to each target type.
Exit gate: the full farm loop (clear, plant, water, sleep stub, harvest) works on the emulator by tapping.

## Phase 6 — Shell, start, day cycle and personal screens
6.1 `ScreenHost`, panels, back handling, toasts, the shared control styles (§3.6), `UiProbe` + `DebugReceiver`.
6.2 Title (three slot cards — filled: Continue; empty: New farm; Delete with confirm and backup — plus the quick settings panel), New farm (both steps as DES, in the order of P20: names, farm name and Pace first, then the paper-doll farmer with Surprise me; Suggest builds names from the player name; Pace starts on Classic).
6.3 End of day (DES: "Sleep until {weekday}", Keep working) → night → Morning summary (DES layout; the rows come from night events, each with its shortcut) → Calendar (DES: 7 days, past faded, today ringed, day details, day action buttons by weekday).
6.4 Satchel (tabs, selection bar actions DES), Tool shed storage (tap moves the whole stack, Store all produce, capacity bars), Plot details (bars, yield note, Harvest / Water / Compost ×N), Wardrobe (DES, Undo changes).
6.5 Menu (DES list) and Settings (DES groups and switches, all live; D2 changes; Back up / Restore / Credits).
UI checks: every row of Title, New farm, End of day, Morning summary, Calendar, Satchel, Tool shed storage, Plot details, Wardrobe, Menu, Settings.

## Phase 7 — Village, store and market
7.1 Village map (DES illustration, building tags, dashed tags for locked places with "when it opens" cards, the farmer token walking, the card with "Here today", Go buttons).
7.2 General store (dialogue layout, hearts, choices from story data; Buy seeds & supplies; Just browsing).
7.3 Store counter (Buy basket with − and reasons; Sell tab weekdays only; Sell all · +N).
7.4 Market stall (spaces, picker, Low/Fair/High with notes DES, stall level strip, Open the stall only on market days, "Unsold produce goes back to the shed"), `MarketSimulator` (TDD, B10), the ~30 s market scene with Skip (B10 step 5), Market day results (DES rows, takings, best seller, feedback line, Chat with the regular once, Open storage, Head home, Stall upgrades).
7.5 Resident chat screen + schedules + gifts + friendship (B20).
UI checks: all Village rows; a scripted weekday sale and a Saturday market run.

## Phase 8 — Building, crafting and animals
8.1 Buildings & upgrades screen (DES layout; real costs; booking; "building" status; locked chapters; Restore it at the café link), `ConstructionService` (2 nights; Workshop Lv5 1 night).
8.2 Build menu, buy land, clear lot refund, farmland making new fields (new plots appear), polytunnel beds, storage shed capacity, farm stand stocking and nightly sales.
8.3 Fences per field (B6) with the field sign sheet. Gates (B6): levels 3–5 use the gate in the art (front-left edge); levels 1–2 get an authored gate in the same spot. Check each field's art, and make the nav blockers follow.
8.4 Materials, debris spots (`farm-debris.json`, coordinates on open meadow checked against the nav grid), clearing with the hoe, Monday respawn.
8.5 Workshop (Tools / Farm items / Mill tabs DES; recipes B16; jobs overnight; tool levels change tool behaviour: can Lv3 row, hoe Lv2 two plots, basket Lv2 row), satchel upgrades, compost bay.
8.6 Kitchen (Farmhouse Lv4+), mill recipes (locked until Ch3).
8.7 Animals: coop levels and hens, hutches, collect eggs, ducks, egg stand; beehives (honey, +1 yield radius); orchard (autumn apples); farmhouse Lv6 trees; farmhand Lv7.
8.8 Café restoration screen (DES give/need rows, Reopen, after-state).
UI checks: all rows for Buildings & upgrades, Workshop, Café restoration, plus the build menu and field sheet.

## Phase 9 — Story system and the first chapters
9.1 Story data model + loader + validator (C11), `ObjectiveEvaluator` (all predicate types, TDD), `StoryRunner` (chapter unlocks, scene triggers, effects).
9.2 Dialogue presentation (resident chat + letter cards + farmer thoughts in italics), choices, effects.
9.3 Journal (Story chapters list with sealed chapters, tasks with Go/Deliver/Set up links; Order slips tab with slip paper, have/need, Deliver to list; Neighbours tab with hearts, likes, where to find them, Show on map).
9.4 Order slips (story + recurring, B19), the order box, Deliver order slip screen (pack crates, set off, rewards, clue card).
9.5 Intro storybook (C2) with code-authored illustrations, played after Begin; replay from the Journal.
9.6 Prologue, Chapter 1 and Chapter 2 content complete with scenes, slips #13 and #14, the first hen, the lease payment, the café, the first market, the Delivery driver.
UI checks: play from New farm to the end of Chapter 2 on the emulator using DEBUG day/coins helpers only where waiting would take too long; screenshot each scene.

## Phase 10 — Chapters 3–5, finale, endings, post-game
10.1 Chapter 3 (grower, compost tutorial, supplier board B18, store Lv2, mill Lv2 + flour, pooled slips, six-item stall).
10.2 Chapter 4 (depot scene, depot Lv2, storage Lv3, slip #20, contract offer screen, opinion lines).
10.3 Chapter 5 (lay out the slips page, reveal, clue recap, depot meeting), Finale (big market, coordinated delivery, choice screen, Not yet + journal entry point).
10.4 Both endings + golden-hour ending scene + credits; post-game systems (co-op board / distributor collection), post-game lines.
10.5 Write the remaining everyday lines (3 per resident per chapter, C1 voice), birthday lines, heart thank-yous.
UI checks: DEBUG-jump to each chapter, complete it, and screenshot both endings and the post-game boards.

## Phase 11 — Audio
11.1 Port the PopBlocks audio engine (§3.9) with its tests; `NullAudioOutput` in tests.
11.2 Simblossom profiles and SFX; hook the screens and events; ducking under dialogue; settings and volumes; audio focus and noisy route behaviour from PopBlocks.
UI checks: logcat shows the audio output started; settings switches take effect. (Listening is the owner's morning check.)

## Phase 12 — Accessibility, backup, performance, release checks
12.1 Large text, strong outlines, reduced effects, left-handed, haptics — all live and covered by the UI sweep.
12.2 Back up through the share sheet and restore through the file picker (§3.8); damaged-save recovery message.
12.3 Performance pass: measure the farm screen at each zoom step while walking (gfxinfo, meminfo) on the emulator; remove allocations in draw; tune the cache budget; record `PERFORMANCE.md`.
12.4 Release build, the no-INTERNET check, the dependency list check (`dotnet list package --include-transitive` shows only Microsoft.* packages in the app).

## Phase 13 — Full UI sweep, fixes and hand-over
13.1 Complete `tests/ui/controls.json` for all 146 design controls + D2/D3 additions, then run `Invoke-UiSweep.ps1`. Fix failures (commit per fix); anything unfixable goes in BLOCKERS.
13.2 Fill Appendix F §F6 with results and screenshot paths; update `PROGRESS.md` with a summary at the top (what's done, what's not, test totals, the key blockers).
13.3 Final docs pass (`README.md`, `docs/ARCHITECTURE.md`, `GAME_DESIGN.md`, `STORY_BIBLE.md`, `ART_GUIDE.md`).
## Phase 14 — Small moments (owner tickets SB-6 to SB-30, AskyTasky project SB)
Source: the open tickets of project SimBlossom in AskyTasky, pulled 14 Nov 2026. Order: charm first, then fishing, then bench moments (later stories read the earlier ones: fish prices use the charm multiplier, the Framed fish print and Wind chime are decorations, bench thoughts read charm and fishing flags). Every step follows §5.0; all numbers live in content JSON.
14.1 SB-6 Icons instead of words on the farm's world tags (a setting).
14.2 Farm charm (story SB-16): 14.2a CharmService and charm.json (SB-17) · 14.2b starting clutter (SB-18) · 14.2c decorations (SB-19) · 14.2d price modifier (SB-20) · 14.2e HUD pill and Charm sheet (SB-21) · 14.2f story hooks (SB-22) · 14.2g integration tests, sweep, docs (SB-23). A new farm starts at **-100** (owner decision 14 Nov: debris spots count -2 each).
14.3 Pond fishing (story SB-7): 14.3a fish.json (SB-8) · 14.3b pond target and rod (SB-9) · 14.3c mini-game (SB-10) · 14.3d fish items, selling, market category (SB-11) · 14.3e tintable fish rendering (SB-12) · 14.3f legendary, Catch card, Pond almanac (SB-13) · 14.3g rod upgrades (SB-14) · 14.3h audio, sweep, docs (SB-15).
14.4 Bench moments (story SB-24): 14.4a sitting view (SB-25) · 14.4b farmer thoughts (SB-27) · 14.4c musical chimes (SB-26) · 14.4d small visitors (SB-28) · 14.4e rested buff (SB-29) · 14.4f audio, bench parity, sweep, docs (SB-30).
UI checks: one check file per story (`ui-checks-P14-charm.json`, `-fishing.json`, `-bench.json`; `ui-checks-P14.json` is the Phase 13 walkthrough), screenshots `docs/overnight/screens/P14-<story>-*.png`.

Exit gate (= the /goal): every phase done or recorded with a fallback; build and tests green; the app runs on the emulator; PROGRESS.md complete; nothing pushed.

## Phase 23 — 0.2.0, the kitchen update (owner, 7 Dec 2026)
Rules: B24–B30 and the changes to B1–B23. Story: C1, C13. Screens: D2, D3 and the approved design boards. Art: E6, which must be extracted before this phase starts. One release; no feature flags: a feature that can't be finished is left out of reach, listed under "Unfinished" in PROGRESS.md, and holds the release (H73). Phases 15–22 are recorded in PROGRESS.md only. Every step follows §5.0 and adds its new state to `NightRunner.Digest` and the v2 save.

23.0 **Test window (build this first; every later step uses it).** While testing, a separate PowerShell console opens beside the emulator and shows, live, what is being tested and each outcome: the build, `dotnet test`, and the emulator checks (each check by name with PASS or FAIL). The script that opens it also starts the emulator if it isn't running. When testing ends the window shows **DONE**, the passed and failed counts and a list of the failures, and **stays open** until closed; the emulator stays open too. A failure must show in words, not colour alone. The window never waits for input, so an unattended run is not held up; a new test run may reuse or replace it. Existing result files (`docs/overnight/ui-checks-*.json`) are still written.
23.1 Save schema 2: `SaveData.CurrentSchemaVersion = 2`, `SaveMigration_1_to_2`, registered where the app builds `SaveRepository`. Later steps extend it.
23.2 Either/or ingredients in the recipe system; one Pickles recipe.
23.3 Kitchen state and rules (B24): levels, learned dishes, where ingredients come from, batches, quality, satchel-first output; Farmhouse Lv4 gives Lv2.
23.4 Content: the 23 dishes, `kitchen.json`, bread moved to the kitchen, Smoked fish at Lv4, Farmhouse Lv4 text, Mill Lv4 "Mill & millstones" with instant flour.
23.5 Kitchen Lv3–5 construction on the Farmhouse page.
23.6 Kitchen screen and the cottage card's Cook button.
23.7 The `requests` random stream.
23.8 The starter chain (B25) and the Journal Requests tab.
23.9 Weekly requests (B25).
23.10 The Old Inn (building id `inn`, `inn.json`), its restoration and the village map.
23.11 The Chef (C1).
23.12 The Inn board and the Tasting menu (B26).
23.13 Stars, the Cookbook and the new story predicates (C11).
23.14 Farm map extension: 2280 × 700, camera, tiles, overview, nav grid.
23.15 River, footbridge and its note (B27).
23.16 The four parcels (B27).
23.17 Sprinklers (B28).
23.18 The full migration and its tests (B29).
23.19 Morning summary rows, tip cards, Field guide pages, the three cooking steps of the walkthrough, and the new sounds.
23.20 Off-season produce on the store's Buy tab (B9).
23.21 Tuning, data: move every number written in C# into content; the tuning layer (limits, dials, phone-wide storage) over the loaded content, including season length (B30).
23.22 Tuning, screens: the Tuning tab and "Every number" (B30).
23.23 `Version.props` 0.2.0 / code 3 (only if nothing is unfinished); docs; the PROGRESS summary; UI checks (`scripts/ui/checks/P23-kitchen.ps1`) and screenshots `docs/overnight/screens/P23-*.png`.

UI checks: cook from the cottage on day one; K1 pinned and sent; the inn restored and a board request sent; the bridge mended and River meadow bought; a sprinkler waters its plots overnight; the overview at the new width; a schema 1 save opens; off-season produce bought; a dial and a single number changed, then reset.
Exit gate: build and tests green; the app runs on the emulator; PROGRESS.md complete; nothing pushed. The owner then tests with an exported real save before releasing.

---

# 6. Findings and evidence

## 6.1 Sources examined
| Id | Source | How it was examined |
|---|---|---|
| S1 | `Countryside_Farming_Game_Technical_Specification_v2.md` (1,412 lines) | Read in full |
| S2 | Design artifact "Simblossom — UI & Assets" (`claude.ai/artifact/MoE6XsHi357fE4NdxxSR8B`), version `1794332477-a151` | Every page file read: style tile, brand, 7 asset atlases, the screen guide (146 controls), the markup and logic of 17 screens; Title, End of day, Menu, Wardrobe and Tool shed storage were checked through the guide's control list only |
| S3 | Three exports from the owner: `Simblossom — Look & Feel.html` (0.29 MB), `— Assets.html` (4.3 MB), `— Android View.html` (13.5 MB) | Decoded the bundler format (gzip + base64 manifest per page, nested pages) and extracted every embedded file |
| S4 | Artifact asset inventory | 508 files, 15.3 MB: 502 SVG + 6 WebP |
| S5 | Repo `E:\Simblossom` | git; branches `development` (current) and `live`; remote GitHub; one commit; `README.md` only |
| S6 | PopBlocks repo (owner's, public) | Audio engine (`src/PopBlocks.Engine/Audio`, 27 files, ≈5,500 lines, pure C#), `AndroidAudioOutput`, csproj, the overnight plan format, `Check-Permissions.ps1`, test package versions |
| S7 | Claude Code docs (code.claude.com) | Computer use, permission modes, unattended runs, `/goal` |
| S8 | Microsoft / .NET sources | `PathBuilder` source (source.dot.net), MAUI Graphics bitmap export, .NET 10 Android default API level |

## 6.2 Owner decisions (10 Nov 2026)
| # | Question | Decision |
|---|---|---|
| A1 | What wins between spec and design | A detailed ruling → Appendix A |
| A2 | Scope | The whole game: Chapters 1–5 and both endings |
| A3 | Design systems not in the v2 spec (animals, bees, orchard, workshop, café, deliveries, land, fences, wardrobe) | All in scope |
| A4 | Player character | Keep a character; tapping something makes the character path-find there before the menu/screen opens; no WASD |
| A5 | Platforms | Android only for the first build; desktop later |
| B6 | Design files | Three HTML exports supplied |
| B7 | Rendering | Our own SVG reader drawing with MAUI's built-in tools, results cached as images |
| B8 | Fonts | Download Fraunces and Nunito |
| B9 | Farmhouse Lv10 "Plantation house" | Rename to "Country estate" |
| C10 | Name / id | Simblossom, `com.devcrafthouse.simblossom` |
| C11 | Prologue | A basic non-interactive intro describing the city, then start on the farm |
| C12 | Cast | The design's cast; the shopkeeper handles building work |
| C13 | Story text | Draft a full story; it will be revised later |
| C14 | Languages | English only |
| D15 | Numbers and formulas | Written by Claude, using the designer's numbers where possible |
| D16 | Energy | Stamina for the character; a bench to sit and regain it quickly; not a punishment, a pause to think |
| D17 | Weekday selling | Design version, no daily limit |
| D18 | Seasons | Four seasons; out-of-season crops stop growing and are never destroyed |
| E19 | Tooling | .NET 10, MAUI, Android SDK and emulator are installed |
| E20 | Testing | TDD for mechanics; use the emulator to check the app and every button; ask for remote control at the start and document it |
| E21 | Platforms | Latest Android; no Windows build |
| E22 | Morning | Phone testing and smoothness checks in the morning from a checklist |
| E23 | Audio | Base it on PopBlocks' audio generation |
| E24 | Backup | MAUI share sheet out, file picker in, no extra packages |
| E25 | Performance | 60 fps, never under 30 fps on a mid-range phone, under 300 MB |
| F26 | Git | Commit each step; NEVER push |
| F27 | Blockers | Never stop; write to `docs/BLOCKERS.md`, take the simplest fallback, carry on; never add a NuGet package that isn't approved |
| F28 | Launch | Ask for remote-control approval at the beginning so the session can work alone |

### Second round (11 Nov 2026) — every assumption checked with the owner
| # | Assumption put to the owner | Decision |
|---|---|---|
| Q0 | 107 assets missing from the exports | Pull them from the design artifact → done through a temporary export board (owner approved), board deleted afterwards; all 345 assets present |
| Q0b | Are the exports the latest design? | Yes, they're current |
| Q1 | One save vs slots | **Three save slots**; delete with confirm + backup |
| Q2 | Fields and fences walkable | **Every object blocks** (fences of all levels, buildings, trees, props); walking over fields and crops is fine; a gate per field on the side nearest a path — check the art for gates, add them if missing |
| Q3 | Village map walking | Farmer walks on the map too |
| Q4 | Market results instant | **Watch customers:** a ~30 s animated scene, skippable, then results |
| — | Confirmed as drafted | Min Android 7.0 (API 24) · no day/night tint during play · building levels shown on the farm · delivery driver is the former coworker · "Chapter 1 · Bare Ground" inserted · role names for residents · stamina numbers · starting state (150 coins, 12 lettuce + 6 turnip seeds) · one 400-coin lease instalment · water lasts ~2 nights · winter: turnip and carrot only · rabbit nibbling kept · free hens, no feed · upgrade cost scale · land from Chapter 2 · store sells timber/stone/paint from the start · Auto permission mode · copy PopBlocks audio code · Debug-only dev menu and adb hooks · commit everything incl. design exports · hide the Language row |

### Third round (20 Nov 2026) — the tutorial becomes a story
| # | Question | Decision |
|---|---|---|
| G29 | Story frame for the practice farm | The practice farm is a childhood memory: a child version of the player spends the spring holidays on Grandpa's farm and Grandpa shows them the ropes. It is **memory only**: the adult story (the laid-off clerk and the lease, C2/C3) is unchanged and the leased land is not Grandpa's farm. This overrides V2 §4.2 only in so far as the player has a grandfather; the land is still earned. |
| G30 | Name | The child calls him **Grandpa**. |
| G31 | Look | The child is the player's own creation drawn smaller. Grandpa is a paper doll that walks beside the child, and has a portrait on the message card. |
| G32 | Scope | All 58 steps stay, in the same order with the same checks, reworded as a conversation. |
| G33 | Ending | When the walkthrough ends the child goes back to school, a "Twenty-five years later" page follows, and then the existing intro storybook ("The Last Commute") and the real farm. |

### Fourth round (20 Nov 2026) — owner play-test of the holidays
| # | Question | Decision |
|---|---|---|
| G34 | New farm order | Name, farm name and pace first, then design the farmer; the last category button is Begin. Pace starts on **Classic** on New farm (the engine default stays Relaxed). The farm name is built from the player name ({name}'s Farm) and follows it until typed over; Suggest cycles name-based ideas, then the fixed ones |
| G35 | Gender toggle | The big figure on the creator card and in the Wardrobe is redrawn at once when Woman / Man / Non-binary is chosen |
| G36 | Tutorial card | The card never covers the control to press: on the map, store, counter, upgrades and market screens it sits on the side away from the lit control |
| G37 | Fishing step | The fishing bar (the green box) and the Hold button are both lit on the Land the fish step (an exception to one highlight at a time) |
| G38 | Leaving the farm | Opening the map puts the farmer at the road edge (the bus spawn point); the map token goes back to the farm when the map is opened from the farm |
| G39 | Last step | The Good morning panel is closed when Grandpa says goodbye |
| G40 | Debug menu | Debug builds get a 🐞 button on the farm HUD (and Settings → Game → Debug menu) instead of the never-built long-press; Release has neither |
| G41 | Seed shelf | The shelf rule stays (season × store level, so a Lv1 store has no Summer seeds); the counter explains it and the store never runs out |
| G42 | Crowd wish | The market crowd only wants a kind of goods the player can sell at their point in the story (held, growable, buyable, gatherable or makeable now); fixed for the day in the night |
| G43 | Field guide | How to play becomes the Field guide: a wiki with a grouped, iconed table of contents, search, links between pages and Back/Forward history; every page is readable from the start |

### Fifth round (7 Dec 2026) — the 0.2.0 kitchen update
| # | Question | Decision |
|---|---|---|
| H44 | Scope and release | Kitchen, Old Inn and new land all in one release, 0.2.0 / version code 3, built as Phase 23 in an unattended run |
| H45 | Spec | Folded into B, C, D and E; no separate appendix |
| H46 | Order of work | Spec, then design boards and art (approved by the owner), then extraction, then the run, then a local test with a real save, then release |
| H47 | Fishing and charm | Already shipped (B22, B23): no feature flags or fallbacks |
| H48 | Sprinklers | Added back; spray reaches any outdoor plot in range, across fences; a spare takes no space |
| H49 | Saves | A real bump to schema 2 with a 1 → 2 migration |
| H50 | Map | Extend east across a river; no hedge bushes; new parcels have clutter like the old ones |
| H51 | Footbridge | From Chapter 2, introduced by a note from across the river; old saves see it on loading |
| H52 | Names | The Old Inn (text and ids `inn`), the Chef, the Inn board; level names as drafted |
| H53 | Balance | The drafted numbers; existing jam and bread market prices kept |
| H54 | Pickles | One either/or recipe; the player chooses carrots or turnips |
| H55 | Quality | Dishes can be Fresh; at Kitchen Lv5 all Fresh or better gives Exceptional |
| H56 | Bread | Moves from the mill to the oven (23rd dish); Mill Lv4 becomes "Mill & millstones" with instant flour |
| H57 | Kitchen levels | Lv3 can be bought without Farmhouse Lv4 |
| H58 | Cooked dishes | Satchel first; all dishes, the flower bundle included, count as Preserves |
| H59 | Mushroom fry | Learned the first time wild mushrooms are gathered |
| H60 | Inn board | Dishes of the current or next kitchen level; learned when asked; one request in three has a condition; first requests on reopening |
| H61 | Bonus and tasting menu | 60% seeds, 25% recipe card, 15% unowned decoration; cards run out into decorations; the Tasting menu is a fifth card with the same pay and bonus |
| H62 | Weekly requests | Liked dishes have double weight |
| H63 | Migration | Farmhouse ≥ 4 → Kitchen Lv4; Mill Lv4 → Lv3; running bread and Mill Lv4 flour jobs finish at once |
| H64 | Extras | Field guide pages, tip cards, Morning summary rows, new sounds, three cooking steps after the harvest in the walkthrough |
| H65 | Art and text | Claude draws in the design project, fences by hand, mock-ups for every new or changed screen; the run writes the remaining text for review |
| H66 | Off-season goods | The store sells out-of-season picked produce from its usual range, Standard only, at 2 × wholesale (found testing the owner's Summer save: K1 could not be cooked) |
| H67 | Mushroom fry for old saves | Not granted; learned the next time mushrooms are gathered (replaces the "holds mushrooms" part of H59's migration) |
| H68 | Tuning | Players can change the game's numbers, in 0.2.0: everything listed in B30, including presentation, audio and practice-farm gifts |
| H69 | Tuning controls | A new Settings tab with ten dials (25–400%) and an "Every number" screen; a dial multiplies edited values; reset per row, group and all |
| H70 | Tuning behaviour | Phone-wide; safe limits; applies straight away; the practice farm follows it; seasons of 14–56 days in whole weeks, ending tonight if already past |
| H71 | Watching the tests | A console window beside the emulator shows the build, unit tests and emulator checks live, then a DONE summary, and stays open; built as step 23.0 |
| H72 | How 0.2.0 is built | One unattended run through all 24 steps |
| H73 | A feature that can't be finished | Finish the rest, leave that feature out of reach, list it, and hold the release (no 0.2.0 version bump) until the owner decides; replaces the §5.0 feature-flag fallback for this phase |

## 6.3 Defaults chosen in the first draft (all reviewed with the owner on 11 Nov — see the second-round table above)
| # | Default | Reason |
|---|---|---|
| R1 | Residents keep role labels as names | Matches the design and keeps the v2 naming policy satisfied with no trademark screening |
| R2 | Min Android 7.0 (API 24), target API 36 | "Latest Android" = target the newest API (36 is the .NET 10 default); the minimum is the same as PopBlocks so more phones can run it. Change `SupportedOSPlatformVersion` if you want a higher minimum |
| R3 | ~~One farm save~~ → **three slots** (owner, Q1) | — |
| R4 | No day/night tint during play | Design rule "no clocks"; golden hour at end of day |
| R5 | ~~Fields and fences don't block~~ → **every object blocks; fields walkable; gates** (owner, Q2) | — |
| R6 | Story chapter labels add "Chapter 1 · Bare Ground" between the design's Prologue and Chapter 2 | Keeps the v2 arc and the design's labels without a gap |
| R7 | Delivery driver is the "former coworker" | The design describes them as an ex-distributor driver, which fits the v2 role |
| R8 | Store Lv1 sells timber, stone and paint | Without it the Chapter 2 café restoration would stall on materials |
| R9 | Debris spots, stamina costs, all upgrade costs, market maths | Owner delegated numbers (D15); all in Appendix B as JSON-editable data |

## 6.4 Design facts used (evidence)
- Viewport 915 × 412 landscape; 22 screens; 146 controls; button language and UI rules (S2 guide, style tile) → Appendix D.
- Farm data object (S2 AndFarm, extracted to `design/layout/farm-layout.json`): world 1480 × 700; zoom steps [0.5, 0.65, 0.8, 1, 1.25]; fields Home 16, North 9, Road 9, East 12, Pond corner 9, South 12; parcels East 600, Pond corner 900, South 1,500; build menu costs Farm land 100, Polytunnel 400, Chicken hutch 250, Storage shed 200, Farm stand 300, Orchard 350, Beehives 220; fence cost per plot 0/15/30/50/80 and bonuses; crop sprite 96 × 156, anchor (48, 130); regrowing crops strawberry, blueberry, tomato reset to stage 2; dig-up needs a confirm; clear-lot refunds 50%.
- Crop values (S2 crops atlas): Lettuce 4 d/25 w/12, Potato 6/20/13, Strawberry 8/25/28, Sunflower 9/20/38, Blueberry 11/25/32, Turnip 5/20/11, Carrot 6/20/15, Tomato 10/25/18, Pumpkin 13/30/60, Corn 12/25/22.
- Store (S2 Store counter): seeds Lettuce 10, Potato 12, Strawberry 30, Sunflower 24, Blueberry bush 40, Carrot 12; Compost 15; Fence panel 20; wholesale Strawberry 24, Lettuce 11, Potato 10, Blueberry 30, Carrot 11, Turnip 9.
- Market (S2): base Strawberry 32, Blueberry 40, Sunflower 44, Lettuce 14, Carrot 15, Potato 13, Egg 9; price multipliers 0.85/1/1.2; stall spaces 4/6/8 by level.
- Calendar (S2): 28-day seasons; Day 12 is a Thursday; market Saturday and Sunday; weekday store; birthdays.
- Satchel 40 spaces; storage 60/120/200/320/500 (S2).
- Workshop recipes, café restoration (Timber 40, Stone 20, Paint 6, Coins 600), building names per level, "ready in 2 days", "[cost]/[materials]" placeholders (S2).
- Story pieces (S2 Journal, General store, Deliver, Morning summary, Market day): Prologue · Arrival, Chapter 2 tasks, order slips #13–#15 with notes, the clue card, resident roles, likes, locations.
- Settings (S2): Music, Sound effects, Large text, Reduced effects, Haptics, Left-handed, Strong outlines, Language (English, Afrikaans, Nederlands, Español), Pace, Back up, Restore, Credits.

## 6.5 Technical findings (evidence)
1. **Exports vs artifact.** The exports bundle every image a page shows as a static `<img>`, but not images the page picks in its script. Matching files by SHA-256 against the artifact's asset list, 238 of the 345 referenced assets were in the exports. The other 107 were missing: 60 fence halves, 5 lot/farmland overlays, 10 hair fronts, 4 portraits, 22 props and 6 tiles. The artifact's image domain only serves files inside the design page, so a direct request in the built-in browser or Brave was redirected back to the design. With the owner's OK they were pulled through a temporary export board, which was then deleted from the design (11 Nov). **All 345 are now in `assets/`.** 163 artifact assets are referenced nowhere (earlier iterations) and were ignored.
2. **SVG feature profile** (302 extracted SVGs): `path` 19,399, `circle` 7,888, `ellipse` 3,188, `radialGradient` 158, `linearGradient` 4, `pattern` 2, `g` 112, `rect` 10; path commands M L Q C A V H Z, relative m l q; 19 compact arc flags; `stroke-dasharray` 19; `paint-order` 20. No embedded images, filters, masks or text. → A small renderer is enough.
3. **`PathBuilder.Build`** (Microsoft.Maui.Graphics source): parses SVG path data including arcs, but reads arc flags only as a separate "1" token, skips unknown commands silently and swallows exceptions in Release → write our own tokenizer.
4. **Offscreen bitmaps:** `Microsoft.Maui.Graphics.Platform.PlatformBitmapExportContext` exists for Android, so the cache needs no SkiaSharp.
5. **Coordinate conventions:** every sprite SVG's origin is its ground anchor (crops `-48 -130 96 156`, doll `-54 -110 110 122`, buildings likewise). The farm map's viewBox is `-760 -200 1480 700`.
6. **Baked art on the farm map:** the design map has the farmer (one `<g transform="translate(-56 276) scale(0.6)">`) and the cottage, tool shed, greenhouse and coop painted in. Removing the group and every shape fully inside each building hit box gives a clean base map (`farm_world_map_nobuildings.svg`, verified by rendering). Atlas building sprites composited back at fitted origins and scales look right (starting values in `farm-layout.json`).
7. **Fonts:** Google Fonts ships Fraunces (`opsz, wght, SOFT, WONK`) and Nunito (`wght`) only as variable fonts. Static instances were generated with fontTools (`varLib.instancer`) at the weights the design uses.
8. **Claude Code:** computer use in the CLI is macOS-only; on Windows it's a Desktop-app feature (Settings → Enable computer use). Apps are approved per session ("Allow for this session"), not ahead of time → request access in Phase 0 while the owner is present. Permission modes: Manual, Accept edits, Plan, Auto (classifier), Bypass permissions (Pro/Max toggle; "only use this in sandboxed containers or VMs"). `/goal <condition>` keeps a session working until a model judges the condition met; it does not change the permission mode, so pair it with Auto. Whether computer use works while the desktop is locked isn't documented → keep the PC awake and unlocked, and test with adb first.
9. **.NET 10 Android:** `net10.0-android` targets API 36 by default. Android 16 enforces edge-to-edge and .NET 10 changes MAUI's safe-area defaults → handle safe areas explicitly. On large screens (sw600dp+) Android ignores the orientation lock — fine for phones.
10. **PopBlocks precedent (same machine, same owner):** `net10.0-android`, min SDK 24, `SkipValidateMauiImplicitPackageReferences`, xUnit 2.9.3, a procedural audio engine with no audio files or permissions (AudioTrack output, focus handling, a `NullAudioOutput` for tests), an overnight plan with never-stop rules, per-phase commits, a gate before each commit, and a no-INTERNET permission script — all reused here.
11. **Artifact version drift:** the design artifact's live version changed while this spec was written (`1794332477-a151` → `1794333667-af7e` → `1794380279-5434`). The owner confirmed the exports are the current design (Q0b).
12. **Machine:** Windows x64, `.dotnet` and `.android` folders present in the user profile; the presence of the SDK, workload and AVD is the owner's confirmation (E19) and is re-checked in Phase 0.
13. **Fence gates in the art:** fence levels 3–5 have a gate on the front-left edge of the home field (picket gap, dry-stone gap, iron gate); levels 1–2 have none (B6).
