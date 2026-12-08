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
- [ ] Farm screen pans and zooms at a steady 60 fps; never visibly drops below 30 fps (`adb shell dumpsys gfxinfo com.devcrafthouse.simblossom` — janky frames < 5%).
- [ ] Memory under 300 MB (`adb shell dumpsys meminfo com.devcrafthouse.simblossom` → TOTAL PSS).
- [ ] First open of the farm after launch: under 3 s on the phone.

## F5. Story (can be checked with the debug menu)
- [ ] Debug menu (Debug builds only: the 🐞 button on the farm HUD, or Settings → Game → Debug menu): jump to any chapter, add coins/items, sleep nights. Use it to see Chapters 3–5, both endings and post-game.
- [ ] Twist: all 9 clues appear before Chapter 5 (C10).

## F6. Verified by Claude Code on the emulator

Debug build on `emulator-5554` (Pixel 7, API 36), run with `scripts/ui/Invoke-UiSweep.ps1` over `tests/ui/controls.json`. 174 rows: every control of Appendix D4 (148) plus the D2 and D3 additions (26).

- **tapped:** 112 rows. The sweep set up the state with debug commands, tapped the control by its automation id and checked the screen, panel or control that should result. Screenshot in `docs/overnight/screens/sweep-<row>-<id>.png`.
- **covered:** 61 rows. These need a state the sweep cannot cheaply build (a planted crop, a market run, a delivery, the finale), so the phase check script named in the table drives them; the sweep passes the row only if that script's results file (`docs/overnight/ui-checks-P*.json`) has no failures. Their screenshots are `docs/overnight/screens/P*-*.png`.
- **hidden:** 1 row. Settings, Language: English only by decision (Appendix A row 22), so the row is not in the app.
- **failed:** 0 rows.

