namespace Simblossom.Contracts;

public enum StallPrice
{
    Low,
    Fair,
    High,
}

// Commands of the village (Phase 7)

/// <summary>Chat with a resident (once a day earns friendship).</summary>
public sealed record ChatWith(string ResidentId) : ICommand;

/// <summary>Give a resident something from the satchel or the shed (once a week earns friendship).</summary>
public sealed record GiveGift(string ResidentId, string ItemId, QualityLevel Quality) : ICommand;

/// <summary>Put some of a stack on the stall (from the satchel first, then the shed). Needs a free space or a matching stack.</summary>
public sealed record StallPut(string ItemId, QualityLevel Quality, int Quantity) : ICommand;

/// <summary>Take a whole stack back off the stall; it goes to the shed (overflow to the satchel).</summary>
public sealed record StallTake(string ItemId, QualityLevel Quality) : ICommand;

public sealed record SetStallPrice(StallPrice Price) : ICommand;

/// <summary>"Open the stall": works the market out and publishes <see cref="MarketOpened"/>. Once per market day.</summary>
public sealed record OpenStall : ICommand;

// Events

public sealed record MarketSaleRow(int Visitor, string ItemId, string Name, QualityLevel Quality, int Price);

public sealed record MarketRow(string ItemId, string Name, QualityLevel Quality, int Offered, int Sold, int Coins);

/// <summary>The finished market day. The scene plays <see cref="Sales"/> back; the results screen shows the rest.</summary>
public sealed record MarketReport(
    string PreferenceWords,
    string PriceNote,
    int Visitors,
    IReadOnlyList<MarketRow> Rows,
    IReadOnlyList<MarketSaleRow> Sales,
    int Takings,
    string BestSeller,
    string Feedback,
    int WentBack,
    string CharmFeedback = "",
    string Neighbours = "",
    int Commission = 0);

public sealed record MarketOpened(MarketReport Report) : IGameEvent;

public sealed record FriendshipChanged(string ResidentId, int Hearts, int PointsGained) : IGameEvent;

// Snapshots (asked for by the village screens)

public sealed record ResidentSnapshot(
    string Id,
    string Name,
    string About,
    string Portrait,
    int Hearts,
    string HeartWords,
    bool Met,
    bool HereToday,
    string PlaceKey,
    string Where,
    bool ChattedToday,
    bool GiftedThisWeek,
    bool Birthday,
    IReadOnlyList<string> Likes);

public sealed record StallSnapshot(
    IReadOnlyList<StackSnapshot> Stacks,
    int Spaces,
    StallPrice Price,
    bool MarketDay,
    bool OpenedToday,
    string Weekday,
    string WeatherWords,
    string PreferenceWords,
    string PriceNote,
    string UpgradeNote,
    IReadOnlyList<FishRow>? Fish = null)
{
    public IReadOnlyList<FishRow> FishList => Fish ?? [];
}

/// <summary>One thing on the store's shelves.</summary>
public sealed record ShelfItem(string Id, string Name, bool IsSeed, int Price, string Note);

public sealed record VillageSnapshot(
    string Weekday,
    IReadOnlyList<ResidentSnapshot> Residents,
    StallSnapshot Stall,
    bool StoreOpen,
    int Coins);

// Buildings & upgrades (Phase 8)

/// <summary>Pay for a building's next level and book the work.</summary>
public sealed record UpgradeBuilding(string BuildingId) : ICommand;

public sealed record BuildingFinished(string BuildingId, string Name, int Level) : IGameEvent;

/// <summary>An upgrade was paid for and the work has begun; it finishes in the night (<see cref="Level"/> is the level it will reach).</summary>
public sealed record BuildingBooked(string BuildingId, int Level) : IGameEvent;

/// <summary>Something was put out on the market stall: a fish (<see cref="IsFish"/>) or a stack of produce.</summary>
public sealed record StallStocked(bool IsFish) : IGameEvent;

public sealed record MaterialNeed(string ItemId, string Name, int Need, int Have);

/// <summary>One row of the Buildings &amp; upgrades screen.</summary>
public sealed record UpgradeRow(
    string Id,
    string Name,
    string Kind,
    int Level,
    int MaxLevel,
    string LevelName,
    string Effect,
    string? NextName,
    string? NextEffect,
    int Coins,
    IReadOnlyList<MaterialNeed> Materials,
    string Status,
    bool CanAfford,
    string? Locked,
    string? Missing,
    int NextLevel = 0);

