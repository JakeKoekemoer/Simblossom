# Appendix C — Story bible, quests and dialogue (draft 1)

The owner asked for a full story that can be revised later (OWN C13). Everything here becomes **data** in `content/story/*.json` (format in §C9) so it can be rewritten without touching code. Lines marked **(DES)** are taken word-for-word from the approved design.

## C0. Writing rules
- British English (the design uses "colour", "neighbours", "jumper").
- Warm, practical, lightly funny. Setbacks are real but never bleak. No villains with faces: "the distributor" is a company, not a person.
- Residents are named by role (Shopkeeper, Café owner, School cook, Care worker, Delivery driver, Neighbouring grower, Market regular, Chef). No proper names except the player's and the farm's (player-chosen).
- Residents speak to the player as "you". When they speak *about* the player, use the pronoun tokens `{they}`, `{them}`, `{their}` (set on New farm: she/her, he/him, they/them, DES) and write sentences that work for all three ("I told {them} so", not "{they} is").
- Tokens: `{player}` player name, `{farm}` farm name, `{season}`, `{weekday}`.
- No clocks or deadlines in any line. Orders always say "no deadline".
- Every scene is short: a player can read it in under a minute. Choices never lock content; at most they change the next line.

## C1. Residents

| Role | About (DES) | Where to find them | Likes (gifts, slip items) | Birthday |
|---|---|---|---|---|
| Shopkeeper | Runs the general store and hears everything first. | General store, every day | Crisp greens, a chat (DES) → lettuce, carrot, pickles | Summer 6 |
| Café owner | Waiting for the café to reopen. Bakes when nervous. | Outside the café (before it reopens); in the café after; market square on Sundays | Lettuce, strawberries (DES) → jam | Spring 15 (DES) |
| School cook | Feeds 60 children on a tight budget. Keeps lists. | General store on weekday mornings (Mon–Fri); market square on Saturdays | Potatoes, carrots (DES) → bread | Autumn 20 |
| Care worker | Brings flowers to the residents every Friday. | General store on Fridays; market square on Sundays | Sunflowers (DES) → flower bundle, honey | Winter 9 |
| Delivery driver | Used to drive for the distributor that left town. | Bus stop on Saturdays (DES); the co-op depot, still Saturdays, once the Chapter 4 depot talk is done | Anything on time (DES) → eggs, bread, apples | Summer 23 |
| Neighbouring grower | Has land across the river and nobody to sell to. (Chapter 3) | The mill on weekdays from Chapter 3; market square on Saturdays and Sundays | Compost, honey, pumpkins | Autumn 4 |
| Market regular | A weekend market visitor with opinions. | Market day results (DES), market square on market days | Blueberries, strawberries | Spring 26 |
| Chef | Trained in the city, came home to cook what grows here. | Outside the Old Inn on Sundays once you have the notebook; in the inn every day from Lv2 | Tomatoes, wild mushrooms, honey, anything Exceptional | Winter 18 |

**The Chef** has 3 everyday lines per chapter in the C0 voice, for example: "A good tomato needs nothing. A bad one needs a chef." / "The city taught me knives. This valley taught me patience." / "Bring me something I can't buy. That's the whole job." Thank-yous: 3♥ the Cornbread recipe and 5 compost; 5♥ 10 iron and 400 coins "for the first season's tomatoes". The Chef knows nothing about the order-slip twist and must never hint at it (C10).

**Chat lines.** Each resident has, per chapter, 3 everyday lines (picked in order, then repeated last), plus a birthday line and a thank-you at 3 and 5 hearts. A thank-you gives a one-off item (items only, no new art): Shopkeeper 3♥ 5 compost, 5♥ 20 timber; Café owner 3♥ 2 jam, 5♥ 300 coins "for the first year's lettuce"; School cook 3♥ 6 eggs, 5♥ 2 flour; Care worker 3♥ flower bundle, 5♥ 10 paint; Delivery driver 3♥ 10 timber, 5♥ iron 6; Neighbouring grower 3♥ 5 compost, 5♥ 10 pumpkin seeds; Market regular 3♥ 1 strawberry jam, 5♥ 2 blueberry bush seeds.

