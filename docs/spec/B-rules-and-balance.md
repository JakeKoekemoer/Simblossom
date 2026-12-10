# Appendix B — Game rules, formulas and balance numbers

Every number here goes into JSON content files under `src/Simblossom.App/Resources/Raw/content/` (SPEC §4.6), **not** into C# constants. The C# rules read them. Each rule below gets unit tests written **before** the code (TDD, SPEC §3.10). Where the approved design shows a number, it is used and marked **(DES)**. Everything else is chosen here and may be re-tuned later by editing JSON.

Integers only for money ("coins"). Percentages are applied with `Math.Round(x, MidpointRounding.AwayFromZero)` at the end of a calculation, never in the middle.

## B1. Starting state (new farm)

| Item | Value |
|---|---|
| Date | Year 1, Spring, Day 1 (a Sunday) |
| Coins | 150 |
| Satchel | 12 Lettuce seeds, 6 Turnip seeds (gift from the shopkeeper, given in the Prologue) |
| Tools | Watering can Lv1, Hoe Lv1, Harvest basket Lv1 |
| Farmhouse | Lv1 Tumbledown shack |
| Kitchen | Lv1 Hearth, part of the cottage; opens after Prologue step p1 (B24) |
| Storage (tool shed) | Lv1 Leaky shed (60 spaces) |
| Greenhouse | Lv1 Polytunnel (3 beds) — locked until Chapter 1 task "Patch the polytunnel" completes (costs nothing, it is a story beat) |
| Chicken coop | Lv1 Hutch, 0 hens. First hen arrives in Chapter 2 (gift from the School cook). |
| Market stall | Lv1 Trestle table (4 spaces) |
| Home field | 16 plots, all overgrown (weeds), fence Lv1 Wild hedgerow |
| Other fields | Not present. Home lots "north" and "road" are empty build lots. Parcels "east" (600), "west" (900), "south" (1500) are for sale **(DES)**. Four more parcels lie across the river behind a broken footbridge (B27). |
| Debris | 8 debris spots (B11) start filled |
| Village | Store Lv1 Struggling, Café Lv1 Closed up, Workshop Lv1 Disused, Mill Lv1 Derelict (locked to Ch3), Co-op depot Lv1 Abandoned (locked to Ch4), Bus stop Lv1 Sign post, Old Inn Lv1 Boarded-up inn |
| Pace | Chosen on New farm (Relaxed default) **(DES)** |
| Stamina | 100 / 100 |

## B2. Calendar and the night

- 4 seasons in order Spring, Summer, Autumn, Winter; 28 days each; then the year number goes up.
- Weekday of day *d* (1–28): `Sunday` when `(d-1) % 7 == 0`, then Monday, Tuesday… So Day 1, 8, 15, 22 are Sundays and Day 12 is a Thursday **(DES)**.
- Store buys produce Monday–Friday. Seeds and goods can be bought every day.
- Market opens Saturday and Sunday. The stall can be set up any day; "Open the stall" works once per market day.
- The day ends only when the player confirms **Sleep** (End of day screen). No real-world clock is ever read by the simulation.

**Night pipeline (in this exact order, deterministic):**
1. **Growth** for every planted plot and bed (B5).
2. **Water drain** (B4).
3. **Nibbling** check (B6, fence Lv1 fields only, Classic pace only).
4. **Animals and trees**: eggs, honey, apples (B13).
5. **Jobs**: workshop jobs finish; compost bays turn scraps to compost; construction counters go down by 1 and buildings finish at 0 (B17).
6. **Passive sales**: farm stand, egg stand, store produce annex (B9).
7. **Story and orders**: evaluate objective triggers; deliver new order slips into the order box; queue morning notes (Appendix C); pin the next kitchen request (B25) and, on the night before a Monday, pin the weekly requests and refresh the Inn board (B25, B26; `requests` stream).
8. **Date** moves forward; on day 1 of a season, run the season change (B5.4) and the "harvest supper" (Farmhouse Lv9).
9. **Weather** of the new day is taken from the forecast; if it is Rain, every outdoor plot's water becomes 100.
10. **Morning jobs**: farmhand waters the Home field (Farmhouse Lv7); debris respawns on Mondays (B11); kitchen garden compost on Mondays (Farmhouse Lv5); sprinklers water the plots they cover (B28).
11. **Stamina** set to max.
12. **Save** (atomic, SPEC §3.8). Build the Morning summary from the events raised in steps 1–11.

## B3. Crops (10)

| Id | Name | Seasons | Seed cost | Growth days | Water/day | Yield | Base price | Wholesale | Market base | Regrow days | Sensitivity |
|---|---|---|---:|---:|---:|---|---:|---:|---:|---:|---|
| lettuce | Lettuce | Spring, Autumn | 10 (DES) | 4 (DES) | 25 (DES) | 2–3 | 12 (DES) | 11 (DES) | 14 (DES) | 0 | High |
| potato | Potato | Spring, Autumn | 12 (DES) | 6 (DES) | 20 (DES) | 3–5 | 13 (DES) | 10 (DES) | 13 (DES) | 0 | Low |
| strawberry | Strawberry | Spring, Summer | 30 (DES) | 8 (DES) | 25 (DES) | 2–3 (DES) | 28 (DES) | 24 (DES) | 32 (DES) | 4 (DES) | Medium |
| sunflower | Sunflower | Spring, Summer | 24 (DES) | 9 (DES) | 20 (DES) | 1–2 | 38 (DES) | 32 | 44 (DES) | 0 | Low |
| blueberry | Blueberry | Spring, Summer | 40 (DES) | 11 (DES) | 25 (DES) | 2–4 | 32 (DES) | 30 (DES) | 40 (DES) | 5 | Medium |
| turnip | Turnip | Spring, Autumn, Winter | 8 | 5 (DES) | 20 (DES) | 2–4 | 11 (DES) | 9 (DES) | 12 | 0 | Low |
| carrot | Carrot | Spring, Autumn, Winter | 12 (DES) | 6 (DES) | 20 (DES) | 2–4 | 15 (DES) | 11 (DES) | 15 (DES) | 0 | Low |
| tomato | Tomato | Summer | 20 | 10 (DES) | 25 (DES) | 2–4 | 18 (DES) | 15 | 21 | 4 | Medium |
| pumpkin | Pumpkin | Autumn | 45 | 13 (DES) | 30 (DES) | 1–2 | 60 (DES) | 51 | 69 | 0 | Medium |
| corn | Corn | Summer, Autumn | 18 | 12 (DES) | 25 (DES) | 2–4 | 22 (DES) | 19 | 25 | 0 | Low |

- The design satchel labels Lettuce, Potato, Strawberry, Sunflower and Blueberry as "Spring crop" **(DES)**. All 10 have Spring or a later season as shown.
- The store's seed range depends on the store level and the season (B9).
- **Stage** shown = `min(4, floor(4 × progress / growthDays))`; ready when `progress ≥ growthDays`. Asset key `crops/{id}_stage{n}`.
- **Regrow** crops (strawberry, blueberry, tomato) **(DES)**: after harvest, `progress = growthDays − regrowDays`. For strawberry that is stage 2, matching the design.
- Crop scraps: harvesting a non-regrowing crop or digging up any crop gives 1 `crop_scrap` (used by the compost bay).

## B4. Water and weather

