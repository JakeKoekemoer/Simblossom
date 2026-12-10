using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.State;

public enum ToolKind
{
    WateringCan,
    Hoe,
    Seeds,
    Basket,
}

/// <summary>The paper-doll choices (Appendix E2). Indices follow the design's order.</summary>
public sealed record FarmerLook(
    int Skin = 1,
    string Face = "woman",
    string HairStyle = "short",
    int HairColor = 0,
    string Top = "oat",
    string Legs = "olive",
    string Shoes = "boots",
    string? Hat = null,
    string? Item = null,
    int TopColor = -1,
    int LegsColor = -1,
    int ShoesColor = -1,
    int HatColor = -1,
    int ItemColor = -1)
{
    /// <summary>How many colour swatches a piece of clothing or a held item can be recoloured with (0 to 9). A colour of -1 is the colour the art was drawn in.</summary>
    public const int ColourCount = 10;
}

/// <summary>A spot the farmer stood on in one place, in that place's units (32.3).</summary>
public readonly record struct SavedPlace(float X, float Y);

public sealed class PlayerState
{
    public string Name { get; set; } = "Farmer";
    public string FarmName { get; set; } = "Hedgerow Farm";
    public string Pronouns { get; set; } = "they";
    public FarmerLook Look { get; set; } = new();
    public required Stamina Stamina { get; init; }

    /// <summary>Where the farmer stands, in farm-world units. Movement is the one place floats are allowed.</summary>
    public float X { get; set; }
    public float Y { get; set; }
    public bool Sitting { get; set; }

    /// <summary>32.3: the play space the farmer is in ("forest", "quarry", "iron_mine"), or null on the farm. X and Y are then in that space's own units.</summary>
    public string? Space { get; set; }

    /// <summary>32.3: where the farmer last stood in each place they have left, by place id; "farm" is where they walked off the farm. A place with no entry starts at its own spawn.</summary>
    public Dictionary<string, SavedPlace> Places { get; } = new(StringComparer.Ordinal);
}

public sealed class ToolState
{
    public int CanLevel { get; set; } = 1;
    public int HoeLevel { get; set; } = 1;
    public int BasketLevel { get; set; } = 1;
    public int SatchelLevel { get; set; } = 1;
    /// <summary>The fishing rod: 0 until it is found in the Prologue, then 1 to 3 (SB-9). Used from the green button at the pond, never from the tool dock.</summary>
    public int RodLevel { get; set; }
    /// <summary>The axe and the pickaxe (32.1): 0 until bought from the Foreman, then 1. Timber needs the axe; stone and iron need the pickaxe.</summary>
    public int AxeLevel { get; set; }
    public int PickaxeLevel { get; set; }
    public ToolKind Selected { get; set; } = ToolKind.Hoe;
    public string? SelectedSeed { get; set; }
}

/// <summary>A field of plots with one fence around it, or the beds of an indoor building.</summary>
public sealed class FieldState
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public bool Indoor { get; init; }
    public int FenceLevel { get; set; } = 1;
    public List<Plot> Plots { get; } = [];
}

/// <summary>Building ids used as keys of <see cref="GameState.BuildingLevels"/>.</summary>
public static class Buildings
{
    public const string Farmhouse = "cottage";
    public const string Shed = "shed";
    public const string Greenhouse = "greenhouse";
    public const string Coop = "coop";
    public const string Stall = "stall";
    public const string Store = "store";
    public const string Cafe = "cafe";
    public const string Workshop = "workshop";
    public const string Mill = "mill";
    public const string Depot = "depot";
    public const string Bus = "bus";
    /// <summary>SB-34: internal levels 1 to 3, shown as level 0 (Tree stump seat), 1 and 2.</summary>
    public const string Bench = "bench";
    /// <summary>The cottage kitchen (0.2.0, Appendix B24). Read it through KitchenService: the Pantry comes with the Farmhouse.</summary>
    public const string Kitchen = "kitchen";
    /// <summary>The Old Inn in the village (0.2.0, Appendix B26).</summary>
    public const string Inn = "inn";
    /// <summary>The way over the river (0.2.0, Appendix B27): level 1 broken, level 2 mended.</summary>
    public const string Footbridge = "footbridge";

    public static readonly IReadOnlyList<string> All = [Farmhouse, Shed, Greenhouse, Coop, Stall, Store, Cafe, Workshop, Mill, Depot, Bus, Bench, Kitchen, Inn, Footbridge];
}

