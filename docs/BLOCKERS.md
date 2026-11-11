# Blockers and the fallbacks taken

Format: what · why · fallback · how to fix.

## B1 — Computer use on the emulator window not granted (P0.4)
- **What:** The "Allow for this session" request for the Android Emulator (`qemu-system-x86_64.exe`) came back denied.
- **Why:** Owner's choice or the prompt was dismissed; it can't be re-granted by the session itself.
- **Fallback:** adb only: `screencap` for screenshots, logcat `SBUI` for control maps, `input` for taps, `uiautomator dump` for system dialogs.
- **How to fix:** In a new session, approve the emulator when asked. Checks that needed it are listed in the morning checklist.
