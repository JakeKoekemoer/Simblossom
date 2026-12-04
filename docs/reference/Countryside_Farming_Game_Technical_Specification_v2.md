# Project: Untitled Countryside Farming Game
## Game Design & Technical Specification — Revision 2

**Status:** Concept and implementation blueprint  
**Revision:** 2.0 — story, art direction, rendering strategy, and dependency policy revised  
**Target runtime:** .NET 10 LTS  
**Application framework:** .NET MAUI  
**Primary platforms:** Android and Windows desktop  
**Visual style:** Fixed-camera isometric voxel art  
**Rendering approach:** Custom C# isometric renderer using MAUI `GraphicsView` / `Microsoft.Maui.Graphics`  
**Game model:** Offline, single-player, local saves  
**Working title:** Not selected. All proper names are intentionally withheld until an originality and trademark screening process is completed.

---

# 1. Product vision

This is a cozy, single-player farming and community-building game about stepping away from an exhausting city routine and building a life with purpose.

The protagonist is not a chosen hero, a secret royal, or the beneficiary of an inheritance. They are an ordinary, low-paid city worker who has reached the point where their life feels like an endless cycle of commuting, working, paying bills, and repeating the same week.

They make a difficult decision: leave the city, use their modest savings to secure a neglected piece of land, and try to build something of their own.

The player starts with almost nothing. They clear the land, improve the soil, plant crops, sell produce, meet nearby residents, and gradually build a viable farm. As the farm grows, the player discovers that the surrounding community has problems of its own. Their success eventually becomes the starting point for something larger than one farm.

The emotional promise is:

> You do not need to inherit a fortune or become somebody important to build a meaningful life. You can start small, learn as you go, and make something worthwhile with what you have.

The game should feel warm and optimistic without pretending that money, work, or setbacks do not matter.

## 1.1 Non-negotiable product principles

- Entirely playable offline. No account, online multiplayer, leaderboard, or required server.
- No advertisements, microtransactions, premium currency, energy, lives, or artificial play limits.
- No real-money purchases or pay-to-progress mechanics.
- No login streaks, missed-day penalties, or real-world timers that pressure players to return.
- The player controls when an in-game day ends.
- Crops and animals must not be permanently destroyed because the player took a break.
- All gameplay purchases use currency earned through play.
- The player can make steady progress without buying every upgrade.
- Save data is local and belongs to the player.
- Code should be readable, intentionally structured, and understandable to a developer who is learning the codebase.
- External dependencies must be kept to a minimum and each one must have a clear justification.
- The game world should be drawn and animated in code wherever that is practical.
- Game rules must not depend on the presentation framework or rendering implementation.

---

# 2. Game identity and naming policy

No final game title, town name, company name, character name, farm name, or fictional organisation name is approved yet.

This is deliberate. We must not assume that a name is available simply because it sounds unusual or because a quick web search does not find an exact match.

## 2.1 Naming rules

Every proposed proper name must pass these checks before it becomes part of the production game:

1. Search the exact phrase in quotation marks.
2. Search spelling variations, phonetic similarities, abbreviations, and plural forms.
3. Search existing video games, books, films, television, comics, toys, and entertainment franchises.
4. Search game storefronts and app stores.
5. Search relevant trademark databases, including WIPO and the relevant national trademark offices for intended release markets.
6. Check domain and social-handle availability if the name will be used publicly.
7. Have a qualified trademark professional assess any serious candidate before commercial release.

A web search is an initial screening step, not legal clearance. A name can be unused in games but still conflict with a registered mark in a relevant category.

## 2.2 Creative naming policy

- Create names from original combinations of sounds, words, and meanings.
- Avoid names strongly associated with existing farming games or well-known fictional worlds.
- Do not reuse character names from popular games, films, books, or television.
- Do not use a famous fictional town as a template with one letter changed.
- Avoid generic titles that are difficult to distinguish in app stores.
- Keep a naming register recording each candidate, search date, search terms, possible conflicts, and clearance status.
- Use role labels such as `Shopkeeper`, `Carpenter`, and `Market Organizer` in the design document until names are approved.

The project remains untitled until this process is complete. The lack of a final title does not block development.

---

# 3. Genre, camera, and visual direction

| Area | Decision |
|---|---|
| Genre | Cozy farming and community-building simulation |
| Camera | Fixed isometric camera |
| Visual style | Voxel-inspired, block-based, low-poly forms |
| Rendering | Custom 2.5D isometric projection |
| Platforms | Android and Windows desktop first |
| Core loop | Prepare → plant → tend → harvest → store → sell → reinvest |
| Time | Player-controlled in-game days |
| Economy | One earnable currency |
| Play style | Relaxed, strategic, story-led |
| Connectivity | Offline |

## 3.1 What “fixed-camera voxel” means technically

The art will look like a three-dimensional block-built world, but the first release will not use a full real-time 3D camera or a general-purpose 3D engine.

The renderer will project block-shaped world objects onto a 2D drawing surface using an isometric transform. Each voxel-like object is described by a small amount of geometry and colour data. The renderer draws the visible top and side faces in the correct depth order.

This is commonly described as a **2.5D isometric renderer**.

It gives us:
- A consistent fixed camera angle.
- A voxel / block-built appearance.
- Depth, height, shadows, and layered objects.
- A world that can be drawn procedurally in C#.
- No requirement for a separate 3D game engine in the initial release.
- A small dependency footprint.

It does not give us:
- A freely rotatable 3D camera.
- True 3D perspective projection.
- Arbitrary camera angles.
- Full 3D physics.

Those capabilities are not required by the selected design. If genuine 3D becomes a firm requirement later, it should be treated as a separate rendering-engine decision rather than quietly expanding the first version.

## 3.2 Camera behaviour

The camera angle is fixed. The player may:
- Pan the view across the farm.
- Zoom in and out within defined limits.
- Follow the player character or a selected work area.
- Recenter the camera on the farmhouse or player.

The player may not rotate the camera in the initial release.

The camera must behave consistently on touchscreens and desktop displays.

## 3.3 Visual style

