using System.Text.Json.Serialization;

namespace Simblossom.Infrastructure.Saves;

// The save file's shape, schema version 2 (SPEC §3.8). Plain data only; SaveMapper turns it into game state and back.
// New optional parts may be added without a version bump as long as old files still load; anything else needs an
// ISaveMigration.

public sealed class SaveData
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public ulong Seed { get; set; }
    public Dictionary<string, RngStateData> RngStates { get; set; } = [];
    public CalendarData? Calendar { get; set; }
    public PlayerData? Player { get; set; }
    public FarmData? Farm { get; set; }
    public InventoryData? Inventory { get; set; }
    public EconomyData? Economy { get; set; }
    public VillageData? Village { get; set; }
    public StoryData? Story { get; set; }
    public ResidentsData? Residents { get; set; }
    /// <summary>Optional: the Pond almanac (saves from before it have none).</summary>
    public FishingData? Fishing { get; set; }
    /// <summary>Optional (P30.26): the day journal and today's ledger. Older saves have none.</summary>
    public RecordsData? Records { get; set; }
    public Dictionary<string, string> Settings { get; set; } = [];
}

public sealed class RngStateData
{
    public ulong State { get; set; }
    public ulong Increment { get; set; }
}

public sealed class CalendarData
{
    public int Year { get; set; } = 1;
    public string Season { get; set; } = "Spring";
    public int Day { get; set; } = 1;
    /// <summary>How long a season was when this was saved; absent when it was the standard 28 days (B30).</summary>
    public int? SeasonLength { get; set; }
    public string Pace { get; set; } = "Relaxed";
    /// <summary>Today and the next seven days, e.g. "Sunny", "Sunny!" (hot), "Cloudy", "Rain".</summary>
    public List<string> Forecast { get; set; } = [];
}

public sealed class LookData
{
    public int Skin { get; set; } = 1;
    public string Face { get; set; } = "woman";
    public string HairStyle { get; set; } = "short";
    public int HairColor { get; set; }
    public string Top { get; set; } = "oat";
    public string Legs { get; set; } = "olive";
    public string Shoes { get; set; } = "boots";
    public string? Hat { get; set; }
    public string? Item { get; set; }
    /// <summary>Colour swatches of the clothes and the held item; -1 is the colour the art was drawn in (what an older save, which has none of these, gets).</summary>
    public int TopColor { get; set; } = -1;
    public int LegsColor { get; set; } = -1;
    public int ShoesColor { get; set; } = -1;
    public int HatColor { get; set; } = -1;
    public int ItemColor { get; set; } = -1;
}

public sealed class PlayerData
{
    public string Name { get; set; } = "Farmer";
    public string FarmName { get; set; } = "Hedgerow Farm";
    public string Pronouns { get; set; } = "they";
    public LookData Look { get; set; } = new();
    public int Stamina { get; set; }
    public int StaminaMax { get; set; }
    /// <summary>SB-29: the rested charges left (0 to 3). Missing in older saves: none.</summary>
    public int RestedCharges { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    /// <summary>32.3: the play space the farmer is in, null on the farm. Optional: older saves have none.</summary>
    public string? Space { get; set; }
    /// <summary>32.3: where the farmer last stood in each place they left, by place id. Optional.</summary>
    public Dictionary<string, PlaceData>? Places { get; set; }
}

public sealed class PlaceData
{
    public float X { get; set; }
    public float Y { get; set; }
}

public sealed class CropData
{
    public string CropId { get; set; } = "";
    public int Progress { get; set; }
    public int CareDays { get; set; }
    public int CareSum { get; set; }
    public int DrySpells { get; set; }
    public bool Nibbled { get; set; }
    public int? RolledYield { get; set; }
}

public sealed class PlotData
{
    public string Id { get; set; } = "";
    public string State { get; set; } = "Overgrown";
    public int Water { get; set; }
    public int Fertility { get; set; }
    public string? LastHarvestedCrop { get; set; }
    public bool RichBonus { get; set; }
    public CropData? Crop { get; set; }
}

public sealed class FieldData
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Indoor { get; set; }
    public int FenceLevel { get; set; } = 1;
    public List<PlotData> Plots { get; set; } = [];
}

public sealed class FarmData
{
    public List<FieldData> Fields { get; set; } = [];
    public int StorageSheds { get; set; }
    public int HarvestCrates { get; set; }
}

public sealed class StackData
{
    public string Item { get; set; } = "";
    public string Quality { get; set; } = "Standard";
    public int Quantity { get; set; }
}

public sealed class ToolsData
{
    public int Can { get; set; } = 1;
    public int Hoe { get; set; } = 1;
    public int Basket { get; set; } = 1;
    public int Satchel { get; set; } = 1;
    /// <summary>The fishing rod level, 0 when not found yet (SB-9). Optional: older saves have none.</summary>
    public int Rod { get; set; }
    /// <summary>The axe and the pickaxe (32.1), 0 when not bought. Optional: older saves have none.</summary>
    public int Axe { get; set; }
    public int Pickaxe { get; set; }
    public string Selected { get; set; } = "Hoe";
    public string? SelectedSeed { get; set; }
}

