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

/// <summary>Everything content/fish.json holds. Weights are per mille (a tenth of a percent) so 0.2% stays a whole number.</summary>
public sealed record FishRules(
    IReadOnlyDictionary<FishTier, int> TierWeights,
    IReadOnlyDictionary<string, string> Shapes,
    IReadOnlyList<FishDefinition> Species,
    IReadOnlyList<RodDef> Rods)
{
    public static readonly string[] ShapeFamilies = ["slim", "round", "long", "big"];

    public static readonly FishRules Empty = new(
        new Dictionary<FishTier, int>(), new Dictionary<string, string>(), [], []);

    public FishDefinition? Find(string id) => Species.FirstOrDefault(s => s.Id == id);

    /// <summary>The rod of this level, or the lowest one when the level is unknown.</summary>
    public RodDef? Rod(int level) => Rods.FirstOrDefault(r => r.Level == level) ?? Rods.OrderBy(r => r.Level).FirstOrDefault();
}
