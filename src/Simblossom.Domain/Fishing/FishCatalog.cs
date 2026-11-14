using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Fishing;

/// <summary>A species with its chance, in the same whole units for every species of one query.</summary>
public sealed record FishWeight(FishDefinition Fish, long Weight);

/// <summary>SB-8: which fish can be caught today and how likely each one is. Pure; no randomness here.</summary>
public static class FishCatalog
{
    /// <summary>Each species in the tier counts once, twice when today's weather matches its boost; this is the unit that makes whole numbers of it.</summary>
    public const long Scale = 1_000_000;

    public static IReadOnlyList<FishDefinition> InSeason(FishRules rules, Season season) =>
        rules.Species.Where(s => s.Seasons.Contains(season)).ToList();

    /// <summary>The tier weights after the rod's shifts (taken from Common), per mille.</summary>
    public static Dictionary<FishTier, int> TierWeightsFor(FishRules rules, int rodLevel)
    {
        var weights = Enum.GetValues<FishTier>().ToDictionary(t => t, t => rules.TierWeights.GetValueOrDefault(t));
        var rod = rules.Rod(rodLevel);
        if (rod is null) return weights;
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
    public static IReadOnlyList<FishWeight> WeightsFor(FishRules rules, Season season, WeatherKind weather, int rodLevel)
    {
        var tierWeights = TierWeightsFor(rules, rodLevel);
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
