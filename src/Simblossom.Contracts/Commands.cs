namespace Simblossom.Contracts;

/// <summary>Something the player asks for. Every state change goes through a command (SPEC §3.7).</summary>
public interface ICommand;

/// <summary>The answer to a command: done, or refused with words the player can read.</summary>
public readonly record struct CommandResult(bool Ok, string? Reason = null, bool NeedsConfirmation = false, string? Note = null)
{
    public static readonly CommandResult Done = new(true);

    public static CommandResult Refused(string reason) => new(false, reason);
}

/// <summary>What a tap on the world can land on. Kind + key, e.g. ("plot", "A1"), ("building", "cottage"), ("bench", "").</summary>
public readonly record struct TargetId(string Kind, string Key = "")
{
    public const string Plot = "plot";
    public const string Building = "building";
    public const string Lot = "lot";
    public const string Sign = "sign";
    public const string Debris = "debris";
    public const string Clutter = "clutter";
    public const string Decor = "decor";
    public const string Bench = "bench";
    public const string Pond = "pond";
    public const string OrderBox = "orderbox";
    public const string Footbridge = "footbridge";
    public const string Ground = "ground";
    public const string Resource = "resource";

    public static TargetId ForPlot(string plotId) => new(Plot, plotId);

    public override string ToString() => Key.Length == 0 ? Kind : $"{Kind}:{Key}";

    public static TargetId Parse(string text)
    {
        int colon = text.IndexOf(':');
        return colon < 0 ? new TargetId(text) : new TargetId(text[..colon], text[(colon + 1)..]);
    }
}

public enum Tool
{
    WateringCan,
    Hoe,
    Seeds,
    Basket,
}

public enum QualityLevel
{
    Standard,
    Fresh,
    Exceptional,
}

public enum PaceSetting
{
    Relaxed,
    Classic,
}

// Tools and seeds
public sealed record SelectTool(Tool Tool) : ICommand;
public sealed record SelectSeed(string CropId) : ICommand;
/// <summary>Cycles the seed chip to the next owned seed.</summary>
public sealed record NextSeed : ICommand;

// Plots
/// <summary>The green action button: does the selected tool's job on the plot.</summary>
public sealed record UseTool(string PlotId) : ICommand;
public sealed record ClearPlot(string PlotId) : ICommand;
public sealed record PlantSeed(string PlotId, string? CropId = null) : ICommand;
public sealed record WaterPlot(string PlotId) : ICommand;
public sealed record HarvestPlot(string PlotId) : ICommand;
public sealed record DigUp(string PlotId, bool Confirmed) : ICommand;
public sealed record CompostPlot(string PlotId) : ICommand;

// Movement
public sealed record WalkTo(TargetId Target) : ICommand;
public sealed record WalkToPoint(float X, float Y) : ICommand;

/// <summary>Sets a spare sprinkler on an empty plot (0.2.0, B28).</summary>
public sealed record PlaceSprinkler(string PlotId, string Kind) : ICommand;

public sealed record PickUpSprinkler(string PlotId) : ICommand;
/// <summary>Sit on a bench. The cottage bench by default; the id of a decor spot holding a Garden bench (SB-30);. (32.6: the market square bench on the village map is gone; benches are in places you walk.)</summary>
public sealed record Sit(string Spot = "") : ICommand;
public sealed record StandUp : ICommand;

/// <summary>P20: the player leaves the farm for the village map. The farmer is put at the road edge (where the bus left them); a walk, the bench and the fishing line are put away. Raises no arrival.</summary>
public sealed record LeaveFarm : ICommand;

/// <summary>SB-26: play a chime while sitting. 0 to 4 are the bell-flowers at the bench's feet, 5 to 7 the tubes of a placed Wind chime.</summary>
public sealed record TapChime(int Index) : ICommand;

/// <summary>SB-28: tap the small visitor on the bench. It reacts, and the Journal's Visitors page records it.</summary>
public sealed record TapVisitor : ICommand;

// Inventory
public sealed record MoveStack(bool FromSatchel, string ItemId, QualityLevel Quality) : ICommand;
public sealed record StoreAllProduce : ICommand;

// Store
public sealed record BasketEntry(string Id, bool IsSeed, int Quantity);
public sealed record BuyItems(IReadOnlyList<BasketEntry> Basket) : ICommand;
public sealed record SellStack(string ItemId, QualityLevel Quality) : ICommand;

/// <summary>31.3: one line of the sell list: how many of a stack in the satchel to sell.</summary>
public sealed record SellEntry(string ItemId, QualityLevel Quality, int Quantity);

/// <summary>31.3: "Sell for N": the chosen lines and the chosen fish (indexes into the fish list), all or nothing.</summary>
public sealed record SellItems(IReadOnlyList<SellEntry> Basket, IReadOnlyList<int>? FishIndexes = null) : ICommand;

// Fields
/// <summary>Builds the next fence level round a field (one level at a time).</summary>
public sealed record UpgradeFence(string FieldId) : ICommand;

// Farmer
/// <summary>The wardrobe's choices. Face is "woman", "man" or "nb"; pronouns follow it unless given.</summary>
public sealed record LookChoice(int Skin, string Face, string HairStyle, int HairColor, string Top, string Legs, string Shoes, string? Hat, string? Item = null,
    int TopColor = -1, int LegsColor = -1, int ShoesColor = -1, int HatColor = -1, int ItemColor = -1);
public sealed record ChangeLook(LookChoice Look, string? Pronouns = null) : ICommand;

// Day
public sealed record Sleep : ICommand;
public sealed record SetPace(PaceSetting Pace) : ICommand;
