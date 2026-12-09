using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Content;

/// <summary>How easily a crop loses quality: shifts the quality thresholds (Appendix B7).</summary>
public enum Sensitivity
{
    Low,
    Medium,
    High,
}

/// <summary>What the market crowd may prefer on a day (Appendix B10).</summary>
public enum MarketCategory
{
    None,
    Vegetables,
    Fruit,
    Flowers,
    Preserves,
    Fish,
}

public enum ItemKind
{
    /// <summary>Harvested from a crop.</summary>
    Produce,
    /// <summary>Eggs, honey, apples, mushrooms.</summary>
    Gathered,
    /// <summary>Made in the kitchen or the mill.</summary>
    Crafted,
    /// <summary>Timber, stone, paint, iron, wicker, crop scrap.</summary>
    Material,
    /// <summary>Compost, fence panels and other store goods.</summary>
    Goods,
    /// <summary>Things to place on the farm to raise its charm (SB-19).</summary>
    Decoration,
}

public enum Quality
{
    Standard,
    Fresh,
    Exceptional,
}

public enum Pace
{
    Relaxed,
    Classic,
}

/// <summary>One crop (content/crops.json, Appendix B3). The harvested item has the same id as the crop.</summary>
public sealed record CropDef(
    string Id,
    string Name,
    IReadOnlyList<Season> Seasons,
    int SeedCost,
    int GrowthDays,
    int WaterPerDay,
    int YieldMin,
    int YieldMax,
    int BasePrice,
    int Wholesale,
    int MarketBase,
    int RegrowDays,
    Sensitivity Sensitivity,
    MarketCategory Category,
    int StoreLevel = 1,
    string? SeedName = null)
{
    public bool Regrows => RegrowDays > 0;

    public bool InSeason(Season season) => Seasons.Contains(season);

    /// <summary>What the store calls the seed ("Blueberry bush", otherwise "{Name} seeds").</summary>
    public string SeedLabel => SeedName ?? $"{Name} seeds";

    /// <summary>The picture stage 0–4 for a progress value (Appendix B3).</summary>
    public int StageFor(int progress) => Math.Clamp(4 * progress / GrowthDays, 0, 4);
}

/// <summary>One fence level (content/fences.json, Appendix B6). Bonuses stack upward.</summary>
public sealed record FenceDef(int Level, string Name, string Bonus, int CostPerPlot);

/// <summary>Anything that can sit in the satchel or the shed (content/items.json plus one entry per crop).</summary>
public sealed record ItemDef(
    string Id,
    string Name,
    ItemKind Kind,
    int Wholesale,
    int Market,
    MarketCategory Category = MarketCategory.None,
    int BuyPrice = 0,
    int StoreLevel = 1,
    string? Asset = null)
{
    public bool CanBeSold => Wholesale > 0;

    public bool SoldByStore => BuyPrice > 0;
}

public sealed record WaterRules(int Full, int EmptyPlotThreshold, int Drain, int DrainBehindFence, int FenceDrainLevel, int HotExtraDrain);

public sealed record GrowthRules(int FenceBonusLevel, int FenceBonus);

/// <summary>Quality numbers in thousandths, so no floating point is needed (0.90 = 900).</summary>
public sealed record QualityRules(
    int CareBase,
    int CareFertility,
    int CareInSeason,
    int DrySpellPenalty,
    int WalledGardenBonus,
    int WalledGardenLevel,
    int FreshThreshold,
    int ExceptionalThreshold,
    int SensitivityShift);

public sealed record SoilRules(
    int NewPlot,
    int HarvestLoss,
    int RegrowLoss,
    int Minimum,
    int RotationBonus,
    int CompostFloor,
    int PoorBelow,
    int FairBelow,
    int GoodBelow);

public sealed record NibbleRules(int ChancePercent, int MaxFenceLevel, int YieldLoss);

public sealed record YieldRules(int RichBonus, int WalledGardenBonus, int WalledGardenLevel, int BeehiveBonus, int GreenhouseBonus, int PoorSoilPenalty);