| Row | Screen | Control | Result | Evidence |
|---|---|---|---|---|
| 2 | Title | New farm | pass (tapped) | `docs/overnight/screens/sweep-2-title.slot2.new.png` |
| 3 | Title | Settings | pass (tapped) | `docs/overnight/screens/sweep-3-title.settings.png` |
| 4 | Title | Settings panel: switches | pass (tapped) | `docs/overnight/screens/sweep-4-quicksettings.music.png` |
| 5 | Title | Settings panel: Done | pass (tapped) | `docs/overnight/screens/sweep-5-quicksettings.done.png` |
| 6 | New farm | Back (step 1) | pass (tapped) | `docs/overnight/screens/sweep-6-newfarm.back.png` |
| 7 | New farm | Step 1 Woman / Man / Non-binary | pass (tapped) | `docs/overnight/screens/sweep-7-newfarm.farmer.man.png` |
| 7a | New farm | Step 1 Previous / Next category | pass (tapped) | `docs/overnight/screens/sweep-7a-newfarm.category.next.png` |
| 8 | New farm | Step 1 Surprise me | pass (tapped) | `docs/overnight/screens/sweep-8-newfarm.surprise.png` |
| 9 | New farm | Step 1 Tabs | pass (tapped) | `docs/overnight/screens/sweep-9-newfarm.tab.hair.png` |
| 10 | New farm | Step 1 Option tiles | pass (tapped) | `docs/overnight/screens/sweep-10-newfarm.tile.skin.2.png` |
| 11 | New farm | Step 1 Hair colour swatches | pass (tapped) | `docs/overnight/screens/sweep-11-newfarm.haircolour.1.png` |
| 12 | New farm | Finish: Name your farm | pass (tapped) | `docs/overnight/screens/sweep-12-newfarm.next.png` |
| 13 | New farm | Step 2 Your name / Farm name fields | pass (tapped) | `docs/overnight/screens/sweep-13-newfarm.farmname.png` |
| 14 | New farm | Step 2 Suggest | pass (tapped) | `docs/overnight/screens/sweep-14-newfarm.suggest.png` |
| 15 | New farm | Step 2 Relaxed / Classic | pass (tapped) | `docs/overnight/screens/sweep-15-newfarm.pace.classic.png` |
| 16 | New farm | Step 2 Change look | pass (tapped) | `docs/overnight/screens/sweep-16-newfarm.changelook2.png` |
| 18 | Farm | Drag anywhere on the farm | pass (covered) | `scripts/ui/checks/P5-farm.ps1` |
| 19 | Farm | + / - | pass (tapped) | `docs/overnight/screens/sweep-19-farm.hud.zoomin.png` |
| 20 | Farm | Overview button | pass (tapped) | `docs/overnight/screens/sweep-20-farm.hud.overview.png` |
| 21 | Farm | Date and weather pill | pass (tapped) | `docs/overnight/screens/sweep-21-farm.hud.date.png` |
| 22 | Farm | Task chip | pass (tapped) | `docs/overnight/screens/sweep-22-farm.hud.task.png` |
| 23 | Farm | Coins | pass (tapped) | `docs/overnight/screens/sweep-23-farm.hud.coins.png` |
| 24 | Farm | Map | pass (tapped) | `docs/overnight/screens/sweep-24-farm.hud.map.png` |
| 25 | Farm | Satchel | pass (tapped) | `docs/overnight/screens/sweep-25-farm.hud.satchel.png` |
| 26 | Farm | Menu | pass (tapped) | `docs/overnight/screens/sweep-26-farm.hud.menu.png` |
| 27 | Farm | Any crop plot | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 28 | Farm | Tool dock | pass (tapped) | `docs/overnight/screens/sweep-28-farm.dock.hoe.png` |
| 29 | Farm | Seed chip | pass (covered) | `scripts/ui/checks/P5-farm.ps1` |
| 30 | Farm | Green action button | pass (covered) | `scripts/ui/checks/P5-farm.ps1` |
| 31 | Farm | Dig up / Clear with the hoe on a crop | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 32 | Farm | Field signs | pass (covered) | `scripts/ui/checks/P5-farm.ps1` |
| 33 | Farm | Field upgrades | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 34 | Farm | Build here lots | pass (tapped) | `docs/overnight/screens/sweep-34-farm.tag.lot.road.png` |
| 35 | Farm | Build menu option | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 36 | Farm | Build menu Build for N | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 37 | Farm | Something you built | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 38 | Farm | For sale signs | pass (covered) | `scripts/ui/checks/P5-farm.ps1` |
| 39 | Farm | Cottage / Tool shed / Greenhouse / Coop sparkles | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 40 | Farm | Moon button | pass (tapped) | `docs/overnight/screens/sweep-40-farm.moon.png` |
| 41 | Plot details | Close / tap the farm | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 42 | Plot details | Harvest | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 43 | Plot details | Water | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 44 | Plot details | Compost x3 | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 45 | Satchel | Close / tap the farm | pass (tapped) | `docs/overnight/screens/sweep-45-satchel.close.png` |
| 46 | Satchel | Produce / Seeds / Tools tabs | pass (tapped) | `docs/overnight/screens/sweep-46-satchel.tab.seeds.png` |
| 47 | Satchel | Any item | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 48 | Satchel | Store (Produce) | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 49 | Satchel | To market (Produce) | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 50 | Satchel | Plant on farm (Seeds) | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 51 | Satchel | Upgrade at workshop (Tools) | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 52 | Tool shed storage | Close / tap outside | pass (tapped) | `docs/overnight/screens/sweep-52-storage.close.png` |
| 53 | Tool shed storage | Any item (either side) | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 54 | Tool shed storage | Store all produce | pass (tapped) | `docs/overnight/screens/sweep-54-storage.storeall.png` |
| 55 | Tool shed storage | Upgrade shed | pass (tapped) | `docs/overnight/screens/sweep-55-storage.upgrade.png` |
| 56 | Wardrobe | Close / Done | pass (tapped) | `docs/overnight/screens/sweep-56-wardrobe.close.png` |
| 57 | Wardrobe | Woman / Man / Non-binary | pass (tapped) | `docs/overnight/screens/sweep-57-wardrobe.farmer.man.png` |
| 58 | Wardrobe | Surprise me | pass (tapped) | `docs/overnight/screens/sweep-58-wardrobe.surprise.png` |
| 59 | Wardrobe | Tabs | pass (tapped) | `docs/overnight/screens/sweep-59-wardrobe.tab.hair.png` |
| 60 | Wardrobe | Option tiles | pass (tapped) | `docs/overnight/screens/sweep-60-wardrobe.tile.skin.2.png` |
| 61 | Wardrobe | Hair colour swatches | pass (tapped) | `docs/overnight/screens/sweep-61-wardrobe.haircolour.1.png` |
| 62 | Wardrobe | Undo changes | pass (tapped) | `docs/overnight/screens/sweep-62-wardrobe.undo.png` |
| 62a | Wardrobe | Previous / Next category | pass (tapped) | `docs/overnight/screens/sweep-62a-wardrobe.category.next.png` |
| 63 | End of day | Sleep until | pass (tapped) | `docs/overnight/screens/sweep-63-endofday.sleep.png` |
| 64 | End of day | Keep working / tap outside | pass (tapped) | `docs/overnight/screens/sweep-64-endofday.keepworking.png` |
| 65 | Morning summary | View plot | pass (covered) | `scripts/ui/checks/P6-shell.ps1` |
| 66 | Morning summary | Read it | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 67 | Morning summary | Go to cafe | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 68 | Morning summary | Start the day | pass (tapped) | `docs/overnight/screens/sweep-68-morning.start.png` |
| 69 | Calendar | Close | pass (tapped) | `docs/overnight/screens/sweep-69-calendar.close.png` |
| 70 | Calendar | Any day | pass (tapped) | `docs/overnight/screens/sweep-70-calendar.day3.png` |
| 71 | Calendar | Day action button | pass (tapped) | `docs/overnight/screens/sweep-71-calendar.action.png` |
| 72 | Village map | Close | pass (tapped) | `docs/overnight/screens/sweep-72-map.close.png` |
| 73 | Village map | Any building or name tag | pass (tapped) | `docs/overnight/screens/sweep-73-map.building.store.png` |
| 74 | Village map | Go home (Your farm) | pass (tapped) | `docs/overnight/screens/sweep-74-map.card.go.png` |
| 75 | Village map | Go to workshop | pass (tapped) | `docs/overnight/screens/sweep-75-map.card.go.png` |
| 76 | Village map | Help restore it (Cafe) | pass (tapped) | `docs/overnight/screens/sweep-76-map.card.go.png` |
| 77 | Village map | Go to the store | pass (tapped) | `docs/overnight/screens/sweep-77-map.card.go.png` |
| 78 | Village map | Go to market | pass (tapped) | `docs/overnight/screens/sweep-78-map.card.go.png` |
| 79 | Village map | Bus stop / Mill / Co-op depot | pass (tapped) | `docs/overnight/screens/sweep-79-map.building.mill.png` |
| 80 | Village map | Close on the card | pass (tapped) | `docs/overnight/screens/sweep-80-map.card.close.png` |
| 81 | General store | Close (top right) | pass (tapped) | `docs/overnight/screens/sweep-81-store.close.png` |
| 82 | General store | Order slip card | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 83 | General store | Who keeps sending these? | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 84 | General store | Sell 2 lettuce | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 85 | General store | Buy seeds and supplies | pass (tapped) | `docs/overnight/screens/sweep-85-store.seeds.png` |
| 86 | General store | Just browsing leave | pass (tapped) | `docs/overnight/screens/sweep-86-store.leave.png` |
| 87 | Store counter | Back | pass (tapped) | `docs/overnight/screens/sweep-87-counter.back.png` |
| 88 | Store counter | Buy / Sell tabs | pass (tapped) | `docs/overnight/screens/sweep-88-counter.tab.sell.png` |
| 89 | Store counter | Any shelf item | pass (tapped) | `docs/overnight/screens/sweep-89-counter.item.seed.turnip.png` |
| 90 | Store counter | minus in the basket | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 91 | Store counter | Buy for N | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 92 | Store counter | Sell all | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 93 | Market stall | Back | pass (tapped) | `docs/overnight/screens/sweep-93-stall.back.png` |
| 94 | Market stall | A filled space | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 95 | Market stall | An empty space | pass (tapped) | `docs/overnight/screens/sweep-95-stall.space0.png` |
| 96 | Market stall | Low / Fair / High | pass (tapped) | `docs/overnight/screens/sweep-96-stall.price.high.png` |
| 97 | Market stall | Upgrades | pass (tapped) | `docs/overnight/screens/sweep-97-stall.upgrades.png` |
| 98 | Market stall | Open the stall (an empty stall on a market day refuses; a stocked stall is covered by P7) | pass (tapped) | `docs/overnight/screens/sweep-98-stall.open.png` |
| 99 | Market day results | Chat with the regular | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 100 | Market day results | Open storage | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 101 | Market day results | Head home | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 102 | Market day results | Stall upgrades | pass (covered) | `scripts/ui/checks/P7-village.ps1` |
| 103 | Deliver order slip | Back | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 104 | Deliver order slip | Pack crate | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 105 | Deliver order slip | Set off with the cart | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 106 | Deliver order slip | Back to the farm (after) | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 107 | Deliver order slip | Read in journal (after) | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 108 | Workshop | Back | pass (tapped) | `docs/overnight/screens/sweep-108-workshop.back.png` |
| 109 | Workshop | Tools / Farm items / Mill tabs | pass (tapped) | `docs/overnight/screens/sweep-109-workshop.tab.mill.png` |
| 110 | Workshop | A recipe | pass (tapped) | `docs/overnight/screens/sweep-110-workshop.recipe.can2.png` |
| 111 | Workshop | Craft | pass (tapped) | `docs/overnight/screens/sweep-111-workshop.make.can2.png` |
| 112 | Workshop | See the mill five levels | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 113 | Cafe restoration | Back | pass (tapped) | `docs/overnight/screens/sweep-113-cafe.back.png` |
| 114 | Cafe restoration | Give N | pass (tapped) | `docs/overnight/screens/sweep-114-cafe.give.coins.png` |
| 115 | Cafe restoration | Reopen the cafe | pass (tapped) | `docs/overnight/screens/sweep-115-cafe.reopen.png` |
| 116 | Cafe restoration | Back to the map (after) | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 117 | Cafe restoration | Cafe upgrades (after) | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 118 | Buildings and upgrades | Back | pass (tapped) | `docs/overnight/screens/sweep-118-upgrades.back.png` |
| 119 | Buildings and upgrades | Building buttons | pass (tapped) | `docs/overnight/screens/sweep-119-upgrades.building.shed.png` |
| 120 | Buildings and upgrades | Level thumbnails | pass (tapped) | `docs/overnight/screens/sweep-120-upgrades.level.3.png` |
| 121 | Buildings and upgrades | Ask the carpenter / Help fund this upgrade | pass (tapped) | `docs/overnight/screens/sweep-121-upgrades.book.png` |
| 122 | Buildings and upgrades | Restore it at the cafe | pass (covered) | `scripts/ui/checks/P8-build.ps1` |
| 123 | Buildings and upgrades | Greyed buttons | pass (tapped) | `docs/overnight/screens/sweep-123-upgrades.building.mill.png` |
| 124 | Journal | Close | pass (tapped) | `docs/overnight/screens/sweep-124-journal.close.png` |
| 125 | Journal | Story / Order slips / Neighbours tabs | pass (tapped) | `docs/overnight/screens/sweep-125-journal.tab.order_slips.png` |
| 126 | Journal | Chapter buttons | pass (tapped) | `docs/overnight/screens/sweep-126-journal.chapter.1.png` |
| 127 | Journal | Go / Deliver / Set up | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 128 | Journal | An order slip | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 129 | Journal | Plan the delivery (slip 14) | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 130 | Journal | Grow it on the farm (slip 15) | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 131 | Journal | A neighbour | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 132 | Journal | Show on map | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| 133 | Menu | Close / tap outside / Resume | pass (tapped) | `docs/overnight/screens/sweep-133-menu.resume.png` |
| 134 | Menu | Journal | pass (tapped) | `docs/overnight/screens/sweep-134-menu.journal.png` |
| 135 | Menu | Calendar | pass (tapped) | `docs/overnight/screens/sweep-135-menu.calendar.png` |
| 136 | Menu | Buildings | pass (tapped) | `docs/overnight/screens/sweep-136-menu.buildings.png` |
| 137 | Menu | Wardrobe | pass (tapped) | `docs/overnight/screens/sweep-137-menu.wardrobe.png` |
| 138 | Menu | Storage | pass (tapped) | `docs/overnight/screens/sweep-138-menu.storage.png` |
| 139 | Menu | Settings | pass (tapped) | `docs/overnight/screens/sweep-139-menu.settings.png` |
| 141 | Settings | Back | pass (tapped) | `docs/overnight/screens/sweep-141-settings.back.png` |
| 142 | Settings | Switches | pass (tapped) | `docs/overnight/screens/sweep-142-settings.largetext.png` |
| 143 | Settings | Language Change | hidden by design | English only (OWN C14, Appendix A row 22): the Language row is hidden by design. |
| 144 | Settings | Pace Switch | pass (tapped) | `docs/overnight/screens/sweep-144-settings.pace.png` |
| 145 | Settings | Back up / Choose | pass (tapped) | `docs/overnight/screens/sweep-145-settings.backup.png` |
| 146 | Settings | Credits View | pass (tapped) | `docs/overnight/screens/sweep-146-settings.credits.png` |
| D2.1 | Settings (D2) | Music volume slider | pass (tapped) | `docs/overnight/screens/sweep-D2.1-settings.musicvolume.png` |
| D2.2 | Settings (D2) | Sound effects volume slider | pass (tapped) | `docs/overnight/screens/sweep-D2.2-settings.soundvolume.png` |
| D3.1 | Intro storybook | Next page | pass (tapped) | `docs/overnight/screens/sweep-D3.1-intro.next.png` |
| D3.2 | Intro storybook | Skip | pass (covered) | `scripts/ui/checks/P9-story.ps1` |
| D3.3 | Resident chat | Chat | pass (tapped) | `docs/overnight/screens/sweep-D3.3-talk.chat.png` |
| D3.4 | Resident chat | Give a gift | pass (tapped) | `docs/overnight/screens/sweep-D3.4-talk.gift.png` |
| D3.5 | Contract offer | Keep the farm as it is | pass (covered) | `scripts/ui/checks/P10-late-story.ps1` |
| D3.6 | Finale choice | Choose the coop | pass (covered) | `scripts/ui/checks/P10-late-story.ps1` |
| D3.7 | Ending | Continue to credits | pass (covered) | `scripts/ui/checks/P10-late-story.ps1` |
| D3.8 | Credits | Back | pass (tapped) | `docs/overnight/screens/sweep-D3.8-credits.back.png` |
| D3.9 | Title (tutorial) | How to play | pass (tapped) | `docs/overnight/screens/sweep-D3.9-title.guide.png` |
| D3.10 | Menu (tutorial) | How to play | pass (tapped) | `docs/overnight/screens/sweep-D3.10-menu.guide.png` |
| D3.11 | How to play | A topic | pass (tapped) | `docs/overnight/screens/sweep-D3.11-guide.topic.farm-stamina.png` |
| D3.12 | How to play | Tips while you play switch | pass (tapped) | `docs/overnight/screens/sweep-D3.12-guide.tips.png` |
| D3.13 | How to play | Back | pass (tapped) | `docs/overnight/screens/sweep-D3.13-guide.back.png` |
| D3.14 | Settings (tutorial) | Tips switch | pass (tapped) | `docs/overnight/screens/sweep-D3.14-settings.tips.png` |
| D3.15 | Settings (tutorial) | How to play Read | pass (tapped) | `docs/overnight/screens/sweep-D3.15-settings.guide.png` |
| D3.16 | Tip card | Got it | pass (covered) | `scripts/ui/checks/P13-tutorial.ps1` |
| D3.17 | Tip card | Turn tips off | pass (covered) | `scripts/ui/checks/P13-tutorial.ps1` |
| D3.18 | Tip card | How to play link | pass (covered) | `scripts/ui/checks/P13-tutorial.ps1` |
| D3.19 | How to play | Replay the practice farm and walkthrough | pass (tapped) | `docs/overnight/screens/sweep-D3.19-guide.replay.png` |
| D3.20 | Walkthrough | Next (information steps) | pass (covered) | `scripts/ui/checks/P14-walkthrough.ps1` |
| D3.21 | Walkthrough | Skip tutorial | pass (covered) | `scripts/ui/checks/P14-walkthrough.ps1` |
| D3.22 | Walkthrough | Drag to look around, + and minus zoom, tap the cottage, clear, plant, water, the moon | pass (covered) | `scripts/ui/checks/P14-walkthrough.ps1` |
| D3.23 | Settings (voices) | Character voices switch | pass (tapped) | `docs/overnight/screens/sweep-D3.23-settings.voices.png` |
| D3.24 | Settings (voices) | Voices volume slider | pass (tapped) | `docs/overnight/screens/sweep-D3.24-settings.voicevolume.png` |
| 1 | Title | Continue card | pass (tapped) | `docs/overnight/screens/sweep-1-title.slot1.continue.png` |
| 140 | Menu | Save and quit | pass (tapped) | `docs/overnight/screens/sweep-140-menu.savequit.png` |
| 17 | New farm | Step 2 Begin (the practice farm opens first) | pass (tapped) | `docs/overnight/screens/sweep-17-newfarm.begin.png` |

