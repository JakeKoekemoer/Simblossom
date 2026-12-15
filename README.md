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

## Testing on a device
The end-to-end suite plays the whole game on an emulator or a USB phone, taps every control it can reach, looks for
soft-locks and measures CPU, frames and memory per action. It is Python 3 (standard library only):
```bash
python3 scripts/e2e/run_e2e.py --build debug --device low        # functional run, budget-phone emulator
python3 scripts/e2e/run_e2e.py --build profile --device both     # performance run (Release speed + test hooks)
```
Or from PowerShell: `.\scripts\Invoke-Tests.ps1 -E2E`. Everything about it (builds, the debug guard, the play-through
logic, the results format, what is and is not covered) is in [docs/testing/E2E.md](docs/testing/E2E.md).
Debug builds write every screen and control to logcat (`SBUI`) and accept commands through a debug-only broadcast;
`python3 scripts/e2e/explore.py map|tap <id>|state` pokes a running device by hand.

## Layout
```text
src/Simblossom.Domain          rules (pure C#, references nothing)
src/Simblossom.Contracts       snapshots, commands, events, ids
src/Simblossom.Engine          GameSession, night pipeline, movement, story runner
src/Simblossom.Rendering       SVG reader, draw lists, camera, bitmap cache
src/Simblossom.Infrastructure  content loading, saves, backup
src/Simblossom.Audio           procedural music, sound and character voices (synth core from PopBlocks)
src/Simblossom.App             the MAUI app (screens, HUD, Android pieces)
tests/                         xUnit projects per layer (device tests: scripts/e2e)
assets/  design/               the approved art, fonts and design exports
docs/                          spec, reference, overnight run notes
```
Dependency rules (checked by tests): Domain and Contracts reference nothing; Engine uses Domain and Contracts;
Rendering uses Contracts; Infrastructure uses Domain and Contracts; the App uses them all. No game rule lives in a
view, a view model or a draw method.

## Git
Work happens on `development`. `live` is the release branch and is not touched by the build run.