/// <summary>The farming numbers of Appendix B4–B8 and B14 (content/farming.json).</summary>
public sealed record FarmingRules(WaterRules Water, GrowthRules Growth, QualityRules Quality, SoilRules Soil, NibbleRules Nibbling, YieldRules Yield, SprinklerRules Sprinklers);

/// <summary>How many plot steps each sprinkler reaches (Appendix B28).</summary>
public sealed record SprinklerRules(int Reach, int QualityReach);

/// <summary>Stamina numbers (content/stamina.json, Appendix B12). Costs are the Classic values.</summary>
public sealed record StaminaRules(
    int BaseMax,
    int MaxPerFarmhouseLevel,
    int Water,
    int WaterCanLevel2,
    int WaterRowCanLevel3,
    int ClearWeeds,
    int ClearDebris,
    int ClearClutter,
    int Plant,
    int Harvest,
    int DigUp,
    int Collect,
    string WornOutMessage);

/// <summary>Price multipliers in percent (content/market.json, Appendix B7, B9, B10).</summary>
public sealed record PricingRules(
    int StandardPercent,
    int FreshPercent,
    int ExceptionalPercent,
    int LowPricePercent,
    int FairPricePercent,
    int HighPricePercent,
    int AnnexBonusPercent,
    int AnnexStoreLevel,
    int OffSeasonProduceTimes = 2)
{
    public int QualityPercent(Quality quality) => quality switch
    {
        Quality.Exceptional => ExceptionalPercent,
        Quality.Fresh => FreshPercent,
        _ => StandardPercent,
    };
}

/// <summary>The market day numbers (content/market.json "market", Appendix B10). Factors are percentages.</summary>
public sealed record MarketRules(
    int BaseVisitors,
    int AttemptsPerVisitor,
    int PurchaseChancePerMille,
    int LowPriceFactor,
    int FairPriceFactor,
    int HighPriceFactor,
    int PreferredBonus,
    int RainPercent,
    int SunnyPercent,
    int VarietyPercent,
    int VarietyItems,
    int RainProofStallLevel,
    int LingerBonus,
    int RegularPerHeart,
    int GuestsBonus,
    int GuestsFarmhouseLevel,
    int CafeBonus,
    int BusLevel2Saturday,
    int BusLevel3BothDays,
    int BusLevel4Sunday,
    int BusLevel5BothDays,
    IReadOnlyList<int> StallSpaces,
    IReadOnlyDictionary<MarketCategory, int> PreferenceWeights);

/// <summary>Friendship numbers (content/residents.json "friendship", Appendix B20).</summary>
public sealed record FriendshipRules(int PointsPerHeart, int MaxPoints, int Chat, int LikedGift, int OtherGift, int Delivery, int BirthdayGiftMultiplier);

/// <summary>A thank-you gift at 3 or 5 hearts: an item (or coins when Item is "coins").</summary>
/// <param name="Recipe">A dish taught along with the gift.</param>
/// <param name="AlsoItem">A second thing given with it.</param>
public sealed record ThankYou(int Hearts, string Item, int Quantity, string Line, string? Recipe = null, string? AlsoItem = null, int AlsoQuantity = 0);

/// <summary>Where a resident is every day once a building has reached a level.</summary>
public sealed record ResidentHome(string Building, int Level, string Place);

/// <summary>Once a scene has been seen, a resident's scheduled days are spent somewhere new.</summary>
public sealed record ResidentMove(string AfterScene, string Place);

/// <summary>One resident (content/residents.json, Appendix C1). Residents are named by role.</summary>
public sealed record ResidentDef(
    string Id,
    string Name,
    string About,
    string Portrait,
    IReadOnlyList<string> Likes,
    Calendar.Season BirthdaySeason,
    int BirthdayDay,
    int FromChapter,
    IReadOnlyDictionary<Calendar.Weekday, string> Schedule,
    string Where,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Lines,
    string BirthdayLine,
    IReadOnlyList<ThankYou> ThankYous,
    string? RequiresFlag = null,
    ResidentHome? Home = null,
    bool LikesExceptional = false,
    ResidentMove? Move = null);

