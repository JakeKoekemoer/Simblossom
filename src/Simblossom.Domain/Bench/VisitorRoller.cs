using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Bench;

/// <summary>SB-28: who comes to the bench. Pure: the rules, the season, the farmhouse level, the kind of bench and a random stream.</summary>
public static class VisitorRoller
{
    /// <summary>The visitors allowed here and now.</summary>
    public static IReadOnlyList<VisitorDef> Allowed(VisitorRules rules, Season season, int farmhouseLevel, string benchKind) =>
        rules.Kinds.Where(v => v.Seasons.Contains(season) && farmhouseLevel >= v.MinFarmhouse && v.Benches.Contains(benchKind)).ToList();

    /// <summary>One roll for a sit: the chance, and (only when it comes) one more number to choose among the allowed. Null when nobody comes.</summary>
    public static VisitorDef? Roll(VisitorRules rules, Season season, int farmhouseLevel, string benchKind, Pcg32 rng)
    {
        if (!rng.Chance(rules.ChancePercent)) return null;
        var allowed = Allowed(rules, season, farmhouseLevel, benchKind);
        return allowed.Count == 0 ? null : allowed[rng.NextInt(allowed.Count)];
    }
}