Use a warm, handcrafted voxel aesthetic:
- Chunky silhouettes and readable forms.
- Soft, restrained shadows.
- Slightly varied block sizes for natural scenery.
- Rounded or softened details where the voxel grid allows.
- Bright but not neon colours.
- Clear contrast between interactable and decorative objects.
- Small animations that bring the world to life without excessive effects.

The world should feel like a miniature countryside diorama.

---

# 4. Story — a life built from the ground up

## 4.1 Premise

The protagonist lives in a crowded city and works in a low-paid administrative role at a large food distribution company. Their job is routine and unglamorous: checking stock records, reconciling deliveries, updating spreadsheets, and investigating discrepancies.

They are good at the work, but the job offers little security and almost no chance of advancement. Rent, transport, and everyday expenses consume most of their income. Their weeks blur together.

At work, they repeatedly see a problem: perfectly edible food is discarded because it arrives outside a narrow delivery window, does not meet cosmetic standards, or is no longer needed by the time the warehouse has processed the order. Meanwhile, smaller local suppliers struggle to get their products onto the same distribution network.

The protagonist raises practical suggestions. They are ignored. Later, the company automates part of the department and removes several positions, including theirs.

The protagonist is not suddenly wealthy. They receive a modest final payment, sell a few possessions, and make a risky but deliberate decision.

They find a low-cost rural land-restoration lease. The land is neglected and unproductive, but it comes with a small, basic structure, access to water subject to careful use, and a clear path to earning a longer lease through improvements.

They move out of the city.

They are not running a farm yet. They are starting with a patch of ground, a few tools, limited money, and the determination to make a different life.

## 4.2 The land is earned, not inherited

The land is obtained through a public rural regeneration or land-restoration program. The protagonist signs a lease with clear conditions:
- The land must be actively maintained.
- The player must restore usable growing areas over time.
- The lease is affordable but not free.
- Demonstrable improvements can lead to a long-term lease or purchase option.
- The protagonist has no special family connection to the property.
- No relative has died, become ill, or left the protagonist an estate.

This creates an understandable early objective: make the land productive enough to secure a stable future.

The land is neglected, not magically cursed or secretly valuable. Its improvement comes from the player's work.

## 4.3 The story's central themes

- Escaping a life that feels predetermined.
- Finding dignity in practical work.
- Learning that independence requires patience and planning.
- Discovering the value of community without making the player dependent on other people.
- Understanding that success can be measured in security, time, relationships, and choice—not only money.
- Turning a broken supply chain into a fairer local network.

The story should balance humour, warmth, setbacks, and emotional moments. It must not become relentlessly bleak.

## 4.4 Main cast — roles only until names are cleared

**The Protagonist**
- Customisable name and appearance.
- Former food-distribution administration worker.
- Practical, observant, a little cynical at the beginning.
- Has useful planning and stock-management skills but little farming experience.
- Learns through play; the player is not expected to know agriculture.

**The Local Shopkeeper**
- Runs the only small general store nearby.
- Knows the residents and the area's history.
- Provides seeds, basic supplies, and early advice.
- Has seen the settlement lose customers and services over time.

**The Carpenter**
- Repairs tools, buildings, fences, and farm structures.
- Is blunt but dependable.
- Explains upgrades through practical benefits rather than arbitrary quest rewards.

**The Market Organizer**
- Coordinates the weekend market.
- Helps the player understand demand, produce quality, presentation, and pricing.
- Wants the market to become a reliable source of income for local producers.

**The Naturalist**
- Understands local soil, weather, pollinators, and native plants.
- Introduces composting, soil restoration, and beneficial insects.
- Encourages the player to improve the land rather than simply extract from it.

**The Former Coworker**
- Appears later in the story.
- Knew the protagonist in the city.
- Initially seems to represent the life the protagonist left behind.
- Eventually becomes important to the central story reveal.

**The Regional Buyer**
- A recurring customer whose orders are unusually consistent.
- Communicates mostly through purchase requests and delivery notes.
- Their identity and purpose are revealed late in the story.

**Other Residents**
- A small cast of recurring villagers with their own routines, skills, needs, and story arcs.
- Their lives should not revolve entirely around the player.

## 4.5 Full story structure

### Prologue — The Last Commute

Opening sequence:
1. Show the protagonist travelling through a crowded city.
2. Show a short, repetitive workday in the distribution office.
3. Show discarded produce and stock reports that do not match actual demand.
4. The protagonist suggests a practical change and is dismissed.
5. A restructuring notice removes their position.
6. They return to a small rented room and review their expenses.
7. They find the rural land-restoration listing they had previously saved.
8. After a difficult decision, they accept the lease and leave the city.

The opening should be concise and interactive. Do not trap the player in a long cinematic before they can play.

### Chapter 1 — Bare Ground

- The protagonist arrives at the neglected property.
- The player learns movement, camera pan, zoom, interaction, clearing, tilling, planting, and watering.
- The first seed purchase is affordable.
- The first crop is deliberately quick-growing and forgiving.
- The player harvests and sells the first produce.
- The first small building repair makes the property feel less temporary.
- The chapter ends when the player earns enough to cover the next lease payment and buy a modest supply of seeds.

Emotional beat: the protagonist has completed the first honest day's work that directly improves their own future.

### Chapter 2 — A Small Routine

- The player establishes a repeatable crop rotation.
- The weekday wholesaler becomes available.
- The weekend market is introduced.
- The player meets the shopkeeper, carpenter, and market organizer.
- A small delivery helps the local shop avoid running out of fresh produce.
- The player can choose which crops to prioritise.
- The farm's first permanent upgrade becomes available.

Emotional beat: the protagonist begins to enjoy the rhythm of the work rather than simply enduring it.

### Chapter 3 — More Than One Farm

- The player unlocks additional plots and a wider crop selection.
- The naturalist introduces soil quality, compost, and seasonal planning.
- A neighbouring grower asks for help finding a reliable buyer.
- The player can purchase or trade goods from local producers for resale at the market.
- The market begins to attract more visitors.
- A recurring bulk order arrives from the unnamed regional buyer.

Gameplay expansion: produce quality, supplier relationships, storage planning, and market stall management.

Emotional beat: the player realises the farm is becoming useful to other people.

### Chapter 4 — The Supply Line

