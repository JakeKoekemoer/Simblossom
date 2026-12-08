# Architecture

Simblossom is a C# / .NET 10 / .NET MAUI (Android only) game. Seven source projects, one direction of dependency.

| Project | Holds | References |
|---|---|---|
| `Simblossom.Domain` | Pure rules: calendar, weather, crops, soil, water, quality, inventory, economy, market, friendship, construction, crafting, animals, story model and evaluator, slips, PCG32 random streams | nothing |
| `Simblossom.Contracts` | Snapshots, commands, events, ids (what the UI may read and ask for) | nothing |
| `Simblossom.Engine` | `GameSession` (partial classes per area), `NightRunner` (the night pipeline and state digest), movement (nav grid, A*, village paths), story runner | Domain, Contracts |
| `Simblossom.Rendering` | SVG reader, draw lists, painter, camera, bitmap cache, map tiles, the walkthrough spotlight shape and the rotation rule (`OrientationPolicy`). Never changes state | Contracts |
| `Simblossom.Infrastructure` | Content loading and validation, `SaveRepository`, `SaveMapper`, backup and restore parsing | Domain, Contracts |
| `Simblossom.Audio` | Procedural synth, music sequencer, speech babble for the character voices, Simblossom profiles and sounds (core ported from PopBlocks) | nothing |
| `Simblossom.App` | MAUI shell: `ScreenHost`, C# screens on a 915 x 412 design-unit surface, HUD, world drawing, Android pieces, Debug-only probe and receiver | all of the above |

Architecture tests fail the build if a layer reaches the wrong way.

