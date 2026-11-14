using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Fishing;

/// <summary>A species with its chance, in the same whole units for every species of one query.</summary>
public sealed record FishWeight(FishDefinition Fish, long Weight);

/// <summary>What the player's fishing history does to a cast: the catches since the last Legendary, and whether this season's Legendary is already taken.</summary>
public readonly record struct FishLuck(int CatchesSinceLegendary = 0, bool LegendaryTaken = false);

/// <summary>SB-13: the Legendary's odds as a pure function of the rod and the pity counter.</summary>
public static class LegendaryOdds
{
    /// <summary>Per mille: the tier weight times the rod's multiplier, plus 1 (PityPerMille) for every PityStep catches from PityAfter on.</summary>
    public static int PerMille(FishRules rules, int rodLevel, int catchesSinceLegendary)
    {
        int multiplier = rules.Rod(rodLevel)?.LegendaryMultiplier ?? 1;
        int odds = rules.TierWeights.GetValueOrDefault(FishTier.Legendary) * multiplier;
        var l = rules.Legendary;
        if (catchesSinceLegendary >= l.PityAfter) odds += ((catchesSinceLegendary - l.PityAfter) / l.PityStep + 1) * l.PityPerMille;
        return odds;
    }
}

/// <summary>SB-8: which fish can be caught today and how likely each one is. Pure; no randomness here.</summary>
public static class FishCatalog
{
    /// <summary>Each species in the tier counts once, twice when today's weather matches its boost; this is the unit that makes whole numbers of it.</summary>
    public const long Scale = 1_000_000;

    public static IReadOnlyList<FishDefinition> InSeason(FishRules rules, Season season) =>
        rules.Species.Where(s => s.Seasons.Contains(season)).ToList();

    /// <summary>The tier weights after the rod's shifts (taken from Common), per mille.</summary>
    public static Dictionary<FishTier, int> TierWeightsFor(FishRules rules, int rodLevel, FishLuck luck = default)
    {
        var weights = Enum.GetValues<FishTier>().ToDictionary(t => t, t => rules.TierWeights.GetValueOrDefault(t));
        var rod = rules.Rod(rodLevel);
        if (rod is null) return weights;
        // The Legendary: the rod's multiplier and the pity counter; none at all once this season's is taken. The difference comes from Common.
        int legendary = luck.LegendaryTaken ? 0 : LegendaryOdds.PerMille(rules, rodLevel, luck.CatchesSinceLegendary);
        weights[FishTier.Common] -= legendary - weights[FishTier.Legendary];
        weights[FishTier.Legendary] = legendary;
        foreach (var (tier, shift) in rod.TierShifts)
        {
            if (tier == FishTier.Common) continue;
            weights[tier] += shift;
            weights[FishTier.Common] -= shift;
        }
        return weights;
    }

    /// <summary>
    /// The species in season with their weights. A tier with nothing in season hands its weight to the next tier down;
    /// within a tier every species counts once, or twice when its weather boost matches today.
    /// </summary>
    public static IReadOnlyList<FishWeight> WeightsFor(FishRules rules, Season season, WeatherKind weather, int rodLevel, FishLuck luck = default)
    {
        var tierWeights = TierWeightsFor(rules, rodLevel, luck);
        var result = new List<FishWeight>();
        long carry = 0;
        for (var tier = FishTier.Legendary; tier >= FishTier.Common; tier--)
        {
            long tierWeight = tierWeights[tier] + carry;
            carry = 0;
            var inTier = rules.Species.Where(s => s.Tier == tier && s.Seasons.Contains(season)).ToList();
            if (inTier.Count == 0)
            {
                carry = tierWeight;
                continue;
            }
            int total = inTier.Sum(s => Multiplicity(s, weather));
            foreach (var s in inTier)
                result.Add(new FishWeight(s, tierWeight * Scale * Multiplicity(s, weather) / total));
        }
        return result.OrderBy(w => w.Fish.Tier).ThenBy(w => w.Fish.Id, StringComparer.Ordinal).ToList();
    }

    private static int Multiplicity(FishDefinition s, WeatherKind weather) => s.Weather == weather ? 2 : 1;

    /// <summary>True when a species with a rare-or-better tier has its weather boost today and is in season (the pond's "something is moving" line).</summary>
    public static bool RareStirring(FishRules rules, Season season, WeatherKind weather) =>
        rules.Species.Any(s => s.Tier >= FishTier.Rare && s.Seasons.Contains(season) && s.Weather == weather);
}