- Plot water: 0–100. Watering sets it to **100** (DES).
- A plot counts as **watered** when `water ≥ waterPerDay` of its crop (an empty plot uses 25). The farm card shows "watered" / "needs water" in words.
- **Nightly drain:** `water = max(0, water − drain)`, `drain = 50`, or `25` on a field with fence Lv3+ ("holds water an extra day", DES). Add `+15` drain if today was hot.
- **Rain** (new day's weather): outdoor plots' water = 100. Greenhouse/polytunnel beds are indoor: rain never waters them; the building card's "Water beds" waters all its beds in one action (DES).
- **Forecast:** the next 7 days are always known (Calendar). Weather is drawn from the `weather` RNG stream when a day is added to the forecast.

| Season | Sunny | Cloudy | Rain | Hot (share of sunny days) |
|---|---:|---:|---:|---:|
| Spring | 50% | 25% | 25% | 0% |
| Summer | 60% | 25% | 15% | 35% |
| Autumn | 40% | 30% | 30% | 0% |
| Winter | 45% | 35% | 20% | 0% |

Forced weather: Spring Day 1 is Sunny. The first Rain cannot come before Day 3.

## B5. Growth

### B5.1 Each night, for each planted plot or bed
1. If the crop is out of season and the plot is outdoors → no growth, no quality change ("resting until {season}"). **Never destroyed** (OWN D18).
2. Else if watered → `progress += 1` (+1 more on a fence Lv4+ field, "grows a day faster", DES, but never more than reaching ready). Record a **care day** for quality (B7).
3. Else (dry):
   - **Relaxed:** no growth, no penalty ("Crops never wilt", DES).
   - **Classic:** no growth and `drySpells += 1` ("slow down and lose freshness", DES).
4. If `progress ≥ growthDays` → ready (stays ready forever until harvested).

### B5.2 Indoor beds
Greenhouse/polytunnel beds grow any crop in any season. Greenhouse Lv4 "Potting yard": newly planted crops in its beds start at `progress = 2` (capped at `growthDays − 1`). Greenhouse Lv5: tomato, corn and pumpkin get +1 yield in its beds.

### B5.3 Planting rules
Plant only on cleared, empty soil. Out-of-season seeds can be planted outdoors (the card warns "Out of season: it will rest until {season}") — they simply don't grow until their season. Indoors always fine.

### B5.4 Season change
Nothing is removed. Out-of-season crops show the "resting" label. Store seed list refreshes. Debris refills.

## B6. Fences (DES, 5 levels per field)

| Level | Name | Bonus | Cost per plot |
|---|---|---|---:|
| 1 | Wild hedgerow | none | 0 |
| 2 | Rail fence | No nibbling | 15 |
| 3 | Picket fence | Water drain halved (25) | 30 |
| 4 | Dry-stone wall | +1 growth per watered night | 50 |
| 5 | Walled garden | +1 yield; quality score +0.10 | 80 |

Price = plots in that field × cost per plot (DES). Bonuses stack upward (Lv5 has all of them). Upgrades go one level at a time and finish instantly with a "plop" (DES: "Upgrade builds the next level with a plop").

**Fences block walking at every level, including the Lv1 hedgerow (OWN Q2).** **Gates (checked against the art, 11 Nov):** in the design, levels 3–5 already have a gate on each field's front-left (south-west) edge: a post gap in the picket fence and the dry-stone wall, and an iron gate in the walled garden. Levels 1–2 (hedgerow, rail fence) have none. Use the art's gate position for levels 3–5. For levels 1–2, add a gap with a small authored gate in the same spot, so the gate never moves when the fence is upgraded. Leave a 3-cell gap in the nav blocker at the gate. Check every field's art (home, north, road, east, pond corner, south); if one field's gate sits elsewhere, follow its art. The owner's fallback was "the side nearest a path" for gates the art lacks, but the art does define the spot, so keeping one position across all levels wins. Log this in DECISIONS.

**Nibbling** (Classic pace only, fence Lv1 only): each night each ready-or-growing crop has a 4% chance (`events` stream) to be nibbled: yield −1 at harvest (minimum 1). Shown on the plot card as "Nibbled by rabbits". Max once per crop.

Fields (DES): Home 16 plots; North 9; Road 9; East 12; Pond corner ("west") 9; South 12; River meadow 12; Ford field 16; Hillside 16; Long acre 20 (131 plots in all). A field exists once Farm land is built on its lot (home field exists from the start).

## B7. Quality (Standard, Fresh, Exceptional)

For each crop instance keep `careDays` (watered growth nights) and `careSum`.
On each watered growth night: `careSum += 0.5 + 0.3 × (fertility / 100) + 0.2 × (inSeason ? 1 : 0)` (indoors counts as in season).

At harvest:
- `score = careSum / max(1, careDays)`
- `score −= 0.05 × drySpells` (Classic only)
- `score += 0.10` on a fence Lv5 field
- thresholds: Exceptional `≥ 0.90`, Fresh `≥ 0.70`, else Standard. Sensitivity shifts both thresholds: High `+0.05`, Low `−0.05`.

No randomness in quality. Price multipliers: Standard ×1.00, Fresh ×1.25, Exceptional ×1.60. Quality is always shown as a word plus its icon (DES `ui/icons/standard|fresh|exceptional`).

Inventory stacks are per (item, quality).

## B8. Soil

- Fertility 0–100. Newly cleared plot: 60. Labels (words, DES "Soil · Good/Rich"): Poor < 30 ≤ Fair < 50 ≤ Good < 85 ≤ Rich.
- Harvest of a non-regrowing crop: −8. Regrow harvest: −3. Minimum 10.
- Rotation: planting a crop different from the plot's last harvested crop: +5.
- **Compost** (DES "Compost ×3", "soil becomes Rich (+1 berry next harvest)"): sets fertility to `max(fertility, 85)` and marks `richBonus` = next harvest +1 yield. Can't use on a plot already Rich with the bonus pending.
- Fertility < 30 → yield −1 (minimum 1). Low fertility never blocks planting.

## B9. Selling and buying

### Store counter (DES)
- **Sell** tab (Mon–Fri only; on weekends it says "The store buys produce and fish on weekdays. At the weekend, sell them at the market stall." and the Open the stall button becomes the main action): it works like Buy (31.3): rows for what is in the satchel (tap to add one, "All" for the whole stack) go into the basket, which shows the total and a "Sell for N" button; each line pays `wholesale × qualityMultiplier` per item, rounded once per line. Stock in the shed or crop store is listed greyed out with "In the shed"; tapping it says to bring it to the satchel first. Selling is all or nothing. No daily limit (OWN D17).
- **Buy** tab (every day): seeds by season and store level; goods: Compost 15 (DES), Fence panel 20 (DES, decoration), Timber 6, Stone 8, Paint 25; from Store Lv2 also Iron 30 and Wicker 10 (Workshop Lv3: Timber 4).
- Store Lv1 seed range: lettuce, turnip, potato, carrot (whatever is in season). Lv2+: all crops in season. Blueberry is sold as "Blueberry bush" (DES). The counter explains an empty or short seed shelf in one line naming the store level that sells more (P22.2); the store holds no stock, so nothing ever sells out.
- **Off-season produce (0.2.0):** the Buy tab also sells **picked produce** of crops that are out of season, from the store's usual range (Lv1: lettuce, turnip, potato, carrot; Lv2+: all ten). Always **Standard** quality, at **2 × the crop's wholesale price**. It never runs out.
- Store Lv3 "Produce annex": wholesale prices +10% at the counter.
- Basket rules (DES): tap item adds 1, "−" removes 1, "Buy for N" pays; greyed with reason when empty or too costly.

### Passive sales (night step 6)
- **Farm stand** (build menu, 300, DES): holds up to 8 items the player puts in it (card "Stock the stand"). Sells up to 4 per night at wholesale × quality.
- **Egg stand** (Coop Lv5): sells all eggs in the coop's tray each night at wholesale.

## B10. Market day simulation (DES screen, numbers here)

Inputs: stall spaces (Lv1 4, Lv2 6, Lv3 8, Lv4 8, Lv5 10), each space holds one stack (item + quality + quantity); price setting Low/Fair/High (DES ×0.85 / ×1.00 / ×1.20); weather; crowd preference; bus stop level; residents.

1. **Crowd preference** of the day (`market` stream): Vegetables, Fruit, Flowers, Preserves or Fish. Shown as "Crowd wants {x} today" (DES). **P22.3 (OWN G42):** only kinds the player can sell are drawn (weights renormalised, still one draw): something held (satchel, shed, stall), growable (seeds held, a crop planted, seeds the store sells today), buyable (store goods, the supplier board when open), gatherable (beehives, apple trees, a rod for fish) or makeable with an unlocked recipe whose ingredients can be had the same ways. Vegetables are always possible. The wish is rolled in the night (step 10) on market days and kept in flags, so it never changes during the day.
2. **Visitors** `V = 14 + bus + stallLinger + regular + farmhouseGuests + café`
   - bus: Lv2 +6 on Saturday; Lv3 +4 both days; Lv4 +6 on Sunday; Lv5 +6 both days (cumulative)
   - stallLinger: Lv2+ +3
   - regular: +1 per heart of the Market regular
   - farmhouseGuests: +4 on Saturday at Farmhouse Lv8+
   - café: +4 when the café is open (Lv2+); +6 instead once the Old Inn is Lv3+ (B26)
   - weather: Rain × 0.6 (no reduction at Market stall Lv4+, DES "rain no longer thins the crowd"); Sunny × 1.1
   - variety: ×1.10 when 4+ different items are on the stall
3. Each visitor makes up to 2 purchase attempts. For each attempt pick a stack weighted by `appeal = 1.0 (+0.5 if in the preferred category) × priceFactor` where priceFactor Low 1.3, Fair 1.0, High 0.7. Buy if a `market` roll < `0.55 × priceFactor`. Exceptional items of the same crop sell before Fresh, Fresh before Standard (DES "Exceptional quality sold first").
4. Price paid per item = `marketBase × quality × priceSetting`.
5. **Market scene (OWN Q4):** after "Open the stall" the simulation result is computed first (steps 1–4), then played back as a ~30 s animated scene on the market-square backdrop (`scenes/market_square`): visitors (simple doll figures built from the farmer layers with random looks) walk in, stop at the stall, and each purchase shows a small item icon and a coin pop with the price; stall stacks count down. A **Skip** button (top right) jumps straight to the results. Reduced effects: a 5 s fade summary instead. The scene only plays back the computed result — it never changes it.
6. Results screen (DES): per row "sold N of M · +coins", total takings, best seller, one line of feedback, unsold count "went back to the shed". Unsold → storage (overflow to satchel if storage full; never lost).

Categories: Vegetables = lettuce, potato, turnip, carrot, tomato, pumpkin, corn. Fruit = strawberry, blueberry, apple. Flowers = sunflower, neighbour's cut flowers. Preserves = every kitchen dish (B24, the flower bundle included) and honey. Eggs count as Vegetables for preference purposes.

## B11. Materials and debris

| Material | Sources |
|---|---|
| Timber | Clear a stump (2–3), store 6 (4 with Workshop Lv3) |
| Stone | Clear a rock (2–3), store 8 |
| Paint | Store 25 |
| Iron | Store 30; 1 iron from each rock with 10% chance |
| Wicker | Store 10 (Store Lv2); cutting back a bramble thicket with the hoe (1 each; more grow on bought parcels). Corrected in P22.4 to match farm-clutter.json |
| Crop scrap | Harvests/dig-ups (B3) |
| Compost | Store 15; compost bay (5 scraps → 1 compost after 2 nights); kitchen garden (Farmhouse Lv5) 1 every Monday |

**Debris spots**: 8 fixed spots on the farm meadow (listed in `content/farm-debris.json`, coordinates chosen in Phase 8 on open grass away from paths and fields: 4 rocks, 3 stumps, 1 mushroom patch). Clearing uses the hoe (stamina B12). Cleared spots refill every Monday morning. Mushrooms: 2–3 "Wild mushrooms" (forage, wholesale 10, market 12). Newly bought parcels arrive overgrown: buying turns the parcel into an empty lot with 2 hedge bushes to clear (wicker) — the lot can be built on immediately (DES "Buy turns it into an empty lot you can build on").

## B12. Stamina (OWN D16)

| Rule | Value |
|---|---|
| Max | 100 + 10 per farmhouse level above 1 (Lv10 = 190) |
| Costs (Classic) | Water a plot 2 (Can Lv2: 1; Lv3 row of 3: 2 total) · Clear weeds 4 · Clear rock/stump/hedge 6 · Plant 1 · Harvest 1 per plot · Dig up 1 · Collect eggs/honey/apples 1 |
| Costs (Relaxed) | Half, rounded up |
| Free | Walking, talking, buying, selling, menus, market, deliveries, crafting |
| At 0 | Tool actions are refused with a word message: "You're worn out. Sit on the bench for a moment, or go to bed." Everything free still works. |
| Bench | Farm bench next to the cottage (fixed spot in farm layout). Tap → farmer walks there and sits. Rest overlay shows "Resting…" and a filling bar; refills 8, 12 or 15 stamina per real second by bench level (SB-34: Tree stump seat, Plank bench, Garden bench; empty to 100 in under 7 s at the top level; rates in `bench.json` levels, costs in `buildings.json`; a farm saved before bench levels keeps the top level). Tap anywhere or "Get up" to stand; stands automatically when full. The game date never moves while resting. |
| Sleep | Refills to max |
| UI | HUD pill "Stamina 64 / 100" with a small leaf bar; colour is never the only cue |

The bench also exists on the village map (market square bench) for the same purpose.

## B13. Animals, bees, orchard

- **Hens**: coop capacity Lv1 1, Lv2 2, Lv3 4, Lv4 4 hens + 2 ducks, Lv5 same as Lv4 + egg stand. Each Chicken hutch built on a lot adds 1 hen (DES "One more hen: an extra egg each morning"). Hens are not bought: they arrive with coop/hutch upgrades ("A neighbour's hen needs a home").
- Visiting the coop (card "Collect eggs", DES) collects the tray and feeds the hens. A hen fed today lays 1 egg the next morning (duck: 1 duck egg). A day without a visit: no egg tomorrow, nothing else happens. Animals never die or get sick.
- Egg: wholesale 9, market 10 (DES egg "about 9 coins"). Duck egg: 14 / 16.
- **Beehives** (build, 220, DES): 1 honey jar every 4 nights (tray of max 3). Honey 30 / 36. Plots within 140 world units of the hive anchor get +1 yield (DES "Bees help nearby crops (+1 yield)").
- **Orchard** (build, 350, DES "Five fruit trees. Apples in autumn."): in Autumn, every 3 nights the trees fill to 5 apples (max 5 waiting). Apple 12 / 14. Spring: blossom (cosmetic). Farmhouse Lv6 adds 3 apple trees by the cottage (same rule, max 3).

## B14. Yield

`yield = rngInRange(min, max, "yield" stream) + richBonus + walledGarden + beehive + greenhouseLv5 − nibbled − poorSoil`, minimum 1. Shown on the plot card as a range before harvest ("Yields 2–3 · about 32 coins each", DES wording).

## B15. Inventory and storage

- Stacks **(DES, P30.29)**: a space holds one stack of one item at one quality, up to **20 in the satchel and 50 in storage**. Fish never stack (one space each). Seeds and tools use no space.
- Satchel: 20 spaces (400 items of one kind at most). Upgrades at the Workshop: Lv2 28 spaces (Wicker 6, Coins 200), Lv3 36 (Wicker 10, Iron 2, Coins 500).
- Storage (tool shed) capacity by level **(DES)**: 24 / 40 / 64 / 96 / 150 spaces. +24 per Storage shed built on a lot (DES). +6 per Harvest crates crafted (DES). (Same room in items as before for a mixed load, about twice as much for a single crop.)
- Crop store **(DES, P30.30)**: crops, fruit and flowers have a store of their own, 16 / 24 / 36 / 52 / 80 spaces by shed level, 50 to a space. The shed keeps goods, materials and crafted items. Overflow from the satchel goes to the store the item belongs to ("Satchel full · 3 sent to the crop store"). "Store all produce" sends crops to the crop store and gathered items (eggs, honey) to the shed. Unsold stall goods return to their own store. An older save has its crops moved out of the shed on load; what does not fit stays in the shed.
- Harvest when the satchel is full: items go to storage automatically ("Satchel full · 3 sent to the shed"). If both are full: harvest is refused with a message and the crop stays ready (never lost).
- Moving stacks (DES): tap a stack moves the whole stack to the other side; "Store all produce".

## B16. Workshop and mill recipes (kitchen: B24)

| Where | Recipe | Needs | Time | Effect |
|---|---|---|---|---|
| Workshop Lv1+ | Harvest crates | Timber 8 (DES) | now | +20 storage |
| Workshop Lv1+ | Rail fence ×4 | Timber 4 (DES) | now | Decoration piece ×4 |
| Workshop Lv2+ | Watering can Lv2 | Iron 2, Timber 2, Coins 150 | 1 night | Water 1 plot for 1 stamina |
| Workshop Lv2+ | Watering can Lv3 | Iron 3, Timber 4, Coins 300 (DES) | 1 night (DES) | Waters a row of 3 (DES) |
| Workshop Lv2+ | Hoe Lv2 | Iron 2, Timber 2 (DES) | 1 night (DES) | Clears/tills 2 plots at once (DES) — the selected plot and the next in its row |
| Workshop Lv2+ | Harvest basket Lv2 | Wicker 6, Coins 150 (DES) | 1 night (DES) | Picks every ripe plot in the selected plot's row (DES) |
| Workshop Lv2+ | Satchel Lv2 / Lv3 | B15 | 1 night | B15 |
| Workshop Lv2+ | Compost bay | Timber 10, Stone 4 | now | Placed by the tool shed (fixed spot); turns 5 scraps → 1 compost over 2 nights |
| Workshop Lv4+ | Planter box | Timber 3, Sunflower 1 (DES) | now | Decoration by the cottage door; market visitors +1 |
| Workshop Lv4+ | Garden bench | Timber 6, Iron 1 (DES) | now | Second rest bench (by the fields) |
| Workshop Lv4+ | Sprinkler | Iron 4, Stone 2, Coins 250 | now | Waters the plots around it, 3 × 3 (B28) |
| Workshop Lv5 | Quality sprinkler | Iron 8, Stone 4, Coins 500 | now | Waters the plots around it, 5 × 5 (B28) |
| Mill Lv2+ (Ch3) | Flour | 3 corn | 1 night; **at once from Mill Lv4** | 40 / 48 |

Bread is a kitchen dish from 0.2.0 (B24).

At the workshop and mill a recipe's ingredient quality does not matter; products are Standard unless all ingredients are Exceptional (then Exceptional). Kitchen quality is in B24. The craft screen lists exactly what is missing (DES).

## B17. Buildings, levels, costs and effects

Construction: farm buildings and village projects take **2 nights** (DES "ready in 2 days"); Workshop Lv5 makes it 1 night. One construction at a time per building. Fields and build-menu items finish instantly with a plop (DES).

### Farmhouse (10 levels, DES names)
| Lv | Name | Cost | Effect (words on the upgrade screen) |
|---|---|---|---|
| 1 | Tumbledown shack | — | Where it all starts. Max stamina 100. |
| 2 | Mended shack | 250 coins, Timber 10 | Max stamina 110. |
| 3 | Repaired cottage | 600, Timber 20, Stone 10 | Max stamina 120. |
| 4 | Family home | 1,200, Timber 30, Stone 20, Paint 4 | Max stamina 130. Pantry: cook from storage, in batches. |
| 5 | Farmstead | 2,000, Timber 40, Stone 30, Paint 6 | Max stamina 140. Kitchen garden: 1 compost every Monday. |
| 6 | Orchard cottage | 3,200, Timber 50, Stone 40, Paint 8 | Max stamina 150. Three apple trees by the cottage. |
| 7 | Stone manor | 5,000, Timber 60, Stone 60, Paint 10, Iron 10 | Max stamina 160. A farmhand lodges and waters the Home field every morning. |
| 8 | Manor with wings | 7,500, Timber 80, Stone 80, Paint 12, Iron 15 | Max stamina 170. Guests stay over: +4 market visitors on Saturdays. |
| 9 | Grand farmhouse | 11,000, Timber 100, Stone 100, Paint 16, Iron 20 | Max stamina 180. Harvest supper each season: +1 heart with everyone you've met. |
| 10 | Country estate | 16,000, Timber 120, Stone 120, Paint 20, Iron 30 | Max stamina 190. Fountain and an avenue of trees. |

### Storage (DES names and spaces)
Lv2 Tool shed 200 coins, Timber 10 · Lv3 Shed + lean-to 600, Timber 25, Stone 10 · Lv4 Red barn 1,500, Timber 50, Stone 25, Paint 4 · Lv5 Barn & silo 3,500, Timber 80, Stone 50, Iron 10.

### Greenhouse (DES names)
Lv1 Polytunnel 3 beds · Lv2 Glasshouse 6 beds: 800, Timber 20, Iron 6 · Lv3 Large glasshouse 10 beds: 1,800, Timber 30, Iron 12 · Lv4 Potting yard (seedlings start 2 days ahead): 3,000, Timber 40, Stone 20, Iron 16 · Lv5 Lantern glasshouse (+1 yield tomato/corn/pumpkin): 5,000, Timber 60, Iron 25, Paint 8.

### Market stall (DES names)
Lv2 Awning stall 6 spaces, visitors linger: 300, Timber 10, Paint 2 · Lv3 Double stall 8 spaces: 800, Timber 20, Paint 4 · Lv4 Market hall (rain doesn't thin the crowd): 2,000, Timber 40, Stone 20, Paint 6 · Lv5 Covered market 10 spaces, neighbours' produce sells beside yours (Ch3+ supplier goods, B18): 4,000, Timber 60, Stone 40, Paint 10, Iron 10.

### Chicken coop (DES names)
Lv2 Coop and run 2 hens: 300, Timber 12 · Lv3 Big run 4 hens: 900, Timber 25, Wicker 6 · Lv4 Poultry yard +2 ducks: 2,000, Timber 30, Stone 20 · Lv5 Egg stand: 3,000, Timber 40, Paint 6.

### Village projects ("Help fund this upgrade", DES)
| Building | Lv2 | Lv3 | Lv4 | Lv5 |
|---|---|---|---|---|
| General store | Restocked — full seed range, iron and wicker for sale: 400, Timber 15 | Produce annex — wholesale +10%: 1,200, Timber 30, Paint 4 | Two-storey store — one extra order slip each week: 2,500, Timber 50, Stone 30, Paint 8 | Heart of the village — +1 extra heart progress when you chat at the store: 4,500, Timber 70, Stone 50, Paint 12 |
| Café | **Restoration** (DES): Timber 40, Stone 20, Paint 6, Coins 600 — reopens, weekly greens order | Garden terrace — café orders +50% items and pay: 1,500, Timber 30, Paint 6 | Tea room — weekly sunflower order: 3,000, Timber 50, Stone 20, Paint 8 | Conservatory café — weekly jam order at 1.5× wholesale: 5,000, Timber 60, Iron 15, Paint 10 |
| Workshop | Working workshop — tools & farm items: 300, Timber 10 | Timber yard — timber costs 4: 900, Timber 25, Stone 10 | Joinery — decorations: 1,800, Timber 40, Iron 6 | Builder's yard — construction 1 night: 3,500, Timber 60, Stone 30, Iron 12 |
| Mill (Ch3 unlock) | Restored mill — flour: 1,500, Timber 40, Stone 30, Iron 6 | Mill & granary — flour jobs ×2 per night: 2,500, Timber 40, Stone 40 | Mill & millstones — flour is ground at once: 4,000, Timber 50, Stone 40, Iron 10 | Mill estate — flour wagon: deliveries need no cart trip: 6,000, Timber 70, Stone 60, Iron 15 |
| Co-op depot (Ch4 unlock) | Delivery area — combined orders, Ch4 story: 1,200, Timber 40, Stone 20 | Cooperative hub — delivery rewards +20%: 2,500, Timber 50, Iron 10 | Co-op sign — +1 heart with every resident: 3,500, Paint 12, Timber 30 | Co-op hall — post-game meeting hall: 6,000, Timber 80, Stone 60, Paint 12 |
| Bus stop | Shelter — Saturday visitors: 300, Timber 10 | Green-roof stop — more visitors, supplier notice board: 900, Timber 20, Paint 4 | Bike shelter — Sunday visitors: 1,800, Timber 30, Iron 6 | Village halt — more visitors both days: 3,500, Timber 50, Stone 30, Paint 8 |

**What the perks do (P24; numbers in `game-rules.json` under `perks`).**
- Kitchen garden (Farmhouse Lv5): 1 compost on Monday morning, to the shed first; none if shed and satchel are both full.
- Harvest supper (Farmhouse Lv9): on day 1 of a season, +1 heart with everyone met.
- Heart of the village (Store Lv5): a chat with someone who is at the store that day gives 40 points instead of 20.
- Garden terrace (Café Lv3): the café's weekly order lines are 150% of the rolled size, rounded up. Tea room (Lv4): a weekly slip for 4 sunflowers at the usual slip pay. Conservatory (Lv5): a weekly slip for 2 jars of strawberry or blueberry jam at 1.5× wholesale (×1.2 more with the depot bonus). Only one of each waits at a time.
- Mill estate (Mill Lv5): the flour wagon delivers a slip with no packing, leaving alone what is packed for other slips.
- Co-op sign (Depot Lv4): +1 heart with every resident, once, the next morning. Co-op hall (Depot Lv5): after either ending, every Wednesday all residents are at the depot.

Upgrades are never required to finish the story except where Appendix C names one (café restoration Ch2, mill Lv2 Ch3, depot Lv2 Ch4) — those are cheap enough with basic crops (each under 1,600 coins of value).

### Build menu (DES costs; empty lot → building, instant)
Farm land 100 (adds the lot's plots as a new field, fence Lv1) · Polytunnel 400 (3 indoor beds) · Chicken hutch 250 (+1 hen) · Storage shed 200 (+60 storage) · Farm stand 300 · Orchard 350 · Beehives 220. "Clear lot" refunds 50% (DES) and returns any contents to storage. One building per lot.

### Land (DES)
East meadow 600 · Pond corner 900 · South paddock 1,500. Available from Chapter 2 onward (before that the sign says "Not for sale yet"). Across the river: River meadow 2,500 · Ford field 3,500 · Hillside 5,000 · Long acre 7,500 (B27).

The Old Inn is a village project of its own (B26). The footbridge is a farm project (B27). Kitchen Lv3 to Lv5 are bought on the Farmhouse page (B24).

## B18. Supplier goods (Chapter 3+)
From Chapter 3 the Neighbouring grower offers goods at the **supplier board** (bus stop Lv3 notice board, or the market square card before that): buy at wholesale, sell at market base. Goods: Neighbour's honey (24 → 36), Neighbour's eggs ×6 (45 → 60), Neighbour's cut flowers (Flowers category, 20 → 30). Up to 6 of each per week. With Market stall Lv5, neighbours bring 2 stacks of their own produce to the market and you earn 10% commission on what sells. (P24) From Chapter 3, or at any stall level after the cooperative ending: 2 different supplier goods, 4 of each, each selling at the market's purchase chance, apart from your own goods so they take no space and no customers.

## B19. Order slips and deliveries (DES)

- Slips arrive in the **order box** on the farm (DES prop `props/order_box`) during the night (step 7) and are announced in the Morning summary ("Order slip #15 was in the box", DES).
- A slip lists lines (item × quantity) and 1–5 addresses. "No deadline" is always printed (DES).
- Deliver screen (DES): pack a crate per address (each needs its lines in the satchel or storage), then "Set off with the cart". Delivery happens instantly ("takes the afternoon but not the day", DES). Rewards: coins `= Σ(wholesale × qty) × 1.4` (×1.2 more with Co-op depot Lv3), +30 friendship points per address resident, and the slip's story clue if it has one.
- Story slips are fixed (Appendix C). Recurring slips (from Chapter 2): one per week per open buyer (Café when open; School kitchen; Care centre from Chapter 2; Shop from Chapter 3), rolled from the buyer's likes (Appendix C §C1), size 4–10 items, plus one more at Store Lv4. Unfilled slips simply wait; at most 6 waiting (older recurring ones stay, new recurring ones skip that week).

## B20. Friendship (hearts 0–5, DES)
Points 0–500, hearts = points / 100. Gains: chat once per resident per day +20 (DES: chat then button becomes "Chatted"); a liked item given as a gift (once per week per resident) +40, other gifts +15; delivery +30; birthday doubles a gift. Never decreases. A finished kitchen request or Inn board request gives +40 and does not use up the weekly gift. For the Chef, anything Exceptional counts as a liked gift. Hearts unlock nothing required, only extra lines and a thank-you gift at 3 and 5 hearts (Appendix C §C1).

## B21. Randomness
One save-level seed (from `Guid` at new farm). Named streams derived with SplitMix64 (`weather`, `yield`, `market`, `events`, `orders`, `fishing`, `bench`, `requests`). Implement our own PCG32 (≈30 lines) — never `System.Random` or `Random.Shared` in Domain/Engine — so results are identical across .NET versions. Each stream stores its state in the save.

## B22. Farm charm (SB-17 to SB-23; numbers in `content/charm.json`, `farm-clutter.json`, `decorations.json`, `farm-decor.json`)
One whole-number **charm** for the farm, worked out from its state every time it is needed (never a stored total): Clutter (each starting clutter spot while it stands, per kind: rubbish pile -6, broken crate -5, old tyre -8, rusty bathtub -10, fallen branch -4, bramble thicket -3; each filled debris spot -2) + Overgrown plots (-1 each) + Buildings (+3 per level above 1 for the farmhouse, shed, greenhouse and coop; lot buildings Orchard +8, Beehives +4, Farm stand +3, Polytunnel +2, Storage shed +1, Chicken hutch +2) + Fences (+1 per level above 1 per field) + Decorations (placed ones) + Flowers (+1 per sunflower plot at stage 3 or more, cap +10; spring orchard blossom +2) + Special (the Framed fish print +10).
**A new farm reads -100** (12 clutter spots -68, 8 debris spots -16, 16 overgrown plots -16; owner decision 14 Nov: debris counts). Clutter, decor spots and parcel clutter count only on parcels the player owns.
**Labels** (words, never colour alone): -60 or below Neglected, -59 to -20 Untidy, -19 to 19 Plain, 20 to 59 Tidy, 60 to 99 Lovely, 100 or more Charming. **Multiplier** = 1 + clamp(charm, -100, 100) / 500, 0.80 to 1.20, kept in whole thousandths and shown as a signed whole percent rounded away from zero.
**Clutter.** 12 spots on open meadow (3 rubbish, 2 crates, 2 tyres, 1 bathtub, 2 branches, 2 brambles), each blocks walking until cleared. Clearing: 3 stamina (Relaxed 2); rubbish gives nothing, a crate 2 timber, a tyre 4 coins, the bathtub 3 iron, a branch 1 to 2 timber, a bramble 1 wicker. Clutter never grows back. Each parcel (east, west, south, and the four across the river) arrives with 3 or 4 spots once bought; a parcel cannot be built on until they are cleared.
**Decorations.** 14 decor spots, 2 more per bought parcel, and the cottage wall. One per spot; a stored decoration takes 1 storage space, a placed one none. Charm: planter box +6, garden bench +8, rail fence +1 each (4 per recipe), flower bed +6, bird bath +8, lantern post +5, bunting +4, stepping stones +5, wind chime +5, scarecrow +6, Framed fish print +10 (reward only). Recipes at the Workshop; bunting (90) and stepping stones (128) also at the store from level 2.
**Prices.** Every sale of produce (store counter, market stall, farm stand, egg stand) is multiplied by the charm multiplier and rounded once per stack line (7 lettuce at 11 x 0.92 = 70.84, so 71); a market sale is rounded per customer. Order slips, lease, purchases, friendship and gifts are untouched.

## B23. Pond fishing (SB-7 to SB-15; numbers in `content/fish.json`)
14 species, five tiers. **Tier weights** (per mille, before season and weather): Common 600, Uncommon 280, Rare 100, Very rare 18, Legendary 2. Within a tier every species in season is equally likely and a species whose weather boost matches today counts double; a tier with nothing in season hands its weight to the next tier down (winter has no Very rare fish: Rare takes 118). Winter leaves minnow, stickleback, gudgeon, perch, pike and the Golden Blossom Carp in season.
| Fish | Tier | Seasons | Boost | cm | Store | Market | Shape |
|---|---|---|---|---|---|---|---|
| Minnow | Common | all | none | 4-8 | 6 | 7 | slim |
| Stickleback | Common | all | Rain | 4-7 | 7 | 8 | slim |
| Gudgeon | Common | all | Cloudy | 6-12 | 8 | 9 | long |
| Roach | Common | Spring, Summer, Autumn | none | 10-25 | 9 | 11 | round |
| Rudd | Common | Summer, Autumn | Sunny | 12-28 | 10 | 12 | round |
| Perch | Uncommon | all | Cloudy | 15-35 | 16 | 19 | round |
| Bream | Uncommon | Spring, Summer | Rain | 25-50 | 18 | 22 | big |
| Tench | Uncommon | Summer | Rain | 30-55 | 22 | 26 | big |
| Crucian carp | Uncommon | Spring, Summer, Autumn | none | 20-40 | 24 | 29 | round |
| Eel | Rare | Summer, Autumn | Rain | 40-80 | 40 | 48 | long |
| Pike | Rare | Autumn, Winter | Cloudy | 45-100 | 45 | 54 | long |
| Brown trout | Rare | Spring, Autumn | Cloudy | 25-55 | 50 | 60 | slim |
| Mirror carp | Very rare | Summer, Autumn | Sunny | 45-75 | 120 | 150 | big |
| Golden Blossom Carp | Legendary | all | Sunny | 50-70 | 800 | 1000 | big (fixed colours) |
Each species also has a base colour (HSL), a colour jitter (hue plus or minus degrees, saturation and lightness plus or minus percent) and a one-line almanac note. **Rods** (per level): bite-window bonus, bite-wait reduction, tier weight shifts taken from Common, legendary multiplier: Battered rod (Lv1) none; Mended rod (Lv2) +0.3 s, -1 s, Rare +30; Fine rod (Lv3) +0.3 s, -2 s, Rare +30, Very rare +12, legendary x2.

**The cast and the reel (SB-10; `minigame` in `fish.json`).** No stamina, no coins, and the game date never moves while fishing (it joins the free list of B12). Idle, Casting (600 ms), Waiting, Bite, Reeling, then the fish is caught or slips away. **Wait** = a random 2 000 to 7 000 ms from the `fishing` stream, minus the rod's bite-wait reduction (Lv2 1 s, Lv3 2 s), minus 1 s on a rainy day, never below 1 500 ms. **Bite window**: Classic 1 200 ms, Relaxed 2 500 ms, plus the rod's bonus (+300 ms from Lv2). Missing it: "It got away. Cast again." The fish (species, length, colour, pattern) is **rolled at the bite**, in this order from the `fishing` stream: species by the tier weights, length, hue, saturation, lightness, pattern, and a seed for the reel; the reel never changes it. **Reel**: a bar 0 to 1 000; the catch zone is 260 tall and rises at 900 per second while the button is held and falls at 700 when released, eased over 250 ms, never leaving the bar. The fish marker drifts to a random place at its tier's speed (Common 220, Uncommon 300, Rare 400, Very rare 520, Legendary 700 per second), holds there for its tier's time, then chooses another. Progress starts at 25% and fills 35% per second while the marker is in the zone, drains 20% per second outside it in Classic and not at all in Relaxed; 100% lands the fish. Classic: progress at 0 for 2 s lets it slip ("It slipped away."). Relaxed never loses a fish. Reduced effects: zone 1.5 times taller, marker 30% slower. A tap on the world or the back button reels a line in quietly until a fish is on; then the reel comes first.

**Fish as items, selling and the Fish crowd (SB-11).** Each landed fish is its own item: species, length (whole cm), colour (hue, saturation, lightness, whole numbers) and a pattern seed (0 to 255, picks plain, spots or stripes). It takes **one space** in the satchel or the shed (fish never stack) or one space on the market stall. A landed fish waits to be Kept or Released, and is kept by anything that moves on (casting, walking, sleeping, leaving the game); only **Release** lets it go. With a full satchel it goes on waiting, Keep and casting are refused ("Your satchel is full. Release this one, or make room first."), and it is saved (`fishing.waiting`). "Store all produce" takes the fish too. **Price** = base price x length factor x charm, rounded once at the end; the length factor is 0.8 at the species' shortest length rising evenly to 1.4 at its longest (a 26 cm perch, 15 to 35 cm, is 1.13: market 19 x 1.13 = 21.47, so 21). The store pays the **store price** (weekdays, from the satchel); the stall's visitors pay **market base** x length factor x the price setting x charm. **Market crowd** gains a fifth category, **Fish**; the crowd's preference is rolled with weights Vegetables 30, Fruit 25, Flowers 15, Preserves 15, Fish 15 (`preferenceWeights` in market.json). A fish is one stall space and one market entry; within a species the larger fish sells first. Unsold fish go back to the shed (or the satchel). **Smoked fish** (Kitchen Lv4, B24): 2 fish of any Common, Uncommon or Rare species make 1 Smoked fish (Preserves, store 60, market 72); the two cheapest eligible fish are used so the dear ones are kept; Very rare and Legendary are "Too fine to smoke". Saves gain an optional `inventory.fish` array (species, lengthCm, h, s, l, patternSeed, place Satchel/Storage/Stall); the schema stays v1.

**Catch card, the Legendary and the Pond almanac (SB-13).** A landed fish opens the **Catch card**: the fish at twice the size, its name and tier, its length in words ("31 cm — a good size", "a tiddler", "the biggest yet!" when it is the longest kept of its species and not the first; "a tiddler" below 20 percent of the species' range, "a good size" from 60 percent), and its price in words ("About 19 coins at the store"). **Keep** (green) puts it in the satchel; **Release** gives nothing but the species still counts as seen; the close button keeps it. Rare: a sparkle ring. Very rare: a gold frame (Butter). Legendary: both, a 3 s golden shimmer over the farm (Reduced effects: one plain fade) and the line "A Golden Blossom Carp. The shopkeeper will not believe you." **Legendary odds**: 2 per mille, doubled by the Fine rod, plus 1 per mille for every 50 landings from the 400th without one (the pity counter, saved, reset when one is landed); only **one Legendary per season**: once landed, none bites until the season changes and the almanac says "seen, not biting". The next morning the Morning summary says "Word of your golden carp has reached the village", every resident met gains 40 friendship points and the shopkeeper has a one-off scene. The **Pond almanac** (Journal, Pond tab) has fourteen slots: a caught species shows its best catch tinted, its name, best length, times caught and its note; an uncaught one shows an ink silhouette and "?" with when it bites ("Autumn and Winter · Likes grey skies"). Keeping all fourteen brings the Framed fish print (+10 charm) in the next Morning summary ("The shopkeeper framed a print of your catches"), once. Almanac state is saved (optional \`fishing\` section). Numbers and words are in \`fish.json\` ("legendary", "words").

**Rod upgrades (SB-14; recipes in `recipes.json`, rod numbers in `fish.json` "rods").** Two workshop recipes on the Tools tab (Workshop Lv2 or more, ready after 1 night, like the can and the hoe): **Mended rod** (Lv2): Timber 4, Iron 1, 200 coins. **Fine rod** (Lv3): Timber 6, Iron 3, Wicker 2, 500 coins; the Lv2 must be made first, and nothing can be made before the battered rod is found. Mended: bite window +0.3 s, bite wait 1 s shorter, Rare tier weight 100 to 130 per mille (taken from Common). Fine: the same, wait 2 s shorter, Rare 130, Very rare 18 to 30, Legendary odds x2 (2 to 4 per mille). The Pond card names the rod in words.

**Fishing sounds (SB-15; `Simblossom.Audio/Sounds.cs`).** Eight cues in the music's key: cast (a filtered noise sweep), bobber plop, bite (two short high plucks), reel tick (a ratchet tick every tenth of a second while the button is held on a fish), slip (the soft low error tone), and the catch chime by tier: a rising three-note arpeggio, a fourth note for Rare and better, and for the Legendary a six-note bell fanfare that dips the music to 40 percent for 3 seconds and gives it back (the birdsong ambience is never dipped). Sound effects off means silence; Music off leaves the effects.

## B24. The kitchen (0.2.0; numbers in `content/kitchen.json`, `recipes.json`, `items.json`)
**Access.** Completing Prologue step p1 adds a **Cook** button to the cottage card. The farmer walks to the doorstep and the Kitchen screen opens on two tabs, **Recipes** and **Requests**.

**Cooking** is instant, uses no stamina and never moves the date. A cooked dish goes to the **satchel first**, then the shed. A locked recipe shows as a silhouette with its unlock hint ("A neighbour might teach you this").

**Quality.** All ingredients Exceptional → Exceptional. Otherwise all ingredients Fresh or better → **Fresh**. Otherwise Standard. At Kitchen Lv5, all ingredients Fresh or better → **Exceptional**.

**Selling.** Dishes are items (1 space each), sold at the store counter on weekdays and at the market, and count as Preserves (B10). Market price is `round(wholesale × 1.2)` unless a price is given in the table.

### Kitchen levels
| Lv | Name | How you get it | Effect |
|---|---|---|---|
| 1 | Hearth | Free, after p1 | Cook from the satchel, one dish per tap |
| 2 | Pantry | Free with Farmhouse Lv4 | Cook from storage too; batches ×1 / ×5 / ×all |
| 3 | Oven | 1,200 coins, Stone 20, Iron 4 | Oven recipes. Includes Pantry |
| 4 | Smokehouse | 2,500, Timber 30, Stone 20, Iron 8 | Smoked recipes |
| 5 | Chef's range | 4,500, Stone 30, Iron 15, Paint 6 | Feast recipes; the Lv5 quality rule |

**Lv3 can be bought at any time**, with or without Farmhouse Lv4. Lv4 needs Lv3 and Lv5 needs Lv4. Lv3 to Lv5 are bought from a **Kitchen** row on the Farmhouse page of Buildings & upgrades and follow the B17 construction rules (2 nights; 1 with Workshop Lv5).

### Dishes (23)
| # | Dish | Kitchen | Needs | Wholesale / market | Learned by |
|---|---|---|---|---|---|
| 1 | Lettuce salad | 1 | 2 lettuce | 32 | Day one |
| 2 | Turnip mash | 1 | 2 turnip | 28 | Day one |
| 3 | Pickles | 1 | 4 carrots **or** 4 turnips | 55 / 66 | K1 |
| 4 | Hearty soup | 1 | 2 potato, 1 carrot, 1 turnip | 60 | K2 |
| 5 | Strawberry jam | 1 | 3 strawberries | 90 / 110 | K3 |
| 6 | Blueberry jam | 1 | 3 blueberries | 90 / 110 | K3 |
| 7 | Garden salad | 1 | 2 lettuce, 1 carrot, 1 tomato | 70 | K4 |
| 8 | Flower bundle | 1 | 3 sunflowers | 130 / 160 | K5 |
| 9 | Corn chowder | 1 | 2 corn, 1 potato, 1 egg | 85 | K6 |
| 10 | Pumpkin soup | 1 | 1 pumpkin, 1 potato | 90 | K7 |
| 11 | Mushroom fry | 1 | 3 wild mushrooms, 1 egg | 58 | The first time wild mushrooms are gathered |
| 12 | Baked apples | 1 | 3 apples, 1 honey | 95 | Inn board |
| 13 | Strawberry tart | 3 | 3 strawberries, 1 flour, 1 egg | 180 | Kitchen Lv3 |
| 14 | Honey cake | 3 | 2 flour, 2 eggs, 1 honey | 190 | Kitchen Lv3 |
| 15 | Apple pie | 3 | 4 apples, 1 flour, 1 egg | 145 | Inn board |
| 16 | Pumpkin pie | 3 | 1 pumpkin, 1 flour, 2 eggs | 160 | Inn board |
| 17 | Cornbread | 3 | 2 corn, 1 flour, 1 egg | 130 | Chef 3♥ |
| 18 | Bread | 3 | 2 flour, 1 egg | 110 / 130 | Kitchen Lv3 |
| 19 | Smoked mushrooms | 4 | 4 wild mushrooms | 62 | Kitchen Lv4 |
| 20 | Smoked fish | 4 | 2 fish (not Very rare or Legendary; B23) | 60 / 72 | Kitchen Lv4 |
| 21 | Tomato relish | 4 | 4 tomatoes, 1 honey | 135 | Inn board |
| 22 | Harvest pie | 5 | 1 pumpkin, 2 potatoes, 2 carrots, 1 flour | 200 | Kitchen Lv5 |
| 23 | Valley feast | 5 | 1 hearty soup, 1 garden salad, 1 strawberry tart | 460 | Kitchen Lv5 |

**Pickles** is one recipe with an either/or ingredient and no mixing; the screen offers **With carrots** and **With turnips**. The old note "the café orders 2 bread a week at Café Lv3+" was never built and is unchanged by this update.

## B25. Kitchen requests (numbers in `content/kitchen-requests.json`)
Residents pin requests on the kitchen's **Requests** pinboard; they also show in the Journal's **Requests** tab with a Go link. A request reads **Cook it** (it lists what is missing) or **Send it over** (the dishes are in the satchel or shed). Sending is instant, with no cart trip. Requests are optional, never expire and never gate a chapter.

**Reward:** `round(Σ dish wholesale × quantity × 1.6)` coins and +40 friendship with the resident. A chain request also teaches its recipe.

### The starter chain
One at a time; the next pins the morning after the last one is sent. K1 pins the morning after the Prologue ends. A request pins only when every crop its dish uses has been harvested before or has seeds the store sells this season (indoor beds grow any crop, B5.2); otherwise it waits. Lines are in Appendix C §C13.

| Id | From | Asks for | Unlocks |
|---|---|---|---|
| K1 | Shopkeeper | 1 Lettuce salad | Pickles |
| K2 | Care worker | 2 Turnip mash | Hearty soup |
| K3 | Café owner | 1 Pickles | Strawberry and blueberry jam |
| K4 | School cook | 2 Hearty soup | Garden salad |
| K5 | Market regular | 1 Strawberry jam | Flower bundle |
| K6 | Care worker | 1 Flower bundle | Corn chowder |
| K7 | Delivery driver | 2 Garden salad | Pumpkin soup |
| K8 | Shopkeeper | 1 Exceptional dish (any) | The Chef's notebook (flag `chefs_notebook`) |

### Weekly (rotating) requests
- After K8, **2** pin every Monday; **1** once the Old Inn is Lv2.
- Each comes from a resident the player has met and asks for 1–3 of one dish the player has learned. A dish the resident likes, or one using an ingredient they like, has **double weight**.
- At most 4 wait at once; when the pinboard is full, that week's are skipped.

## B26. The Old Inn, the Inn board, stars and the Cookbook (numbers in `content/inn.json`)
A village building beside the café. Map tag "Old Inn · boarded up" until it opens.

| Lv | Name | Cost | Needs | Effect |
|---|---|---|---|---|
| 1 | Boarded-up inn | — | — | The Chef can be met outside on Sundays once the player has the notebook |
| 2 | Reopened kitchen | Timber 50, Stone 30, Paint 8, 1,000 coins | Chef's notebook; Chapter 2 complete | The Inn board, 2 requests |
| 3 | Dining room | 2,500, Timber 40, Paint 6 | 5 ★ | 3 requests; café's market visitors +6 instead of +4 |
| 4 | Garden tables | 4,000, Timber 50, Stone 30 | 12 ★ | 4 requests; board rewards +25% |
| 5 | Valley restaurant | 7,000, Timber 70, Stone 50, Iron 15, Paint 12 | 25 ★ | The weekly Tasting menu; +1 heart with every resident |

Lv2 is a restoration (give rows, then Reopen), like the café. Lv3 to Lv5 follow the B17 village-project rules.

### The Inn board
- Two requests are there **as soon as the inn reopens**. After that it refreshes every Monday: unfinished requests stay, new ones fill only the empty places.
- **Which dishes:** any dish the player's kitchen can cook now **or at its next level**, learned or not. A dish not yet learned comes with its recipe card and is **learned as soon as it is asked**.
- Quantity 1–4. **One request in three** has a condition (never more than one), picked evenly from those that fit the dish: **Fresh or better**, **Exceptional**, **Foraged** (uses wild mushrooms, honey or apples), **From the oven** (a Lv3 dish), **From the smokehouse** (a Lv4 dish).
- Handed over at the inn: the farmer walks there, the board opens, **Send it over** as in B25.
- **Reward:** `round(Σ dish wholesale × quantity × 2.0)` coins, × 1.25 from inn Lv4; **1 ★** (**2 ★** for an Exceptional condition); +40 Chef friendship; a **15%** chance of a bonus.
- **Bonus:** 60% three seeds (blueberry bush or pumpkin, even odds), 25% a recipe card for a dish not yet learned, 15% one decoration the player does not own yet (planter box, garden bench, rail fence, flower bed, bird bath, lantern post, bunting, stepping stones, wind chime, scarecrow; once all are owned, any of them). With every recipe learned, the 25% goes to decorations (60 / 40).

### The Tasting menu (inn Lv5)
A fifth card beside the four requests, refreshed on Mondays and waiting until done: 1 each of 3 different dishes. Coins as a board request (× 2.0 × 1.25), **3 ★**, +40 Chef friendship, the same 15% bonus.

### Stars and the Cookbook
**Stars** are a running total that never goes down. They gate inn Lv3 to Lv5 and the last two parcels (B27). The **Cookbook** (a Journal tab) shows all 23 dishes as silhouettes until cooked once, then times cooked and best quality. Cooking all 23 gives 1,000 coins and the line "The Chef wants to borrow it. You say no."

## B27. The river, the footbridge and the new land
The farm map grows **east**, across a river: world 1480 × 700 → **2280 × 700**. Every existing coordinate stays as it is.

**Mend the footbridge:** a one-off farm project on the river bank, Timber 30, Stone 20, 800 coins, 2 nights (B17 rules). Available from **Chapter 2**, introduced when land goes on sale by a note from across the river (C13). The bridge blocks walking until mended.

| Lot id | Name | Plots | Price | Also needs |
|---|---|---:|---:|---|
| river | River meadow | 12 | 2,500 | Footbridge mended |
| ford | Ford field | 16 | 3,500 | Footbridge mended |
| hillside | Hillside | 16 | 5,000 | Footbridge mended, 10 ★ ("Cook for the valley and they'll sell you the hillside.") |
| longacre | Long acre | 20 | 7,500 | Footbridge mended, 20 ★ |

They follow the same rules as the older parcels: clutter to clear before building (B22), 2 decor spots each, Farm land makes a field with a Lv1 hedgerow, fences per field with the gate on the front-left edge at every level (B6).

## B28. Sprinklers
- Made at the Workshop (B16). A spare one takes **no space**.
- Placed on an empty, cleared outdoor plot, which it takes up. Picked up again with no loss.
- In night step 10, after the weather, it sets the water of every covered outdoor plot to 100. **Covered** = within 1 plot step (quality: 2) of the sprinkler in both directions of the farm's slanted plot grid, **in whichever field the plot is**. Indoor beds are never covered.
- Walkable. The spray is drawn in code; under Reduced effects it only fades.

## B29. Save schema 2 and the 1 → 2 migration
`SaveMigration_1_to_2` runs on every schema 1 save:
- **Kitchen level:** Farmhouse Lv4 or more → 4. Otherwise Mill Lv4 or more → 3. Otherwise 1.
- **Recipes learned:** the day-one dishes; jams, pickles and flower bundle if Farmhouse ≥ 4; whatever the kitchen level teaches. Mushroom fry is **not** granted: it is learned the next time wild mushrooms are gathered.
- **Chain:** at Chapter 2 or later, or Farmhouse ≥ 4, K1–K3 are marked done (no reward), their unlocks granted, and the chain resumes at K4.
- **Mill jobs:** any bread job finishes at once; a flour job at a Mill Lv4 or more finishes at once. Output goes to the shed, or the satchel if the shed is full.
- Adds the inn (level 1, 0 ★, empty board), an empty cookbook, the four new lots (locked) and the broken footbridge.
- A save already at Chapter 2 or later can mend the bridge at once, and the footbridge note opens **as soon as the farm loads**.
- Every existing coordinate, plot and inventory stack is left alone.

**Tests:** the v1 fixture → migrate → save → load is equal apart from the new fields; a Chapter 3, Farmhouse Lv4 save gives Kitchen Lv4, the chain at K4 and the bridge available; a damaged v2 save falls back to the v1 backup, which then migrates. A local-only test reads the owner's exported save from a path outside the repo (skipped when absent). **That file is never committed.**

## B30. Tuning (0.2.0)
Players may change the game's numbers. It is a single-player game.

**Where and for whom.** A new **Tuning** tab in Settings (also in the title screen's settings panel). The values belong to **the phone**: all three farm slots share them. They are kept with the app's settings, not in a farm save or its backup.

Dials move with **− / +** through 25, 50, 75, 100, 125, 150, 200, 300 and 400%. Values on Every number also change with **− / +** only (holding a button repeats).

**Ten dials**, each 25% to 400% of standard: Rare fish · Rainy days · Market buyers · Selling prices · Buying and building costs · Growth speed · Stamina use · Storage space · Friendship gain · Quest rewards.

**Every number** (a separate screen from the same tab), grouped by topic:
- chances, weights and rarity (fish, weather, nibbling, finds, bench visitors, Inn board and bonus);
- the market crowd; prices, multipliers and rewards; every cost, per level; sizes and capacities (satchel, shed, stall);
- difficulty and effort (fishing mini-game, water, soil, quality thresholds, stamina);
- crop, animal and construction timing; story requirements (lease, café materials, task counts, slip rewards, star gates); friendship points; season length;
- unlock gates; limits and caps; the starting kit (new farms only);
- game feel (walking speed, bite wait and window, rest speed, market scene length);
- screen presentation (zoom steps, fades, animation and thought times); music and sound-effect generation; the practice farm's gifts.

Not editable: map positions, art and story wording.

**Rules**
- Every number has a **safe minimum and maximum**: generous, but nothing that breaks the game. Rules the content validator enforces (for example prices rising Standard → Exceptional) still hold.
- A dial **multiplies** the value of the numbers it covers, hand-edited ones included; the row shows the result, kept inside its limits.
- A change takes effect **straight away**. What is already paid for, growing or forecast stays as it is. Lowering a capacity never deletes anything.
- **Season length:** whole weeks, 14 to 56 days (standard 28). A birthday past the end falls on the last day. If today is already at or past the new length, the next sleep starts the next season.
- The **practice farm** uses the player's values too.
- Changed values are marked in words. **Reset** one row, one group or everything.
- Numbers now written in C# (honey and orchard timing, iron from rocks, season length and the like) move into content data first, so they can be tuned like the rest.
- With standard values the game behaves exactly as B1–B29 say; tests and the determinism check run on standard values.

## B31. Daily records and reports (P30.26, DES)

Every night, just before the date moves (inside step 8 of B2, so the night's own sales and jobs are in), the game writes one **day record** and empties today's **ledger**: coins at the end of the day, coins earned and spent with each **source** (Store, Market, Stand, Orders, Story, Animals, Kitchen, Inn, Build, Land, Seeds, Other), crops harvested and sold by crop, and the plots by state (growing, ready, needing water, empty). The last two years of the longest seasons are kept (448 days); older ones drop off. A change to the coin balance that names no source is written under Other, so the totals always add up. The records are saved as an optional `records` section (the schema stays 2); an older save has none and starts its journal empty. The ledger of the day in progress is saved too.

## B32. Forest, old quarry and iron mine (P30.32, DES)

Three places give a material for **stamina**, a **limited amount a day**. Each gather takes the place's stamina (relaxed pace pays half, rounded up; a nearly empty tank still goes ahead and takes what is left, as B12) and gives `yield` (1) of the item. The stock is full again each morning (step 8 of B2). Which gathers have been taken today is kept in the story flags (`gathered.<place>`), so it is saved with them.

| Place | Gives | Gathers a day | Stamina each | Opens |
|---|---|---|---|---|
| The forest | Timber | 12 | 5 | Chapter 1 (the real farm) |
| The old quarry | Stone | 8 | 7 | Chapter 2 |
| The iron mine | Iron | 3 | 10 | Chapter 3 |

Refusals, in words: not open yet ("… opens in chapter N."), nothing left today ("It fills up again by morning."), worn out (the B12 message), satchel and stores full (B15). Nothing can be gathered on the practice farm. The store still sells timber, stone and iron; gathering is the slower, free way. The numbers are in `game-rules.json` (`gathering`) and in the tuning screen under "Mines and forest" (the stamina cost follows the Stamina use dial).

### B32.1 Tools (32.1, DES)

Gathering needs a **tool**, bought once from the **Foreman** (see B32.2) with coins:

| Tool | Price | Needed for |
|---|---|---|
| Axe | 120 coins | The forest (timber) |
| Pickaxe | 200 coins | The old quarry (stone) and the iron mine (iron) |

The refusal comes after "not open yet": "You need an axe to work at the forest. The Foreman at the quarry sells them." Buying with too few coins says the price and the balance ("The axe costs 120 coins. You have 40."); a tool already owned says so. The prices are `toolShop[].price` in `game-rules.json` and in the tuning screen under "Mines and forest" (the Costs dial). There is one level of each tool for now (`ToolState.AxeLevel` / `PickaxeLevel`, 0 or 1); a save from before them loads with neither. The practice farm sells nothing.

### B32.2 The Foreman (32.2, DES)

The **Foreman** keeps the tool shed at the old quarry. He is a resident like the other nine (a chat a day for friendship, likes stone, iron and timber, a birthday on Autumn 9, two thank-you gifts at 3 and 5 hearts), with two differences: he is **around from the first day**, with no chapter or story flag in the way (`fromChapter` 0), and he is **at the quarry every day** of the week (`schedule`). His chat has a **Tools ›** button that opens the tool shop (list the axe and the pickaxe with their prices and why one cannot be bought yet, then Buy; B32.1). He has a portrait, a speaking voice (deep and slow) and lines for every chapter.

### B32.3 Places to walk (32.3 to 32.6, DES)

The forest, the old quarry and the iron mine are no longer buttons on the map: each is a **place to walk**, like the farm. Its card on the village map has **Enter** (a closed place says when it opens and offers OK; the practice farm refuses). The card shows what is left today, what a swing costs, and what tool is needed.

- **Four places keep their own position.** The farm and each of the three places remember where the farmer last stood; going in puts them there, and a place never visited starts at its entrance. A game saved in a place opens in that place. The positions are an optional section of the save (`player.space`, `player.places`); an older save starts on the farm.
- **Walking is tap-to-walk, as on the farm**: tap open ground to walk there, tap a tree, rock or vein to walk to it and take one. The round action button at the bottom right does the sensible thing: **Chop** beside a tree, **Mine** beside a rock or ore, **Leave** anywhere else. Nobody sits or sleeps there.
- **The rules are the ones of B32 and B32.1**: a swing is one gather from the place (the axe for the forest, the pickaxe for the quarry and the mine; stamina; the day's stock; room in the satchel). The trees, rocks and ore are **where the farmer stands to swing**, not a second stock: when the day's stock is gone, every tree stands as a stump and every rock or vein as a small one, and the screen says "No timber left today. It comes back by morning."
- **Shapes** (`spaces.json`, one entry per place, so more can be added): the **forest** (960 × 560) has five trees and a border of trees round it. The **quarry** and the **mine** (960 × 640) follow the approved mine design: a **crescent rock face** across the back of a worn clearing, with seams of that mine's one ore in it; a stone hoist (quarry) or a timber tunnel mouth with a lantern and rails (iron mine); a cart, a sign, a barrel, a crate and fences; five rocks or four veins to break. Nothing can be walked through, behind the rock face or into the tunnel. A mine opens at the widest zoom, so its rock face is in view. A mine that is worked out for the day shows each rock cracked and without ore.
- **A remembered spot that can no longer be stood on** (a place's shape changed between versions) is replaced by the entrance.
- The old bench on the village map (rest without moving) is gone.