### Phase checks (all green on the emulator)
| Phase | Script | Result |
|---|---|---|
| 5 Farm | `scripts/ui/checks/P5-farm.ps1` | 49/49 |
| 6 Shell | `P6-shell.ps1` | 65/65 |
| 7 Village | `P7-village.ps1` | 51/51 |
| 8 Build | `P8-build.ps1` | 48/48 |
| 9 Story | `P9-story.ps1` | 42/42 |
| 10 Late story | `P10-late-story.ps1` | 35/35 |
| 11 Audio | `P11-audio.ps1` | 15/15 |
| 12 System | `P12-system.ps1` | 18/18 |
| 13 Tutorial | `P13-tutorial.ps1` | 31/31 |
| 14 Walkthrough and practice farm | `P14-walkthrough.ps1` | 62/62 |
| 15 Character creator | `P15-creator.ps1` | 33/33 |
| 16 Voices | `P16-voices.ps1` | 24/24 |
| 27 Sampled instruments and the new soundtrack | `P27-music.ps1` | 15/15 |
| 28 Performance report | `P28-perf.ps1` | 13/13 |
| 29 Border in the ground, southern edge, catch kept | `P29-border-fishing.ps1` | 16/16 |

### Not verified overnight (please check by hand)
- Border (29): on a phone, pan round every edge at several zooms; new ground should appear without a noticeable pause.
- Music (27): listen on a real phone, with speaker and headphones. Previews on the PC: `scripts/audio/render-previews.ps1`.
- Play download (27): upload the `.aab` to internal app sharing and install from Play. Only the local stand-in was tested, not the real download, a lost connection or waiting for Wi-Fi.
- Memory (27): with the SoundFont the emulator is over the 300 MB budget (`docs/BLOCKERS.md`). Measure a Release build on a phone.
- Back up: the share sheet opens and Back returns safely. Restore: the file picker opens and cancelling is safe. Picking a real file and restoring it by tapping was not driven (the import itself is covered by tests).
- Audio: the engine runs and obeys Settings (levels and cue counts in logcat), and the voice engine is asked, plays and stops as it should, but nobody listened to the music or the voices. WAV samples were rendered for the owner to audition (`docs/AUDIO.md`).
- The commercial ending is covered by engine tests; the cooperative ending was played through on the emulator.
- Performance was measured on a Debug build in the emulator (draw time average 4 to 5 ms; memory 258 to 303 MB); see `docs/overnight/PERFORMANCE.md`. Try a Release build on a real phone.
- Known gaps (see `docs/overnight/DECISIONS.md`): rail fence, planter and bench decorations are not built; fence gate art for levels 1 and 2 is not authored; hedge bushes on bought land are not modelled.
