using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Fishing;

/// <summary>How rare a fish is (Appendix B23). The order matters: a tier with nothing in season hands its weight to the one before it.</summary>
public enum FishTier
{
    Common,
    Uncommon,
    Rare,
    VeryRare,
    Legendary,
}

/// <summary>A colour in HSL: hue in degrees 0 to 359, saturation and lightness in whole percent.</summary>
public readonly record struct FishColour(int H, int S, int L);

/// <summary>How far one catch's colour may stray from the species' base colour: hue plus or minus degrees, saturation and lightness plus or minus percent.</summary>
public sealed record FishJitter(int Hue, int Saturation, int Lightness);

/// <summary>One of the fish of the pond (content/fish.json).</summary>
/// <param name="Weather">The weather that doubles this fish's chance today; null for none.</param>
/// <param name="Shape">The art family: slim, round, long or big.</param>
/// <param name="FixedColours">True for the Golden Blossom Carp, whose art ignores the tint.</param>
public sealed record FishDefinition(
    string Id,
    string Name,
    FishTier Tier,
    IReadOnlyList<Season> Seasons,
    WeatherKind? Weather,
    int MinCm,
    int MaxCm,
    int StorePrice,
    int MarketBase,
    string Shape,
    FishColour BaseColour,
    FishJitter Jitter,
    string Note,
    bool FixedColours = false);

/// <summary>One rod level: what it adds to the bite window, how much shorter the wait is, and how it shifts the tier weights (SB-14).</summary>
/// <param name="TierShifts">Per mille added to a tier and taken from Common.</param>
/// <param name="LegendaryMultiplier">Multiplies the legendary odds (1 for none).</param>
public sealed record RodDef(
    int Level,
    string Name,
    int BiteWindowBonusMs,
    int BiteWaitReductionMs,
    IReadOnlyDictionary<FishTier, int> TierShifts,
    int LegendaryMultiplier);

/// <summary>How a fish moves on the reel bar: its speed (thousandths of the bar per second) and how long it holds before choosing a new place.</summary>
public sealed record MarkerRules(int SpeedPerMillePerSecond, int HoldMinMs, int HoldMaxMs);

/// <summary>The numbers of the cast, wait, bite and reel (SB-10), all from content/fish.json "minigame". Times in milliseconds, bar positions in thousandths.</summary>
public sealed record MinigameRules(
    int CastMs,
    int WaitMinMs,
    int WaitMaxMs,
    int RainWaitReductionMs,
    int WaitFloorMs,
    int BiteWindowClassicMs,
    int BiteWindowRelaxedMs,
    int FillPercentPerSecond,
    int DrainPercentPerSecondClassic,
    int DrainPercentPerSecondRelaxed,
    int StartProgressPercent,
    int SlipMs,
    int ZoneHeightPerMille,
    int ZoneRisePerMillePerSecond,
    int ZoneFallPerMillePerSecond,
    int ZoneEaseMs,
    int ReducedZoneScalePercent,
    int ReducedMarkerSpeedPercent,
    IReadOnlyDictionary<FishTier, MarkerRules> Markers)
{
    public static readonly MinigameRules Empty = new(600, 2000, 7000, 1000, 1500, 1200, 2500, 35, 20, 0, 25, 2000, 260, 900, 700, 250, 150, 70,
        new Dictionary<FishTier, MarkerRules>());
}

/// <summary>The Legendary fish's extra rules and its words (SB-13). After <see cref="PityAfter"/> catches without one, the odds rise by PityPerMille per further PityStep catches.</summary>
public sealed record LegendaryRules(int PityAfter, int PityStep, int PityPerMille, int NewsFriendship, string CatchLine, string NewsRow, string PrintRow)
{
    public static readonly LegendaryRules Empty = new(400, 50, 1, 40, "", "", "");
}

/// <summary>Where the length words change (percent of the way from the species' shortest to longest): a tiddler below the first, a good size from the second.</summary>
public sealed record WordsRules(int TiddlerBelowPercent, int GoodSizeFromPercent)
{
    public static readonly WordsRules Empty = new(20, 60);
}

/// <summary>Everything content/fish.json holds. Weights are per mille (a tenth of a percent) so 0.2% stays a whole number.</summary>
public sealed record FishRules(
    IReadOnlyDictionary<FishTier, int> TierWeights,
    IReadOnlyDictionary<string, string> Shapes,
    IReadOnlyList<FishDefinition> Species,
    IReadOnlyList<RodDef> Rods,
    MinigameRules Minigame,
    LegendaryRules Legendary,
    WordsRules Words)
{
    public static readonly string[] ShapeFamilies = ["slim", "round", "long", "big"];

    public static readonly FishRules Empty = new(
        new Dictionary<FishTier, int>(), new Dictionary<string, string>(), [], [], MinigameRules.Empty, LegendaryRules.Empty, WordsRules.Empty);

    /// <summary>The art of the Golden Blossom Carp and any other species with fixed colours: it ignores the tint.</summary>
    public const string FixedColourArt = "fish/blossom_carp";

    /// <summary>The asset key of a species: its shape family's body (from "shapes"), or the fixed-colour art.</summary>
    public string ArtKey(FishDefinition species) => species.FixedColours ? FixedColourArt : Shapes[species.Shape];

    public FishDefinition? Find(string id) => Species.FirstOrDefault(s => s.Id == id);

    /// <summary>The rod of this level, or the lowest one when the level is unknown.</summary>
    public RodDef? Rod(int level) => Rods.FirstOrDefault(r => r.Level == level) ?? Rods.OrderBy(r => r.Level).FirstOrDefault();
}
