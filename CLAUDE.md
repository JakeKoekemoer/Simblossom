# Simblossom — rules for Claude Code

You are building Simblossom, an Android farming game in C# / .NET 10 / .NET MAUI, in an unattended overnight run.

**Start here:** `docs/spec/SPEC.md` (sections 1–6), then the appendices it points to when a phase needs them. Progress lives in `docs/overnight/PROGRESS.md`. After any context compaction: re-read this file, SPEC §5.0 and PROGRESS.md, then resume at the first unfinished step.

## Hard rules
1. **Never stop and never ask** after Phase 0. Missing detail → choose, and log one line in `docs/overnight/DECISIONS.md`. Blocked → simplest working fallback, log it in `docs/BLOCKERS.md`, carry on.
2. **Never add a NuGet package** that isn't on the approved list in SPEC §3.2.
3. **Git:** branch `development` only. Commit after every numbered step. **Never push.** Never pull, rebase, amend, force, `reset --hard`, delete branches, or touch `live`.
4. **Gate before every commit:** `dotnet build Simblossom.sln` and `dotnet test` green. Never commit red; never weaken a test to go green.
5. **TDD** for every rule and engine behaviour: failing test first.
6. **Layers:** no game rules in views, view models, event handlers or draw methods. Domain references nothing. The renderer never changes state.
7. **Determinism:** no `DateTime.Now`, `Random.Shared` or real timers in Domain or Engine; integers for money.
8. **Look and feel** comes from the approved design (`design/exports/`, `assets/`). Use the extracted art; don't redraw it. Colour is never the only cue; no clocks or countdowns.
9. **Offline:** no network calls in the app, no INTERNET permission in Release, no analytics. The one download is Google Play's own: it fetches the asset pack (art and SoundFont) after install.
10. **Test on the emulator** at the end of every phase with the end-to-end suite: `python3 scripts/e2e/run_e2e.py` (see `docs/testing/E2E.md`). Look at the screenshots in its results folder.

## Where things are
- Rules and numbers: `docs/spec/B-rules-and-balance.md` · Story: `C-story.md` · Screens and controls: `D-screens-and-controls.md` · Assets: `E-assets.md` · Precedence: `A-precedence.md`
- Design layout data: `design/layout/` · Art: `assets/` (manifest `assets/asset-manifest.json`) · Fonts: `assets/fonts/`
- Original v2 spec: `docs/reference/`
