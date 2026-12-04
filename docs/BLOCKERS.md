# Blockers and the fallbacks taken

Format: what · why · fallback · how to fix.

## B1 — Computer use on the emulator window not granted (P0.4)
- **What:** The "Allow for this session" request for the Android Emulator (`qemu-system-x86_64.exe`) came back denied.
- **Why:** Owner's choice or the prompt was dismissed; it can't be re-granted by the session itself.
- **Fallback:** adb only: `screencap` for screenshots, logcat `SBUI` for control maps, `input` for taps, `uiautomator dump` for system dialogs.
- **How to fix:** In a new session, approve the emulator when asked. Checks that needed it are listed in the morning checklist.

## Memory above the Phase 12 figures on the emulator (14 Nov 2026, 14.3h)
- **What:** `Measure-Performance.ps1` (Debug build, emulator) now shows 283 to 363 MB PSS across the zoom steps, against 258 to 303 MB at Phase 12 (budget 300 MB). Frame times are unchanged.
- **Why:** more sprites are on the farm since Phase 12 (starting clutter, decorations, the rod in hand) and more screens keep bitmaps; the tinted fish are not drawn on the farm. A Debug build on an emulator is not a phone.
- **Fallback:** lower the bitmap cache budget in `MauiProgram.cs` from 64 MB to 48 MB.
- **How to fix:** measure a Release build on a real phone; if it is over budget, lower the budget and check the gallery and almanac still look right.