## Rules that shape the code
- **No game rules in views, view models, event handlers or draw methods.** Screens send commands to the session and draw snapshots.
- **Determinism.** No `DateTime.Now`, `Random.Shared` or real timers in Domain or Engine. Randomness comes from named PCG32 streams (weather, yield, market, events, orders) seeded from the farm seed. Money is integer coins. The same seed and the same commands always give the same `NightRunner.Digest`.
- **Data, not code, for content.** Crops, items, fences, weather, market, residents, buildings, recipes, debris, story chapters/scenes/slips/lines and `features.json` live in `src/Simblossom.App/Resources/Raw/content/`. Validators (`ContentValidator`, `StoryValidator`) run at load.
- **Saves.** One JSON file per slot (three slots), written through `save.tmp` and then swapped in, keeping the previous save as `save.backup.json`, with a schema version number. Back up shares that same file; restore parses it first and keeps the replaced farm in a backups folder.
- **Tutorial.** `content/tips.json` -> `TipDef` (Domain) -> `TipService.Next` picks the card for a place; `GameSession.NextTip` / `GuideTopics` / the `SeeTip` command keep what was read as `tip.<id>` flags in the farm save. `ScreenHost.MaybeShowTip` asks when a place opens; the **guided walkthrough** is `content/tutorial.json` -> `TutorialDef` -> `TutorialService` (a step machine over the flags `tutorial.step` and `tutorial.done`; signals from the screen such as pan, zoom and card-closed, and the game's own events such as PlotCleared, Planted, Watered and DayEnded, move it on; a signal that comes early skips ahead over steps that only wait for signals). The walkthrough is played on the **practice farm** (`PracticeFarm.Create`, Engine): a separate `GameState` built from the player's name and look, flagged `practice`, with no story, slips, lots or debris, never saved. `GameServices` keeps the real session aside (`BeginPractice` / `EndPractice`); the real farm is saved at Begin with the flag `tutorial.pending`, so Continue plays the practice first, and `EndPractice` clears it, sets `tutorial.done` and marks the cards the practice taught as read. `GameSession.TutorialStep` / `Signal` and the `TutorialNext` / `TutorialSkip` / `TutorialStart` commands expose it; `CoachOverlay` (App) draws the card, the ring and the light grey veil (shape: `Spotlight` in Rendering), and `Camera.GlideToward` flies to the cottage and the field; it never decides anything. `TipPanel` and `GuideScreen` only draw it. The on/off switch is a device setting (`AppSettings.Tips`).
- **Offline.** No network code, no INTERNET permission in Release, no analytics. The one download is done by the Play Store, not the game: the `gameassets` fast-follow pack (art and SoundFont) in bundle builds. `scripts/Check-Permissions.ps1` and `scripts/Check-Dependencies.ps1` enforce it.
- **Debug tooling.** Debug builds log every screen and control (`SBUI` in logcat) and accept set-up commands by broadcast (`scripts/ui/Send-Debug.ps1`). Neither is compiled into Release.

- **Player tuning (B30).** Every game number lives in content (`game-rules.json` holds those that belong nowhere else), and `tuning-rules.json` names, groups and bounds each one. `Tuner` (Infrastructure) writes the player's changes over the content files, loads and validates the result, and refuses a change that fails; with nothing changed the files pass through byte for byte, so tests and the determinism check see the standard game. The changes are kept in `tuning.json` beside the app's settings, never in a farm save. `GameServices.ApplyTuning` hands the new content to the running farm (`GameSession.Retune`) and to the audio. A new number in content needs a rule (or an entry under `ignore`) or `TunerTests` fails.

## Flow of a command
`Screen button -> GameSession method (Engine) -> Domain rules -> new GameState + events -> snapshot -> screen redraw`.
Sleeping runs `NightRunner`, always in this order: crop growth, water drain, rabbits, animals and trees, construction and jobs, passive sales, story and order slips, the date (and the season change), the new day's weather, morning jobs, stamina, save. The market is not part of the night: it runs when the player opens the stall.

## Scripts
`scripts/build.ps1`, `test.ps1`, `install.ps1` (APK), `ui/Install-Bundle.ps1` (the Play bundle, with the asset pack delivered after install), `Check-Permissions.ps1`, `Check-Dependencies.ps1`; `scripts/ui/` has the emulator helpers, the per-phase checks (`checks/P5..P12`), `Invoke-UiSweep.ps1` (over `tests/ui/controls.json`) and `Measure-Performance.ps1`.

## Crash reports (SB-31)
The game itself stays offline: no INTERNET permission, no network code. A crash is written down on the phone and the player decides what happens to it.
- **Plain code, tested** (`Simblossom.Infrastructure/Crash`): `CrashReportStore` (a folder of `crash-<date>-<time>.txt`, written atomically, the newest 20 kept, list/read/delete/combine), `CrashReportFormatter` (the report text, a compacted stack trace that shows one lap of a repeating loop and how many laps there were), `Breadcrumbs` (a ring of the last 40 things the game did), `ExitReasons` (which Android exit records count) and `CrashListPresenter` (the words of the screen). A report holds no farm name and no save data: breadcrumbs carry command and screen names only.
- **Android hooks** (`App/Diagnostics.cs`, installed first in `MainApplication`): the managed `AppDomain`, task and `AndroidEnvironment` exception events, a `Java.Lang.Thread` default uncaught-exception handler, and a try/catch around `CreateMauiApp`. Each writes a report, then lets the crash go on. A stack overflow reaches `AppDomain.UnhandledException` on Android with its repeated frames, so it is reported like any other crash.
- **Exit records**: `MainActivity.OnCreate` reads `ActivityManager.GetHistoricalProcessExitReasons` (Android 11 and later) and writes one report for each earlier run that ended in a kill, low memory, a hang or a crash the game did not write up itself (`exit-seen.txt` remembers which were read).
- **Memory**: `OnTrimMemory` and `OnLowMemory` trim the bitmap cache (`BitmapCache.TrimTo`); the frame timer logs one bad frame and carries on, and lets the third in a row through.
- **Screen**: Menu row "Crash reports" opens `CrashReportsPanel` (`crashreports`): the list, a report's text, Share (a `.txt` through the system share sheet), Share all (one combined `.txt`), Delete and Delete all with a confirm. Nothing is sent by the game.
- **Debug only**: `crash` (an exception on the UI thread), `crash overflow` (a stack overflow), `crash java` and `report <n>` (sample reports). Check: `scripts/ui/checks/P14-crashes.ps1`.
- **Sending reports to the API** needs a way to post without a reCAPTCHA token, the INTERNET permission and a change to the offline rule; it is not built (SB-38).
