# SimBlossom

A cozy, offline, single-player farming and community game for Android, written in C# on .NET 10 and .NET MAUI.
You leave the city, take on a small farm, grow and sell crops, get to know seven neighbours and follow a story
through five chapters to one of two endings. No internet, no accounts, no ads, no purchases.

- **App id:** `com.devcrafthouse.simblossom` · landscape game (the title, New farm and How to play also work upright) · Android 7.0 (API 24) and up, targeting API 36
- **Spec:** [docs/spec/SPEC.md](docs/spec/SPEC.md) and its appendices A–G
- **Progress of the build:** [docs/overnight/PROGRESS.md](docs/overnight/PROGRESS.md) · blockers: [docs/BLOCKERS.md](docs/BLOCKERS.md)

## What you need
- .NET SDK 10.0.x with the `android` workload (MAUI itself comes from NuGet)
- Android SDK with platform-tools and an emulator image (the scripts look in `ANDROID_HOME`, `ANDROID_SDK_ROOT`,
  `%LOCALAPPDATA%\Android\Sdk` and `C:\Program Files (x86)\Android\android-sdk`)
- Windows PowerShell 5.1 or later for the scripts

## Build, test, run
```powershell
.\scripts\build.ps1                      # dotnet build Simblossom.sln -c Debug
.\scripts\build.ps1 -Configuration Release
.\scripts\test.ps1                       # all unit tests (no emulator needed)
.\scripts\ui\Start-Emulator.ps1          # boot the AVD and wait for it
.\scripts\install.ps1                    # build, adb install, launch
.\scripts\Check-Permissions.ps1          # Release APK must not ask for INTERNET
.\scripts\Check-Dependencies.ps1         # only approved packages, nothing that phones home
```
Logs: `adb logcat -s Simblossom` (app) and `adb logcat -s SBUI` (UI probe, Debug builds only).

## Checking the UI on the emulator
Debug builds write every screen and control position to logcat (`SBUI`) and accept set-up commands through a
debug-only broadcast. The scripts in `scripts/ui/` use those:

| Script | What it does |
|---|---|
| `Get-UiMap.ps1` | The current screen, its controls (device pixels) and toasts |
| `Tap.ps1 -Id farm.hud.map` | Taps a control by id |
| `Send-Debug.ps1 "coins 500"` | Set-up commands: `newfarm`, `chapter`, `coins`, `item`, `seeds`, `date`, `day`, `flag`, `level`, `stall`, `storage`, `screen <id>`, `teleport`, `walk`, `zoom`, `setting <name> on/off`, `closepanels`, `deleteslots`, `probe` and more (see `MainPage.OnDebugCommand`) |
| `Screenshot.ps1 -Name P5-farm` | Saves `docs/overnight/screens/P5-farm.png` |
| `Invoke-UiSweep.ps1` | Runs every control in `tests/ui/controls.json` (156 rows) and writes `docs/overnight/ui-sweep-results.json` |
| `checks/P13-tutorial.ps1` | Tip cards, How to play and the tips switch |
| `checks/P14-walkthrough.ps1` | The practice farm and its walkthrough, from a brand-new farm through the real New farm screen, to the real farm |
| `checks/P15-creator.ps1` | The character creator of the 12 Nov design: New farm and the Wardrobe |
| `New-SweepReport.ps1` | Turns those results into the F6 table of the morning checklist |
| `checks/P5-farm.ps1` ... `P12-system.ps1` | The per-phase emulator checks |
| `Measure-Performance.ps1` | Frame times and memory at the five zoom steps |

## Layout
```text
src/Simblossom.Domain          rules (pure C#, references nothing)
src/Simblossom.Contracts       snapshots, commands, events, ids
src/Simblossom.Engine          GameSession, night pipeline, movement, story runner
src/Simblossom.Rendering       SVG reader, draw lists, camera, bitmap cache
src/Simblossom.Infrastructure  content loading, saves, backup
src/Simblossom.Audio           procedural music, sound and character voices (synth core from PopBlocks)
src/Simblossom.App             the MAUI app (screens, HUD, Android pieces)
tests/                         xUnit projects per layer + tests/ui/controls.json
assets/  design/               the approved art, fonts and design exports
docs/                          spec, reference, overnight run notes
```
Dependency rules (checked by tests): Domain and Contracts reference nothing; Engine uses Domain and Contracts;
Rendering uses Contracts; Infrastructure uses Domain and Contracts; the App uses them all. No game rule lives in a
view, a view model or a draw method.

## Git
Work happens on `development`. `live` is the release branch and is not touched by the build run.