public sealed record UpgradesSnapshot(IReadOnlyList<UpgradeRow> Rows, int Coins);

// Workshop, kitchen, mill, compost bay (Phase 8)

/// <summary>Start a recipe at the workshop, kitchen or mill.</summary>
public sealed record Craft(string RecipeId, string? Choice = null, int Count = 1) : ICommand;

/// <summary>Put crop scraps into the compost bay (in fives).</summary>
public sealed record FeedCompostBay : ICommand;

public sealed record RecipeRow(
    string Id,
    string Name,
    string Text,
    IReadOnlyList<MaterialNeed> Needs,
    int Coins,
    int Nights,
    string TimeWords,
    string? Blocker,
    bool CanStart,
    string? ResultItem);

public sealed record JobRow(string RecipeId, string Name, string Status);

public sealed record WorkshopSnapshot(string Place, string Title, int Level, IReadOnlyList<RecipeRow> Recipes, IReadOnlyList<JobRow> Jobs, int Coins, int Scraps, bool HasBay);

// Debris (Phase 8)

/// <summary>Clear a rock, stump or mushroom patch on the meadow (walks there first).</summary>
public sealed record ClearDebris(string SpotId) : ICommand;

public sealed record DebrisCleared(string SpotId) : IGameEvent;

// Clutter (SB-18)

/// <summary>Clear a piece of starting clutter (walks there first). It never grows back.</summary>
public sealed record ClearClutter(string SpotId) : ICommand;

public sealed record ClutterCleared(string SpotId, string Kind) : IGameEvent;

// Decorations (SB-19)

/// <summary>Stand a decoration you own on a decor spot (walks there first).</summary>
public sealed record PlaceDecoration(string SpotId, string DecorationId) : ICommand;

/// <summary>Move a placed decoration to another empty decor spot.</summary>
public sealed record MoveDecoration(string SpotId, string ToSpotId) : ICommand;

/// <summary>Take a placed decoration back to storage.</summary>
public sealed record PutAwayDecoration(string SpotId) : ICommand;

public sealed record DecorationPlaced(string SpotId, string DecorationId) : IGameEvent;

public sealed record DecorationMoved(string FromSpotId, string ToSpotId) : IGameEvent;

public sealed record DecorationPutAway(string SpotId, string DecorationId) : IGameEvent;

// Lots, land and the farm's animals (Phase 8)

public sealed record BuyLand(string LotKey) : ICommand;

public sealed record BuildOnLot(string LotKey, string ItemKey) : ICommand;

public sealed record ClearLot(string LotKey) : ICommand;

public sealed record CollectEggs : ICommand;

public sealed record CollectHoney : ICommand;

public sealed record CollectApples : ICommand;

public sealed record StockStand(string ItemId, QualityLevel Quality, int Quantity) : ICommand;

public sealed record TakeBackStand : ICommand;

public sealed record LotBuilt(string LotKey, string ItemKey) : IGameEvent;

public sealed record BuildOption(string Key, string Name, string Effect, int Cost, string? Reason);

public sealed record LotSnapshot(string Key, string Name, string? Built, string? BuiltName, int RefundCoins, IReadOnlyList<BuildOption> Options, int Plots);

// Café restoration (Phase 8)

public sealed record GiveToCafe(string Item) : ICommand;

public sealed record ReopenCafe : ICommand;

public sealed record CafeBar(string Item, string Name, int Needed, int Given, int Have);

public sealed record CafeSnapshot(bool Open, bool Unlocked, IReadOnlyList<CafeBar> Bars, bool AllFull, string Story, string? LockedText = null);

// The Old Inn restoration (0.2.0, Appendix B26) uses the café's shapes.
public sealed record GiveToInn(string Item) : ICommand;

public sealed record ReopenInn : ICommand;

// The story (Phase 9)

public sealed record ObjectiveCompleted(string Id, string Text) : IGameEvent;

public sealed record ChapterUnlocked(int Number, string Label, string Title) : IGameEvent;

/// <summary>A scene is waiting to be shown (the screens show it when the farmer is free).</summary>
public sealed record ScenePending(string SceneId) : IGameEvent;