Everyday lines (Chapters 1–2; write further chapters in the same voice, 3 per resident per chapter — Phase 10 task):
- **Shopkeeper:** "Rain's coming, my knee says. My knee's usually right." / "People used to drive into town for greens. Some of them have stopped." / "That roof of yours — I've got a ladder and opinions, whenever you're ready."
- **Café owner:** "I've baked three cakes this week and nobody to sell them to. Want one? Don't answer, take it." / "When the café was open, this whole corner smelled of toast." / "Patch the roof, paint the shutters, and I'll have the kettle on by Saturday." (DES)
- **School cook:** "Sixty lunches, one budget, and a fridge that hums in B flat." / "I write everything down. Habit from a job I didn't like much." / "Your potatoes held up beautifully in the soup. Don't let it go to your head."
- **Care worker:** "Fridays are flower days. The residents count them." / "One of them used to farm. He says your rows are crooked, which means he likes you." / "Sunflowers make a room feel like it's facing somewhere."
- **Delivery driver:** "Seven years I drove their vans. Then one Tuesday, no more depot." / "The bus brings Saturday people. Saturday people buy strawberries." / "If you ever need a hand with a cart, I know where the potholes are."
- **Market regular:** "Best berries in the square. Same again next week?" (DES) / "I come for the bread and stay for the gossip. There's no bread yet. Fix that." / "Exceptional ones first, always. I can tell from here."

## C1b. Spring holidays at Grandpa's (OWN G29–G33, the practice farm)

