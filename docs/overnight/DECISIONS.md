# Decisions made without the owner (one line each)

| # | Step | Decision | Why |
|---|---|---|---|
| 1 | P0.4 | Computer use not granted → every UI check runs through adb; system dialogs adb can't show go to the morning checklist. | Spec §3.13: computer use is optional. |
| 2 | P0.5 | Commit trailer is `Co-Authored-By: Claude <noreply@anthropic.com>` as written in SPEC §5.0. | Repo instructions win over the tool default. |
| 3 | P0 | End check for "nothing pushed" uses `git log origin/live..development`. | `origin/development` doesn't exist and `git remote`/`fetch` are denied. |
| 4 | P0.3 | Emulator starts with `-no-snapshot-save -no-boot-anim`. | Faster, repeatable boots. |
| 5 | P2.1 | TDD is done as: write the test file first, then the code, then run. The separate "watch it fail" run is skipped when the failure would only be a compile error. | Keeps the night moving; every rule still has its tests written before its code. |
| 6 | P2.2 | Group opacity is multiplied into each child's opacity instead of compositing the group off-screen. | No overlapping translucent children in the assets that would show the difference; far cheaper. |
| 7 | P2.2 | The parser also accepts S/T path commands, skew/matrix transforms, rgb() colours, fill-rule and percentages, though the assets don't use them. | Authored art (E5) may; unknown things are still counted, never silently dropped. |
| 8 | P2.6 | The painter places art with canvas Translate + Scale, not ICanvas.ConcatenateTransform. | On Android (MAUI 10.0.110) ConcatenateTransform applied the scale twice; seen in the first gallery screenshot. It is kept only for matrices with rotation or skew, which placement never uses. |
| 9 | P2.6 | Debug commands (DebugReceiver, DebugCommandBus) and a minimal UiProbe arrive now instead of P6.1. | The gallery and the P2.7 timing run need adb control; P6.1 extends them. |
| 10 | P3.1 | Scripts read and write repo text with System.IO.File (UTF-8, no BOM), never Get-Content/Set-Content. | Windows PowerShell 5.1 re-encoded non-ASCII characters in PROGRESS.md; found and repaired in the same step. |
| 11 | P3.3 | Added content/farming.json (water, growth, quality, soil, nibbling, yield numbers); pricing multipliers sit in market.json and satchel/storage sizes in items.json. | SPEC 4.6 lists no file for these numbers, and Appendix B says every number lives in JSON. |
| 12 | P3.3 | Quality scores are whole thousandths (0.90 = 900). | Determinism rule: integers for stats, no floating point in Domain. |
| 13 | P3.3 | A first ContentLoader (Infrastructure) arrives with the content model so rule tests run on the real JSON; P4.5 extends it. | Tests the balance data and the rules together. |
| 14 | P3.9 | A tool action is refused only at 0 stamina; with less than its cost left it still happens and takes what remains. | B12 says actions are refused "at 0"; this keeps stamina a pause, not a punishment (owner D16). |
| 15 | P4.2 | The determinism test of P4.2 compares a full text digest of the state; the same script is compared again as save JSON in P4.5 once the save format exists. | The save repository is a later step; the digest covers every saved field and the random streams. |
| 16 | P4.2 | Night steps 4-7 and 10 (animals, jobs, passive sales, story, morning jobs) are named hooks on the session that later phases fill. | Keeps the B2 order in one method from the start. |
| 17 | P4.3 | Every field's gate sits in the middle of its front-left (south-west) fence edge, the same spot at all five fence levels. | Appendix B6: the art's gap is on that edge; one position across levels wins over "nearest a path". Exact spot to be checked against the art with the nav overlay in P5/P8.3. |
| 18 | P4.3 | A building blocks the lower middle of its hit box (its plinth); the farmer stands just below the bottom-centre. | farm-nav.json asks for the sprite plinth; this is the simple reading, tunable after the overlay check. |
| 19 | P4.3 | The engine walks at a constant 180 units a second; the 0.1 s ease in and out is left to the renderer. | Keeps Tick(dt) exact and testable. |
| 20 | P4.3 | The farmer's live position is read from GameSession.Farmer every frame and is not part of the cached snapshot. | Rebuilding the whole snapshot 60 times a second while walking would cost frames. |
| 21 | P5.1 | Crops and weeds are drawn at 0.78 of their frame, soil tiles at 0.778, the farmer at 0.5, the bench at 0.62. | A plot diamond is 73.6 x 36.8 units and the tile art is 94.6 wide; checked on the emulator against the design screenshot. |
| 22 | P5.1 | P5.1 and P5.3 are one commit; P5.2's + / - buttons and overview map arrive with the HUD (P5.5). | The canvas, the camera gestures and the farmer are one drawable and could not be built or checked apart. |
| 23 | P5.1 | The order box is the mailbox already painted on the base map; no extra sprite is drawn for it. | It sits exactly at the nav file's order-box point. |
| 24 | P5 | The game runs full screen (system bars hidden, swipe to show) and draws into the display cutout; HUD controls keep the design's 26-30 dp margins. | A status bar over the HUD's top row looked wrong; D1 asks that controls stay in the safe area and backgrounds bleed. |
| 25 | P5 | The watered look is a darker diamond drawn over the soil, not the tiles/watered_soil art. | That tile is a raised block and read as a box on the field; the design describes "a darker diamond". |
| 26 | P5 | The moon button shows an End-the-day card on the farm and sleeps directly until the End of day screen exists (P6.3). | The spec's "sleep stub" for Phase 5. |
| 27 | P5 | Per-phase UI checks live in scripts/ui/checks/P<n>-*.ps1 and write docs/overnight/ui-checks-P<n>.json. | Repeatable adb checks per phase; Invoke-UiSweep covers the full control list in P13. |
| 28 | P6 | Phase 6's steps 6.1 to 6.5 are one commit. | The screens are only reachable and checkable through the screen host; splitting would have meant committing screens nobody could open. |
| 29 | P6 | Engine events are held back until the command has marked the state as changed. | A UI check found the HUD showing yesterday's date after sleeping: listeners were reading the snapshot from before the command. Covered by two new tests. |
| 30 | P6 | No layout adds safe-area padding (a handler mapping sets SafeAreaEdges.None everywhere). | The game is full screen with its own margins; .NET 10 otherwise pads every nested layout near the cutout. |
| 31 | P6 | Settings live in MAUI Preferences (per device), not in the save; Pace stays in the save. | They must work on the title screen before any farm is loaded. |
| 32 | P6 | The farmer's look gains an optional held Item (wardrobe's Item tab); on the farm the hand shows the active tool instead. | Appendix E2 lists the item layer and the design has an Item tab. |
| 33 | P6 | docs/reference/design-screen-text.md holds the text of all 22 design screens, read from the export. | Wording reference for the remaining phases; the browser pane could not take screenshots while hidden. |
| 34 | P7 | The crowd preference shown on the stall is read from a copy of the market stream, so looking never uses a roll and the market then uses the same one. | The design shows "Crowd wants X today" before opening; determinism must hold. |
| 35 | P7 | Until the story system sets it (P9), the chapter flag defaults to 1; residents appear from their `fromChapter`. | Everyday lines and who is in the village depend on the chapter. |
| 36 | P7 | Selling to the shopkeeper gives no friendship; friendship comes only from chats, gifts and deliveries (B20), not the design's "+1 heart". | B20 takes precedence (A-precedence) and the numbers there are exact. |
| 37 | P7 | Bus stop, Mill and Depot show as dashed "closed" tags until their building level is 2 or more; their cards explain how they open. | Appendix D says the card explains when they open; building work is Phase 8. |
| 38 | P7 | Debug commands `date <n>`, `chapter <n>`, `stall <item> <quality> <n>` set up UI checks (Debug builds only). | Weekend and chapter states are otherwise days of play away. |
| 39 | P8 | The Home field's fence levels stay on the field sign sheet (P5); the Buildings & upgrades list covers the eleven buildings, not the field. | The field already has its own upgrade sheet with per-plot costs (B6). |
| 40 | P8 | Construction is saved in the village section (building id -> nights left) and counted down in night step 5 before any later job hook. | B2 step 5 lists construction with jobs. |
| 41 | P8 | Workshop, kitchen, mill and compost bay are one data-driven recipe system (content/recipes.json, CraftingService) with jobs saved in the village section; the compost bay is a recipe place fed in fives of crop scraps. | One rule set for B16; no code per recipe. |
| 42 | P8 | Decoration recipes (rail fence, planter box, garden bench) are not in recipes.json: there is nowhere to place decorations in this version. | B16 lists them as decorations only; they give no rule effect except +1 market visitor from the planter box, noted for P12 if time allows. |
| 43 | P8 | A plot "row" is the plots sharing the row number of their id (A1, B1, C1, D1); the upgraded hoe/can/basket reach along it. | Plot ids are a column letter plus a row number in the design. |