/// <summary>One level of a building: what it is called, what it does, what the upgrade to it costs (Appendix B17).</summary>
public sealed record BuildingLevelDef(
    int Level,
    string Name,
    string Effect,
    int Coins = 0,
    IReadOnlyDictionary<string, int>? Materials = null,
    int MinChapter = 0,
    int MinStars = 0,
    string? RequiresFlag = null,
    string? Requires = null)
{
    public IReadOnlyDictionary<string, int> Needs => Materials ?? new Dictionary<string, int>();
}

/// <summary>A farm building or village project with its levels (content/buildings.json).</summary>
public sealed record BuildingDef(string Id, string Name, string Kind, IReadOnlyList<BuildingLevelDef> Levels, bool Restoration = false)
{
    public int MaxLevel => Levels.Count;

    public BuildingLevelDef Level(int level) => Levels[Math.Clamp(level, 1, Levels.Count) - 1];

    public BuildingLevelDef? Next(int level) => level >= Levels.Count ? null : Levels[level];
}

/// <summary>One recipe or job (content/recipes.json, Appendix B16).</summary>
public sealed record RecipeDef(
    string Id,
    string Place,
    string Name,
    string Text,
    int MinLevel,
    IReadOnlyDictionary<string, int> Needs,
    int Nights = 0,
    int Coins = 0,
    int MinChapter = 0,
    string? Item = null,
    int Quantity = 1,
    string? Effect = null,
    IReadOnlyList<RecipeChoice>? Choices = null,
    string? Learn = null,
    int InstantFromLevel = 0)
{
    /// <summary>The ingredient sets to choose between: each is the recipe's fixed needs plus one choice. One set when there is no choice.</summary>
    public IEnumerable<(string? Choice, IReadOnlyDictionary<string, int> Needs)> NeedSets()
    {
        if (Choices is null || Choices.Count == 0)
        {
            yield return (null, Needs);
            yield break;
        }
        foreach (var choice in Choices)
        {
            var all = new Dictionary<string, int>(Needs, StringComparer.Ordinal);
            foreach (var (item, n) in choice.Needs) all[item] = all.GetValueOrDefault(item) + n;
            yield return (choice.Id, all);
        }
    }

    /// <summary>Every item the recipe can take, whichever choice is made.</summary>
    public IEnumerable<string> IngredientIds() => NeedSets().SelectMany(s => s.Needs.Keys).Distinct(StringComparer.Ordinal);
}

/// <summary>One side of an either/or ingredient (Pickles: with carrots or with turnips). Never mixed.</summary>
public sealed record RecipeChoice(string Id, string Name, IReadOnlyDictionary<string, int> Needs);

/// <summary>Satchel and storage sizes (content/items.json "inventory", Appendix B15).</summary>
public sealed record InventoryRules(
    IReadOnlyList<int> SatchelSpaces,
    IReadOnlyList<int> StorageSpaces,
    int StorageShedBonus,
    int HarvestCratesBonus,
    int SatchelStack = 20,
    int StorageStack = 50,
    IReadOnlyList<int>? CropSpaces = null,
    int CropStack = 50);

