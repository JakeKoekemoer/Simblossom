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
    string TaskText);

public enum PlotStatus
{
    Overgrown,
    Empty,
    Growing,
    Ready,
    Resting,
}

/// <summary>One plot as the farm screen and the plot card need it. Every state is also given in words.</summary>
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
    int NightsLeft);

public sealed record StackSnapshot(string ItemId, string Name, QualityLevel Quality, int Quantity, int SellValue, string Kind);

public sealed record InventorySnapshot(
    IReadOnlyList<StackSnapshot> Satchel,
    int SatchelUsed,
    int SatchelCapacity,
    IReadOnlyList<StackSnapshot> Storage,
    int StorageUsed,
    int StorageCapacity,
    IReadOnlyList<SeedSnapshot> Seeds);

public sealed record SeedSnapshot(string CropId, string Name, int Count);

/// <summary>The whole published state. Views and view models read this and nothing else.</summary>
public sealed record GameSnapshot(
    long Version,
    HudSnapshot Hud,
    IReadOnlyList<PlotSnapshot> Plots,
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
