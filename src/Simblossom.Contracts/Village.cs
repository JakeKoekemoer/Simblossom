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
    int WentBack);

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
    string UpgradeNote);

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
    string? Missing);

public sealed record UpgradesSnapshot(IReadOnlyList<UpgradeRow> Rows, int Coins);

// Workshop, kitchen, mill, compost bay (Phase 8)

/// <summary>Start a recipe at the workshop, kitchen or mill.</summary>
public sealed record Craft(string RecipeId) : ICommand;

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