/// <summary>Everything the rules read. Built once at start by the ContentLoader and never changed.</summary>
public sealed record GameContent
{
    public required GameRules Rules { get; init; }
    public required IReadOnlyDictionary<string, CropDef> Crops { get; init; }
    public required IReadOnlyList<FenceDef> Fences { get; init; }
    /// <summary>All items, including one produce item per crop.</summary>
    public required IReadOnlyDictionary<string, ItemDef> Items { get; init; }
    public required WeatherTable Weather { get; init; }
    public required FarmingRules Farming { get; init; }
    public required StaminaRules Stamina { get; init; }
    public required PricingRules Pricing { get; init; }
    public required InventoryRules Inventory { get; init; }
    public required MarketRules Market { get; init; }
    public required FriendshipRules Friendship { get; init; }
    public required IReadOnlyDictionary<string, ResidentDef> Residents { get; init; }
    public required IReadOnlyDictionary<string, BuildingDef> Buildings { get; init; }
    public required IReadOnlyDictionary<string, RecipeDef> Recipes { get; init; }
    /// <summary>The cottage kitchen (content/kitchen.json).</summary>
    public Domain.Kitchen.KitchenRules Kitchen { get; init; } = Domain.Kitchen.KitchenRules.Default;
    /// <summary>Requests from the village (content/kitchen-requests.json).</summary>
    public Domain.Kitchen.RequestRules Requests { get; init; } = Domain.Kitchen.RequestRules.Empty;
    /// <summary>The Old Inn (content/inn.json).</summary>
    public Domain.Village.InnRules Inn { get; init; } = Domain.Village.InnRules.Default;
    public Domain.Story.StoryContent Story { get; init; } = Domain.Story.StoryContent.Empty;
    /// <summary>The farm charm numbers (content/charm.json).</summary>
    public Domain.Charm.CharmRules Charm { get; init; } = Domain.Charm.CharmRules.Empty;
    /// <summary>The clutter kinds (content/farm-clutter.json).</summary>
    public Domain.Charm.ClutterRules Clutter { get; init; } = Domain.Charm.ClutterRules.Empty;
    /// <summary>The decorations (content/decorations.json).</summary>
    public Domain.Charm.DecorRules Decor { get; init; } = Domain.Charm.DecorRules.Empty;
    /// <summary>The pond: fish, tier weights and rods (content/fish.json).</summary>
    public Domain.Fishing.FishRules Fish { get; init; } = Domain.Fishing.FishRules.Empty;
    /// <summary>The bench scene: camera, thoughts, chimes, visitors, the rested buff (content/bench.json).</summary>
    public Domain.Bench.BenchRules Bench { get; init; } = Domain.Bench.BenchRules.Empty;
    /// <summary>What the farmer thinks while sitting (content/story/bench-thoughts.json).</summary>
    public IReadOnlyList<Domain.Bench.ThoughtDef> Thoughts { get; init; } = [];
    /// <summary>The tutorial cards and How to play topics (content/tips.json).</summary>
    public IReadOnlyList<Domain.Tips.TipDef> Tips { get; init; } = [];
    /// <summary>The guided walkthrough for a new farm (content/tutorial.json).</summary>
    public Domain.Tips.TutorialDef Tutorial { get; init; } = new([], []);
    /// <summary>P22.4: the Field guide's hand-written pages (content/guide.json "articles").</summary>
    public IReadOnlyList<Domain.Guide.GuideArticleDef> GuideArticles { get; init; } = [];
    /// <summary>P22.4: words added to generated Field guide pages, by page id (content/guide.json "notes").</summary>
    public IReadOnlyDictionary<string, Domain.Guide.GuideNoteDef> GuideNotes { get; init; } = new Dictionary<string, Domain.Guide.GuideNoteDef>();

    public RecipeDef Recipe(string id) =>
        Recipes.TryGetValue(id, out var r) ? r : throw new KeyNotFoundException($"Unknown recipe '{id}'.");

    public BuildingDef Building(string id) =>
        Buildings.TryGetValue(id, out var b) ? b : throw new KeyNotFoundException($"Unknown building '{id}'.");

    public ResidentDef Resident(string id) =>
        Residents.TryGetValue(id, out var r) ? r : throw new KeyNotFoundException($"Unknown resident '{id}'.");

    public CropDef Crop(string id) =>
        Crops.TryGetValue(id, out var crop) ? crop : throw new KeyNotFoundException($"Unknown crop '{id}'.");

    public ItemDef Item(string id) =>
        Items.TryGetValue(id, out var item) ? item : throw new KeyNotFoundException($"Unknown item '{id}'.");

    public FenceDef Fence(int level) => Fences[Math.Clamp(level, 1, Fences.Count) - 1];

    /// <summary>The produce item for each crop: same id, sold at the crop's prices.</summary>
    public static ItemDef ProduceItem(CropDef crop) =>
        new(crop.Id, crop.Name, ItemKind.Produce, crop.Wholesale, crop.MarketBase, crop.Category, Asset: $"produce/{crop.Id}");
}