- The player restores a small delivery area and improves storage.
- Additional local producers join the weekly market.
- The player fulfils larger orders without sacrificing all their market stock.
- The former coworker visits from the city.
- The coworker explains that the old distribution company is restructuring its regional supply model.
- The regional buyer increases its orders and asks about exclusive supply.
- The player is offered a more profitable but restrictive contract.

The player can inspect the offer and discuss it with residents. The decision is not a timed event.

Emotional beat: the protagonist is being offered the security they once wanted, but the terms resemble the system they left.

### Chapter 5 — The Other Side of the Ledger

The story reveal:

The recurring regional buyer is not a single large corporation. It is a coordinated group of independent local buyers: the school kitchen, a care centre, several cafés, the local shop, and a small group of former distribution workers who have been organising a fairer purchasing and delivery network.

The former coworker is helping coordinate it.

They have been pooling orders because each buyer alone was too small to negotiate reliable deliveries. The protagonist's farm became the first dependable supplier, and the player's old stock-planning skills helped make the network practical.

The exclusive contract offer from the large company is revealed to be a conventional consolidation deal: it would make the protagonist's farm profitable in the short term, but it would pull local suppliers into restrictive terms and undermine the independent network.

The surprise is not that the protagonist has secretly become rich or that the land hides a fortune. The surprise is that the player's small, ordinary decisions have helped create a new local food network—and that the people involved have been building it together.

The protagonist is invited to help establish a producer-owned cooperative.

### Finale — A Different Kind of Success

- The player prepares the largest farmers' market yet.
- Local producers bring their own goods.
- The community network begins its first coordinated delivery.
- The protagonist receives a final choice:
  - Accept a lucrative exclusive contract and focus on growing one large commercial farm.
  - Join the independent cooperative, retain control of their own farm, and help coordinate a shared network.
- Both choices provide a satisfying conclusion and continued free play.
- The cooperative path is the intended emotional resolution, but the commercial path must not be framed as a moral failure.
- The ending shows the protagonist looking over the farm at sunset, no longer alone in the work.

Post-story play continues. There is no forced end date, no credits-only lockout, and no requirement to choose one ending to keep farming.

## 4.6 How to make the twist fair

The reveal must feel surprising but earned.

Foreshadowing:
- The regional buyer uses several delivery addresses.
- Orders are placed by different people but share a consistent format.
- Some orders request small quantities that do not make commercial sense for one large buyer.
- Villagers occasionally mention that the school, café, and care centre have been coordinating purchases.
- The former coworker asks unusually detailed questions about stock rotation and delivery reliability.
- A later journal entry or delivery note hints at pooled purchasing.

Do not reveal the answer too early. Do not hide information unfairly either. On replay, players should recognise the clues.

---

# 5. Core gameplay loop

The main loop is:

1. Review the date, weather forecast, crop conditions, storage, and orders.
2. Plan what to plant, water, harvest, craft, or deliver.
3. Move around the farm and use tools.
4. Harvest mature crops and collect animal products.
5. Store, process, or sell goods.
6. Spend earned currency on seeds, tools, buildings, and upgrades.
7. Talk to residents or complete non-expiring story tasks.
8. Sleep when ready to advance the in-game day.

The player is free to choose their priorities. The game should not turn every day into a checklist.

## 5.1 Time system

- Time advances during active play only for visual day-cycle effects and character routines.
- The simulation advances one full day when the player chooses to sleep.
- The player can remain awake and continue working without a forced deadline.
- Closing or suspending the app pauses the simulation.
- There is no real-world clock dependency.
- Story tasks and deliveries do not expire.
- Market days are part of the in-game calendar, not real-world weekends.

---

# 6. Farming simulation

Crop definitions are data-driven. The same growth service handles every crop; new crops should normally be added by editing content data rather than writing new crop-specific logic.

## 6.1 Crop attributes

| Attribute | Purpose |
|---|---|
| Id | Stable internal key |
| DisplayName | Player-facing name |
| SeedCost | Cost of a seed packet |
| GrowthDays | Base number of growth days |
| WaterRequiredPerDay | Daily water requirement |
| MinimumYield / MaximumYield | Harvest quantity range |
| BaseSellPrice | Standard sale price |
| RegrowDays | Days to regrow after harvest; zero means no regrowth |
| ValidSeasons | Seasons in which planting is allowed |
| QualitySensitivity | Effect of care on quality |
| SpriteKey / VoxelModelKey | Renderer asset key |

## 6.2 Initial crop roster

These are balancing starting points, not final values.

| Crop | Growth days | Water/day | Yield | Base price | Notes |
|---|---:|---:|---:|---:|---|
| Turnip | 3 | 20 | 2–4 | 8 | Beginner crop; forgiving |
| Lettuce | 4 | 25 | 2–3 | 12 | Quick; water-sensitive |
| Carrot | 5 | 15 | 2–4 | 15 | Reliable everyday crop |
| Potato | 6 | 20 | 3–5 | 13 | High yield |
| Tomato | 7 | 30 | 2–4 | 22 | Warm season; regrows |
| Strawberry | 8 | 25 | 2–3 | 28 | Higher value; regrows |
| Pumpkin | 10 | 35 | 1–2 | 65 | Slow, valuable seasonal crop |
| Corn | 8 | 25 | 2–4 | 24 | Useful bulk crop |
| Sunflower | 9 | 20 | 1–2 | 38 | Seeds and decoration |
| Blueberry | 11 | 25 | 2–4 | 32 | Long-term bush crop |

All crop values live in JSON content files. The game must validate the data when loading it and report a useful error if a definition is invalid.

## 6.3 Plot state

Each farm plot stores:
- Plot identifier and world coordinates.
- Soil state.
- Crop identifier, if planted.
- Growth progress.
- Water level.
- Soil fertility.
- Plant health.
- Ready-to-harvest state.
- Planting day and last simulation day processed.

## 6.4 Growth rules

At day advancement:
1. Read the crop definition.
2. Determine whether the crop is in a valid season.
3. Apply rain or weather effects.
4. Calculate water availability.
5. Apply soil fertility and crop-care effects.
6. Advance growth if conditions are sufficient.
7. Pause growth or reduce quality potential if water is low.
8. Mark the crop ready when maturity is reached.
9. Apply regrowth rules after harvest where appropriate.

