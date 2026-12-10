# Appendix D — Screens and every control

The approved design is the source of truth for layout, look and behaviour. Open `design/exports/Simblossom — Android View.html` in a browser (it runs offline) and press Play on any screen to see it working. This appendix lists **every control** (148: 146 from the design's own "Screen map & button guide", plus 2 added by the character creator redesign of 12 Nov: see design/updates/2026-11-12/) plus the changes and new screens this spec adds. The emulator UI sweep (SPEC Phase 13) must tap every row in these tables.

## D1. Layout rules
- Designed for an Android phone in **landscape**, 915 × 412 dp. The game is landscape: `SensorLandscape` whenever a farm is open (the practice farm too). The screens met before a farm is open (title, its Settings panel and delete prompt, How to play, New farm) follow how the phone is held, so a name can be typed on an upright phone; held upright they are laid out on the same surface turned on its side, 412 × 915 dp, scaled the same way (`Simblossom.Rendering.OrientationPolicy`). Opening a farm from an upright phone turns the screen to landscape and says so in a toast. Lay screens out in device-independent units and scale with a uniform factor `min(width/915, height/412)`, centred, with the parchment background filling any spare edge. Respect safe areas (.NET 10 `SafeAreaEdges`; Android 16 edge-to-edge is enforced): HUD controls stay inside the safe area; backgrounds bleed to the edges.
- Fonts: Fraunces (headings, names, numbers), Nunito (body, buttons, labels) — static TTFs in `assets/fonts/` (SPEC §3.6).
- Button language (DES): one green main action per screen; cream outlined = option; gold = suggested; greyed = still tappable and says why; dark pill = information only; ✦ sparkle = tappable world object; × closes a panel; ‹ goes back a screen; tapping outside a panel closes it.
- Every state is stated in words; colour is never the only cue. Touch targets ≥ 48 dp (44 dp minimum where the design shows 44). No clocks, timers or countdowns anywhere.
- Toasts: dark pill with a sage tick, ~2.6 s (DES), top or bottom as each design screen shows.
- "Plop" animation (DES): new things scale in with a soft overshoot and a puff of dirt; removed things scale out with a puff. Reduced effects → a short fade instead.

## D2. Changes to the design's controls
| Screen | Change | Why |
|---|---|---|
| Farm | Tapping a plot, building, lot, sign, debris, bench or ✦ makes the farmer walk there first; the card opens on arrival. Tapping again while walking re-targets. The green action button walks the farmer next to the selected plot first, then acts. HUD buttons act immediately. The farmer can't walk through fences, buildings, trees or props; each field has a gate. | OWN A4, Q2 |
| Title | Three slot cards instead of one Continue card: filled → Continue (farm name, chapter, season/day); empty → New farm; Delete on a filled card (confirm, keeps a backup). | OWN Q1 |
| Market stall | "Open the stall" plays a ~30 s market scene (visitors buy, coin pops, Skip) before Market day results. | OWN Q4 |
| Farm | New HUD pill under the coins: "Stamina 64 / 100" with a leaf bar (information only). | OWN D16 |
| Farm | New world objects: farm bench (by the cottage), debris spots, order box (opens Journal → Order slips), compost bay and farm stand when built. | B11, B12, B19 |
| Farm | "Build here" lots also offer "Stock the stand" on a farm stand. | B9 |
| Village map | A small farmer token walks along the village paths to the tapped building, then the card opens. A walk still going when the map is closed never finishes later; opened again from the farm the token is on the farm (P20). | OWN A4 |
| Village map | Building cards list "Here today: …" residents with a "Chat" button each (opens Resident chat). | C1 schedules |
| General store | Adds "Pay the lease (400)" (Chapter 1) and contract-opinion choice (Chapter 4) when relevant. | C4, C7 |
| Buildings & upgrades | "Ask the carpenter" is labelled "Ask the shopkeeper". Real costs from B17 replace "[cost]/[materials]". | OWN C12, B17 |
| Plot details | Shows "Soil · {label}", "Quality so far · {grade}", "Out of season: resting until {season}" when relevant. | B5, B7, B8 |
| Settings | Language row hidden (English only). Music and Sound effects rows gain a volume slider each. A Character voices switch and a Voices volume slider follow them (full Settings only). | OWN C14, V2 §18 |
| Journal | Story tab: "Read the beginning again" (intro). Order slips tab: "Lay them out" in Chapter 5. | C2, C8 |
| Menu | Adds "Credits" only after an ending (also in Settings). | C8 |
| Farm | The cottage card shows **Cook** after p1. The overview map covers the wider farm (2280 × 700). The footbridge is a world object with its own card (needs, Mend). An empty cleared plot offers placing a spare sprinkler; a placed one can be picked up. | B24, B27, B28 |
| Village map | The Old Inn stands beside the café; tag "Old Inn · boarded up" until it opens; its card shows "Here today" and Go. | B26 |
| Buildings & upgrades | A **Kitchen** row on the Farmhouse page (Lv3 to Lv5); an Old Inn row in Village. | B24, B26 |
| Journal | New **Requests** tab (with Go to the kitchen) and **Cookbook** tab. | B25, B26 |
| Morning summary | Rows for a new kitchen request and for a changed Inn board. | B25, B26 |
| Field guide, tip cards | Pages and one-time tips for cooking, requests, the Old Inn, the footbridge and sprinklers. | 0.2.0 |
| Practice farm | Three more steps after the harvest: the cottage, Cook, a Lettuce salad. | C1b |
| Audio | New cues: cooking, sending a request, earning a star, sprinklers. | 0.2.0 |
| Settings | A sixth tab, **Tuning**: ten dials, an "Every number" screen, reset per row, group and all. | B30 |
| Store counter | The Buy tab gets a **Seeds & supplies / Produce** switch; Produce lists the off-season produce (Standard). | B9 |

## D3. New screens (same visual language as the design)
| Screen | Built like | Contents and controls |
|---|---|---|
| Intro storybook | Morning summary (backdrop + cream panel) | 5 pages (C2). Next ›, Skip, tap to advance. |
| Letter / note card | Order slip paper (Journal) | Title, text, "OK". Used for the lease letter, notes left on the step, clue cards. |
| Resident chat | General store | Portrait, hearts, line, choices on the right (Chat, Give a gift ›, story choices, Leave; "Shop ›" (`talk.shop`) for the shopkeeper). Gift opens a satchel picker. Closing a screen opened from here (the shop) returns to the same conversation, nothing said again. |
| Bench rest overlay | Toast + panel | "Resting…", stamina bar filling, "Get up". |
| Order box | Journal → Order slips | Opens the journal on the newest slip. |
| Contract offer | Café restoration (picture left, panel right) | Letter left, terms right, "Keep it in the journal", "Talk to the neighbours". "There's no deadline on this." |
| Finale choice | Market day results (dialog over scene) | Golden-hour backdrop, two option cards, "Not yet". |
| Ending | Morning summary | Ending text (C8), golden-hour farm, "Roll credits", "Keep farming". |
| Credits | Settings panel | Scrolling list: design, code, fonts (Fraunces, Nunito — SIL OFL), audio (MeltySynth; GeneralUser GS by S. Christian Collins; effects from the PopBlocks engine). Skippable. |
| Supplier board | Store counter (Buy tab) | Neighbour's goods, weekly stock left, Buy for N. |
| Kitchen | Workshop | Tabs **Recipes** (23 dishes, silhouettes with hints, Cook; ×1 / ×5 / ×all from Lv2; Pickles offers With carrots / With turnips). The list is ordered **ready to cook first**, then missing ingredients, then not learned; a recipe not learned shows its silhouette with the name hidden ("? ? ?"). A header chip with the kitchen level ("Oven · Lv 3") opens the Kitchen row in Buildings & upgrades and **Requests** (Cook it / Send it over). B24, B25. |
| Old Inn restoration | Café restoration | Give rows, then Reopen. B26. |
| Inn board | Journal → Order slips | The requests (and the Tasting menu card at Lv5) with conditions, rewards and the star total; Send it over. While the dishes are not ready the button reads **Cook it** and sends the farmer home to the Kitchen with that dish selected. B26. |
| Footbridge note | Letter card | C13. |
| Every number | Field guide (contents left, rows right) | Groups left; each row has its name, value, limits, "changed" in words and Reset. B30. |
| Farm stand | Satchel picker | Up to 8 items, "Put out", "Take back". |
| Delete farm | Letter card | "Delete {farm}? A backup copy will be kept." Cancel / Delete. |
| Market scene | Market stall backdrop | Visitors walk to the stall and buy; item icon + coin pop per sale; stacks count down; Skip. ~30 s. |
| Slot picker for restore | Letter card | "Restore this backup into which slot?" three slot buttons, Cancel. |
| Tip card (tutorial) | Letter card, over the screen it explains | Group label, title, 1 to 3 sentences, **Got it**, **Field guide** (opens on that tip), **Turn tips off**. Shows once per farm, the first time a place opens (content/tips.json); never over a story scene, the title, the intro or a market run. Marked read the moment it shows. |
| Field guide (P22.6, was How to play) | Wiki: contents left, page right | Back (‹; Android Back walks the page history first, then returns to the Menu if opened from it). **Left:** a search box (every word must match; title matches first; each result shows its section and the matching line) and the table of contents: eight sections with icons (How to play, Crops & seeds, Items & materials, Fish, Crafting, Buildings, Market & selling, Farming basics), each opening and closing with its page count, one open at a time (opened with no page asked for, the guide shows a short Welcome page with every section closed; a linked page opens its section and its row scrolls into view); rows have a picture and the title; the open page is Butter with a ▸; How to play keeps its four groups and the ✓ on tips seen (ids guide.topic.&lt;tip&gt;; other rows guide.entry.&lt;page&gt;). **Right:** ◀ Back and ▶ Forward, the section as a breadcrumb, a picture and the title, a fact box, the text (links underlined, bold and green; tapping one opens that page), See also pills; on How to play pages the ✓ legend, **Replay the walkthrough** (needs a farm) and **Tips while you play: On/Off**. Every page readable from the start. Opens from the Menu header, the title screen, Settings, the tip card (on that tip), the market's "?" (what the crowd wants) and the store's seed note; needs no farm. Upright on a phone held upright. |
| Practice farm and walkthrough (coach) | The farm screen, and as the lessons need them the village map, the store, its counter, the upgrades and the market, with a message card over them | **Begin** on New farm opens a separate **practice farm**, not the real game: built from the player's name and look, never saved, starting on a Friday (the store buys today; after one night it is Saturday and the market is open), with no story, no lots for sale, no debris and no clutter. Its field has ripe lettuce, growing turnips, cleared soil and weeds; it also has the pond, the decor spots, a first-level bench and the village. A guided walkthrough of 58 steps waits for the player to do each thing and teaches the whole game in order: look around and zoom; the cottage and its card; clear, plant and water; the plot details card (the Growth bar fills one step each night a crop has had its water; a dry crop only waits); harvest; the satchel (a neighbour leaves 8 lettuce and 6 turnips to sell); decoration and charm (a bird bath is given, then placed on a decor spot); worn out (stamina is set to 10), sitting on the bench until rested, Get up; the village, the general store and its counter (the message minimises itself on the store screens; All on the Sell tab, then the Sell button, then the Buy tab, the carrot seeds and the Buy button, one at a time, then the back buttons home, each ringed on its own screen); the cottage card's Upgrades (timber and coins are given), the bench row, the green Book button and the back button; fishing (an old rod is given): Cast a line, waiting for the bite, holding the round button to keep the fish in the green zone until the bar fills, Keep; ending the day; the Saturday market (a fish on the stall, Open the stall, the market run where neighbours come one at a time and Skip jumps to the results, the results, Head home); one more night, which finishes the bench. What the player is given arrives as its step is entered and goes with the practice farm. A step shows only on the screen or screens it names; on any other it waits, and the ring and the veil follow the control on whichever screen that is. The big lessons (welcome, drag to look around, zoom in, zoom out, the end) put the message in the middle of the screen; the rest sit at the left (at the right, or bottom right, on screens whose controls are on the left) with a gold pulsing ring round what to use, and the camera flies to the cottage, the field, a decor spot, the bench and the pond. The card is small (about 300 wide, never more than about a third of the screen) and has a **minimise** button: it turns into a pill that names the step ("▸ 12/58 · Plant"), the grey veil goes with it, and it stays minimised from step to step (the pill nudges when the step changes) until the player taps the pill. Buttons: **Next** (information steps), **Skip step** (action steps: moves on one step, the steps it passes still give their goods), **Skip tutorial** (asks twice: the first tap changes it to "Tap again to skip all"), and **Go to my farm** at the end. Only one thing is lit at a time (the ring and the veil follow the last thing the step points at that is on screen, so a green button takes over from the plot, the Go button from the building); the one exception is the fishing step "Land the fish", which lights the bar with the green zone and the Hold button together (`lightAll`, P20). The card never covers the control to press: for steps that point at controls it keeps the author's place unless that would cover the lit control, then it takes the nearest free place (other side, then other height), decided again only when the step or the lit control changes. The last step closes the Good morning panel so Grandpa's goodbye shows alone. The shop and upgrade screens start the message minimised, so it never hides them, and when the player leaves the screen a step is about, a pill stays at the bottom ("▸ Back to the tutorial: Sell your crops") and tapping it goes back there. The farm has 300 units of room past its edge, so the camera can put the pond clear of the card. Doing a lesson early never leaves the walkthrough stuck: what was done is remembered, and a step whose lesson is already done is passed when it is reached (clearing every weed, watering every plot, pressing + at the closest zoom). Looking around and zooming never jump ahead of a lesson, and a pinch counts once, as where it ended. It never blocks the game: touches pass through. The places the practice farm lacks (journal, café, workshop, neighbours, lots, the wardrobe) answer with a toast. At the end the intro storybook and the real farm follow. Closing the app mid-practice makes Continue start it again. Replay from How to play (the real farm waits unchanged). The walkthrough is a **conversation** (OWN G29–G33, Appendix C §C1b): the player is drawn as a child (0.75 of the usual scale) on the practice farm, and **Grandpa**, a paper doll, follows a step behind and sits beside the child on the bench. The card has a speaker row: a round portrait (Grandpa, or the child's own look) and a name ("GRANDPA", or the player's name); narration has no portrait and shows in italics; an optional child reply sits under the text with a small child portrait. Each step names its speaker, and may carry a reply, in content/tutorial.json. The last step is Grandpa saying goodbye (button "Say goodbye"). Text, order, screens, foci, speakers, replies and grants in content/tutorial.json. |

## D4. The design's control list (148 controls, verbatim from the design guide; the Previous / Next category rows were added on 12 Nov)
Notes: "stays here" means the screen does not change. "Goes to" lists every possible destination.

### Title — _Start, 5 controls_
First screen. Pick up your save or start a new farm.

Reached from: Menu, New farm

| Control | Does | Goes to |
|---|---|---|
| Continue card | Loads your save and opens the farm | Farm |
| New farm | Starts a new save: name, farm name, pace and look | New farm |
| Settings | Opens the one Settings menu in a panel on this screen: the same five tabs and rows as the in-game Settings (P15.2). Farm-only rows (Pace) say "Open a farm to use this" and are disabled. Held upright the panel is taller | stays here |
| Settings panel: tabs (`settings.tab.sound`, `.display`, `.controls`, `.game`, `.help`) | Show that tab's rows | stays here |
| Settings panel: switches | Turn each setting on or off | stays here |
| Settings panel: Done, ×, or tap outside | Closes the panel | stays here |

### New farm — _Start, 14 controls_
Set up a new save in two steps (P20, after the owner's play-test): first your name, the farm's name and the pace, then make your farmer.

Reached from: Title

| Control | Does | Goes to |
|---|---|---|
| ‹ Back (step 1) | Returns to the title screen | Title |
| Step 1 · Your name / Farm name fields | Type to rename; the preview card updates. The farm name starts as "{name}'s Farm" and follows the name as it is typed, until the player types their own farm name | stays here |
| Step 1 · Suggest | Fills in another farm name idea built from the name ("{name}'s Patch", "{name}'s Acre", "Little {name}"), then the fixed ones (Bramble End, Willow Patch…); it follows the name again afterwards | stays here |
| Step 1 · Relaxed / Classic | Chooses how forgiving watering is; the note explains each. **Classic** is chosen to begin with | stays here |
| Step 1 · Design your farmer › (`newfarm.next`) | Goes on to step 2 with the names kept | stays here |
| Step 2 · Woman / Man / Non-binary icons (bottom middle) | Sets the farmer and their pronouns (she/her, he/him, they/them), shown on the farmer card; villagers use them in dialogue. Every outfit and hairstyle is open to everyone | stays here |
| Step 2 · Surprise me | Rolls a random look (keeps the farmer choice) | stays here |
| Step 2 · Icon tabs: Skin · Hair · Top · Bottoms · Shoes · Hat · Item | Switch which part you are changing | stays here |
| Step 2 · ‹ Previous / Next › (either side of the icons) | Step back or on through the categories; each shows where it goes. Previous is greyed on the first category (a tap says so). On the last category (Item) the forward button becomes **Begin ›**, which creates the farm and opens the practice farm: there is no separate Begin button | stays here |
| Step 2 · Option tiles | Put that piece on; the big preview updates at once. The row scrolls sideways when there are more than fit (two rows when the phone is held upright) | stays here |
| Step 2 · Hair colour swatches (Hair tab) | Recolour the hair; style tiles update too | stays here |
| Step 2 · Colour swatches (Top, Bottoms, Shoes, Hat and Item tabs) | The colour the piece wears is named at the left; a cross disc goes back to the colour it was drawn in, then ten swatches. Every tile on the tab and the farmer follow. Not shown for no hat or empty hands | stays here |
| Step 2 · ‹ | Back to step 1 (the names) with your choices kept | stays here |

### Farm — _Farm, 23 controls_
The home screen. A big farm you drag and zoom; tap plots, buildings, empty lots and land for sale. The controls stay put at the edges.

Reached from: Buildings & upgrades, Calendar, Deliver order slip, End of day, Journal, Market day results, Menu, Morning summary, New farm, Plot details, Satchel, Title, Tool shed storage, Village map, Wardrobe

| Control | Does | Goes to |
|---|---|---|
| Drag anywhere on the farm | Moves the view; you can drag a little past the farm edge on every side. Trees stand out there, and the farmer stops just short of them | stays here |
| + / − | Zoom in and out (five steps). Fully out shows the whole farm on one screen | stays here |
| Overview button (farm thumbnail) | Shows or hides the overview map. On the map, tap a spot to jump there; gold dots = for sale, cream = empty lots | stays here |
| Date & weather pill | Opens the week calendar and forecast | Calendar |
| Task chip (Lettuce 4/6) | Opens the journal at your current tasks | Journal |
| Coins (dark pill) | Information only: your coins (go down when you buy land or build) | stays here |
| Map | Opens the village map. The farmer is put at the road edge (the bus-arrival spawn point, bottom right) and any walk, the bench or a fishing line is put away; when the map opens from the farm its token starts on the farm (P20). Coming back to the farm, the camera follows the farmer | Village map |
| Satchel | Opens what you are carrying | Satchel |
| Menu (red dot = new) | Opens the menu | Menu |
| Any crop plot | Selects it (dashed outline). A card shows what is growing; Details opens the plot screen | Plot details |
| Tool dock: can / hoe / seeds / basket | Only on screen while a plot is selected or the farmer stands on one (or the walkthrough points at it). Selects a tool; the green button changes to Water, Clear, Plant or Harvest | stays here |
| Seed chip (when Seeds selected) | Steps through all 10 seed types you own | stays here |
| Green action button (`farm.action`) | Only on screen when there is something to do, and says what: the tool's verb on a plot; **Clear** by a rock, stump or rubbish pile; **Pick** by mushrooms; **Fish** at the pond (greyed **No rod** before the rod is found, and says "You need a rod"). It goes when the farmer walks away. When a card is open its buttons live here too (31.7): the card keeps its words and × only, and what it offered (Sleep, Cook, Upgrades, Storage, Eggs, Honey, Apples, Stock, Sprinkler, Pick up, Dig up, Details, Sit, Move, Put away, Almanac) becomes the current task of this button, with the others as up to four small round icons beside it (`farm.action.alt.<card button id>`, 38 across, tapped in a 48 square, mirrored when left-handed). Tap an icon to make it the big button's task; the big button does it. A lesson that points at a task has it on the big button already. The end-of-day question keeps its own buttons. New crops plop into the soil; picked or cleared ones plop out with a puff of dirt | stays here |
| Dig up (plot card) / Clear with the hoe on a crop | Removes the crop: first tap asks you to confirm (button turns gold), second tap plops it out and leaves empty soil | stays here |
| Field signs (“Home field · Lv 2 ↑”) | Opens field upgrades: 5 fence levels (hedgerow, rail, picket, dry-stone wall, plastered walled garden), each with a bonus. Price = plots × coins per plot, so bigger fields cost more | stays here |
| Field upgrades: a level / Upgrade for N | Previews that fence and its bonus; Upgrade builds the next level with a plop. Greyed buttons say why (built, or needs the level before) | stays here |
| “Build here” lots (dashed outline) | Opens the build menu for that lot | stays here |
| Build menu: an option | Farm land, polytunnel, chicken hutch, storage shed, farm stand, orchard or beehives; shows what it does and its cost | stays here |
| Build menu: Build for N | Builds it on the lot with a plop. Farm land adds plots you can plant straight away; buildings appear on the lot. × or tapping the farm closes the menu | stays here |
| Something you built | Card; the action button offers its job and Clear lot (half refund, lot goes back to empty) | Buildings & upgrades |
| For sale signs (and the overgrown land) | Card with size and price. Buy turns it into an empty lot you can build on. Says so if you can’t afford it | stays here |
| ✦ Cottage / Tool shed / Greenhouse / Coop | Card (title and ×); its jobs are on the action button: Sleep, Storage, Beds or Eggs, plus Upgrades | End of day, Tool shed storage, Buildings & upgrades |
| Moon button | Asks whether to end the day | End of day |

### Plot details — _Farm, 4 controls_
Panel for one crop plot: what is growing and what it needs.

Reached from: Farm, Morning summary

| Control | Does | Goes to |
|---|---|---|
| × / tap the farm | Closes the panel | Farm |
| Harvest | Picks the berries into your satchel; growth resets and the panel shows “regrows in 4 days” | stays here |
| Water | Fills the water bar to 100 | stays here |
| Compost ×3 | Uses one compost: soil becomes Rich (+1 berry next harvest) | stays here |

### Satchel — _Farm, 7 controls_
What you carry. Tabs for produce, seeds and tools; the bottom bar acts on the selected item.

Reached from: Farm

| Control | Does | Goes to |
|---|---|---|
| × / tap the farm | Closes the satchel | Farm |
| Produce / Seeds / Tools tabs | Switches the list | stays here |
| Any item | Selects it; the bottom bar shows its details | stays here |
| Store (Produce) | Moves the whole stack to the tool shed | stays here |
| To market (Produce) | Opens your market stall to set it up | Market stall |
| Plant on farm (Seeds) | Back to the farm to plant | Farm |
| Upgrade at workshop (Tools) | Opens the workshop | Workshop |

### Tool shed storage — _Farm, 4 controls_
Move items between your satchel, the crop store and the goods shed. Items stack (20 to a satchel space, 50 to a store space; fish never stack), and every store shows its fullness in words (Empty, Plenty of room, Room to spare, Filling up, Nearly full, Full) as well as a bar and "used / spaces".

Reached from: Farm, Market day results, Menu

| Control | Does | Goes to |
|---|---|---|
| × / tap outside | Closes storage | Farm |
| Crop store / Goods shed tabs (`storage.tab.crops`, `storage.tab.goods`) | Show one store at a time: crops, fruit and flowers, or goods, materials and gathered items | stays here |
| Any stack (either side; `storage.satchel.*`, `storage.crops.*`, `storage.shed.*`) | Moves the stack to the other side as far as it fits; the words and bars update | stays here |
| Store all produce | Crops go to the crop store, gathered goods (eggs, timber) to the goods shed | stays here |
| Upgrade shed | Opens buildings & upgrades | Buildings & upgrades |

### Wardrobe — _Farm, 9 controls_
Change your farmer’s look any time: the same choices as a new farm.

Reached from: Menu

| Control | Does | Goes to |
|---|---|---|
| × | Keeps the look and returns to the farm | Farm |
| Woman / Man / Non-binary icons (bottom middle) | Sets the farmer and their pronouns (she/her, he/him, they/them), shown on the farmer card; villagers use them in dialogue. Every outfit and hairstyle is open to everyone | stays here |
| Surprise me | Rolls a random look (keeps the farmer choice) | stays here |
| Icon tabs: Skin · Hair · Top · Bottoms · Shoes · Hat · Item | Switch which part you are changing | stays here |
| ‹ Previous / Next › (either side of the icons) | Step back or on through the categories; each shows where it goes. Previous is greyed on the first category. On the last category the forward button becomes **Done ›** and returns to the farm (there is no separate Done button) | stays here or Farm |
| Option tiles | Put that piece on; the big preview updates at once. The row scrolls sideways | stays here |
| Hair colour swatches (Hair tab) | Recolour the hair; style tiles update too | stays here |
| Colour swatches (Top, Bottoms, Shoes, Hat and Item tabs) | As on New farm: the colour is named, a cross disc is the original, ten swatches | stays here |
| Undo changes | Puts back the look you had when you opened the wardrobe | stays here |

### End of day — _Day cycle, 2 controls_
Confirms ending the day. Sleeping saves the game.

Reached from: Farm

| Control | Does | Goes to |
|---|---|---|
| Sleep until Friday | Saves, skips the night and shows the morning summary | Morning summary |
| Keep working / tap outside | Back to the farm, same day | Farm |

### Morning summary — _Day cycle, 4 controls_
What happened overnight, with shortcuts to anything new.

Reached from: End of day

| Control | Does | Goes to |
|---|---|---|
| View plot | Opens the ripe strawberry plot | Plot details |
| Read it | Opens the journal (order slips) | Journal |
| Go to café | Opens the café restoration | Café restoration |
| Start the day | Opens the farm | Farm |

### Calendar — _Day cycle, 3 controls_
This week’s weather, market days and events. Past days are faded.

Reached from: Farm, Menu

| Control | Does | Goes to |
|---|---|---|
| × | Back to the farm | Farm |
| Any day | Shows that day’s forecast and what is on | stays here |
| Day action button | Today → farm · Friday → workshop · Saturday → market stall · Sunday → neighbours (past days have none) | Farm, Workshop, Market stall, Journal |

### Village map — _Village, 9 controls_
An illustrated map of the village. Tap a building or its name tag; a card says what is there and takes you in.

Reached from: Café restoration, Farm, General store, Journal, Market stall, Workshop

| Control | Does | Goes to |
|---|---|---|
| × | Back to the farm | Farm |
| Any building or name tag | Highlights it and opens a card: what is there today, plus a Go button | stays here |
| Go home (Your farm) | Back to the farm | Farm |
| Go to workshop | Craft items and upgrade tools | Workshop |
| Help restore it (Café) | Give materials to reopen it | Café restoration |
| Go to the store | Talk to the shopkeeper | General store |
| Go to market | Set up your weekend stall | Market stall |
| Bus stop / Mill / Co-op depot | Dashed tags: the card explains when they open; OK closes it | stays here |
| × on the card | Closes the card | stays here |

### General store — _Village, 6 controls_
Chat with the shopkeeper. Choices on the right; the conversation changes as you pick.

Reached from: Journal, Store counter, Village map

| Control | Does | Goes to |
|---|---|---|
| × (top right) | Leave for the map | Village map |
| Order slip card | Opens the journal to read the slip | Journal |
| Who keeps sending these? | Shopkeeper answers; this choice then disappears | stays here |
| Sell your produce › | Opens the store counter on the Sell tab (31.3); nothing is sold until you press Sell for N there | Store counter |
| Buy seeds & supplies | Opens the shop counter (buy and sell) | Store counter |
| Just browsing · leave | Back to the map | Village map |

### Store counter — _Village, 6 controls_
Buy seeds and supplies, or sell produce at wholesale price.

Reached from: General store

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the shopkeeper | General store |
| Buy / Sell tabs | Switches between buying and selling | stays here |
| Any shelf item (Buy) | Adds one to the basket; the badge shows how many | stays here |
| − in the basket | Removes one | stays here |
| Buy for N | Pays, empties the basket; coins update. Says why if the basket is empty or too costly | stays here |
| How the store works (Buy, P22.2) | Shown with a line above the shelf when the season and store level leave the seed shelf empty or short ("No summer seeds at this store yet. Upgrade the General store to Restocked to sell …"). The store has no stock and never runs out. | Field guide: store page |
| Sell basket (Sell tab) | Rows for the satchel (tap = add one, All = whole stack; shed stock greyed with a reason); the basket shows each line, the total and **Sell for N** (all or nothing). The old instant "Sell all" is gone (31.3). | stays here |

### Market stall — _Village, 6 controls_
Set up the weekend stall: what to sell and at what price.

Reached from: Calendar, Journal, Satchel, Village map

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the map | Village map |
| A filled space | Takes that produce off the stall | stays here |
| An empty space | Opens a picker of what you carry; tap one to put it out (× or tap outside cancels) | stays here |
| Low / Fair / High | Sets prices; the note explains the trade-off and prices on the stall update | stays here |
| Upgrades | Opens buildings & upgrades | Buildings & upgrades |
| Open the stall | Runs the market day and shows the takings | Market day results |

### Market day results — _Village, 4 controls_
End-of-market takings and a moment with a regular.

Reached from: Market stall

| Control | Does | Goes to |
|---|---|---|
| Chat with the regular | Friendship +1; the button changes to “Chatted” | stays here |
| Open storage | Shows where unsold produce went | Tool shed storage |
| Head home | Back to the farm | Farm |
| Stall upgrades | Opens buildings & upgrades | Buildings & upgrades |

### Deliver order slip — _Village, 5 controls_
Pack a crate for each address on the slip, then deliver by cart.

Reached from: Journal

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the journal | Journal |
| Pack crate (each address) | Marks that crate packed (tap again to unpack); the counter updates | stays here |
| Set off with the cart | When all 3 are packed: delivers and shows rewards and a story clue. Otherwise says what is missing | stays here |
| Back to the farm (after) | Opens the farm | Farm |
| Read in journal (after) | Opens the journal | Journal |

### Workshop — _Village, 5 controls_
Craft farm items and upgrade tools. The mill tab shows what unlocks later.

Reached from: Calendar, Satchel, Village map

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the map | Village map |
| Tools / Farm items / Mill tabs | Switches the recipe list (Mill explains it is locked) | stays here |
| A recipe | Shows what it does and what it needs (green = have enough) | stays here |
| Craft | Starts the job (tools ready after a night; items made now). If short, it says exactly what is missing | stays here |
| See the mill’s five levels (Mill tab) | Opens buildings & upgrades | Buildings & upgrades |

### Café restoration — _Village, 5 controls_
A village project: give materials until the café can reopen.

Reached from: Buildings & upgrades, Journal, Morning summary, Village map

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the map | Village map |
| Give N (each material) | Gives what you have toward it; the bar fills. “Need N” explains what is missing | stays here |
| Reopen the café | When every bar is full: reopens it (picture and dialogue change). Otherwise lists what is still needed | stays here |
| Back to the map (after) | Opens the map | Village map |
| Café upgrades (after) | Opens buildings & upgrades | Buildings & upgrades |

### Buildings & upgrades — _Progress, 6 controls_
All buildings and the home field: the farmhouse has 10 levels (shack to plantation house), the rest 5. Pick a building, pick a level, see what it adds.

Reached from: Café restoration, Farm, Market day results, Market stall, Menu, Tool shed storage, Workshop

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the farm | Farm |
| Building buttons (Farm / Village) | Shows that building; opens on its next level | stays here |
| Level thumbnails (10 for the farmhouse, 5 for the rest) | Previews that level: picture, name, what it adds; “You” marks your level | stays here |
| Ask the carpenter / Help fund this upgrade | Books the next level (ready in 2 days); the building is marked “building” | stays here |
| Restore it at the café (Café, next level) | Opens the café restoration | Café restoration |
| Greyed buttons (built / later / locked) | Say why they can’t be bought yet | stays here |

### Journal — _Progress, 9 controls_
Story tasks, order slips and neighbours in one book.

Reached from: Calendar, Deliver order slip, Farm, General store, Menu, Morning summary

| Control | Does | Goes to |
|---|---|---|
| × | Back to the farm | Farm |
| Story / Order slips / Neighbours tabs | Switches the page | stays here |
| Chapter buttons | Shows that chapter’s tasks (Chapter 3 is sealed) | stays here |
| Go / Deliver / Set up (per task) | Jumps to where the task is done: store, deliveries, café or market | General store, Deliver order slip, Café restoration, Market stall |
| An order slip | Shows its lines with what you have vs. need | stays here |
| Plan the delivery (slip #14) | Opens deliveries | Deliver order slip |
| Grow it on the farm (slip #15) | Back to the farm to grow what is missing | Farm |
| A neighbour | Shows their friendship, likes and where to find them | stays here |
| Show on map | Opens the map | Village map |

### Menu — _System, 8 controls_
The pause menu: every secondary screen is one tap from here.

Reached from: Farm, Settings

| Control | Does | Goes to |
|---|---|---|
| × / tap outside / Resume | Back to the farm | Farm |
| Journal | Tasks, order slips, neighbours | Journal |
| Calendar | Week view and forecast | Calendar |
| Buildings | Buildings & upgrades | Buildings & upgrades |
| Wardrobe | Change your farmer’s look | Wardrobe |
| Storage | Tool shed storage | Tool shed storage |
| Settings | All settings | Settings |
| Save & quit | Saves and returns to the title screen | Title |

### Settings — _System, 6 controls_
All settings in five tabs (P15.1): **Sound** (music, sound effects, character voices and their volumes), **Display** (large text, reduced effects, icons instead of words, strong outlines), **Controls** (haptics, left-handed), **Game** (pace, back up, restore, crash reports, credits, the version) and **Help** (tips, how to play). The tabs are named in words; the active one is the green main button and is spoken as "selected". The screen remembers the tab while it is open and opens on Sound (or on the tab named: `settings:game`). Every row keeps its automation id (`settings.music` and so on); the tabs are `settings.tab.<name>`. The title screen opens the very same menu in a panel (`quicksettings`, with `quicksettings.close` and `quicksettings.done`), so both entry points show the same tabs and rows (P15.2) and use the `settings.*` ids. Pace needs an open farm and shows "Open a farm to use this", disabled, on the title screen. Every switch takes effect straight away.

Reached from: Menu

| Control | Does | Goes to |
|---|---|---|
| ‹ Back | Back to the menu | Menu |
| Switches | Music, sound effects, large text, reduced effects, vibration (the haptics switch: a short buzz when the farm looks better; needs no permission), left-handed layout, strong outlines | stays here |
| Language · Change | Steps through the available languages | stays here |
| Pace · Switch | Relaxed ↔ Classic watering rules | stays here |
| Crash reports row (SB-36) | Menu row `settings.crashreports` opens the Crash reports panel (`crashreports.panel`): `crashreports.item.<n>` a report (title and date), `crashreports.text` its text, `crashreports.share`, `crashreports.delete` (then `crashreports.delete.confirm` / `.keep`), `crashreports.back`, `crashreports.shareall`, `crashreports.deleteall` (then `.confirm` / `.keep`), `crashreports.empty` ("No crash reports. That is good news."), `crashreports.privacy` ("Nothing is sent anywhere. Share a report only if you want to."), `crashreports.close`. | opens the panel |
| Back up / Choose | Saves a backup file / opens the phone’s file picker to restore one | stays here |
| Credits · View | Plays the credits | stays here |

### D3 additions for the farm charm (SB-18 to SB-22)
| Screen | Built like | Contents and controls |
|---|---|---|
| Settings, Show words on labels | Settings switch | `settings.iconlabels`: off (the default) the building view's markers show only icons; on, they add their words (P30.16). |
| Farm HUD, charm pill | The stamina pill, tappable | `farm.hud.charm`: label and percent in words ("Untidy -9%"). Opens the Charm sheet. |
| Charm sheet | Field sheet | `charm.sheet` heading, seven breakdown rows `charm.sheet.row.*`, `charm.sheet.next`, buttons `charm.sheet.where` ("Show the clutter" closes the sheet and rings every bit of clutter, a bold ring with a cross, and every empty decor spot, a thin ring with a plus, on the farm until "Hide the clutter" or the day ends; the overview map shows the same as dots, 31.6), `charm.sheet.decorations`, `charm.sheet.close`. |
| Clutter card | Debris card | "Rubbish pile · Clear it (2 stamina)". No button of its own: the green button (`farm.action`) clears it, as it does rocks, stumps and mushrooms. |
| Decor sheet and card | Field sheet and card | `farm.decor.sheet`, `farm.decor.place.<id>`, `farm.decor.close`; the card's `farm.decor.move`, `farm.decor.putaway` and `farm.decor.sit` are tasks of the action button (`farm.action.alt.<id>`, 31.7). Empty decor spots show a faint dashed circle only while something can be placed or moved. |
| Sell lists and market results | Store counter, market stall | One hint line: "Prices -9% · your farm looks Untidy. Tidy up to earn more." (none when Plain); market results add "Shoppers liked the look of your farm." when charm is above zero. |
| Morning summary row | Morning summary | "Your farm now looks Tidy · prices +4%" with a See why button that opens the Charm sheet. |

### D3 additions for pond fishing (SB-9 to SB-15)
| Screen | Built like | Contents and controls |
|---|---|---|
| Pond card | Farm card | Opens when the farmer reaches the south bank (tap anywhere on the pond). `farm.pond.title` "The pond", `farm.pond.state` the water in words ("Still water", "Rain patters on the pond", "Something is moving under the surface") and the rod ("Mended rod"), the almanac (`farm.pond.almanac`, a task of the action button; opens the Journal Pond tab), `farm.pond.close`. Casting is the green button (`farm.action`, "Fish"; greyed "No rod" until the rod is found, and says "You need a rod"). Probe id `farm.pond.card`. |
| Fishing | Farm HUD | While a line is out: a hint pill `farm.fishing.hint` (no clocks), the big round button `farm.fishing.hold` ("Tap!" at a bite, "Hold" while reeling; it takes the green action button's place) and the reel bar `farm.fishing.reel` on the right with the strip's `farm.fishing.progress` percentage. Tap the ground or press back while waiting to reel in. |
| Catch card | Field sheet | `farm.catch.card`: the fish at 2x (`farm.catch.name`, `.tier`, `.length`, `.price`, `.special` for the Legendary), buttons `farm.catch.keep` (green), `farm.catch.release`, `farm.catch.close` (keeps the fish). Rare: sparkle ring; Very rare: gold frame; Legendary: both and a golden shimmer. |
| Journal, Pond tab | Journal tab | `journal.pond.tab`, `journal.pond.heading`, `journal.pond.summary` ("3 of 14 fish caught"), fourteen slots `journal.pond.slot.<id>` (tinted best catch with length and count, or a silhouette and a "when it bites" hint), `journal.pond.tutorial` ("How to fish", shows `journal.pond.tips`), `journal.pond.go`. |
| Workshop, Tools tab | Recipe cards | `workshop.recipe.rod2` (Mended rod) and `workshop.recipe.rod3` (Fine rod). |
| Satchel, Tools tab | Tool tile | `satchel.tool.rod` once the rod is found; fish tiles `satchel.fish.<n>` on the Produce tab, `counter.fish.<n>` and `counter.sellfish.<n>` at the store, `storage.fish.<n>`, `stall.pickfish.<n>`. |

### D3 additions for bench moments (SB-25 to SB-30)
| Screen | Built like | Contents and controls |
|---|---|---|
| Farm, sitting | Farm HUD | While sitting the HUD fades except `farm.hud.stamina`; the screen state line reads `sitting`. `farm.bench.bar` is the slim rest bar ("Resting", then "Rested"); `farm.bench.getup` is the Get up button at the bottom centre; `farm.bench.thought` is the italic card above the farmer (its label is the line). Any tap on the world stands the farmer up first. |
| Farm, chimes | World objects | `farm.bench.flower.0` to `.4`: the five bell-flowers at the cottage bench; `farm.bench.chime.0` to `.2`: the three tubes of a placed Wind chime. A tap plays the note and does not stand the farmer up. |
| Farm, visitor | World object | `farm.bench.visitor` (the label is the visitor's id: robin, butterfly, hedgehog or cat). A tap makes it react and writes it in the Journal. |
| Farm, bench hint (SB-34) | Label | `farm.bench.hint`: "Upgrade the bench in Buildings & upgrades" under the rest bar while sitting on a cottage bench below the top level. The Buildings screen has a Bench row, `upgrades.building.bench` (Lv 1 of 3). |
| Decor card, Garden bench | Decor card | `farm.decor.sit`: Sit on the Garden bench. |
| Journal, Visitors tab | Journal tab | `journal.visitors.tab`, `journal.visitors.heading`, `journal.visitors.summary` ("2 of 4 visitors met"), four slots `journal.visitors.slot.<id>` (the animal and the season it was first met in, or a dashed outline and "Sit quietly on a bench and see who comes."). |

## Building view (`buildview`, P30.15, DES)

The farm seen from above, full screen, opened by the round **Build** button on the farm (`farm.hud.build`, right edge under the Menu button) or by tapping an unbuilt lot, a field sign or the broken footbridge on the farm (argument `lot:KEY`, `sign:FIELD`, `footbridge`). It replaces the floating tags on the farm, which are gone. Nothing in it needs the farmer to walk.

| Control | Id | What it does |
|---|---|---|
| Back | `buildview.back` | Closes the open card first, then leaves the view. |
| Coins | `buildview.coins` | The player's coins. |
| Picture | `buildview.map` | The base map, buildings small, dashed outline round each lot. |
| Markers | `buildview.sign.FIELD`, `buildview.lot.KEY`, `buildview.footbridge` | One per place (rules from the old tags: river land hidden until the bridge is mended; no lots on the practice farm; the footbridge from Chapter 2 while broken). Icon only by default; words when `settings.iconlabels` is on. A screen reader always gets the words. |
| Card | `buildview.card`, `.title`, `.detail`, `.close` | Opens on tap: buy land (`buildview.card.buy`), build here (`.build`, opens `build:KEY`), clear a built lot (`.clearlot`), mend the bridge (`.mend`), or the five fence levels (`buildview.sheet.level1..5`). |

Land for sale also shows the dashed outline on the farm itself.

## Crop overview (`crops`, P30.20, DES)

Opened by the round seed-packet button on the farm (`farm.hud.crops`, left of Build). Back: `cropoverview.back`. Summary line `cropoverview.summary` ("3 crops · 1 ready · 2 need water"). Groups per field and the greenhouse (`cropoverview.group`), each crop a row `cropoverview.row.PLOT` with its words (`.words`), a growth bar, a water bar (each with an icon) and a ★ Ready marker; tap opens the plot details. With nothing planted: `cropoverview.none`. The same two bars show on the farm as thin upright bars standing in the world beside each plant (growth on the left, water on the right, each with a small icon once zoomed in), only while the farmer is inside that field's fence (31.4); Settings, Display, "Show crop bars" (`settings.cropbars`) turns them off.

## Day report (`dayreport`, P30.27, DES)

Opened from "See today's report" on the End of day panel (`endofday.report`, argument `today`) and from the "View report" button on the Morning summary's farm rows (argument `morning`, which shows the day that just ended). Back: `dayreport.back`; title `dayreport.title`, date `dayreport.subtitle`. Left, **Money**: Earned and Spent (`dayreport.earned`, `dayreport.spent`) each followed by its sources (`dayreport.in.Store`, `dayreport.out.Seeds`, …), then **Crops picked and sold** (`dayreport.crop.ID`, "picked 4 · sold 3"). Right, **Growing now**: every crop with the Crop overview's row (`dayreport.row.PLOT`, growth bar, water bar, words, tap opens the plot). A morning with no record (the very first day) says so (`dayreport.norecord`).

## Journal, Records tab (P30.28, DES)

An eighth Journal tab, **Records** (`journal.tab.records`, argument `journal:records`), full width, with a choice of window (`journal.records.last14`, `.season`, `.all`) and two charts: **Coins at the end of each day** (`journal.records.coins`, a line with a marker on every day) and **Crops picked each day** (`journal.records.harvest`, bars with the number over each tall bar). Both have labelled 0, half and top values on a tidy scale, the first and last date under the axis, a dashed line and name where a season begins, and a sentence under the chart (`journal.records.coins.words`, `journal.records.harvest.words`) that says the same in words. With no nights yet: `journal.records.empty`. The numbers come from `RecordsPresenter` over `GameSession.BuildRecordPoints()`.

## Forest, old quarry and iron mine: places to walk (Phase 32; replaces P30.33's gather panel)

The village map has name tags for the three places (`map.tag.forest`, `map.tag.quarry`, `map.tag.iron_mine`, a card like any building's). The card (`map.card.title`) says what is left today and what a swing costs (`map.card.stock`), what tool is needed if the farmer has none (`map.card.toolhint`), who is here (the Foreman, at the quarry, with his Chat button), and **Enter** (`map.card.go`); a place not yet open says when it opens and offers OK. There is no bench on the map any more, and no instant gathering.

**Walking screen** (`space`, argument the place id): the farm's own canvas on the place's ground (a green forest; the quarry and the mine are the approved mine scenes: a clearing under a crescent rock face). Controls, in the farm's design units: Leave (`space.leave`, round ‹ at the top left; Android Back does the same), the place's name (`space.name`) and what is left today in words (`space.stock`), coins (`space.coins`), stamina (`space.stamina`), the satchel (`space.satchel`, opens the satchel panel over the place), zoom in and out (`space.zoomin`, `space.zoomout`) and the round action button (`space.action`: **Chop** by a tree with an axe icon, **Mine** by a rock or ore with a pickaxe icon, **Leave** elsewhere). A tap on open ground walks there; a tap on a tree, rock or vein walks to it and takes one (the toast says what was taken and what is left, or why not). Pinch and drag work as on the farm. The screen frees its ground when it is left.

**Tool shop** (`toolshop`, from the Foreman's chat button **Tools ›** `talk.shop`): the Foreman's portrait and a board of rows, one per tool (`toolshop.row.axe`, `toolshop.row.pickaxe`) with a name, what it is for, a line saying why it cannot be bought yet (`toolshop.why.<id>`) and **Buy · price** (`toolshop.buy.<id>`, greyed when it cannot be bought) or **✓ Owned** (`toolshop.owned.<id>`). Coins are shown (`toolshop.coins`); the back button (`toolshop.back`) returns to the chat exactly as it was.
