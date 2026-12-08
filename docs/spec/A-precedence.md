# Appendix A — What wins: v2 spec vs approved design vs owner decisions

This appendix settles every place where the three sources disagree. When you (Claude Code) are unsure what to build, look here first.

**Sources**
- **V2** = `docs/reference/Countryside_Farming_Game_Technical_Specification_v2.md` (the original spec).
- **DES** = the approved design ("Simblossom — UI & Assets"), exported to `design/exports/*.html` and extracted to `assets/` + `design/layout/*.json`.
- **OWN** = the owner's answers of 10 Nov 2026 and later rounds (recorded in SPEC §6.2). The latest round wins; the 7 Dec 2026 round covers the 0.2.0 update.

**Precedence order (highest first)**
1. OWN answers.
2. This spec set (`docs/spec/*`), which applies OWN and fills gaps.
3. DES for anything visual, any screen, any control, any number shown on a screen, the cast and the chapter labels.
4. V2 for product principles, story arc, architecture, testing, conventions.
5. If none of the above covers it: pick the option that keeps the build green, keeps saves loading, matches the Hedgerow Tales look, and is easiest to change later. Write one line in `docs/overnight/DECISIONS.md`.

## A.1 Topic-by-topic ruling

| # | Topic | V2 says | DES says | Ruling (what you build) |
|---|---|---|---|---|
| 1 | Product principles (V2 §1.1) | Offline, no ads/IAP, no timers, player ends the day, nothing destroyed by breaks, local saves, minimal dependencies | Same spirit ("no clocks, no timers, no deadline") | **V2 wins, with one change:** a stamina system now exists (OWN D16). It is never a punishment: resting on a bench refills it in seconds and sleeping refills it fully. |
| 2 | Name (V2 §2) | Untitled until trademark review | "Simblossom" logo, icon, brand page | **Simblossom.** Solution `Simblossom.sln`, namespaces `Simblossom.*`, app id `com.devcrafthouse.simblossom`, display name "Simblossom". Residents keep role labels as names (Shopkeeper, Café owner…), so no proper names need clearing. Keep V2's naming policy for any future proper names (`docs/NAMING_REGISTER.md`). |
| 3 | Art style (V2 §3, §3.3, §21) | Procedural voxel | Hedgerow Tales storybook: ink outlines, wobble, muted meadow palette, thatch and timber | **DES wins.** Voxel is dropped entirely. |
| 4 | Rendering (V2 §3.1, §12) | 2.5D voxel projection of block models | Pre-drawn 1480×700 farm map with sprites placed at anchor points, y-sorted | **DES wins.** Our own SVG-subset renderer on MAUI `GraphicsView` / `Microsoft.Maui.Graphics`, bitmaps cached per zoom step (OWN B7). See SPEC §3.4. |
| 5 | Camera (V2 §3.2) | Fixed, pan, zoom, follow, recenter | Drag pan with overscroll, 5 zoom steps [0.5, 0.65, 0.8, 1, 1.25], overview map | **DES wins** for controls. Also: camera gently follows the character only while it walks off-screen; "Recenter" is the overview-map tap. No rotation. |
| 6 | Platforms (V2 header, §13, §25.2) | Android + Windows | Android landscape 915×412 | **Android only** this build (OWN A5, E21). Keep the code free of Android assumptions outside `Platforms/Android` so desktop can be added later. No Windows target in the csproj. |
| 7 | Player character (V2 §13, §21.3) | WASD/tap movement, 4-direction walk cycles | No farmer on the farm screen; paper-doll farmer in New farm/Wardrobe | **OWN A4:** a visible farmer walks. Tapping any world object makes the farmer path-find there first; the card, screen or action happens on arrival. HUD buttons act immediately. The farmer is drawn from the paper-doll layers (front view); walking is animated in code (bob, flip, dust). No WASD. **OWN Q2 (11 Nov):** every object blocks walking (buildings, fences of every level including the hedgerow, trees, rocks, stumps, props, the pond); walking over fields and crops is fine. Each field gets one gate. The art has one on the front-left edge at fence levels 3–5; levels 1–2 get an authored gate in the same spot (B6). |
| 8 | Story arc (V2 §4) | Prologue city sequence, Chapters 1–5, finale, two endings, fair twist | Journal shows "Prologue · Arrival", "Chapter 2 · A Small Routine", "Chapter 3" sealed; order slips with clues | **Whole arc in scope (OWN A2).** Chapter labels: Prologue · Arrival, Chapter 1 · Bare Ground, Chapter 2 · A Small Routine, Chapter 3 · More Than One Farm, Chapter 4 · The Supply Line, Chapter 5 · The Other Side of the Ledger, Finale · A Different Kind of Success. Full text in Appendix C. |
| 9 | Opening (V2 §4.5 Prologue) | Interactive commute/office/notice/room | Bus stop "where the prologue starts"; "stepped off the bus with a key and a letter" | **OWN C11:** a short non-interactive storybook intro ("The Last Commute", 5 pages, skippable) describing the city, then the player starts at the farm. |
| 10 | Cast (V2 §4.4) | Shopkeeper, Carpenter, Market Organizer, Naturalist, Former Coworker, Regional Buyer, residents | Shopkeeper, Café owner, School cook, Care worker, Delivery driver (ex-distributor), Neighbouring grower, Market regular | **DES cast (OWN C12).** Mapping: Carpenter → Shopkeeper does building work ("Ask the shopkeeper"). Market Organizer → market tips come from the Market regular and tutorial cards. Naturalist → Neighbouring grower teaches soil and compost (Ch3). Former Coworker → the Delivery driver worked at the same distributor. Regional Buyer → the pooled order slips. |
| 11 | Time (V2 §5.1) | Player-controlled days; visual day cycle during play | No clocks; golden-hour scene at end of day | Day ends only when the player sleeps. **No day/night tint during play** (DES rule "no clocks"). Golden hour appears on End of day and the finale. |
| 12 | Calendar | Mon–Fri wholesaler, weekend market | 28-day seasons, Spring → Summer on Day 29, Day 12 is a Thursday, market Sat + Sun | 4 seasons × 28 days (OWN D18). Day 1 of every season is a Sunday. Store buys produce Mon–Fri; market opens Sat and Sun. |
| 13 | Crop numbers (V2 §6.2) | Turnip 3/20/8, Carrot 5/15/15, Tomato 7/30/22, Pumpkin 10/35/65, Corn 8/25/24 | Turnip 5/20/11, Carrot 6/20/15, Tomato 10/25/18, Pumpkin 13/30/60, Corn 12/25/22 | **DES numbers.** Full table in Appendix B §B3. |
| 14 | Growth stages (V2 §21.2) | Seed, early, mid, mature, ready, icon | Sown, Sprout, Young, Growing, Ready + produce icon | **DES** (5 stages, index 0–4). |
| 15 | Water (V2 §6.5) | 0–100, tool tier adds a known amount | Water fills to 100; farm card says "watered / needs water"; Pace Relaxed/Classic | Water 0–100, watering fills to 100, nightly drain 50. "Watered" = water ≥ the crop's daily need. Pace setting decides what happens when dry. Appendix B §B4. |
| 16 | Wholesaler (V2 §7.1) | Separate wholesaler, daily demand, price range | General store "Store counter" Sell tab, Sell all per stack | **DES (OWN D17):** sell at the store counter Mon–Fri, no daily limit, fixed wholesale price per crop × quality. |
| 17 | Market (V2 §7.2) | Choose display, preferences, presentation, recap | Stall spaces, Low/Fair/High prices, "crowd wants fruit today", Open the stall → results, unsold to shed, chat with the regular | **DES**, with the simulation in Appendix B §B10. **OWN Q4 (11 Nov):** before the results, a ~30 s animated market scene plays (visitors walk up and buy), with a Skip button. |
| 18 | Upgrades (V2 §8) | 11 lines, 2–4 tiers | Farmhouse 10 levels; Storage, Greenhouse, Market stall, Chicken coop, General store, Café, Workshop, Mill, Co-op depot, Bus stop 5 levels; field fences 5 levels; tools via Workshop | **DES.** V2-only items: Seed satchel → satchel upgrades at the workshop; Compost bin → "Compost bay" farm item; Sprinkler → dropped in the first build, **back from 0.2.0** (OWN, 7 Dec 2026; B28), alongside the farmhand at Farmhouse Lv7; Delivery cart → co-op depot levels. Costs: Appendix B §B17 (DES costs were placeholders). |
| 19 | Animals, crafting (V2 §9) | Phase 7, optional | Coop, eggs, hutch, beehives, orchard, workshop, mill | **In scope (OWN A3).** |
| 20 | Farmhouse Lv10 | — | "Plantation house" | **Renamed "Country estate"** (OWN B9). Asset file already renamed. |
| 21 | Farmhouse Lv2 / Lv3 text | — | "Sleeping restores more energy" / "Saves the day" | Lv2: "A proper roof, a chimney and a porch step. Max stamina +10." Lv3: "Moved into the cottage: fresh thatch and a real bed. Max stamina +10." Saving is automatic at every level. |
| 22 | Languages | — | Settings lists English, Afrikaans, Nederlands, Español | **English only (OWN C14).** Hide the Language row. Keep all player-facing text in `.resx` so translations can be added later. |
| 23 | Audio (V2 §25.7) | Small platform abstraction, no package | Music + SFX switches | Procedural audio ported from PopBlocks (OWN E23), then **real instruments (owner, 8 Dec): `MeltySynth` and the GeneralUser GS SoundFont for music and tonal effects**; the procedural synthesiser stays for the rest and as the fallback. SPEC §3.9. |
| 24 | Saving (V2 §15) | Versioned JSON, temp-then-replace, backup | Sleeping saves; Save & quit; Back up / Restore | V2 rules + DES buttons. Backup uses the MAUI share sheet; restore uses the MAUI file picker (OWN E24). **Three save slots (OWN Q1, 11 Nov):** the title screen shows three slot cards (farm name, chapter, season/day, or "Empty"). Tap a filled slot to continue, an empty one to start a new farm. Deleting a farm needs a confirm and keeps a backup file. |
| 25 | Screens (V2 §17) | 13 screens | 22 screens + guide | **DES 22 screens**, plus the screens DES does not draw but the story needs (Intro storybook, Resident chat, Contract offer, Finale choice, Ending + credits, Bench rest, Order box). Build these in the same visual language. Appendix D. |
| 26 | Accessibility (V2 §18) | Text size, high contrast, colour not alone, reduced effects, volumes, remap, touch targets | Large text, Reduced effects, Haptics, Left-handed, Strong outlines; ≥48 px targets; state in words | Union of both, minus desktop remapping (no desktop). Strong outlines doubles as high contrast. Separate Music and SFX switches **plus** volume sliders in the same Settings group. |
| 27 | Testing (V2 §19) | Unit, rendering, integration, manual | — | V2 + **TDD for all mechanics** + emulator UI sweep of every control (OWN E20). |
| 28 | Roadmap (V2 §20), DoD (V2 §23) | Phases 0–7 | — | Replaced by SPEC §5 phases and gates. |
| 29 | Storyboard (V2 §22) | 16 voxel panels | — | Replaced by the intro storybook pages (Appendix C §C2) and the ending scene. |
| 30 | Palette (V2 §21.5) | Voxel palette | Hedgerow Tales palette + Simblossom brand colours | **DES.** SPEC §3.6. |
| 31 | Village life | Villagers with routines | Static portraits, village map with buildings | Residents do not walk around the world. Each has a weekly schedule of where they can be found (Appendix C §C1). |
| 32 | Weather icons | Forecast visible | Sunny, Cloudy, Rain icons only | Three weather types. "Hot" is a flag on sunny Summer days shown in words ("Sunny · hot"). Winter rain is still called rain. |
| 33 | Debris / materials | — | Iron, timber, wicker, stone, paint "from clearing land or the store"; rocks/stumps "clear later" | Materials system in Appendix B §B11. |
| 34 | Dig up | — | Two-tap confirm (button turns gold) | **DES.** Digging up returns nothing except 1 crop scrap (for compost). |
| 35 | Tutorial story frame | A practice farm of numbered lessons | — | **OWN G29–G33:** the practice farm is the player as a child on Grandpa's farm in the spring holidays, taught by Grandpa in conversation; it ends with the child going back to school, "Twenty-five years later", then the intro storybook. Memory only: the adult story and the lease are unchanged. Overrides V2 §4.2 only for "no family connection": the land is still earned. Appendix C §C1b. |

## A.2 V2 sections that no longer apply
V2 §3.1 (voxel meaning), §12 (voxel renderer, projection code, voxel model data), §13 Windows bullets, §21 (art atlas), §22 (storyboard), §25 (open decisions — all resolved), and the Windows platform in §10/§11. Everything else in V2 still applies unless the table above overrides it.

## A.3 Things DES shows that are placeholders in DES and are now defined here
- All "[cost]" and "[materials]" upgrade costs → Appendix B §B17.
- Prices, quantities, coins and hearts shown on design screens are example states (the design shows Day 12 with 1,240 coins). Starting values → Appendix B §B1.
- "Costs on the upgrade screen are placeholders" (DES guide note) → replaced by §B17.