**Fairness rule:** low water pauses growth before it causes serious damage. Crops do not die after one missed day. A player returning after a break can resume care.

## 6.5 Water and weather

- Plot water uses a 0–100 scale.
- Watering adds a known amount based on the tool tier.
- Rain adds water to exposed plots.
- Hot weather increases evaporation.
- Greenhouses protect crops from weather and reduce water loss.
- Forecasts are visible before the day is advanced.
- Water is not a monetised scarcity mechanic.

## 6.6 Soil

Soil fertility is a long-term farm-planning feature:
- Repeated planting can gradually reduce fertility.
- Compost and crop rotation restore it.
- Low fertility modestly affects growth or quality; it must not make land unusable.
- Soil information is visible in the crop/plot panel.
- The naturalist teaches the system through optional tutorials.

## 6.7 Quality

Three readable grades:
- **Standard:** ordinary care.
- **Fresh:** suitable season, good water, healthy soil.
- **Exceptional:** excellent care and favourable growing conditions.

Quality affects sale value and customer interest. The player sees the grade before selling.

---

# 7. Selling and economy

## 7.1 Weekday wholesaler

Available Monday to Friday in the in-game calendar.

- Offers predictable baseline prices.
- Shows requested products and quantities.
- Allows the player to sell any accepted goods up to daily demand.
- Prices move within a small, visible range.
- Inventory is not destroyed if the player does not sell.
- Include a clear “sell selected” and “sell all accepted” action.

## 7.2 Weekend farmers' market

Available on the in-game weekend.

- The player chooses what to display.
- Customers have visible preferences for fresh vegetables, fruit, flowers, and variety.
- Presentation and stall upgrades influence customer interest.
- Sales are a relaxed management activity, not a reflex-based timed challenge.
- A recap shows revenue, best sellers, and customer feedback.
- Unsold stock returns to storage.

## 7.3 Local supply network

Introduced in later chapters:
- Local producers offer goods for purchase or trade.
- The player can fulfil combined orders.
- Storage and delivery capacity become meaningful planning choices.
- The cooperative ending unlocks a shared order board and larger coordinated deliveries.
- This is all simulated locally; no online services are required.

## 7.4 Economy principles

- One currency only.
- No premium currency or random loot.
- Seed prices and upgrade costs are visible.
- Basic crops always provide a reliable way to earn money.
- The player cannot permanently soft-lock the farm by spending badly.
- The game should not inflate costs faster than realistic player income.
- No mandatory purchase is required to complete the story.

---

# 8. Shop, tools, and upgrades

All upgrades are purchased with earned in-game currency.

| Upgrade | Effect | Suggested tiers |
|---|---|---|
| Watering Can | More water per action | 3 |
| Seed Satchel | More seed stack capacity | 3 |
| Hoe | Faster soil preparation / small area action | 3 |
| Harvest Basket | More carried produce | 3 |
| Storage Shed | More storage capacity | 4 |
| Compost Bin | Restores soil fertility over time | 3 |
| Sprinkler | Waters nearby plots automatically | 3 |
| Greenhouse | Enables protected growing | 2 expansions |
| Market Stall | More display space and presentation | 3 |
| Delivery Cart | Reduces delivery effort | 2 |
| Farmhouse | Adds storage, customisation, and comfort | Several cosmetic / functional improvements |

Upgrades are conveniences and new options, not mandatory gates to the story.

Decorations are separate from functional upgrades. Players should be able to make the farm beautiful without sacrificing progression efficiency.

---

# 9. Animals and crafting

These are planned after the crop-and-selling loop is enjoyable.

## 9.1 Animals

Initial candidates:
- Chickens: eggs.
- Goats: milk.
- Sheep: wool.

Rules:
- Animals require food, shelter, and basic care.
- Missing a day reduces happiness or production; it does not kill the animal.
- Products are collected through simple interactions.
- Animal welfare is part of the tone: no harsh punishment systems.

## 9.2 Crafting

Possible recipes:
- Compost from plant waste.
- Jam from fruit.
- Flour from grain at a restored mill.
- Flower bundles for market customers.
- Preserves and pickled vegetables.

Recipes are deterministic and show required ingredients before crafting.

---

# 10. Technical stack and dependency policy

## 10.1 Core technology

| Concern | Choice | Reason |
|---|---|---|
| Language | C# | Primary development language |
| Runtime | .NET 10 LTS | Supported long-term runtime |
| App framework | .NET MAUI | Android and desktop application host |
| UI | Native MAUI controls and XAML where useful | Menus, dialogs, inventory, settings |
| World drawing | MAUI `GraphicsView` and `Microsoft.Maui.Graphics` | Built-in 2D drawing canvas |
| Simulation | Plain C# class libraries | Testable game rules |
| Content data | `System.Text.Json` | Built into .NET |
| Save data | `System.Text.Json` file persistence | Avoid a database dependency for the first version |
| Dependency injection | MAUI / Microsoft.Extensions.DependencyInjection integration | Use framework-provided DI |
| Logging | `Microsoft.Extensions.Logging` | Framework-provided logging |
| Tests | xUnit or MSTest, development-only | Verify logic without launching the game |

## 10.2 Explicit dependency policy

The game should not add a NuGet package simply because it is convenient.

Before adding any package, document:
- What problem it solves.
- Why the .NET / MAUI framework cannot solve it already.
- Package size and runtime cost.
- Platform support.
- Maintenance and licensing status.
- Whether the functionality can be implemented safely in a small amount of project code.

### Avoid in the first release

- No Unity, Unreal, Godot, Stride, or MonoGame dependency.
- No SkiaSharp dependency for the selected renderer.
- No Entity Framework Core.
- No SQLite package unless save requirements prove that JSON files are insufficient.
- No Newtonsoft.Json; use `System.Text.Json`.
- No CommunityToolkit dependency by default; use straightforward C# and MAUI APIs.
- No third-party animation framework.
- No online analytics or advertising SDK.
- No cloud save or account SDK.

This is not a rule against all packages forever. A package is acceptable when it solves a real problem better and more safely than maintaining custom code.

## 10.3 What MAUI provides and what it does not

