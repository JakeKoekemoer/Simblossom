# Appendix F — Morning checklist (for the owner)

Claude Code updates this file at the end of the run: it ticks what it verified on the emulator and adds anything it could not check. Do these on a **real phone** (mid-range Android, USB debugging on).

## F1. Read first
- [ ] `docs/overnight/PROGRESS.md` — which phases finished, commit hashes, test counts.
- [ ] `docs/BLOCKERS.md` — every fallback taken. Decide which to fix first.
- [ ] `docs/overnight/DECISIONS.md` — choices made without you.
- [ ] `git log --oneline development` — nothing was pushed; `live` is untouched.

## F2. Install
- [ ] `dotnet build src/Simblossom.App -c Release -f net10.0-android` then install the APK from `bin/Release/net10.0-android/` (or `scripts/install.ps1`).
- [ ] `scripts/Check-Permissions.ps1 -Apk <apk>` passes (no INTERNET permission).

## F3. Play-through (about 20 minutes)
- [ ] Title: three slot cards; start farms in two slots; delete one (confirm, backup file appears).
- [ ] Title → New farm: every skin, hair style and colour, top, bottom, shoe, hat and item shows correctly; pronoun choice; Surprise me; farm name Suggest; Relaxed/Classic note.
- [ ] Intro storybook: 5 pages, Skip works.
- [ ] Farm: drag, overscroll, all five zoom steps, overview map jump; tap plots, buildings, lots, signs — the farmer walks there first, then the card opens; the farmer never walks through fences, buildings, trees or props, and enters fields through each field's gate.
- [ ] Prologue tasks complete in order; HUD task chip updates.
- [ ] Clear, plant, water, sleep, morning summary, harvest; plop animations; toasts.
- [ ] Stamina drops with work; at 0 tools refuse with the message; bench rest refills in a few seconds; sleep refills.
- [ ] Store: buy seeds (basket, −, too costly), sell on a weekday, refused on a weekend with the message.
- [ ] Market on a Saturday: stall spaces, Low/Fair/High, open the stall, the ~30 s market scene (and Skip), results, unsold returns to the shed, chat with the regular once.
- [ ] Order slip #13 and #14 deliveries, clue card, hearts.
- [ ] Café restoration gives/needs, reopen.
- [ ] Buildings & upgrades: real costs, "Ask the shopkeeper", building appears at its new level on the farm after 2 nights.
- [ ] Field fence upgrade with plop; price = plots × per-plot cost.
- [ ] Build menu on an empty lot; buy a parcel; clear lot refund.
- [ ] Workshop recipe, overnight tool upgrade, Hoe Lv2 two-plot action.
- [ ] Coop: collect eggs.
- [ ] Settings: every switch takes effect at once (large text, reduced effects, strong outlines, left-handed swaps tool dock and action button, haptics on harvest, music and sound volume).
- [ ] Back up (share sheet opens with a .json) and Restore (file picker) round trip.
- [ ] Close the app mid-day and reopen: same state; force-stop and reopen: last save loads.
- [ ] Rotate/lock/unlock the phone; Android back button behaves like ‹ or ×.

## F4. Smoothness (real phone)
- [ ] Farm screen pans and zooms at a steady 60 fps; never visibly drops below 30 fps (`adb shell dumpsys gfxinfo com.koekemoer.simblossom` — janky frames < 5%).
- [ ] Memory under 300 MB (`adb shell dumpsys meminfo com.koekemoer.simblossom` → TOTAL PSS).
- [ ] First open of the farm after launch: under 3 s on the phone.

## F5. Story (can be checked with the debug menu)
- [ ] Debug menu (Debug builds only, Settings → long-press the version label): jump to any chapter, add coins/items, advance days. Use it to see Chapters 3–5, both endings and post-game.
- [ ] Twist: all 9 clues appear before Chapter 5 (C10).

## F6. Verified by Claude Code on the emulator
(Claude Code fills this in: each screen, each control row from Appendix D, pass/fail, screenshot path under `docs/overnight/screens/`.)