/// <summary>The player was shown a scene to the end.</summary>
public sealed record FinishScene(string SceneId) : ICommand;

/// <summary>The player picked a choice in a scene: its effects apply and it will not be offered again.</summary>
public sealed record PickChoice(string SceneId, int Line, int Choice) : ICommand;

/// <summary>A resident's chat opened (counts as meeting them).</summary>
public sealed record OpenChat(string ResidentId) : ICommand;

/// <summary>Pay a lease instalment at the store.</summary>
public sealed record PayLease(int Amount) : ICommand;

/// <summary>Tap the greenhouse: after the first sale the polytunnel is patched and the beds open.</summary>
public sealed record VisitGreenhouse : ICommand;

// The journal (Phase 9)

public sealed record ObjectiveRow(string Id, string Text, string Hint, int Current, int Target, bool Done, string? GoTo, bool Optional = false);

/// <summary>One chapter of the journal. State: Done, Current or Sealed (sealed chapters show only their name).</summary>
public sealed record ChapterRow(int Number, string Label, string Title, string Blurb, string State, IReadOnlyList<ObjectiveRow> Objectives);

public sealed record JournalSnapshot(IReadOnlyList<ChapterRow> Chapters, string TaskText, int CurrentChapter);

// Order slips (Phase 9)

/// <summary>Pack (or unpack) the crate for one address of a slip.</summary>
public sealed record PackCrate(int SlipId, string Address) : ICommand;

/// <summary>"Set off with the cart": delivers the slip when every crate is packed.</summary>
public sealed record SetOffCart(int SlipId) : ICommand;

public sealed record SlipLineRow(string ItemId, string Name, int Need, int Have, string Address);

public sealed record SlipAddressRow(string ResidentId, string Name, string Portrait, bool Packed, IReadOnlyList<SlipLineRow> Lines);

public sealed record SlipRow(
    int Id,
    string Title,
    bool Recurring,
    IReadOnlyList<SlipAddressRow> Addresses,
    string Note,
    string? Clue,
    int RewardCoins,
    int PackedCount,
    bool AllPacked,
    string NoDeadline,
    bool ByWagon = false,
    bool CanSend = false);

public sealed record SlipsSnapshot(IReadOnlyList<SlipRow> Waiting, int Delivered);

public sealed record SlipDelivered(int SlipId, int Coins, string? Clue) : IGameEvent;

// Chapters 3 to 5, the finale and the endings (Phase 10)

/// <summary>Buy a neighbour's goods at the supplier board (Appendix B18).</summary>
public sealed record BuySupplier(string ItemId, int Quantity) : ICommand;

public sealed record SupplierRow(string ItemId, string Name, int Price, int MarketPrice, int Left);

public sealed record SupplierSnapshot(bool Open, int WeeklyLimit, IReadOnlyList<SupplierRow> Goods);

/// <summary>The distributor's offer was read (Chapter 4).</summary>
public sealed record OpenContract : ICommand;

/// <summary>The finale choice: "commercial" or "coop".</summary>
public sealed record ChooseEnding(string Ending) : ICommand;

/// <summary>The finale screen was shown (it asks only once by itself; the journal can bring it back).</summary>
public sealed record FinaleSeen : ICommand;

/// <summary>The ending screen was shown.</summary>
public sealed record EndingSeen : ICommand;

/// <summary>The farmer took two steps (the app plays a very soft footstep).</summary>

public sealed record Footstep : IGameEvent;

/// <summary>Gather once at the forest, the old quarry or the iron mine (P30.32). Costs stamina; each place gives a limited amount a day.</summary>
public sealed record Gather(string PlaceId) : ICommand;

/// <summary>One place to gather, as the panel shows it: what is left today and what a gather costs.</summary>
public sealed record GatherRow(string Id, string Name, string ItemId, string ItemName, int Left, int PerDay, int Cost, bool Open, string? Closed);

/// <summary>Buy the axe or the pickaxe from the Foreman (32.1). Once each; the price is in the game rules.</summary>
public sealed record BuyTool(string ToolId) : ICommand;

/// <summary>One thing on the Foreman's board: what it is for, what it costs, whether you have it, and whether you can buy it now.</summary>
public sealed record ToolShopRow(string Id, string Name, string Text, int Price, bool Owned, bool CanBuy, string? Reason);