/// <summary>One caught fish (SB-11): species, length in cm, colour as HSL, pattern seed, and where it is (Satchel, Storage or Stall).</summary>
public sealed class FishData
{
    public string Species { get; set; } = "";
    public int LengthCm { get; set; }
    public int H { get; set; }
    public int S { get; set; }
    public int L { get; set; }
    public int PatternSeed { get; set; }
    public string Place { get; set; } = "Satchel";
}

public sealed class SpeciesRecordData
{
    public int TimesCaught { get; set; }
    public bool Seen { get; set; }
    public int BestLengthCm { get; set; }
    public int H { get; set; }
    public int S { get; set; }
    public int L { get; set; }
}

public sealed class FishingData
{
    public Dictionary<string, SpeciesRecordData> Species { get; set; } = [];
    public int CatchesSinceLegendary { get; set; }
    public int LegendarySeason { get; set; } = -1;
    public bool NewsPending { get; set; }
    public bool PrintPending { get; set; }
    public bool PrintGiven { get; set; }
    /// <summary>A landed fish not yet kept or released. Absent in older saves and when there is none.</summary>
    public FishData? Waiting { get; set; }
}

public sealed class InventoryData
{
    public List<StackData> Satchel { get; set; } = [];
    public int SatchelCapacity { get; set; }
    public List<StackData> Storage { get; set; } = [];
    public int StorageCapacity { get; set; }
    /// <summary>Optional: saves from before the crop store (P30.30) have none; their crops are moved out of the shed on load.</summary>
    public List<StackData>? Crops { get; set; }
    public int CropCapacity { get; set; }
    public Dictionary<string, int> Seeds { get; set; } = [];
    public ToolsData Tools { get; set; } = new();
    /// <summary>Optional: saves from before fishing have none.</summary>
    public List<FishData> Fish { get; set; } = [];
}

public sealed class EconomyData
{
    public int Coins { get; set; }
}

public sealed class VillageData
{
    public Dictionary<string, int> BuildingLevels { get; set; } = [];
    public List<StackData> Stall { get; set; } = [];
    public string StallPrice { get; set; } = "Fair";
    public Dictionary<string, int> Constructing { get; set; } = [];
    public List<JobData> Jobs { get; set; } = [];
    public List<string> ClearedDebris { get; set; } = [];

    /// <summary>Cleared clutter spots (SB-18). Saves without it load with all clutter still there.</summary>
    public List<string> ClearedClutter { get; set; } = [];

    /// <summary>Decorations standing on the farm, spot to decoration (SB-19). Saves without it load with none placed.</summary>
    public Dictionary<string, string> PlacedDecor { get; set; } = [];
}

public sealed class StoryData
{
    /// <summary>Flags and counters: chapter, objectives, scenes seen, lots owned, and other one-off facts.</summary>
    public Dictionary<string, int> Flags { get; set; } = [];
    /// <summary>Text facts that later systems keep (jobs, slips, placed objects), each as its own small JSON string.</summary>
    public Dictionary<string, string> Notes { get; set; } = [];
}

public sealed class ResidentsData
{
    public Dictionary<string, int> Points { get; set; } = [];
    public Dictionary<string, int> LastChat { get; set; } = [];
    public Dictionary<string, int> LastGift { get; set; } = [];
    public Dictionary<string, int> LineIndex { get; set; } = [];
    public Dictionary<string, string> LineChapter { get; set; } = [];
    public Dictionary<string, int> ThankedHearts { get; set; } = [];
    public List<string> Met { get; set; } = [];
}

/// <summary>What the title screen shows for a slot without opening the save itself.</summary>
public sealed class SaveMetadata
{
    public string FarmName { get; set; } = "";
    public string PlayerName { get; set; } = "";
    public string DateText { get; set; } = "";
    public string Chapter { get; set; } = "";
    public int Coins { get; set; }
    /// <summary>ISO time of the last save, given by the App (the simulation never reads a clock).</summary>
    public string LastPlayed { get; set; } = "";
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(SaveData))]
[JsonSerializable(typeof(SaveMetadata))]
internal sealed partial class SaveJson : JsonSerializerContext;

public sealed class JobData
{
    public string Recipe { get; set; } = "";
    public int NightsLeft { get; set; }
    public string Quality { get; set; } = "Standard";
}

public sealed class RecordsData
{
    public List<DayRecordData> Days { get; set; } = [];
    public LedgerData Today { get; set; } = new();
}

public sealed class LedgerData
{
    public Dictionary<string, int> In { get; set; } = [];
    public Dictionary<string, int> Out { get; set; } = [];
    public Dictionary<string, int> Harvested { get; set; } = [];
    public Dictionary<string, int> Sold { get; set; } = [];
}

public sealed class DayRecordData
{
    public int Day { get; set; }
    public int Coins { get; set; }
    public int Earned { get; set; }
    public int Spent { get; set; }
    public Dictionary<string, int> In { get; set; } = [];
    public Dictionary<string, int> Out { get; set; } = [];
    public Dictionary<string, int> Harvested { get; set; } = [];
    public Dictionary<string, int> Sold { get; set; } = [];
    public int Growing { get; set; }
    public int Ready { get; set; }
    public int NeedWater { get; set; }
    public int Empty { get; set; }
}
