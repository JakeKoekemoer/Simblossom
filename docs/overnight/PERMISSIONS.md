# Permissions — recorded in Phase 0 (11 Nov 2026)

Approvals last **only for this session**. A new session must ask again.

## Tools found
| Tool | Result |
|---|---|
| .NET SDK | 10.0.403 (9.0.310 also installed) |
| Workloads | `android` 36.1.118, `maui-windows` 10.0.110 (also ios, maccatalyst) |
| Android SDK | `C:\Program Files (x86)\Android\android-sdk` (`ANDROID_HOME` / `ANDROID_SDK_ROOT` not set) |
| adb | `platform-tools\adb.exe` — works |
| Emulator | `emulator\emulator.exe`; one AVD: `pixel_7_-_api_36_0` — boots as `emulator-5554` |
| PopBlocks source | `E:\PopBlocks` present |

## Granted
| What | State |
|---|---|
| Shell: `dotnet`, `adb`, `emulator`, `git status/diff/log/add/commit`, `scripts/*` | Allowed by `.claude/settings.json` (Auto mode) |
| adb control of the emulator (install, input, screencap, logcat) | Works |

## Not granted
| What | Detail |
|---|---|
| Computer use on the Android Emulator window | The approval prompt was shown for `qemu-system-x86_64.exe` (the emulator's process; "Android Emulator" is not a Start-menu name so the first three requests never reached the owner). The result came back **denied**. No apps are in the computer-use allowlist. |
| `git push/pull/fetch/rebase/merge/remote`, `reset --hard`, `commit --amend`, anything on `live` | Denied by settings, as intended. |

## Which tool does which check
| Check | Tool |
|---|---|
| Install, launch, tap, type, back button | adb (`scripts/ui/*.ps1`) |
| Screen and control positions, toasts | adb logcat, tag `SBUI` (UiProbe) |
| Screenshots of the app | `adb exec-out screencap -p`, viewed by the session |
| Frame times, memory | `adb shell dumpsys gfxinfo` / `meminfo` |
| System dialogs (share sheet, file picker) | adb screencap + `uiautomator dump`. Computer use would have been the backup; without it, anything adb can't show goes to the morning checklist. |

## Notes
- `origin/development` does not exist (only `origin/live`), so the end check uses `git log origin/live..development` to show local-only commits.