MAUI provides a cross-platform application framework and a 2D drawing canvas through `GraphicsView` and `Microsoft.Maui.Graphics`.

It does **not** provide a general-purpose 3D game engine.

For this project, the selected fixed-camera voxel art direction does not require a full 3D engine. We will create a custom isometric renderer that draws the top and side faces of block-based objects on the MAUI canvas.

This is a deliberate technical trade-off: a convincing voxel-style 2.5D world with fewer dependencies and a simpler cross-platform codebase.

If the design later changes to require true 3D camera rotation, perspective, dynamic 3D lighting, or complex mesh animation, we must evaluate a GPU-based renderer separately. We should not build an inefficient CPU software 3D engine just to avoid a well-chosen dependency.

---

# 11. Solution and project architecture

Create one Visual Studio solution. The solution name can be changed after the public game title is approved.

```text
CountrysideGame.sln
│
├── Directory.Build.props
├── global.json
├── README.md
│
├── docs/
│   ├── GAME_DESIGN.md
│   ├── ARCHITECTURE.md
│   ├── STORY_BIBLE.md
│   ├── ART_GUIDE.md
│   └── NAMING_REGISTER.md
│
├── src/
│   ├── CountrysideGame.App/
│   │   ├── App.xaml
│   │   ├── AppShell.xaml
│   │   ├── MauiProgram.cs
│   │   ├── Views/
│   │   ├── ViewModels/
│   │   ├── Controls/
│   │   └── Platforms/
│   │       ├── Android/
│   │       └── Windows/
│   │
│   ├── CountrysideGame.Domain/
│   │   ├── Farming/
│   │   ├── Crops/
│   │   ├── Soil/
│   │   ├── Weather/
│   │   ├── Economy/
│   │   ├── Inventory/
│   │   ├── Animals/
│   │   ├── Villagers/
│   │   ├── Story/
│   │   └── Common/
│   │
│   ├── CountrysideGame.Engine/
│   │   ├── GameSession.cs
│   │   ├── Simulation/
│   │   ├── Commands/
│   │   ├── Events/
│   │   ├── Input/
│   │   ├── World/
│   │   └── Snapshots/
│   │
│   ├── CountrysideGame.Rendering/
│   │   ├── IsometricRenderer.cs
│   │   ├── Projection/
│   │   ├── Camera/
│   │   ├── VoxelModels/
│   │   ├── Scene/
│   │   ├── Animation/
│   │   └── Effects/
│   │
│   ├── CountrysideGame.Contracts/
│   │   ├── Render/
│   │   ├── Commands/
│   │   └── Events/
│   │
│   └── CountrysideGame.Infrastructure/
│       ├── Persistence/
│       ├── Content/
│       ├── Audio/
│       └── Logging/
│
└── tests/
    ├── CountrysideGame.Domain.Tests/
    ├── CountrysideGame.Engine.Tests/
    └── CountrysideGame.Infrastructure.Tests/
```

The MAUI app project can multi-target Android and Windows. The platform folders contain only platform-specific lifecycle, permission, file-system, and input details.

## 11.1 Project responsibilities

### `CountrysideGame.App` — application and presentation

- Starts the MAUI application.
- Hosts the farm `GraphicsView`.
- Displays inventory, shop, journal, dialogue, settings, and menus.
- Converts touch and mouse input into engine commands.
- Configures dependency injection.
- Contains platform-specific application integration.
- Does not calculate crop growth, prices, or harvest yield.

### `CountrysideGame.Domain` — game rules

- Defines crops, plots, inventory, produce, prices, seasons, weather, villagers, and story state.
- Calculates crop growth, quality, yield, and transactions.
- Contains no MAUI, rendering, file-system, or platform references.
- Must be testable in an ordinary .NET test process.

### `CountrysideGame.Engine` — simulation coordinator

- Owns the active game session.
- Accepts commands from the presentation layer.
- Validates action flow and coordinates domain services.
- Advances in-game days.
- Publishes game events.
- Produces immutable render snapshots.
- Does not draw pixels.

### `CountrysideGame.Rendering` — voxel-style world drawing

- Converts world coordinates into isometric screen coordinates.
- Draws tile tops, vertical faces, objects, and shadows.
- Sorts objects by depth.
- Handles camera pan and zoom.
- Selects animation frames.
- Implements drawing against the MAUI Graphics canvas API; this is a Microsoft MAUI framework API, not a separate game engine.
- Does not mutate game state or award currency.

### `CountrysideGame.Contracts` — shared boundaries

- Contains immutable render snapshots, platform-neutral commands, and event contracts that genuinely cross project boundaries.
- Keeps the renderer from referencing internal domain entities.
- Must remain small and must not become a general-purpose dumping ground.

### `CountrysideGame.Infrastructure` — storage and external details

- Loads and validates JSON content.
- Saves and loads local game files.
- Maintains backups and save versions.
- Provides audio implementations if required.
- Provides logging adapters where needed.

## 11.2 Dependency direction

```text
CountrysideGame.App
 ├── CountrysideGame.Engine
 ├── CountrysideGame.Rendering
 └── CountrysideGame.Infrastructure

CountrysideGame.Engine
 ├── CountrysideGame.Domain
 └── CountrysideGame.Contracts

CountrysideGame.Rendering
 └── CountrysideGame.Contracts
     (plus the MAUI Graphics API reference used by the renderer)

CountrysideGame.Infrastructure
 ├── CountrysideGame.Domain (only where required by persistence/content)
 └── CountrysideGame.Contracts

CountrysideGame.Contracts
 └── No project references

CountrysideGame.Domain
 └── No project references
```

**Critical rule:** Domain must never reference MAUI, `GraphicsView`, platform APIs, or the renderer.

The renderer reads snapshots. It must not receive mutable domain entities.

---

# 12. Isometric voxel rendering design

## 12.1 Coordinate systems

The world uses a logical grid:
- `X`: east/west tile coordinate.
- `Y`: north/south tile coordinate.
- `Z`: height in voxel units.

The renderer converts these coordinates into 2D screen positions.

For a simple diamond projection:

