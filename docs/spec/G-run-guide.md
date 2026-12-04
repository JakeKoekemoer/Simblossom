# Appendix G — How to start the overnight run (for the owner)

## G1. Before you start (once)
1. **Assets:** done. All 345 design assets are in `assets/`.
2. **Windows power:** Settings → System → Power: *Screen and sleep* → never (plugged in). Turn off the lock screen timeout for tonight. Computer use (screenshots of the emulator) needs an unlocked, awake desktop. adb-based checks work regardless, but keep it awake anyway.
3. **Android emulator:** make sure an AVD exists (the PopBlocks run used a Pixel 7, API 36). Start it once from Android Device Manager so it's warmed up, then close it — Claude Code starts it itself.
4. **Claude desktop app → Settings → Capabilities (or This computer → System):** turn on **Enable computer use** (Windows takes effect immediately).
5. **Permission mode:** the run must not wait for approvals. Use **Auto** mode (a classifier approves routine actions). If you have enabled "Allow bypass permissions mode" in Settings → Claude Code, **Bypass permissions** also works, but Auto is safer on your own PC. The repo's `.claude/settings.json` already allows dotnet, git (no push), adb and emulator commands, and **denies `git push`** and anything touching `live`.

## G2. Start
1. Claude desktop app → **Code** tab → open folder `E:\Simblossom`, branch `development`, mode **Auto**.
2. Send:
   > Read `CLAUDE.md`, then `docs/spec/SPEC.md` and its appendices. Do Phase 0 now while I'm here: start the emulator, request computer-use access to the emulator window, confirm adb works, and tell me when every permission is granted.
3. Approve the **"Allow for this session"** prompt for the Android Emulator app when it appears (this is the remote-control approval; it lasts for the session). Approve anything else Phase 0 asks for.
4. When Claude says Phase 0 is done, send the goal (one line):
   > /goal Every phase in docs/spec/SPEC.md §5 is finished or recorded in docs/BLOCKERS.md with a fallback; `dotnet build` and `dotnet test` pass; the app runs on the emulator; docs/overnight/PROGRESS.md shows each phase with its commit; nothing was pushed.
5. Leave it running. Don't close the desktop app.

## G3. In the morning
Follow Appendix F. If the session stopped early (usage limit, crash), open the same session and say "Resume the overnight run from docs/overnight/PROGRESS.md" — the spec tells Claude how to pick up where it left off.
