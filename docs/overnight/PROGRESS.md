# Simblossom — overnight progress

## Summary of Phase 23 (0.2.0, finished 7 Dec 2026)
_On branch `development`; nothing was pushed and `live` is untouched. Version 0.2.0, code 3._

- **Done:** 23.0 to 23.23: the test window, save schema 2 with the upgrade from 0.1.x, the kitchen and 23 dishes, requests, the Old Inn and Chef, the land across the river, sprinklers, off-season produce, and player tuning (the Tuning tab and Every number).
- **Checks:** unit tests green (one skipped: it reads the owner's save from a path outside the repo); every emulator script passes on its latest run; Debug and Release build; the Release APK asks for no INTERNET permission and uses only approved packages.
- **Found at the end and fixed:** list screens piled up shadow bitmaps until the emulator froze (DECISIONS 219); the "Back to standard" line did not follow the dials; the Tuning tab was clipped upright; three check scripts still used the walkthrough step numbers from before the cooking lesson.
- **For the owner:** review the new story and screen text (DECISIONS rows marked owner review, and 219 to 221), play it on a real phone, then build with `scripts/Build-Aab.ps1`.

## Summary
_Run finished on 12 Nov 2026 (started 11 Nov 2026). Everything is on branch `development`; nothing was pushed and `live` is untouched._

- **Done:** Phases 0 to 13, plus a tutorial (a guided walkthrough that waits for the player, one-time tip cards and a How to play guide, switchable in Settings). The game plays from New farm through the intro, five chapters, both endings, credits and the post-game: farm, village, market, building, crafting, animals, story, audio, accessibility switches, back up and restore.
- **Tests:** 1158 unit tests passing (Domain 562, Engine 273, Rendering 160, Infrastructure 89, Audio 74). UI: P5 49/49, P6 65/65, P7 51/51, P8 48/48, P9 42/42, P10 35/35, P11 15/15, P12 18/18, P13 tutorial 31/31, P14 practice farm and walkthrough 62/62, P15 creator 33/33, P16 voices 24/24 on the emulator, and the Phase 13 sweep over `tests/ui/controls.json`: 174 rows, 112 tapped and passed, 61 covered by the phase checks, 1 hidden by design (Language, English only), 0 failed. Results are in Appendix F section F6 (`docs/spec/F-morning-checklist.md`).
- **Builds:** Debug and Release succeed; the Release APK (32.4 MB) asks for no INTERNET permission (`scripts/Check-Permissions.ps1`); only approved packages (`scripts/Check-Dependencies.ps1`).
- **Not verified, for the morning:** real backup and restore through Android's share sheet and file picker, how the audio sounds, the commercial ending (engine tests only), Release performance on a real phone. Debug-build emulator measurements are in `docs/overnight/PERFORMANCE.md`.
- **Known gaps:** rail fence, planter and bench decorations, fence gate art for levels 1 and 2, hedge bushes on bought land (see `docs/overnight/DECISIONS.md`).
- **Top blockers:** B1: computer use for the emulator window was not granted, so all emulator checks used adb (`docs/BLOCKERS.md`). Nothing else is blocking.
- **Start here in the morning:** `docs/spec/F-morning-checklist.md` (F6 has the sweep results and the by-hand list).
Status key: `done` · `partial` (see notes) · `unfinished` (fallback in `docs/BLOCKERS.md`) · blank = not started.

## Phase 0 — Pre-flight and permissions
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 0.1 | Read rules; create overnight docs | done | (P0) | – | |
| 0.2 | Tool check; `scripts/env.ps1` | done | (P0) | – | .NET 10.0.403; workloads android 36.1.118 + maui-windows; SDK in `C:\Program Files (x86)\Android\android-sdk`; AVD `pixel_7_-_api_36_0` |
| 0.3 | Boot emulator, unlock | done | (P0) | – | `emulator-5554` |
| 0.4 | Computer-use request | done | (P0) | – | Prompt shown; **not granted** → adb only |
| 0.5 | Commit hand-off pack | done | 070439e | not run | |
| 0.6 | Report to owner | done | (P0) | – | |

## Phase 1 — Solution skeleton and build gate
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 1.1 | global.json, Directory.Build.props, Directory.Packages.props, .editorconfig | done | f5aeec2 | – | |
| 1.2 | Projects, references, solution, App csproj, asset/font links | done | 94d396f | – | MAUI + central package management needs an explicit `Microsoft.Maui.Controls` reference |
| 1.3 | MainActivity, MauiProgram, logo page | done | 34c1453 | – | |
| 1.4 | Test projects + architecture test | done | 5e70a65 | 10/10 | |
| 1.5 | Scripts (build, test, install, ui/*, Check-Permissions) | done | cb54d8c | 10/10 | Debug APK embeds its assemblies so plain `adb install` works |
| 1.6 | README, v2 spec in docs/reference | done | e71198a | 10/10 | |
| 1.E | Emulator check: logo screen | done | cb54d8c | 10/10 | `screens/P1-logo.png`: logo + tagline on parchment, fonts load. Status-bar icons are white on parchment (fix with safe areas in P6.1) |

## Phase 2 — Asset pipeline and SVG renderer
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 2.1 | Path tokenizer/parser, arc → cubic | done | bd6d6d1 | 34/34 | |
| 2.2 | SvgParser → SvgDocument; parse report over all assets | done | cff46c4 | 76/76 | All 343 SVGs: zero unknown elements/attributes, zero errors |
| 2.3 | DrawList + SvgPainter | done | c29851c | 97/97 | |
| 2.4 | IBitmapFactory, AndroidBitmapFactory, BitmapCache, MapTiles | done | f1f607c | 127/127 | |
| 2.5 | AssetCatalog + FallbackArt | done | 23d863a | 143/143 | No asset needs fallback art |
| 2.6 | Debug asset gallery | done | b263a93 | 143/143 | Looked at 5 screenshots: art matches the design, 0 fallbacks. Fixed a double-scale bug found on the emulator |
| 2.7 | Performance gate (map tiles) | done | a6dcca5 | 144/144 | Cached redraw 1.1 to 3.8 ms avg (gate 8 ms): no fallback needed. See PERFORMANCE.md |
| 2.E | Emulator check: gallery | done | b263a93 | 144/144 | `screens/P2-gallery-*.png`, `P2-asset-farm-map.png`, `P2-mapperf.png` looked at |

## Phase 3 — Domain core
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 3.1 | Pcg32 + named streams | done | 61cbe5e | 164/164 | Matches the pcg32 reference vector |
| 3.2 | Calendar, WeatherService | done | c7a2ee9 | 200/200 |  |
| 3.3 | Content model + JSON (crops, fences, items), ContentValidator | done | 29717c8 | 257/257 | Extra file content/farming.json for the B4-B8 numbers (DECISIONS 11) |
| 3.4 | Plot state machine | done | 41de87c | 281/281 |  |
| 3.5 | WaterService | done | a2bf2a0 | 303/303 |  |
| 3.6 | GrowthService | done | 4fb4646 | 339/339 |  |
| 3.7 | SoilService, QualityService, YieldService, nibbling | done | 9bea4f8 | 407/407 |  |
| 3.8 | InventoryService | done | 5528495 | 438/438 |  |
| 3.9 | StaminaService | done | cbe2da9 | 467/467 |  |
| 3.10 | PricingService, transactions | done | 4200721 | 513/513 |  |
| 3.E | Emulator check: app still launches | done | dec772a | 513/513 | Installs and launches; screens/P3-boot.png looked at (boot screen, unchanged) |

## Phase 4 — Engine and saving
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 4.1 | GameSession, commands, events, snapshots | done | d5bf4b3 | 549/549 |  |
| 4.2 | NightRunner + golden master | done | 2ee8b8c | 571/571 | Determinism checked with a state digest here; save-JSON golden master follows in 4.5 |
| 4.3 | Movement: nav grid, A*, walking | done | d09b4f7 | 618/618 | All 84 targets reachable through the gates. The debug nav overlay is drawn with the farm screen (P5.1) |
| 4.4 | Targets and hit-testing | done | 215716c | 644/644 |  |
| 4.5 | ContentLoader, SaveRepository, migrations | done | a5ef27c | 680/680 | Includes the save-JSON golden master. ContentLoader arrived in P3.3; the farm layout loader in P4.3 |
| 4.6 | Integration tests | done | 3e5e56d | 689/689 | Market-day and upgrade integration tests are added with those systems (P7, P8) |
| 4.E | Emulator check: app still launches | | | | |

## Phase 5 — The farm screen
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 5.1 | FarmCanvasView + FarmDrawable | done | cdad073 | 709/709 | Committed together with 5.3. Looked at P5-farm-first, P5-farm-zoom1, P5-farm-walking |
| 5.2 | Camera, zoom, overview map | done | cdad073 + 2e4459c | 717/717 | Drag, pinch and camera in cdad073; + / − and the overview map in 2e4459c. Checked: 5 zoom steps, overview opens and closes, drag moves the view |
| 5.3 | The farmer (DollRenderer, walk, sit) | done | cdad073 | 709/709 | The doll is drawn inside FarmDrawable (no separate DollRenderer class yet; the wardrobe preview adds one in P6.4) |
| 5.4 | Tap → walk → arrive → cards | done | 2e4459c | 717/717 | Plot, building, lot, for-sale cards and the field upgrades sheet. Build menu, storage, upgrades, buy land open from P6/P8; until then they say so in a toast |
| 5.5 | HUD | done | 2e4459c | 717/717 | Date and weather, task chip, coins, stamina, Map, Satchel, Menu, overview, zoom, tool dock, seed chip, action button, moon. Map/Satchel/Menu/Calendar/Journal screens arrive in P6–P9 |
| 5.6 | Effects | done | 2e4459c | 717/717 | Dirt puff, water sparkle, harvest pop, crop plop, toast; Reduced-effects variants are coded, switched on from Settings in P6.5 |
| 5.7 | Stamina flow | done | 2e4459c | 717/717 | Costs, refusal at 0 in words, bench rest overlay with refill and automatic stand-up |
| 5.E | Emulator check: farm loop by tapping | done | edeef12 | 717/717 | 49/49 checks in ui-checks-P5.json; screenshots P5-01 to P5-16 saved, seven looked at |

## Phase 6 — Shell, start, day cycle and personal screens
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 6.1 | ScreenHost, panels, back, toasts, styles, UiProbe, DebugReceiver | done | (same commit as 6.E) | 719/719 | Steps 6.1–6.5 are one commit: the screens could only be built and checked through the host. The Debug menu came in P22.1 (a 🐞 HUD button, Debug builds only) |
| 6.2 | Title, New farm | done | (same commit as 6.E) | 719/719 | Three slots, Continue, New farm, Delete with a kept backup, quick settings; two-step New farm with the paper-doll editor |
| 6.3 | End of day, Morning summary, Calendar | done | (same commit as 6.E) | 719/719 | Morning rows come from the night report; shortcuts to screens that don't exist yet say so |
| 6.4 | Satchel, Tool shed storage, Plot details, Wardrobe | done | (same commit as 6.E) | 719/719 | "To market" and "Upgrade at workshop" lead to Phase 7/8 screens |
| 6.5 | Menu, Settings | done | (same commit as 6.E) | 719/719 | All switches live. Language row hidden. Back up, Restore and Credits buttons lead to P12/P10 screens. Music and sound switches are stored; audio arrives in P11 |
| 6.E | Emulator check: all rows of these screens | done | 6a9da11 | 734/734 | 62/62 in ui-checks-P6.json; P5 re-run 49/49. Looked at title, new farm (both steps), calendar, plot details |

## Phase 7 — Village, store and market
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 7.1 | Village map | done | 89d09ba | | Map with walking token (VillagePaths Dijkstra, tested), name tags, closed places dashed, card with "Here today" and Chat |
| 7.2 | General store | done | 89d09ba | | Shared ConversationScreen: chat, gift picker, sell best stack, buy seeds, leave |
| 7.3 | Store counter | done | 89d09ba | | Buy/Sell tabs, basket with badge and minus, Buy for N, Sell all |
| 7.4 | Market stall, MarketSimulator, market scene, results | done | 2dcc2ab, 95e4443, 89d09ba | | Rules + engine in earlier commits; stall, ~27 s scene with Skip (reduced effects: quiet summary), results with regular chat |
| 7.5 | Resident chat, schedules, gifts, friendship | done | 89d09ba | | Seven residents, schedules, gifts once a week, thank-yous at 3 and 5 hearts, saved |
| 7.E | Emulator check: weekday sale, Saturday market | done | 89d09ba | 815/815 | 51/51 in ui-checks-P7.json; looked at map, store, counter, stall picker, scene, results |

## Phase 8 — Building, crafting and animals
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 8.1 | Buildings & upgrades, ConstructionService | done | c28c2ce | 839/839 | ConstructionService + screen; 15/15 UI checks in ui-checks-P8.json (more rows added as P8 grows) |
| 8.2 | Build menu, land, lots, polytunnel, shed, farm stand | done | see 8.E | | BuyLand (Chapter 2+), BuildOnLot for 7 items, ClearLot refund, stand stocking and nightly sales, polytunnel beds, build/stand/greenhouse panels |
| 8.3 | Fences per field, gates | done | see 8.E | | Fence levels and the field sheet came with P5; every fence level already blocks with a 3-cell gate at the front-left edge (see DECISIONS). Authored level 1-2 gate art not drawn |
| 8.4 | Materials, debris | done | see 8.5 | | farm-debris.json (8 spots on open meadow, tested clear of fields and buildings), clear with ClearDebris (walks first), stone/timber/iron/mushrooms, Monday refill, card and drawing |
| 8.5 | Workshop, tool levels, compost bay | done | f6a4ff0 | 871/871 | CraftingService, tool reach, crafting screen; UI checks still to add in 8.E |
| 8.6 | Kitchen, mill | done | see 8.5 | | Kitchen (Farmhouse Lv4+) and mill recipes in recipes.json; same craft screen |
| 8.7 | Animals, bees, orchard, farmhand | done | see 8.E | | AnimalService: hens, ducks, hutches, egg tray, honey, apples, house trees, egg stand, farmhand; the first hen arrives with the story (flag hens.arrived) |
| 8.8 | Café restoration | done | see 8.E | | CafeService + screen: give bars, Reopen, art changes |
| 8.E | Emulator check | done | d341c26 | 910/910 | 48/48 in ui-checks-P8.json; looked at upgrades, workshop, café, build menu, debris |

## Phase 9 — Story system and first chapters
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 9.1 | Story model, ObjectiveEvaluator, StoryRunner | done | 1cf2a7f | 947/947 | story runner + content for Prologue-Ch2; screens in 9.2-9.5 |
| 9.2 | Dialogue presentation | done | see 9.E | | SceneScreen: letter, farmer thoughts, narration, resident portraits, choices that disappear once used; director shows pending scenes when the player is somewhere calm |
| 9.3 | Journal | done | see 9.E | | Story chapters with progress and Go buttons, sealed chapters, Order slips on paper, Neighbours, replay of the intro |
| 9.4 | Order slips, order box, Deliver screen | done | see 9.E | | SlipService (story + weekly slips, packing, rewards, friendship), Deliver screen |
| 9.5 | Intro storybook | done | see 9.E | | Five code-drawn pages, Next, Skip, replay from the journal |
| 9.6 | Prologue, Chapters 1-2 content | done | see 9.E | | story/*.json plays on the emulator from New farm through the Prologue, the store scene, the lease and slip #13; slip #14, the hen and the café scene are covered by engine tests |
| 9.E | Emulator check: Prologue to Chapter 2 | done | 0d97695 | 973/973 | 42/42 in ui-checks-P9.json; looked at intro, letter, journal, deliver |

## Phase 10 — Chapters 3–5, finale, endings, post-game
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 10.1 | Chapter 3 | done | see 10.E | | Seven objectives, grower scene, supplier board (6 of each a week, restock Monday), mill scene, pooled weekly slips with the clue notes, chapter-relative counters |
| 10.2 | Chapter 4 | done | see 10.E | | Depot scene, slip #20, contract screen (no accept button), seven opinion lines, AllOf objective |
| 10.3 | Chapter 5 + finale | done | see 10.E | | Lay them out (reveal with clue recap), depot meeting, big market (visitors x1.5), coordinated delivery, finale choice screen with Not yet |
| 10.4 | Endings, credits, post-game | done | see 10.E | | Both ending scenes and screen, credits (also in the menu), distributor collection and bigger co-op orders |
| 10.5 | Everyday lines, birthdays, thank-yous | done | see 10.E | | 3 lines x 7 residents x chapters 3, 4, 5 and post-game (story/lines.json); birthdays and thank-yous were already in residents.json |
| 10.E | Emulator check: each chapter, both endings | done | 4e8b2e0 | 997/997 | 35/35 in ui-checks-P10.json |

## Phase 11 — Audio
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 11.1 | Port PopBlocks audio engine + tests | done | see 11.E | | Dsp, patches, voices, synth, reverb, engine, sequencer, cues, ambience, offline renderer, Android output copied from PopBlocks (namespaces changed); 23 audio tests |
| 11.2 | Profiles, SFX, hooks, ducking, settings | done | see 11.E | | Six music profiles + a compact composer, 16 sounds in the music's key, GameAudio (places, dialogue duck 62%, volumes, focus rules), hooks in ScreenHost, footsteps |
| 11.E | Emulator check: audio output started | done | 49b008d | 1021/1021 | 15/15 in ui-checks-P11.json |

## Phase 12 — Accessibility, backup, performance, release
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 12.1 | Accessibility options live | done | see 12.E | | Large text, strong outlines, reduced effects, left-handed and haptics switch live (P6 and P12 checks); colour is never the only cue (words and dashed outlines say the same); no clocks or countdowns |
| 12.2 | Back up / restore, damaged-save message | done | see 12.E | | Backup panel (share sheet) and Restore panel (file picker, slot choice, replace asks twice, old farm kept); damaged-save recovery message was in P4 |
| 12.3 | Performance pass, PERFORMANCE.md | done | see 12.E | | Measure-Performance.ps1 at all five zooms; draw avg 4.4-5.0 ms; cache budget 96 to 64 MB; memory 258-303 MB (Debug) |
| 12.4 | Release build, no-INTERNET check, dependency list | done | see 12.E | | Release builds, APK 32.7 MB, no INTERNET, only approved direct packages (docs/overnight/RELEASE.md) |
| 12.E | Emulator check | done | 54c5833 | 1028/1028 | 18/18 in ui-checks-P12.json |

## Phase 13 — Full UI sweep, fixes and hand-over
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 13.1 | controls.json complete; Invoke-UiSweep; fixes | done | 29b57df | 1028/1028 | 156 rows: 100 tapped, 55 covered by phase checks, 1 hidden (Language), 0 failed; results in docs/overnight/ui-sweep-results.json |
| 13.2 | Appendix F §F6; PROGRESS summary | done | 5b9be87 | 1028/1028 | F6 written with all 156 rows; summary at the top rewritten |
| 13.3 | Final docs pass | done | e5c8c06 | 1028/1028 | README refreshed; ARCHITECTURE, GAME_DESIGN, STORY_BIBLE, ART_GUIDE and NAMING_REGISTER written (they went in with the 13.1 commit) |
| 13.5 | Tutorial: tip cards and How to play | done | 8ce66a0 | 1059/1059 | 31 unit tests added; P13-tutorial 31/31; sweep 166 rows, 0 failed |
| 13.7 | Guided walkthrough (directional tutorial) | done | a17af93 | 1091/1091 | 19 steps; P14 49/49; 32 unit tests added; sweep rerun pending (170 rows in controls.json) |
| 13.8 | Character creator redesign (12 Nov design) | done | 51e4e9a | 1091/1091 | New farm and Wardrobe to the 12 Nov design; 148 controls; P15 33/33 |
| 13.9 | Practice farm: the tutorial split out of the game | done | e243489 | 1107/1107 | practice farm; 22 steps; P14 62/62; sweep rerun pending |
| 13.10 | New soundtrack: written folk tunes, new instruments | done | debbf32 | 1119/1119 | written folk tunes, 12 new instruments; 35 audio tests; WAVs rendered for the owner |
| 13.11 | Character voices: synthesised speech for all dialogue | done | af8f60a | 1144/1144 | 24 speech and voice-engine tests added (60 audio in all); P16 24/24; voices switch and volume in Settings; sweep 174 rows, 0 failed; P7 and P8 now read through story scenes |
| 13.12 | Owner notes 13 Nov: voices rebuilt, music variety, smaller hedge, camera centres on the farmer | done | ae0c5a4 | 1158/1158 | voices rebuilt as clean tonal babble (new clean tests); arrangement changes every 4 bars; hedge scaled to 62%; camera centres on the walking farmer; 74 audio tests; P5 P6 P8 P9 P11 P14 P16 green; full sweep not rerun (no controls changed) |
| 13.13 | Walkthrough spotlight: light grey veil over everything except the target | done | 67b5712 | 1167/1167 | light grey veil with soft cut-out over everything except the target; ring slimmer; 9 Spotlight tests; P14 66/66 |
| 13.14 | SB-5: the walkthrough lights every thing a step names (plot and Harvest button) | done | 4cfca8d | 1172/1172 | Spotlight takes several targets; harvest step has two; P14 67/67 |
| 13.15 | SB-3 and SB-4: the walkthrough prompt minimises while walking; the tile under the farmer is selected | done | 6f9d50f | 1183/1183 | PlotUnderFarmer (8 tests), prompt rule (3 tests); P17 8/8; P14 69/69 |
| 13.16 | Phone rotation: title, New farm and How to play follow the phone; the game is landscape | done | b2e97d1..de3c59c | 1212/1212 | OrientationPolicy (29 tests); P18 34/34 upright on the emulator; P6 P12 P13 P14 P15 P17 rerun green; five commits by area (rule, mechanism, layouts, checks, docs) |

## Phase 14 — Small moments (owner tickets SB-6 to SB-30)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 14.1 | SB-6: icons instead of words on the farm world tags | done | 7bfa6e6 | 1220/1220 | WorldTagPresenter (8 tests); P14-icons 8/8 |
| 14.2a | Charm: CharmService, charm.json (SB-17) | done | 2ea6ce8 | 1280/1280 | 17 Domain + 9 Engine + 9 content tests; a new farm is -32 until the clutter lands |
| 14.2b | Charm: starting clutter (SB-18) | done | a9cf663 | 1302/1302 | 21 new tests; new farm now -100; P14-charm 6/6 |
| 14.2c | Charm: decorations (SB-19) | done | 7385786 | 1346/1346 | 44 new tests; P14-charm 11/11 |
| 14.2d | Charm: price modifier (SB-20) | done | 2ee34ad | 1368/1368 | rounding once per line; 6 old expectations updated (new farm sells at about 0.97); P14-charm 12/12 |
| 14.2e | Charm: HUD pill and Charm sheet (SB-21) | done | df73c78 | 1380/1380 | CharmPresenter (11 tests); P14-charm 19/19 |
| 14.2f | Charm: story hooks (SB-22) | done | 88a15f0 | 1398/1398 | 18 new tests; emulator look in the 14.2g sweep |
| 14.2g | Charm: integration tests, sweep, docs (SB-23) | done | 1c7922c | 1400/1400 | journey test; 10 new controls rows (D3.26 to D3.35); P14-charm 19/19, P14-icons 8/8 |
| 14.3a | Fishing: fish.json (SB-8) | done | ecc90ea | 1423 | 14 species, rods, FishCatalog weights; fishing RNG stream |
| 14.3b | Fishing: pond target and rod (SB-9) | done | 92bf5bf | 1444 | pond target, spot reachable, rod RodLevel + tool effect, Pond card (emulator look in 14.3h) |
| 14.3c | Fishing: mini-game (SB-10) | done | c7b3006 | 1493 | FishingSession state machine, roller, reel UI (emulator look in 14.3h) |
| 14.3d | Fishing: fish items, selling, market category (SB-11) | done | a13411a | 1527 | fish items, Fish crowd, Smoked fish, saves (emulator look in 14.3h) |
| 14.3e | Fishing: tintable fish rendering (SB-12) | done | 9c2f59c | 1574 | tint slots, patterns, bucketed cache; gallery P14-fishing-00 looked at (perf rerun in 14.3h) |
| 14.3f | Fishing: legendary, Catch card, almanac (SB-13) | done | a437431 | 1605 | records, odds and pity, Catch card, Pond tab, village news and print (emulator look in 14.3h) |
| 14.3g | Fishing: rod upgrades (SB-14) | done | 80c9c55 | 1615 | rod2 and rod3 workshop recipes (workshop.recipe.rod2 and rod3 rows in 14.3h) |
| 14.3h | Fishing: audio, sweep, docs (SB-15) | done | f84bd7c | 1629 | audio, rows D3.36-51, P14-fishing 30/30, sweep 5/5, perf re-run noted, docs |
| 14.4a | Bench: sitting view (SB-25) | done | 40d9a8d | 1638 | HUD fade, camera ease to look-at, rest bar, Get up, vignette; a full bar no longer stands up; emulator look in 14.4f |
| 14.4b | Bench: farmer thoughts (SB-27) | done | ffe9041 | 1668 | 93 lines in bench-thoughts.json, ThoughtSelector, validator, thought card; emulator look in 14.4f |
| 14.4c | Bench: musical chimes (SB-26) | done | 05420be | 1684 | ChimeScale, echo, TapChime, bell-flower art (3 frames), note glyph; emulator look in 14.4f |
| 14.4d | Bench: small visitors (SB-28) | done | 576028f | 1711 | VisitorRoller, almanac note, VisitorMotion, 8 SVGs, Journal Visitors tab, Debug visitor command; emulator look in 14.4f |
| 14.4e | Bench: rested buff (SB-29) | done | 357e3fd | 1731 | RestedCharges, StaminaPresenter, save, grant at 10 s; emulator look in 14.4f |
| 14.4f | Bench: audio, parity, sweep, docs (SB-30) | done | fb00f89 | 1753 | cues, garden and village benches, rows D3.52-71 (13 tapped, 7 covered), P14-bench 45/45, P5 50/50, docs |

## Phase 14 follow-ups (owner tickets SB-31 to SB-38, logged 15 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 14.5a | Follow-up: the store counter says where fish and produce go at the weekend (SB-32) | done | a4970a5 | 1774 | StoreCounterPresenter; P14-followups 6/6 |
| 14.5b | Follow-up: fishing hint, and the tap button shown but disabled while fishing (SB-33) | done | 7a737a9 | 1774 | FishingHud presenter; button IsEnabled; P14-fishing 32/33 (a walk timer, since lengthened) |
| 14.5c | Follow-up: bench levels, a level 0 bench that can be upgraded (SB-34) | done | 2cfd37b | 1795 | bench is a building with 3 levels; P14-bench 50/50 |
| 14.5d | Follow-up: local crash capture and the investigation (SB-35) | done | 0f385d2 | 1826 | Found the StackOverflow (arrival loop, DECISIONS 136); reports written on the phone; P14-crashes 24/24 |
| 14.5e | Follow-up: Crash reports screen in the Menu (SB-36) | done | 084c08c | 1826 | Menu row and panel; sweep rows D3.72 to D3.81 |
| 14.5f | Follow-up: crash reports docs and checks (SB-37) | done | f6156e5 | 1826 | ARCHITECTURE, Appendix D, DECISIONS; Release Check-Permissions and Check-Dependencies pass |

## Phase 15 fixes (owner's play-test, 19 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 15.1 | Settings grouped into five tabs (Sound, Display, Controls, Game, Help) | done | 19c9977 | 1858 | SettingsPresenter (7 tests); the tab is kept while the screen is open; every settings.* id kept; `screen settings:<tab>` |
| 15.2 | One Settings menu for the title screen and the game | done | 8fdb5b4 | 1858 | the short quick list is gone; Pace is disabled with "Open a farm to use this" without a farm; P6, P12, P13, P14, P16, P18 scripts and sweep rows updated |
| 15.3 | The cottage bench could not be tapped | done | 544a214 | 1858 | the cottage's hit box covered it; debris, clutter, bench and order box now come after the buildings (BenchReachableTests, 18 tests) |
| 15.4 | Z-order and overlaps on the farm screen | done | 6062c90 | 1858 | first-visit hint no longer over the charm and stamina pills; charm pill 36 high; toast lowered; world tags 32 high and kept apart and out of the HUD (TagLayout, 7 tests); P14-overlap check |
| 15.5 | Z-order of every drawable: lot buildings and fence fronts join the y-sorted list | done | see git log | 1867 | DrawOrder (9 tests); hives over the greenhouse; wall print after the cottage; P15-zorder 45/45 (30 lot photos, buildings at 3 levels, decor, fences, bench) |
| 15.6 | The baked-in props that buildings cut off (skep, shed barrel, coop board, cottage crates) become sorted sprites | done | see git log | 1869 | Extract-MapProps.js; BakedMapPropTests (2); P15-zorder 78/78 with a photo of every pair; stale decoration photos replaced |

## Phase 16 - The walkthrough teaches the whole game (owner request, 19 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 16.1 | Domain: a step can belong to screens and grant goods; 21 new signals | done | 86f1695 | 1901 | TutorialGrants (once per step, steps passed too), screens list, validator checks grants |
| 16.2 | Engine: sitting, decor, the store, upgrades, fishing and the market count as lessons; grants and toast | done | f150726 | 1915 | TutorialFrom maps 14 more events; BuildingBooked and StallStocked events; TutorialSignalTests |
| 16.3 | The practice farm starts on a Friday and has the pond, decor spots and a first-level bench | done | 166d017 | 1919 | NewGameOptions.StartDate; first step grants at the start |
| 16.4 | The coach shows on every screen a step names; the village is open on the practice farm | done | 17ea377 | 1928 | GameScreen.FocusRect (scroll and scale aware, trailing *), positions right and bottomright, world camera, ShowsOn (tested) |
| 16.5 | The new 52-step tutorial.json and its tests | done | dae99a2 | 1939 | content tests (order, grants, screens, skip-ahead guard); an engine test plays every step through real commands on a practice farm with a world |
| 16.6 | Emulator: P14 rewritten to play the whole walkthrough with real taps | done | see git log | 1939 | P14 113/113; cards moved (bottom on the counter, right on the growth card, top on Head home) after looking at the screenshots; P13 and P6 rerun |
| 16.7 | Docs | done | see git log | 1939 | Appendix D row, DECISIONS 144 to 150, this table |

## Phase 17 - Tutorial fixes and a richer character creator (owner play-test, 19 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 17.1 | The walkthrough remembers what was done early (no soft lock); Skip step | done | a6a1cb7 | 1960 | tutorial.seen flags, steps passed with their goods, view signals never jump (TutorialSeenTests 16, engine tests) |
| 17.2 | Zoom: + at the limit counts; a pinch reports once | done | 306fa31 | 1967 | PinchZoomTracker (7 tests) |
| 17.3 | A smaller card with minimise, Skip step, Skip tutorial asking twice; Get up lit | done | 1b4ebf3 | 1968 | pill follows the steps, veil off while minimised |
| 17.4 | Emulator check for the card (P17) and shorter texts | done | aadad10 | 1969 | P17 36/36 including playing the plot job ahead of its lessons; the card never covers the store, counter, upgrades or market controls |
| 17.5 and 17.6 | Finish is the last Next button; every piece can be recoloured | done | a1dbdd0 | 1987 | ColourSwap and FarmerColours (Rendering, 15 tests), look colours through engine and saves |
| 17.7 | Sixteen new pieces of clothing and held items; tiles scroll sideways | done | see git log | 1987 | scripts/art/gen-farmer-pieces.js; P15 40/40; upright (P18 36/36) checked by eye: the swatch row fits and the tiles take two rows |
| 17.8 | Checks and docs | done | see git log | 1987 | P14 113/113, P15 40/40, P17 36/36, P18 36/36, P6 66/66, P9 42/42 on the emulator; D, E, DECISIONS 151 to 155; controls.json rows D3.82 to D3.85 |

## Phase 18 - Tutorial flow fixes (owner play-test, 20 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 18.1 | The shop and upgrade steps split into one press each, with back-button steps; one ring at a time; minimise flag; a pill that takes the player back; fishing and market explained; farm overscroll 300 | done | see git log | 2010 | 58 steps; engine playthrough and content tests updated; P14 126/126, P17 52/52, P15 40/40 (zorder 78/78), P18 36/36, P6 66/66, P9 42/42 on the emulator; screenshots looked at |

## Phase 19 - Spring holidays at Grandpa's (the tutorial as a conversation, owner request 20 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 19.1 | Spec and decisions: OWN G29 to G33, A.1 #35, Appendix C C1b and the seven-page intro, D3 coach row, E assets, DECISIONS 162 to 167 | done | see git log | - | docs only |
| 19.2 | Domain: a step has a speaker (grandpa, child, narration) and an optional child reply; {name} token; the step info carries them | done | see git log | 2021 | TutorialSpeakers, validator rules (reply at most 90, message plus reply at most 280, Grandpa steps only), 11 new tests |
| 19.3 | Engine: the child (FarmerIsChild) and Grandpa (CompanionFollower: walks the child's trail, waits within 44 units, sits beside them on the bench), practice farm only | done | see git log | 2030 | 9 tests (follows, never cuts a corner, sits and gets up, deterministic, practice farm only); follower lives in Engine/Companions because it holds the trail |
| 19.4 | Art: Grandpa's short grey hair, moustache and walking stick, and portraits/grandpa.svg, authored by gen-farmer-pieces.js and registered in the manifest | done | see git log | 2030 | asset counts 404 to 408 svgs (411 entries); item_stick has a colour rule; portrait checked by eye |
| 19.5 | App: the card has a speaker row (portrait and name, narration in italics) and the child's reply; the child is drawn at 0.75 size and Grandpa beside them on the practice farm | done | see git log | 2030 | CoachOverlay.ShowSpeaker, DollLayers.Grandpa, FarmDrawable.DrawGrandpa; AutomationIds tutorial.speaker, tutorial.portrait, tutorial.reply, tutorial.reply.portrait; no Grandpa voice (the card is not spoken); checked on the emulator in 19.8 |
| 19.6 | Content: all 58 steps rewritten as the holiday conversation (Grandpa speaks, 12 child replies, narration opens, goodbye ends); cheers reworded | done | see git log | 2032 | tutorial.json text only; tests: conversation proportions, goodbye ending, last button Say goodbye; DECISIONS 168 to 170 |
| 19.7 | The bridge: two storybook pages (the end of the holidays, Twenty-five years later), a Grandpa line on the lease-listing page, one thought of Grandpa in the arrival scene | done | see git log | 2034 | IntroScreen has 7 pages with two new code-drawn pictures (Lane, Skyline); P9 intro checks updated; pictures checked on the emulator in 19.8 |
| 19.8 | Emulator check (P19) and docs | done | see git log | 2034 | P19 22/22, P14 126/126, P9 45/45, P17 52/52, P6 66/66, P15-zorder 78/78 on the emulator; screenshots looked at (card with portrait, reply, child small with Grandpa beside, bench, both new storybook pages); portrait crop fixed after the first run; P14, P9, P6 follow the new words and the two-line arrival scene; GAME_DESIGN and NAMING_REGISTER updated |

## Phase 20 - Play-test fixes after Grandpa's holidays (owner, 20 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 20.7 | The big figure on the creator card follows the Woman / Man / Non-binary toggle (it kept the old face: the repaint request was lost; DollView now repaints again after the pass) | done | see git log | 2034 | P20 4/4: a screenshot fingerprint of the figure's face differs for each choice and returns on going back; reproduced and checked on the emulator |
| 20.2 | Creator: names, farm name and pace first (Classic to begin with), then the farmer with Begin on the last category; the farm name is built from the player name and Suggest uses it | done | see git log | 2041 | FarmNaming (Domain, 7 tests); newfarm.next added, newfarm.begin and changelook2 gone; P20 12/12, P15 44/44, P18 38/38, P6 67/67, P9 45/45, P19 22/22 on the emulator; DECISIONS 171 to 173; SPEC G34 to G39 |
| 20.3 | The coach card moves to the free side when it would cover the lit control (CardPlacement in Rendering, applied in CoachOverlay for steps that point at controls) | done | see git log | 2048 | 7 CardPlacement tests; Card-Clear helper and 21 new checks in P14; P14 147/147, P17 52/52 on the emulator; counter Sell all and the map Go button looked at; DECISIONS 174 |
| 20.4 | Fishing: the Land the fish step lights the bar with the green zone and the Hold button together (lightAll, the one exception to one highlight at a time) | done | see git log | 2061 | LightAll in the step model, validator, step info and the card; 5 tests; P20 checks both rings and the card clear of them; the bar only appears once reeling starts |
| 20.5 | Leaving the farm: opening the map puts the farmer at the road edge (LeaveFarm), the camera follows them back, the map token starts on the farm (a half-finished token walk is cancelled) | done | see git log | 2061 | LeaveFarm (7 tests) and FishingSession.Abandon (1 test); debug command where; P20 checks the position (1180, 640) and the token; P7 51/51 |
| 20.6 | The practice skips the Good morning screen on the last step, so Grandpa's goodbye shows alone | done | see git log | 2061 | ScreenHost.Go; P14 checks it |
| 20.8 | Emulator checks and docs | done | see git log | 2061 | P20 24/24, P14 147/147, P17 52/52, P19 22/22, P15 44/44, P18 38/38, P6 67/67, P9 45/45, P7 51/51, P15-zorder 78/78 on the emulator; screenshots looked at; SPEC G34 to G39, D map and coach rows, DECISIONS 171 to 176 |

## Phase 22 - Play-test fixes: debug button, empty seed shelf, fair crowd, Field guide wiki (owner, 29 Nov)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 22.1 | Debug menu: a 🐞 HUD button and Settings → Game row open a Debug panel that sends existing debug commands (Debug builds only) | done | see git log | 2069 | DebugPanel.cs is all `#if DEBUG`; HUD obstacle box grows in Debug; DECISIONS 179; checked on the emulator in 22.7 |
| 22.2 | The Buy tab explains an empty or short seed shelf (StoreCatalog.SeedNote, GameSession.ShelfNote, counter.seednote with a How the store works button) | done | see git log | 2075 | 5 Domain and 1 Engine test; B9 and D store counter row; DECISIONS 180 |
| 22.3 | The crowd only wants what the player can sell (MarketAvailability, RollPreference over the available kinds, fixed in the night in flags) | done | see git log | 2090 | 12 Domain and 3 Engine tests; B10 step 1, SPEC G40 to G43; DECISIONS 181 |
| 22.4 | Field guide content: FieldGuide.Build (135 pages in 8 sections from the content files), content/guide.json (14 articles, notes), GuideText links, GuideBook search, FieldGuideValidator | done | see git log | 2122 | 6 GuideText, 18 FieldGuide, 8 validator tests; B11 wicker corrected; DECISIONS 182 |
| 22.5 | Field guide history: GuideHistory (Back, Forward, Visit clears forward, at most 50 pages, Restart) | done | see git log | 2128 | 6 Rendering tests |
| 22.6 | Field guide screen: search, collapsible iconed sections, pages with fact box, linked text and See also, Back/Forward and Android Back; entry points renamed Field guide; market crowd ? and store note link in | done | see git log | 2129 | GameSession.FieldGuide, UiProbe reads formatted labels; D tip card and Field guide rows, GAME_DESIGN; DECISIONS 183; checked on the emulator in 22.7 |
| 22.7 | Emulator checks and docs; from the screenshots: the contents became an accordion with a Welcome page, a linked page's row scrolls into view, search results start at the top, ‹ leaves at once; store goods sit under the seed note, the crowd pill is centred | done | see git log | 2130 | P22 33/33 (new), P13 32/32, P18 38/38, P14 147/147, P6 67/67, P9 45/45, P15-zorder 78/78, P20 24/24, P7 51/51 on the emulator; screenshots looked at (Debug menu, summer shelf, crowd line, welcome, sunflower, wicker search, link); Release build has no DebugPanel, farm.hud.debug or settings.debug; P13, P14, P18 follow the closed sections; DECISIONS 184 |
| 22.8 | Owner change: the logo reads SimBlossom (capital B) in the design artifact and assets/brand/logo.svg | done | see git log | 2130 | design/updates/2026-11-30 (README, AndTitle, AssetsBrand); manifest blob and sha256 updated; title screen looked at on the emulator (P22-logo-title); DECISIONS 185 |
| 22.9 | Owner change: the name reads SimBlossom in the app (label, finale, backup, crash reports, save errors, version line), the README title and the design canvas | done | see git log | 2130 | save-error test changed first (red, then green); APK label SimBlossom (aapt2); settings.version "SimBlossom 0.1.0" on the emulator (P22-rename-settings); P14-crashes 24/24 with the new share file name; DECISIONS 186 |
| 22.10 | Owner report: Visual Studio would not start Simblossom.App ("needs to be deployed"); the solution now marks the app for Deploy in every configuration | done | see git log | 2130 | Simblossom.sln gains Deploy.0 for Simblossom.App (Debug/Release x Any CPU/x64/x86); build green, tests green; DECISIONS 187 |

## Phase 23 - 0.2.0, the kitchen update (owner, 7 Dec)
| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 23.0 | Test window beside the emulator | done | 9eaafd1 | 2130/2130 | Invoke-Tests.ps1; P22 33/33 through the window |
| 23.1 | Save schema 2: `SaveData.CurrentSchemaVersion = 2`, `SaveMigration_1_to_2`, registered where the app builds `SaveRepository`. Later steps extend it. | done | b3dbd5a | 2134/2134 | SaveMigrations.All; the v1 fixture loads through the upgrade |
| 23.2 | Either/or ingredients in the recipe system; one Pickles recipe. | done | c1ee502 | 2140/2140 | RecipeDef.Choices |
| 23.3 | Kitchen state and rules (B24): levels, learned dishes, where ingredients come from, batches, quality, satchel-first output; Farmhouse Lv4 gives Lv2. | done | 2814347 | 2162/2162 | KitchenService, kitchen.json |
| 23.4 | Content: the 23 dishes, `kitchen.json`, bread moved to the kitchen, Smoked fish at Lv4, Farmhouse Lv4 text, Mill Lv4 "Mill & millstones" with instant flour. | done | 347218b | 2177/2177 | 23 dishes; instantFromLevel |
| 23.5 | Kitchen Lv3–5 construction on the Farmhouse page. | done | da8bb3d | 2182/2182 | kitchen building; Farmhouse page row (emulator check with 23.6) |
| 23.6 | Kitchen screen and the cottage card's Cook button. | done | 6cb8b27 | 2193/2193 | KitchenScreen; P23 13/13, P8 48/48 on the emulator; screenshots looked at |
| 23.7 | The `requests` random stream. | done | ab29681 | 2193/2193 | RngStreams.Requests |
| 23.8 | The starter chain (B25) and the Journal Requests tab. | done | 5112c0c | 2205/2205 | KitchenRequestTests; kitchen and journal Requests tabs |
| 23.9 | Weekly requests (B25). | done | cae53d6 | 2217/2217 | weekly requests; mushroom fry; P23-kitchen 20/20 |
| 23.10 | The Old Inn (building id `inn`, `inn.json`), its restoration and the village map. | done | f292165 | 2228/2228 | InnTests; P23-inn 4/4 |
| 23.11 | The Chef (C1). | done | be4c66d | 2240/2240 | ChefTests; P23-inn 6/6 |
| 23.12 | The Inn board and the Tasting menu (B26). | done | cac1b38 | 2260/2260 | Inn board and Tasting menu; P23-inn 12/12 |
| 23.13 | Stars, the Cookbook and the new story predicates (C11). | done | 07657cf | 2271/2271 | Cookbook and story conditions; P23-inn 14/14 |
| 23.14 | Farm map extension: 2280 × 700, camera, tiles, overview, nav grid. | done | 4836b7b | 2278/2278 | Farm 2280 wide with river; P23-land 3/3 |
| 23.15 | River, footbridge and its note (B27). | done | de569c3 | 2285/2285 | Footbridge and its note; P23-land 6/6 |
| 23.16 | The four parcels (B27). | done | 124fd8a | 2294/2294 | Four parcels with their gates; P23-land 8/8 |
| 23.17 | Sprinklers (B28). | done | 98b4007 | 2307/2307 | sprinklers; P23-sprinkler 4/4 |
| 23.18 | The full migration and its tests (B29). | done | 7b672c6 | 2319/2320 | old saves upgrade; owner export checked locally |
| 23.19 | Morning summary rows, tip cards, Field guide pages, the three cooking steps of the walkthrough, and the new sounds. | done | 9707d4c | 2331/2332 | tips, guide, cooking lesson, sounds; P14 151/151 |
| 23.20 | Off-season produce on the store's Buy tab (B9). | done | c1cba8d | 2334/2335 | off-season produce; P23-produce 3/3 |
| 23.21 | Tuning, data: move every number written in C# into content; the tuning layer (limits, dials, phone-wide storage) over the loaded content, including season length (B30). | done | 1aedd33 | 2368/2369 | tuning layer, game-rules.json, season length |
| 23.22 | Tuning, screens: the Tuning tab and "Every number" (B30). | done | 09d3b45 | 2381/2382 | Tuning tab and Every number; P23-tuning 10/10 |
| 23.23 | `Version.props` 0.2.0 / code 3 (only if nothing is unfinished); docs; the PROGRESS summary; UI checks (`scripts/ui/checks/P23-kitchen.ps1`) and screenshots `docs/overnight/screens/P23-*.png`. | done | 5082644 | 2381/2382 | 0.2.0 / code 3; all UI scripts pass; memory, settings and check-script fixes (DECISIONS 219-221) |

## Phase 24 - The building perks that were promised and not built (owner, 8 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 24.1 | Kitchen garden compost, harvest supper. | done | 0bc4b43 | 2390/2391 | |
| 24.2 | Store chat bonus, co-op sign, co-op hall. | done | d2979d9 | 2399/2400 | |
| 24.3 | Café orders (levels 3 to 5). | done | b60d401 | 2408/2409 | |
| 24.4 | Flour wagon. | done | b2b9b66 | 2412/2413 | |
| 24.5 | Neighbours' produce at the stall. | done | 70a93f1 | 2418/2419 | |
| 24.6 | Emulator checks and the depot card. | done | df99e2c | 2418/2419 | P24-perks 9/9 (DECISIONS 223-228) |
| 25.1 | The delivery driver moves to the depot. | done | this commit | 2421/2422 | P25-driver 4/4 (DECISIONS 229) |
| 25.2 | The neighbouring grower spends weekdays at the mill. | done | this commit | 2424/2425 | P25-driver 6/6 (DECISIONS 230) |

## Phase 26 - The farm screen: soft edges, tools only when useful, one action button (owner, 8 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 26.1 | Trees round the farm; the farmer stops short of them. | done | e21deb1 | | |
| 26.2 | One green button; the tool dock only on a plot. | done | 06dfeda | | |
| 26.3 | Bushes over the top seam, UI check scripts, docs. | done | this commit | 2452/2453 | P26-farm-hud 13/13 (DECISIONS 231-234) |

## Phase 27 - Real instruments, a new soundtrack, assets from Play (owner, 8 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 27.0 | Spec, MeltySynth and Play delivery packages, SoundFont. | done | d143bf4 | 2452/2453 | DECISIONS 235-238 |
| 27.1 | Play asset pack and download screen. | done | e7d52e5 | 2477/2478 | Bundle install on the emulator: download screen, then title; second launch skips it (DECISIONS 239-240) |
| 27.2 | Pluggable music voices. | done | fb1512f | 2482/2483 | BLOCKERS: Check-Dependencies and AndroidX SQLite |
| 27.3 | MeltySynth on the music bus. | done | 0252b34 | 2491/2492 | Real-SoundFont tests |
| 27.4 | The app loads the SoundFont. | done | 031e5e3 | 2492/2493 | Emulator: loads in 1.2 s |
| 27.5 | Score notation and humanising. | done | 20b0787 | 2523/2524 |  |
| 27.6 | Seasonal farm music. | done | 18b6043 | 2527/2528 |  |
| 27.7 | Farm Spring and the preview renderer. | done | e36508d | 2533/2534 | The owner approved the preview |
| 27.8 | The other eight pieces. | done | 9cdcf93 | 2608/2609 | Previews sent to the owner |
| 27.9 | Tonal sound effects on samples. | done | 794db6b | 2661/2662 |  |
| 27.E | Emulator check and docs. | done | bf8bbd7 | 2661/2662 | Emulator 15/15; Release bundle loads the SoundFont; memory over budget (BLOCKERS) |

## Phase 28 - Measuring performance (owner, 8 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 28.1 | BenchmarkDotNet benchmarks on the PC. | done | ea30ef3 | 2670/2671 |  |
| 28.2 | Debug builds record timings and write a report. | done | be59061 | 2671/2672 | Report checks 13/13 on the emulator |
| 28.E | Emulator check, first results. | done | e0274e4 | 2671/2672 | Before numbers recorded; release start-up not timed |

## Phase 29 - Border baked into the ground, never lose a catch (owner, 8 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 29.1 | A waiting catch is kept by default. | done | eaf8717 | 2680/2681 | Emulator check in 29.E |
| 29.2 | Deeper southern border; the farmer stops above the trees. | done | 8d4763a | 2685/2686 | Look checked in 29.E |
| 29.3 | Ground and border trees baked into tiles. | done | 50b3f58 | 2691/2692 | Look and timings checked in 29.E |
| 29.E | Emulator check and timings. | done | 38299f8 | 2691/2692 | UI checks 11/11; frame 14.6 to 3.9 ms |
| 29.4 | With a full satchel the catch card stays; the waiting fish is saved. | done | 46ba17f | 2694/2695 | UI checks 16/16 |
| 29.5 | Fix: the ground could stay half painted on an untouched farm. | done | ba97652 | 2694/2695 | Seen and re-checked on a release build |
| 29.6 | End-to-end memory and processor measurement of a Release build. | done | eaa1167 | 2694/2695 | Release build measured end to end; results in PERFORMANCE.md |
| 29.7 | Fix: switched-off sound cost more than sound on. | done | afb8bbe | 2695/2696 | Muted release build: audio thread 8-9% to 6%, audio service 7-8% to 2% |
| 29.8 | Performance findings written up for another developer. | done | (pending) | 2695/2696 | docs/performance/FINDINGS.md |

## Phase 31 - Owner play-test feedback: fixes (owner, 9 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 31.1 | Building view: card refreshes, built lots drawn on the map; farm lot card refreshes. | done | (see git log) | 2907/2908 | UI check in 31.E |
| 31.2 | Shop button in the shopkeeper chat; the dialogue stays as it was after the shop closes. | done | (see git log) | 2913/2914 | UI check in 31.E |
| 31.3 | Sell works like buying: a list, a basket, a total, Sell for N; shed stock greyed out. | done | (see git log) | 2940/2941 | UI check in 31.E |
| 31.4 | Crop bars: vertical, in world space beside each plant, only while the farmer is inside the field. | done | (see git log) | 2947/2948 | Look checked in 31.E |
| 31.5 | Clutter and debris: used from 28 units away, bigger tap targets, walk stops on reaching. | done | (see git log) | 2954/2955 | UI check in 31.E |
| 31.6 | Tidy sheet: Show/Hide the clutter rings clutter and empty decor spots on the farm. | done | (see git log) | 2959/2960 | Look checked in 31.E |
| 31.7 | Action button replaces the cards' text buttons: the card tasks (Sleep, Cook, Upgrades, Eggs, Details, Sit, Move, Put away and the rest) are the big button's current task, the others small icons round it. | done | (see git log) | 2983/2984 | Look checked in 31.E |
| 31.E | Emulator check of Phase 31: every fix and the action button looked at on the emulator; older scripts brought up to date; tutorial ring fixed for card tasks. | done | (see git log) | 3053/3054 | `P31-hud` 12/12, `P30-buildview` 16/16, `P7` 59/59, `P14-charm` 21/21, `P5` 51/51, `P6`, `P26`, `P14-*`, `P23-*` re-run. Found and fixed a crash in the Sell tab (DECISIONS 304) |

## Phase 32 - Walkable forest, quarry and iron mine (owner, 9 Dec)

| Step | What | Status | Commit | Tests | Notes |
|---|---|---|---|---|---|
| 32.1 | Axe and pickaxe: bought once, needed for timber and for stone and iron. | done | (see git log) | 3053/3054 | Saves: optional, old saves load with neither |
| 32.2 | The Foreman (resident, voice, portrait) and his tool shop from the chat. | done | (see git log) | 3053/3054 | Portrait authored (BLOCKERS) |
| 32.3 | Play spaces: state, saved positions, Enter and Leave, one walking world each. | done | (see git log) | 3053/3054 | `spaces.json`; old saves start on the farm |
| 32.4 | Trees, rocks and ore: tap to walk and swing; spent when the day's stock is gone. | done | (see git log) | 3053/3054 | The stock is the place's (DECISIONS 299) |
| 32.5 | The walking screen: the farm's canvas on a forest, quarry or mine ground; half-crescent cliff; the round action button says Chop, Mine or Leave. | done | (see git log) | 3053/3054 | Ground and cliff drawn in code; ore and two icons authored |
| 32.6 | Village map: Enter on the place cards; gather tags and the map bench removed; saved inside a place opens inside it. | done | (see git log) | 3053/3054 | Needs the owner's yes on the bench (DECISIONS 301) |
| 32.E | Emulator check of Phase 32: `P32-spaces` 36/36, `P14-walkthrough` 152/152, `P6-shell`. Found and fixed Leave recursing through Back. | done | (see git log) | 3053/3054 | docs/overnight/ui-checks-P32.json |
| Mines | The approved quarry and iron mine art in the game; stone and iron icons; mines open zoomed out. | done | (see git log) | 3071/3072 | `P32-spaces` 36/36; copper and gold stay designs |

## Unfinished
_None._