```csharp
public static PointF WorldToScreen(
    int x,
    int y,
    int z,
    float tileWidth,
    float tileHeight,
    float voxelHeight)
{
    var screenX = (x - y) * (tileWidth / 2f);
    var screenY = (x + y) * (tileHeight / 2f) - (z * voxelHeight);

    return new PointF(screenX, screenY);
}
```

This is a starting projection formula. Camera offset and zoom are applied afterward.

## 12.2 Voxel object representation

A voxel object should be described as data, not as a hand-written drawing routine for every tree or building.

A simple model may contain:
- Width, depth, and height in voxel units.
- Occupied voxel positions.
- Palette/material identifiers.
- Optional animation states.
- Interaction bounds.
- A stable model key.

For common scenery, use compact templates rather than storing every repeated voxel independently.

Example model categories:
- Small tree.
- Tall tree.
- Bush.
- Rock.
- Fence segment.
- Water trough.
- Raised garden bed.
- Crate.
- Market stall.
- Farm building.

## 12.3 Drawing order

The renderer must draw objects in a deterministic order:
1. Background and sky.
2. Far terrain and water.
3. Ground tile surfaces.
4. Soil and crop plots.
5. Low objects.
6. Characters and animals.
7. Tall objects and foreground details.
8. Interaction highlights and visual effects.
9. MAUI user-interface overlays.

Depth sorting must be based on world position and object footprint, not the order in which objects happen to be loaded.

## 12.4 Rendering performance

- Draw only objects that can affect the visible viewport.
- Cache static geometry and reusable voxel models.
- Avoid rebuilding every object's geometry on every frame.
- Use a stable render snapshot.
- Reuse collections and buffers where practical.
- Keep animation updates separate from crop simulation.
- Use low-detail versions of distant scenery if needed.
- Profile on a mid-range Android device early.
- Do not assume that code-drawn graphics are automatically faster than sprites; measure them.

The initial renderer should prioritise predictable performance and simple code over elaborate lighting.

## 12.5 Sprite and texture policy

The world should be primarily procedural, but not every asset needs to be drawn from primitive shapes.

Use code for:
- Terrain blocks and tile faces.
- Soil states.
- Simple crops and growth stages.
- Fences, crates, tools, and basic props.
- Selection highlights and simple particles.
- Simple UI icons.

Use small authored images only where they provide clear value:
- Character portraits.
- Complex facial expressions.
- Logo/title artwork after name approval.
- Optional decorative details that would be expensive to describe procedurally.

All image assets should be local. No remote asset downloads.

---

# 13. Input and controls

## Android
- Tap to select a tile or object.
- Tap an action button to use the selected tool.
- Drag to pan the camera.
- Pinch to zoom.
- Use large touch targets.
- Essential actions must not require precise multi-touch gestures.

## Windows desktop
- WASD or arrow keys to move the character.
- Mouse click to select and interact.
- Mouse drag or edge-scroll to pan the camera.
- Mouse wheel to zoom.
- Keyboard shortcuts for inventory, journal, and tool selection.
- Every essential action remains available through mouse controls.

The input adapter converts platform input into platform-neutral game commands.

---

# 14. Game loop and simulation performance

- Rendering runs when the view needs to be redrawn.
- Simulation updates happen in response to commands and controlled game-time advancement.
- Do not run crop growth calculations every rendered frame.
- Do not use a real-world timer to advance farm days.
- Use elapsed time only for visual animation and input timing.
- Avoid allocating large object graphs during drawing.
- Keep game state changes deterministic so save/load and tests are reliable.

For this game, a complex physics engine is unnecessary. Character movement can use tile or grid-aware movement with simple collision bounds.

---

# 15. Saving and offline guarantees

The first version should use versioned JSON save files instead of adding a database dependency before one is needed.

Suggested save layout:

```text
Saves/
  Farm_001/
    save.json
    save.backup.json
    metadata.json
```

Use `System.Text.Json`.

Requirements:
- Include a save schema version.
- Write to a temporary file first, then replace the main save.
- Keep a previous known-good backup.
- Save after meaningful actions and day transitions.
- Save when the app is suspended where the platform lifecycle permits.
- Never depend on network access.
- Validate data when loading.
- Provide a useful recovery message if a save is damaged.
- Migrations must preserve old saves when fields are added.
- Do not store currency as floating-point values.

A repository interface keeps persistence separate from game rules:

```csharp
public interface IGameSaveRepository
{
    Task SaveAsync(
        GameSaveData save,
        CancellationToken cancellationToken);

    Task<GameSaveData?> LoadAsync(
        Guid farmId,
        CancellationToken cancellationToken);
}
```

If save requirements later become relational or query-heavy, we can reconsider SQLite. Do not add it pre-emptively.

---

# 16. Example code boundaries

These examples show the intended shape of the code. They are not the complete implementation.

## 16.1 Crop definition

```csharp
public sealed record CropDefinition(
    string Id,
    string DisplayName,
    int GrowthDays,
    int WaterRequiredPerDay,
    int MinimumYield,
    int MaximumYield,
    int BaseSellPrice,
    int RegrowDays,
    string[] ValidSeasons,
    string VoxelModelKey);
```

## 16.2 Crop plot

```csharp
public sealed class CropPlot
{
    public int PlotId { get; init; }
    public string? CropId { get; private set; }
    public int GrowthProgress { get; private set; }
    public int WaterLevel { get; private set; }
    public int Health { get; private set; } = 100;
    public bool IsReadyToHarvest { get; private set; }

    public void Plant(string cropId)
    {
        if (CropId is not null)
        {
            throw new InvalidOperationException(
                "This plot is already planted.");
        }

        CropId = cropId;
        GrowthProgress = 0;
        Health = 100;
        IsReadyToHarvest = false;
    }

    public void AddWater(int amount)
    {
        WaterLevel = Math.Clamp(WaterLevel + amount, 0, 100);
    }
}
```

## 16.3 Rendering boundary

```csharp
public interface IGameRenderer
{
    void Draw(
        ICanvas canvas,
        GameRenderSnapshot snapshot,
        RenderViewport viewport);
}
```

The renderer receives only the information needed to draw. It does not receive a mutable `Farm` object or the save repository.

## 16.4 MAUI host