The practice farm (D3) is a memory. A child version of the player spends the spring holidays on Grandpa's farm; Grandpa shows them around, one lesson at a time. The player's own look is drawn smaller; Grandpa is a paper doll that walks beside the child. The 58 lessons are the same, told as a conversation. From 0.2.0 three more follow the harvest: open the cottage, press Cook, make a Lettuce salad.
- **Speakers.** `grandpa` (the default), `child` (a short reply under Grandpa's line, at most 90 characters) and `narration` (centred italics, no portrait). The first step is narration; the last is Grandpa saying goodbye (button "Say goodbye").
- **Grandpa's voice.** Warm, dry, patient, short sentences. He calls the child `{name}` now and then, not in every line. He never hurries the child: "no deadline" applies. He never explains more than the step needs.
- **The child's voice.** Curious and a little cheeky ("It's taller than me!"). Replies are optional and sparse, about one step in four.
- **Rules.** Role names only ("Grandpa" is a role, like Shopkeeper). No other named people. British English. No clocks or deadlines, and no pronouns for the child except through the `{name}` token (the child's own words are first person). Each message is at most 280 characters including the reply. "Practice" is said once, in the first step: nothing here is kept, and the player can skip.
- **Tokens.** `{name}` is the player's name. The story tokens of C0 work too.
- **Memory only.** Nothing in the adult story depends on the holidays. Two light echoes: a line added to page 6 of C2 and a thought in the arrival letter scene ("Grandpa would have liked this place.").

## C2. Intro storybook — "The Last Commute" (OWN C11, non-interactive)

Shown once, when the practice farm ends (finished or skipped), before the real farm loads. (Pressing **Begin** on New farm opens the practice farm first: see D3.) Seven storybook pages: two about the holidays ending (OWN G33), then the five of "The Last Commute"; each page: a simple illustration drawn in code (Hedgerow Tales palette, ink outlines, no characters' faces), a Fraunces heading, 1–3 sentences in Nunito. Tap or "Next ›" turns the page; "Skip" (top right) goes straight to the farm. Can be replayed from the Journal (Story tab → "Read the beginning again"). Second-person narration avoids pronouns.

| Page | Illustration (code-drawn) | Heading | Text |
|---|---|---|---|
| 1 | A farm lane in spring, a sign post, a bus at the end, a small figure and a taller one with a stick waving | The end of the holidays | Grandpa walked you down the lane to the bus. "Keep growing things," he said, and waved until the bus turned the corner. |
| 2 | A plain night sky over a city skyline, a single lit window; no characters | Twenty-five years later | School ended. Years went by the way they do. |
| 3 | Grey-blue city blocks in rows, a bus, many small identical windows, rain lines | Every weekday, the same | You took the 7:40 bus to a warehouse office, checked stock lists against deliveries, and took the 18:10 bus home. Then you did it again. |
| 4 | A desk with a monitor showing columns, crates of produce by a skip | The numbers never matched | Perfectly good food went in the skip because it arrived a day late, or looked a bit odd. Small growers couldn't get on the trucks at all. You wrote it all down. Nobody read it. |
| 5 | An envelope on a desk, a box of desk things | A notice on a Tuesday | The department was "restructured". You got a modest final payment and a box for your mug. |
| 6 | A small rented room at night, a lamp, a saved page: a field and a cottage outline | A listing you'd saved | A land-restoration lease in the countryside: neglected land, a small shack, a low rent — and a long lease if you bring the land back to life. The photo reminded you of Grandpa's farm. You read it again. Then you signed. |
| 7 | A country road, the bus pulling away, hedgerows, the golden-hour scene (`scenes/golden_hour` cropped) | The end of the line | The bus left you at a sign post with a key and a letter. Somewhere past the hedges was a patch of ground with your name on the lease. |

(The page 7 illustration may reuse `scenes/golden_hour`. The bus stop Lv1 "Sign post" art can sit in the foreground.)

## C3. Prologue · Arrival
*Journal blurb (DES):* "You stepped off the bus with a key and a letter."

**Starts:** after the intro. Farm screen, farmer standing at the road edge of the farm (spawn point in farm layout).

**Opening scene (letter, full-screen card, then dismiss):**
> **The lease office:** "Welcome to the restoration lease. The land is yours to work for as long as it's improving. Rent is due in instalments when you're able — there's no penalty for a slow start. The shop in the village holds the lease book. Good luck. P.S. The roof leaks."

**Objectives (in order; each shows in the journal and the HUD task chip):**
| Id | Text | Hint | Completes when |
|---|---|---|---|
| p1 | Open up the cottage (DES) | Tap the cottage | Farmer arrives at the cottage and the card opens |
| p2 | Clear the first field (DES) | Clear 6 overgrown plots with the hoe | 6 home-field plots cleared |
| p3 | Plant your first seeds (DES) | Pick Seeds, then press Plant | 6 seeds planted |
| p4 | Water them | Pick the watering can | 6 planted plots watered |
| p5 | Go to bed | Tap the moon, or the cottage | Day ends |

**Scene at p1 (cottage card first open):**
> (Farmer thought, italic) "One room, a hard bed, and a tin roof that sings when it rains. It's a start."
> A paper bag on the step: 12 lettuce seeds, 6 turnip seeds, and a note: "Welcome. Lettuce is quick, turnips are forgiving. — the shop."

From p1 on, the cottage card also shows **Cook** (B24).

Completing p5 → Chapter 1 unlocks; Morning summary shows "The shop left you a welcome note" (opens Journal).

## C4. Chapter 1 · Bare Ground
*Blurb:* "Honest work on a patch of ground that's finally yours."

| Id | Text | Hint | Completes when |
|---|---|---|---|
| c1a | Harvest your first crop | Ready crops have a full basket icon | Any harvest |
| c1b | Meet the shopkeeper | Map → General store | Opened the store chat |
| c1c | Sell your first produce | Store counter, weekdays | Any store sale |
| c1d | Mend the roof | Ask the shopkeeper on Buildings & upgrades | Farmhouse reaches Lv2 |
| c1e | Patch the polytunnel | Tap the greenhouse | Visit greenhouse card after c1c (free, instant, unlocks 3 beds) |
| c1f | Deliver order slip #13 | Journal → Order slips | Slip #13 delivered |
| c1g | Pay the first lease instalment | 400 coins, at the store | Paid via store chat choice "Pay the lease (400)" |

**Store scene — first visit (c1b):**
> **Shopkeeper:** "So you're the one who took the old place on. Brave. The last tenant grew mostly nettles."
> **Shopkeeper:** "I keep the seeds, the lease book and everybody's business. Two of those I'll share."
> Choices: "What does the village need?" → "Fresh things. We lost the bus most days, then the café, then half the shelves. Bring me greens and I'll sell them." · "Any advice?" → "Water in the morning, sell on weekdays, and the market's busier when the sun's out."
> (End) Shop tutorial card: "The store buys produce on weekdays at a steady price. The weekend market pays more."

**Order slip #13** (arrives the night after c1c):
> Lines: 8 lettuce, 6 potatoes (DES). One address: "School kitchen · side gate".
> Slip note (DES): "The first slip. Signed only 'the kitchen'."
> Delivered → +180 coins (fixed for this slip, DES), School cook +30.

**Lease payment scene (c1g):**
> **Shopkeeper:** "Four hundred, all there. I'll write it in the book. There — you're a proper tenant now, not a rumour."
> **Shopkeeper:** "Next instalment whenever the land can stand it. The lease isn't a race."

Chapter end card: "You did a full day's work that made your own future a little better. Then you did it again — and this time it felt like yours." → Chapter 2.

## C5. Chapter 2 · A Small Routine (DES tasks)
*Blurb (DES):* "The village is noticing your produce."

| Id | Text (DES) | Hint (DES) | Progress | Completes when |
|---|---|---|---|---|
| c2a | Lettuce for the shop | Sell lettuce to the general store | 0/6 | 6 lettuce sold at the store counter (or the "Sell 2 lettuce" chat choice, DES) |
| c2b | Deliver order slip #14 | Three addresses, one cart | 0/3 | Slip #14 delivered |
| c2c | Help reopen the café | Give timber, paint and coins | 0/4 | Café restoration complete |
| c2d | Try the weekend market | Stalls open Saturday and Sunday | Sat | One market day run |

Also in Chapter 2 (not tasks): land parcels go on sale, with the footbridge note from across the river (C13); the School cook gives the first hen (scene below); the Delivery driver can be met at the bus stop on Saturdays; Market regular appears at the first market.

**Store scene — the order slip question (DES lines):**
> **Shopkeeper:** "Morning! The café's been asking after your lettuce again. And another of those order slips came. Different handwriting, same neat little columns." (DES)
> Choice "Who keeps sending these?" (DES) → **Shopkeeper:** "Couldn't rightly say. Different folk drop them in. Funny thing: the school cook was in yesterday asking the very same about you." (DES)
> Choice "Sell 2 lettuce · +28" (DES) → **Shopkeeper:** "Lovely, crisp as anything. That's the shelf full for the week. Folk had started driving to town for greens." (DES)

**Order slip #14** (arrives the morning Chapter 2 starts):
> Lines and addresses (DES): Café · round the back — 6 lettuce; School kitchen · side gate — 10 potatoes; Care centre · front desk — 2 punnets of strawberries (= 2 strawberries).
> Slip note (DES): "Same neat columns as last week. Different handwriting."
> Delivered → +210 coins (DES), Café owner, School cook, Care worker +30 each (DES).
> Clue card (DES): "We all order on the same paper now. The school cook started it. Easier for you, she said." — *Pronoun fix:* the School cook's pronoun in this line is "she" in the design; keep it (it refers to the School cook, not the player).

**Café restoration (DES):**
> Before: **Café owner:** "Patch the roof, paint the shutters, and I'll have the kettle on by Saturday." (DES)
> After: **Café owner:** "Kettle's on! I'll want your greens every week now." (DES)
> Result (DES): "It now places a small weekly order for greens, and the café owner joins the pooled order slips."

**First hen scene** (night after c2b is delivered; morning note "The school cook left a crate by the gate"):
> A crate with a hen and a note: "She was a school pet. The children say she lays better in the countryside. Please send eggs back for the kitchen sometimes. — the kitchen"
> Effect: coop gets 1 hen.

**First market (c2d) — results scene:** the Market regular line (DES) "Best berries in the square. Same again next week?" (if no berries were sold: "Good stall. Bring berries next time and I'll bring friends.")

**Delivery driver first meeting** (bus stop, a Saturday, any time in Ch2):
> **Delivery driver:** "You're the one with the lettuce. I've seen your crates go past."
> **Delivery driver:** "I drove for the distributor for seven years. Big trucks, tight windows. Half of what we carried came back."
> Choice "I worked for them too — in the office." → **Delivery driver:** "No! Stock lists? Then you're the reason my delivery notes never matched." (laughs) "Small world. Smaller village."
> Choice "Why did they leave?" → **Delivery driver:** "Not enough money in small towns, they said. Plenty of food, though."

Chapter end (all 4 tasks): "The village is starting to set its week by your farm." Mill note appears on the village map (DES): "the miller's family asks for help once the café reopens." → Chapter 3.

## C6. Chapter 3 · More Than One Farm
*Blurb:* "Your farm is becoming useful to other people."

| Id | Text | Hint | Completes when |
|---|---|---|---|
| c3a | Meet the neighbouring grower | The mill on weekdays, the market square at weekends | Chat with them |
| c3b | Try compost on three plots | Tap a plot, then Details → Compost | 3 compost uses |
| c3c | Help restock the store | Buildings & upgrades → General store | Store Lv2 |
| c3d | Sell a neighbour's goods at market | Supplier board at the market square | 1 supplier good sold at market |
| c3e | Help restore the mill | Buildings & upgrades → Mill | Mill Lv2 |
| c3f | Fill three pooled order slips | Journal → Order slips | 3 recurring slips delivered during Ch3 |
| c3g | Run a stall with six different items | Market stall (needs the Awning stall, Lv2) | One market day with 6+ distinct items |

**Neighbouring grower scene (c3a):**
> **Neighbouring grower:** "You're the new one. I've got pumpkins rotting in a shed across the river because there's no one to sell them to."
> **Neighbouring grower:** "Your soil's tired, by the way. I could tell from the bridge. Compost. Rotate. Don't plant lettuce on lettuce."
> Choice "Show me?" → tutorial card: soil labels, compost, rotation (+5 fertility for a different crop).
> Choice "I could sell your pumpkins at my stall." → "Could you? I'll put some honey and eggs on the board too." (unlocks supplier board, B18)

**Pooled slips in Chapter 3** — recurring slips now arrive as one larger slip per week with 2–4 addresses, printed on identical paper. Notes rotate:
- "Same paper again. Someone's ruled the columns by hand."
- "One line is crossed out and rewritten in a different pen: '12 carrots' became '14 carrots — growing boys'."
- "Some of these quantities are tiny. Two potatoes? For a business?"
- "The delivery note says 'consolidated order — thank you for your patience'."

**Mill restored scene (c3e):**
> **Neighbouring grower:** "My grandmother ground corn here. Now we can again. Bring corn, take flour. The café will want bread one day — I've heard her talking about it."

Chapter end: "You've noticed the slips come from many hands but one plan." → Chapter 4. A new building tag on the map: "Co-op depot · Chapter 4" becomes "Co-op depot · ask the delivery driver".

## C7. Chapter 4 · The Supply Line
*Blurb:* "Security is on offer. The terms look familiar."

| Id | Text | Hint | Completes when |
|---|---|---|---|
| c4a | Talk to the delivery driver about the depot | Bus stop, Saturdays | Scene played |
| c4b | Restore the depot's delivery area | Buildings & upgrades → Co-op depot | Depot Lv2 |
| c4c | Make room for more stock | Upgrade storage | Storage Lv3 |
| c4d | Fill the big order (slip #20) without emptying your stall | Pack slip #20, and run a market the same week | Slip #20 delivered and a market run with 4+ items in the same week |
| c4e | Read the distributor's offer | It came in the order box | Contract screen opened |
| c4f | Ask three neighbours what they think | Chat to residents | 3 contract-opinion lines heard |

**Depot scene (c4a):**
> **Delivery driver:** "That depot's been boarded up since they left. I keep thinking: one loading dock, one shared van, everyone's small orders in one run."
> **Delivery driver:** "You know stock rotation better than anyone here. You'd see how to make it work."
> **Delivery driver:** "Also — the distributor's sniffing round again. Restructuring the region, they call it."

**Slip #20** (arrives after Depot Lv2): 30 items across 4 addresses (Café 8 lettuce, School kitchen 10 potatoes + 4 carrots, Care centre 4 sunflowers, Shop 4 eggs). Note: "Signed by five different people. One of them is the delivery driver."

**The offer (c4e) — Contract screen** (new screen, DES style; a letter card left, terms card right):
> "Exclusive regional supply agreement. The distributor will collect your produce weekly at a guaranteed price (wholesale + 20%). In return: all produce to be sold exclusively to the distributor; no direct sales to local shops, cafés or institutions; minimum weekly volumes set by the distributor."
> Buttons: "Keep it in the journal" (closes, no decision) · "Talk to the neighbours". The screen states "There's no deadline on this." There is no accept button yet — the decision is the Finale.

**Opinion lines (c4f)** — one per resident when asked "What do you make of the offer?":
- **Shopkeeper:** "Good money. Steady money. I'd lose my greens, but I'd not blame you. Rent's rent."
- **Café owner:** "I'd miss you terribly. I'd also understand. Can I have that in writing, as a cake?"
- **School cook:** "I've signed contracts like that. They're very kind until they aren't."
- **Care worker:** "Whatever you choose, the residents still want their Friday flowers. That's not a hint. It's a bit of a hint."
- **Delivery driver:** "Minimum volumes set by them. Prices set by them. I know that van. I drove it."
- **Neighbouring grower:** "Guaranteed price is a nice phrase. Ask who guarantees it next year."
- **Market regular:** "Does this mean no market? I'll riot. Politely."

Chapter end: "The offer looks like the security you once wanted. It also looks like the job you left." → Chapter 5.

## C8. Chapter 5 · The Other Side of the Ledger, Finale and endings

### Chapter 5 objectives
| Id | Text | Hint | Completes when |
|---|---|---|---|
| c5a | Lay out all your order slips | Journal → Order slips → "Lay them out" | Reveal scene played (needs slips #13, #14, #20 delivered) |
| c5b | Go to the meeting at the depot | Village map → Co-op depot | Meeting scene played |
| c5c | Prepare the biggest market yet | 8 different items on the stall | Stall set with 8+ distinct items (needs Market stall Lv3) |

**Reveal (c5a) — "Lay them out" (journal page shows all delivered slips side by side):**
> The same ruled paper. The same neat columns. Five kinds of handwriting: the café owner's loops, the school cook's capitals, the care worker's tiny print, the shopkeeper's pencil — and the delivery driver's block letters on every delivery note.
> (Farmer thought) "It isn't one big buyer. It's everyone. They've been pooling their orders so a small farm could fill them."
> Clue recap card lists every clue the player found (C10), so the twist feels earned.

**Meeting (c5b) — at the depot:**
> **Delivery driver:** "You worked it out. We wanted to tell you, but we didn't want you to feel you owed us."
> **School cook:** "Each of us alone was too small to get a delivery. Together we're a decent order. I started the paper. Old habit."
> **Café owner:** "And your farm was the first one that turned up every week."
> **Shopkeeper:** "We want to make it proper. A producer-owned cooperative. Your farm, the neighbour's, whoever joins. Shared van, shared order board."
> **Neighbouring grower:** "Nobody's asking you to choose today. But we'd like you in."

### Finale · A Different Kind of Success
Starts when c5c is done: the **Big market** (a special market day on the next Saturday or Sunday): visitors ×1.5, neighbours' stalls beside yours (cosmetic), and the **first coordinated delivery** plays automatically after the market (scene: the cart and the shared van leave the depot; +1 heart with every met resident).

Then the **Finale choice screen** (new screen, golden-hour backdrop, two cards, no timer, "You can take your time" printed):
- **Accept the exclusive contract** — "Focus on one large commercial farm. Steady guaranteed income every week."
- **Join the cooperative** — "Keep control of your farm and help run a shared network with your neighbours."
A "Not yet" button returns to the farm; the choice can be made any later day from the Journal.

**Ending A — Commercial farm** (not framed as failure):
> **Shopkeeper:** "Well. You'll be the biggest grower in the valley. I'll still sell you seeds — at the full price, mind."
> **Delivery driver:** "The co-op'll go ahead. We'll be fine. You know where the depot is if you ever want a coffee."
> Narration: "The distributor's trucks come every Monday. The farm grows. The work is steady and the future is secure — and some evenings you still walk down to the market, just to see who's there."

**Ending B — The cooperative** (intended emotional resolution):
> **Café owner:** "I'm making a cake shaped like a delivery van. It's not going well. It's going to be delicious."
> **School cook:** "I'll do the paperwork. You do the stock rotation. Nobody else is allowed near the columns."
> Narration: "The shared van leaves the depot on Tuesdays. Your farm is still yours. You're not the only one carrying it anymore."

Both endings: the golden-hour image of the farmer looking over the farm (farm map at golden-hour tint, zoomed out, farmer at the cottage) + credits (skippable, "Credits · View" also in Settings, DES).

## C9. Post-game (both endings)
- No end date, no lockout. All systems continue.
- **Cooperative:** co-op order board at the depot (weekly combined orders from all buyers, larger, +20% at depot Lv3); depot Lv3–5 upgrades unlocked; neighbours' produce at your stall (as Market stall Lv5) regardless of stall level.
- **Commercial:** a weekly "distributor collection" slip in the order box: a fixed list (20–40 items of what you grow most), paid at wholesale +20%, no penalty if not filled. Village recurring slips continue at half frequency. Depot upgrades remain available (the co-op still exists).
- Either way, residents' lines change to post-game lines (3 each, write in Phase 10).

## C10. Twist fairness — clue map (must all exist)
| # | Clue | Where |
|---|---|---|
| 1 | Slip #13 signed only "the kitchen" (DES) | Slip note |
| 2 | "Different handwriting, same neat little columns" (DES) | Shopkeeper, Ch2 |
| 3 | The school cook asks the same question about you (DES) | Shopkeeper, Ch2 |
| 4 | "We all order on the same paper now. The school cook started it." (DES) | Slip #14 clue card |
| 5 | Tiny quantities that make no sense for one business | Ch3 slip note |
| 6 | "Consolidated order" delivery note | Ch3 slip note |
| 7 | School cook: "I write everything down. Habit from a job I didn't like much." | Everyday line |
| 8 | Delivery driver's interest in stock rotation | Ch4 depot scene |
| 9 | Slip #20 signed by five people, one is the driver | Ch4 slip note |
Do not reveal before Chapter 5. On replay all clues are visible in the journal's Story pages.

## C11. Data format (`content/story/*.json`)
```jsonc
// chapters.json
{ "chapters": [ { "id": "ch2", "label": "Chapter 2", "title": "A Small Routine",
    "blurb": "The village is noticing your produce.",
    "unlock": { "chapterComplete": "ch1" },
    "objectives": [ { "id": "c2a", "text": "Lettuce for the shop", "hint": "Sell lettuce to the general store",
        "predicate": { "type": "SellToStore", "item": "lettuce", "count": 6 },
        "goTo": "screen:GeneralStore" } ],
    "onComplete": { "scene": "ch2_end", "unlockChapter": "ch3" } } ] }
// scenes.json: { "id", "location", "trigger", "lines": [ { "speaker": "shopkeeper"|"farmer"|"narration"|"letter", "text", "choices": [ { "text", "next", "effects": [...] } ] } ] }
// slips.json: { "id": 14, "lines": [ { "item", "qty", "address" } ], "note", "clue", "reward": { "coins": 210, "friendship": { ... } } }
// residents.json: role, about, schedule (weekday → location), likes, birthday, lines per chapter, thank-you gifts
```
Predicate types (closed set; add new ones only with tests): `ArriveAt`, `ClearPlots`, `PlantCount`, `WaterCount`, `DayEnded`, `HarvestAny`, `Harvest(item,count)`, `SellToStore(item?,count)`, `OpenChat(resident)`, `BuildingLevel(building,level)`, `DeliverSlip(id)`, `RecurringSlipsDelivered(count)`, `PayLease(amount)`, `MarketRun(minDistinctItems?)`, `CompostUses(count)`, `SupplierGoodSold`, `SceneSeen(id)`, `OpinionsHeard(count)`, `StallDistinctItems(count)`, `Flag(name)`, `KitchenRequestsDone(count)`, `DishCooked(dish?)`, `StarsEarned(count)`.
Validation at load: every reference resolves, every chapter is reachable, no objective can complete before its prerequisites (V2 §19 "Story flags cannot skip required prerequisites").

## C12. Bench thoughts (`content/story/bench-thoughts.json`, SB-27)
The farmer's thoughts on the bench follow the same voice as the rest of the story (C0): British English, warm, lightly funny, no clocks, no deadlines, never a fact the player could not know yet, and the twist clues stay in C10. A line carries `set` (farm or village), optional `season`, `weather`, `chapter` (the first chapter it can appear in) and `untilChapter`, and `when`: conditions over the known facts `hasHen`, `hasRod`, `cafeOpen`, `legendaryCaught`, `pondFished`, `clutterRemaining`, `charmLabel` and `finaleReached`, written `name`, `!name`, `name>N`, `name>=N`, `name<N` or `name=N`. The validator checks that every id is unique, every condition names a known fact, no line mentions a clock or a deadline, and the minimum counts: 10 plain lines for each season, 3 for each of chapters 0 to 5, 3 for the finale and 12 for the village square. The chooser picks with the `bench` random stream and never repeats any of the last five shown (kept in the save). Nudges toward the pond or the rubbish are phrased as a wondering, never as a task.

## C13. The kitchen, the Old Inn and the river (0.2.0)

**Starter-chain request lines** (B25):
| Id | From | Line |
|---|---|---|
| K1 | Shopkeeper | "You've a kitchen in that shack? Prove it. Something green, if you please." |
| K2 | Care worker | "Two of the residents have no teeth and strong opinions. Something soft?" |
| K3 | Café owner | "I can't open yet, but I can practise. Bring me something in a jar." |
| K4 | School cook | "Sixty children, one pot. Show me a soup that stretches." |
| K5 | Market regular | "Toast without jam is just warm bread. Fix that." |
| K6 | Care worker | "Not to eat. For the dining room table. It still counts as cooking." |
| K7 | Delivery driver | "Long drives, bad sandwiches. Anything with a vegetable in it." |
| K8 | Shopkeeper | "Someone left this on my counter years ago. Belongs to a proper cook, I'd say." |

K3's line is for a closed café. If the café has already reopened when K3 pins, a second line is used (written by the Phase 23 run, for the owner to review).

**Footbridge note** (a letter card, when land goes on sale), signed "a neighbour across the river", before the player has met the Neighbouring grower:
> "There's good ground over the river. Nobody's crossed that bridge in years."

**Still to be written by the Phase 23 run**, in the C0 voice, and listed in DECISIONS for the owner to review: the Chef's first meeting and remaining chapter lines, the inn reopening, weekly-request lines, Morning summary rows, tip cards, Field guide pages, Grandpa's three cooking steps, and level and item text.