/// <summary>Everything about one farm that the save file keeps. Mutated only by the Engine through commands and the night.</summary>
public sealed class GameState
{
    public required ulong Seed { get; init; }
    public required RngStreams Rng { get; init; }
    public GameDate Date { get; set; } = GameDate.Start;
    public required Forecast Forecast { get; init; }
    public Pace Pace { get; set; } = Pace.Relaxed;
    public required PlayerState Player { get; init; }
    public ToolState Tools { get; } = new();
    public required PlayerInventory Inventory { get; init; }
    public required Wallet Wallet { get; init; }

    /// <summary>Finished days: coins, money in and out by source, crops harvested and sold (P30.26).</summary>
    public Records.RecordsJournal Records { get; } = new();

    /// <summary>Fields by id. The home field ("field") exists from the start; others appear when farm land is built.</summary>
    public Dictionary<string, FieldState> Fields { get; } = new(StringComparer.Ordinal);

    /// <summary>Level of every farm and village building (1 = the starting state).</summary>
    public Dictionary<string, int> BuildingLevels { get; } = new(StringComparer.Ordinal);

    /// <summary>Upgrades being built: building id → nights left (Appendix B17). One at a time per building.</summary>
    public Dictionary<string, int> Constructing { get; } = new(StringComparer.Ordinal);

    /// <summary>Debris spots cleared this week (they refill on Monday morning).</summary>
    public HashSet<string> ClearedDebris { get; } = new(StringComparer.Ordinal);

    /// <summary>Clutter spots cleared for good (SB-18); clutter never grows back.</summary>
    public HashSet<string> ClearedClutter { get; } = new(StringComparer.Ordinal);

    /// <summary>The decorations standing on the farm (SB-19): decor spot id to decoration id. One per spot.</summary>
    public Dictionary<string, string> PlacedDecor { get; } = new(StringComparer.Ordinal);

    /// <summary>Overnight jobs: workshop work, the compost bay and the mill (Appendix B16).</summary>
    public List<Job> Jobs { get; } = [];

    /// <summary>Free-form flags and counters for story and one-off facts (kept in the save).</summary>
    public Dictionary<string, int> Flags { get; } = new(StringComparer.Ordinal);

    /// <summary>Small text facts later systems keep in the save (jobs, slips, placed objects), each under its own key.</summary>
    public Dictionary<string, string> Notes { get; } = new(StringComparer.Ordinal);

    /// <summary>Storage sheds built on lots and harvest crates crafted: both add shed space.</summary>
    public int StorageSheds { get; set; }
    public int HarvestCrates { get; set; }

    /// <summary>Friendship with each resident met so far (residents never met have no entry).</summary>
    public Dictionary<string, Village.ResidentState> Residents { get; } = new(StringComparer.Ordinal);

    /// <summary>What is on the market stall, one entry per space in use.</summary>
    public List<Market.StallStack> StallStacks { get; } = [];

    public Economy.PriceSetting StallPrice { get; set; } = Economy.PriceSetting.Fair;

    /// <summary>The Pond almanac and the Legendary bookkeeping (SB-13).</summary>
    public Domain.Fishing.FishingRecords FishRecords { get; } = new();

    /// <summary>A landed fish not yet kept or released. Saved, so only the player letting it go can lose it.</summary>
    public Domain.Fishing.FishInstance? WaitingCatch { get; set; }

    public Village.ResidentState Resident(string id)
    {
        if (!Residents.TryGetValue(id, out var r)) Residents[id] = r = new Village.ResidentState();
        return r;
    }

    public int Level(string building) => BuildingLevels.GetValueOrDefault(building, 1);

    public Plot? FindPlot(string plotId, out FieldState? field)
    {
        foreach (var f in Fields.Values)
        {
            foreach (var p in f.Plots)
            {
                if (p.Id == plotId)
                {
                    field = f;
                    return p;
                }
            }
        }
        field = null;
        return null;
    }

    public IEnumerable<(FieldState Field, Plot Plot)> AllPlots()
    {
        foreach (var f in Fields.Values)
            foreach (var p in f.Plots)
                yield return (f, p);
    }
}

/// <summary>A recipe being made overnight. The product's quality is fixed when the work begins.</summary>
public sealed class Job
{
    public required string Recipe { get; init; }
    public int NightsLeft { get; set; }
    public Quality Quality { get; init; } = Quality.Standard;
}