The MAUI view owns a `GraphicsView`. Its drawable delegates drawing to the renderer using the latest immutable snapshot. Input gestures are translated into engine commands.

The `GraphicsView` is a presentation surface, not the game engine.

---

# 17. User interface screens

1. Title and save selection.
2. Main farm view.
3. Inventory and storage.
4. Crop and soil details.
5. Seed and upgrade shop.
6. Wholesaler.
7. Weekend market.
8. Village / local supplier board.
9. Character dialogue.
10. Journal and story records.
11. Map and restoration projects.
12. Settings and accessibility.
13. Save management.

The farm view should remain visually clear. Avoid putting every statistic on screen at once. Contextual panels should appear when the player selects a crop, building, animal, or person.

---

# 18. Accessibility and quality requirements

- Adjustable text size.
- High-contrast interface option.
- Colour is never the only way to show crop condition or quality.
- Reduced screen shake and reduced particle effects.
- Separate music and effects volume.
- Remappable desktop controls.
- Touch targets suitable for mobile.
- Pause and suspend safely at any time.
- Clear feedback for invalid actions.
- Tutorials can be replayed from the journal.
- No punishment for closing the app.
- No real-world deadlines.

---

# 19. Testing strategy

Game rules must be testable without starting MAUI or creating a graphics surface.

## Unit tests
- Crop grows under valid conditions.
- Crop pauses when water is insufficient.
- Rain increases water correctly.
- Crop cannot be planted in an occupied plot.
- Yield stays inside configured bounds.
- Quality follows documented care rules.
- Sale removes inventory and adds currency correctly.
- Purchase fails safely when the player cannot afford it.
- A missed day does not destroy crops or animals.
- Day advancement is deterministic.
- Story flags cannot skip required prerequisites.

## Rendering tests
- World-to-screen projection returns expected positions.
- Camera pan and zoom preserve relative tile positions.
- Depth sorting is deterministic.
- Objects outside the viewport are culled.
- Voxel model definitions reject invalid dimensions.
- Repeated models reuse cached geometry.

## Integration tests
- Plant → advance days → harvest → sell.
- Save → close session → load → verify farm state.
- Buy upgrade → save → reload → verify upgrade.
- Advance to market day → sell → verify recap.
- Load an older save and migrate it.
- Complete story chapters in the intended order.
- Verify both story endings preserve post-game play.

## Manual platform checks
- Android touch, rotation/resume, back navigation, and app suspension.
- Windows mouse, keyboard, window resizing, and app close/resume.
- Verify the same farm save and simulation rules behave identically on both platforms.
- Profile rendering and memory use on a mid-range Android device.

---

# 20. Implementation roadmap

Build small vertical slices. Each phase should produce something demonstrable and testable.

## Phase 0 — Project foundation
- Create the solution and projects.
- Configure .NET 10 MAUI targets.
- Confirm Android and Windows builds.
- Configure dependency injection and logging.
- Add test projects.
- Add the first architecture decision records.

**Exit condition:** empty application launches on Android and Windows; domain tests run independently.

## Phase 1 — Isometric rendering proof of concept
- Create a MAUI `GraphicsView`.
- Draw one diamond ground tile.
- Draw a cube with top, left, and right faces.
- Add a small grid of tiles.
- Add fixed camera pan and zoom.
- Add depth sorting.
- Draw a tree and a simple building from voxel definitions.

**Exit condition:** a small voxel-style farm scene renders smoothly on Android and Windows without a third-party rendering package.

This phase is a technical gate. If the custom renderer cannot meet the performance target on a mid-range Android device, revisit the rendering strategy before creating large amounts of content.

## Phase 2 — Farm interaction
- Add world tile selection.
- Add player movement.
- Add tool selection.
- Add tilling, planting, watering, and harvesting.
- Add crop plot state and JSON crop definitions.
- Add inventory.

**Exit condition:** player can plant, grow, and harvest a crop in the rendered world.

## Phase 3 — Economy
- Add Farm Coins.
- Add seed shop.
- Add wholesaler.
- Add selling and inventory transactions.
- Add storage limits.
- Add local save/load.

**Exit condition:** complete plant → harvest → sell → buy seeds → save → reload.

## Phase 4 — Market and upgrades
- Add weekend market.
- Add customer preferences and recap.
- Add tools, storage, and farm upgrades.
- Tune the economy.

**Exit condition:** player has a meaningful choice between predictable wholesaler sales and the more involved market.

## Phase 5 — Story and settlement
- Add dialogue and journal.
- Add role-based characters.
- Add story milestones and chapter flags.
- Add local restoration projects.
- Implement foreshadowing for the regional buyer reveal.

**Exit condition:** prologue and first three chapters are playable in sequence.

## Phase 6 — Full story and content
- Add remaining chapters and both endings.
- Add more crops, seasons, weather, decorations, and buildings.
- Add audio and visual polish.
- Add accessibility settings.
- Profile Android performance.

**Exit condition:** complete story and post-game play, with no placeholder-critical systems.

## Phase 7 — Optional expansion
- Animals.
- Crafting.
- More suppliers and settlement locations.
- Additional story events.
- macOS host if required.

Do not build the entire settlement, dozens of crops, or a large animal system before the core farming and selling loop is enjoyable.

---

# 21. Art atlas specification

The art atlas is a production guide, not a requirement to generate every asset as a bitmap. Most world objects should be assembled from code-defined voxel models.

## 21.1 Environment atlas

Create model definitions for:
- Grass block variations.
- Dirt and tilled soil.
- Watered soil.
- Stone and wooden paths.
- Fence segments, corners, gates.
- Rocks and weeds.
- Bushes and flowers.
- Small, medium, and large trees.
- Farmhouse.
- Tool shed.
- Barn.
- Greenhouse.
- Water tank and trough.
- Market stall.
- Crates and baskets.
- Delivery cart.

## 21.2 Crop atlas

Each crop needs:
- Seed / freshly planted state.
- Early growth.
- Mid growth.
- Mature state.
- Ready-to-harvest state.
- Harvested produce icon.

Use voxel model variants or small code-generated geometry. Keep crop silhouettes distinct at normal gameplay zoom.

## 21.3 Character atlas

