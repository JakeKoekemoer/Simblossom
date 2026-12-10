namespace Simblossom.Contracts;

/// <summary>What the HUD shows. Immutable; rebuilt by the Engine when state changes.</summary>
public sealed record HudSnapshot(
    string DateText,
    string ShortDateText,
    string Weekday,
    string WeatherWords,
    string WeatherIcon,
    int Coins,
    int Stamina,
    int StaminaMax,
    Tool SelectedTool,
    string ToolVerb,
    string? SelectedSeed,
    string? SelectedSeedName,
    int SelectedSeedCount,
    PaceSetting Pace,
    string TaskText,
    CharmSnapshot Charm,
    int RestedCharges = 0);

public enum PlotStatus
{
    Overgrown,
    Empty,
    Growing,
    Ready,
    Resting,
}

/// <summary>One plot as the farm screen and the plot card need it. Every state is also given in words.</summary>
/// <param name="Sprinkler">The kind of sprinkler standing on the plot, or null.</param>
public sealed record PlotSnapshot(
    string Id,
    string FieldId,
    bool Indoor,
    PlotStatus Status,
    string? CropId,
    string? CropName,
    int Stage,
    string StageWords,
    bool Watered,
    string WaterWords,
    int Water,
    int Fertility,
    string SoilWords,
    bool Nibbled,
    bool RichBonus,
    string YieldWords,
    int NightsLeft,
    int Progress = 0,
    int GrowthDays = 0,
    string QualityWords = "",
    bool Regrows = false,
    int RegrowDays = 0,
    string? Sprinkler = null);

/// <summary>One fence level as the field upgrades sheet shows it.</summary>
public sealed record FenceLevelSnapshot(int Level, string Name, string Bonus, int Cost, bool Built, bool IsNext);

/// <summary>A field with its fence: the sign tag and the upgrades sheet read this.</summary>
public sealed record FieldSnapshot(string Id, string Name, int PlotCount, int FenceLevel, string FenceName, bool CanUpgrade, int UpgradeCost, IReadOnlyList<FenceLevelSnapshot> Levels)
{
    /// <summary>The sign's words, e.g. "Home field · Lv 2".</summary>
    public string SignText => $"{Name} · Lv {FenceLevel}";
}

public sealed record StackSnapshot(string ItemId, string Name, QualityLevel Quality, int Quantity, int SellValue, string Kind);

public sealed record InventorySnapshot(
    IReadOnlyList<StackSnapshot> Satchel,
    int SatchelUsed,
    int SatchelCapacity,
    IReadOnlyList<StackSnapshot> Storage,
    int StorageUsed,
    int StorageCapacity,
    IReadOnlyList<SeedSnapshot> Seeds,
    ToolLevelsSnapshot Tools,
    int CompostCount,
    IReadOnlyList<FishRow>? Fish = null,
    IReadOnlyList<StackSnapshot>? Crops = null,
    int CropsUsed = 0,
    int CropsCapacity = 0)
{
    public IReadOnlyList<FishRow> FishList => Fish ?? [];

    /// <summary>What the crop store holds (P30.30).</summary>
    public IReadOnlyList<StackSnapshot> CropStacks => Crops ?? [];
}

public sealed record ToolLevelsSnapshot(int WateringCan, int Hoe, int Basket, int Satchel, int Rod = 0, int Axe = 0, int Pickaxe = 0);

public sealed record SeedSnapshot(string CropId, string Name, int Count);

/// <summary>One day of the calendar's week. Weather is null for past days and days beyond the forecast.</summary>
public sealed record CalendarDay(int Day, string Weekday, bool IsPast, bool IsToday, string? WeatherWords, string? WeatherIcon, string Tag, string DetailTitle, string DetailText, string? ActionLabel, string? ActionScreen);

/// <summary>The week the Calendar screen shows (Monday to Sunday).</summary>
public sealed record CalendarSnapshot(string Title, string Subtitle, IReadOnlyList<CalendarDay> Days, int TodayIndex);

/// <summary>The whole published state. Views and view models read this and nothing else.</summary>
public sealed record GameSnapshot(
    long Version,
    HudSnapshot Hud,
    IReadOnlyList<PlotSnapshot> Plots,
    IReadOnlyList<FieldSnapshot> Fields,
    InventorySnapshot Inventory,
    float FarmerX,
    float FarmerY,
    bool FarmerSitting)
{
    public PlotSnapshot? Plot(string id)
    {
        foreach (var p in Plots) if (p.Id == id) return p;
        return null;
    }
}