Each character needs:
- Four-direction idle pose if movement requires it.
- Walk cycle.
- Work interaction pose.
- Portrait.
- A small set of facial expressions.

For the first prototype, use simple placeholder voxel characters. Do not delay gameplay implementation for detailed character art.

## 21.4 UI atlas

Create simple icons for:
- Tools.
- Seeds and produce.
- Currency.
- Calendar.
- Weather.
- Crop quality.
- Inventory categories.
- Dialogue.
- Market.
- Shop.
- Journal.

Prefer vector or code-drawn icons where practical. Use images only when they materially improve clarity.

## 21.5 Palette guidance

| Use | Suggested colour |
|---|---|
| Deep outline | `#403A35` |
| Grass | `#82A86B` |
| Light grass | `#B5C98B` |
| Soil | `#8B6048` |
| Soil highlight | `#B9825D` |
| Sky | `#A9D5E8` |
| UI cream | `#F3E7CE` |
| Barn red | `#B96E5B` |
| Flower yellow | `#E8C96B` |
| River | `#75B8C2` |
| Leaf shadow | `#547B50` |

These colours are a starting palette and should be tested for contrast and accessibility.

---

# 22. Storyboard atlas specification

Create a separate storyboard sheet with consistent voxel characters, environments, and lighting. The panels should communicate the story visually without relying on long blocks of text.

Recommended panels:

1. **The commute:** protagonist in a crowded city, surrounded by repetitive buildings and commuters.
2. **The warehouse office:** protagonist checking stock records while edible produce is discarded.
3. **The notice:** protagonist reading the restructuring notice at their desk.
4. **The decision:** a small rented room, bills, savings, and the rural land listing.
5. **The departure:** bus or small vehicle leaving the city behind.
6. **The first view:** protagonist standing before neglected land and a small outbuilding.
7. **The first planting:** hands placing seeds into freshly prepared soil.
8. **The first harvest:** a modest basket of produce.
9. **The first sale:** a small wholesaler transaction.
10. **The market:** first weekend stall with a few customers.
11. **The growing network:** several local producers bringing goods together.
12. **The old coworker:** an unexpected visitor from the city.
13. **The offer:** the exclusive supply contract placed on a table.
14. **The reveal:** the regional buyer's separate order slips connect to the school, care centre, cafés, and local shop.
15. **The cooperative:** local producers and buyers gathered around a shared plan.
16. **The final image:** the protagonist overlooking a thriving farm and active settlement at golden hour.

The reveal panel must not appear in promotional art that is intended to preserve the story surprise.

---

# 23. Definition of done — first playable prototype

The first prototype is successful when:
- The same MAUI solution builds for Android and Windows.
- A fixed-camera voxel-style farm scene is drawn through `GraphicsView`.
- The player can pan and zoom the camera.
- The player can select a plot and use a tool.
- The player can plant, water, advance the day, and harvest.
- Crop growth is data-driven and covered by tests.
- The player can sell produce and buy seeds.
- The farm can be saved, the app closed, and the same state loaded.
- Domain logic has no MAUI or rendering dependency.
- Rendering does not mutate the farm simulation.
- No network connection is required.
- The renderer meets an agreed frame-time and memory budget on a representative Android device.

---

# 24. Development conventions

- Prefer small classes with one clear responsibility.
- Use descriptive names; avoid unexplained abbreviations.
- Keep methods short and focused.
- Use `async` / `await` for I/O, not pure calculations.
- Use interfaces at real boundaries, not automatically for every class.
- Use immutable records for definitions and render snapshots where appropriate.
- Keep domain rules deterministic.
- Add XML documentation to public APIs where it clarifies intent.
- Comment why a non-obvious rule exists, not what an obvious line does.
- Keep tuning values in JSON rather than scattering magic numbers.
- Write tests alongside each mechanic.
- Keep platform-specific code inside the MAUI host or infrastructure adapters.
- Do not introduce a dependency without recording why it is needed.
- Do not put game rules inside event handlers or drawing methods.

---

# 25. Open decisions and risks

These are the remaining decisions to settle before production content is commissioned.

1. **Public title and proper names:** intentionally undecided pending originality screening and trademark review.
2. **Desktop scope:** Windows is the first desktop target. macOS can be added later through MAUI Mac Catalyst. Linux is not an officially supported standard MAUI target.
3. **Renderer:** custom isometric 2.5D renderer using `GraphicsView`; validate performance in Phase 1.
4. **World scale:** begin with a compact farm map and expand only after performance and interaction are proven.
5. **Character movement:** decide between tile-step movement and smooth grid-constrained movement during the prototype.
6. **Save format:** JSON files initially; SQLite only if concrete requirements justify it.
7. **Audio:** start with a small platform audio abstraction; do not add an audio package until the need is defined.
8. **True 3D:** not part of the initial scope. Revisit only if the fixed-camera voxel renderer cannot deliver the desired visual result.

---

# 26. Technical references

The following official Microsoft documentation supports the selected framework and drawing approach. These references explain framework capabilities; they do not imply that MAUI contains a 3D engine.

- .NET MAUI Graphics overview: https://learn.microsoft.com/dotnet/maui/user-interface/graphics/
- MAUI GraphicsView and 2D drawing: https://learn.microsoft.com/dotnet/maui/user-interface/graphics/?view=net-maui-10.0
- Drawing graphical objects with `ICanvas`: https://learn.microsoft.com/dotnet/maui/user-interface/graphics/draw?view=net-maui-10.0
- Supported .NET MAUI platforms: https://learn.microsoft.com/dotnet/maui/supported-platforms?view=net-maui-10.0
- .NET 10 overview and support lifecycle: https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10/overview

---

## Final design statement

This game is about an ordinary person choosing to stop living entirely on somebody else's terms. They leave a crowded city, start with neglected land and limited savings, and gradually build a farm that becomes valuable to the people around it.

The visual world is a fixed-camera voxel countryside rendered by our own lightweight C# drawing layer. The simulation, economy, story, rendering, and platform presentation remain separate projects. Dependencies are introduced only when they provide a clear benefit.

The player is never charged to continue, never punished for taking a break, and never forced to compete with other players.

**The goal is not to keep the player trapped in the game. The goal is to make them want to return to a world they enjoy building.**
