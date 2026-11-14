namespace Simblossom.Domain.Charm;

/// <summary>One label of the charm scale: a score at or above <see cref="Min"/> reads as this label.</summary>
public sealed record CharmLabelDef(string Label, int Min);

/// <summary>The charm numbers (content/charm.json, Appendix B22). Penalties are zero or below, bonuses zero or above.</summary>
public sealed record CharmRules(
    int OvergrownPlot,
    int Debris,
    int BuildingPerLevel,
    IReadOnlyList<string> Buildings,
    int FencePerLevel,
    IReadOnlyDictionary<string, int> LotBuildings,
    string FlowerCrop,
    int FlowerMinStage,
    int FlowerPerPlot,
    int FlowerCap,
    int OrchardBlossom,
    int MultiplierClamp,
    int MultiplierPerMillePerPoint,
    IReadOnlyList<CharmLabelDef> Labels)
{
    public static readonly CharmRules Empty = new(0, 0, 0, [], 0, new Dictionary<string, int>(), "", 0, 0, 0, 0, 100, 2,
        [new CharmLabelDef("Plain", int.MinValue)]);
}

/// <summary>Everything about the farm that charm reads, as plain numbers. The Engine fills it from the state.</summary>
/// <param name="ClutterPenalty">The sum (zero or below) of the clutter spots still on land the player owns.</param>
/// <param name="FlowersInBloom">Flower plots at or past the bloom stage (the cap is applied by the service).</param>
/// <param name="DecorationValue">The charm of the decorations that are placed.</param>
/// <param name="SpecialValue">The charm of special items (the Framed fish print).</param>
public sealed record CharmInput(
    int OvergrownPlots,
    int DebrisSpots,
    int ClutterPenalty,
    IReadOnlyDictionary<string, int> BuildingLevels,
    IReadOnlyList<int> FenceLevels,
    IReadOnlyList<string> LotBuildings,
    int FlowersInBloom,
    bool OrchardInBlossom,
    int DecorationValue,
    int SpecialValue);

/// <summary>A named line of the breakdown on the Charm sheet.</summary>
public sealed record CharmLine(string Name, int Value);

/// <summary>The farm's charm: the score, its label in words, the price multiplier and the breakdown.</summary>
/// <param name="MultiplierPerMille">1000 is no change; 800 to 1200. Whole numbers, so prices never meet floating point.</param>
/// <param name="Percent">The multiplier as a signed whole percent for the screen ("-9%"), rounded away from zero.</param>
/// <param name="ToNext">Points to the next label, or null at the top.</param>
public sealed record CharmResult(int Score, string Label, int LabelIndex, int MultiplierPerMille, int Percent, IReadOnlyList<CharmLine> Lines, int? ToNext, string? NextLabel);

/// <summary>SB-17: one number for the farm, worked out from its state each time (never a stored total, so it cannot drift).</summary>
public static class CharmService
{
    public static CharmResult Compute(CharmInput input, CharmRules rules)
    {
        int clutter = input.ClutterPenalty + rules.Debris * input.DebrisSpots;
        int overgrown = rules.OvergrownPlot * input.OvergrownPlots;

        int buildings = 0;
        foreach (string id in rules.Buildings)
            buildings += rules.BuildingPerLevel * Math.Max(0, input.BuildingLevels.GetValueOrDefault(id, 1) - 1);
        foreach (string lot in input.LotBuildings)
            buildings += rules.LotBuildings.GetValueOrDefault(lot);

        int fences = input.FenceLevels.Sum(level => rules.FencePerLevel * Math.Max(0, level - 1));
        int flowers = Math.Min(rules.FlowerCap, rules.FlowerPerPlot * input.FlowersInBloom) + (input.OrchardInBlossom ? rules.OrchardBlossom : 0);

        var lines = new CharmLine[]
        {
            new("Clutter", clutter),
            new("Overgrown plots", overgrown),
            new("Buildings", buildings),
            new("Fences", fences),
            new("Decorations", input.DecorationValue),
            new("Flowers", flowers),
            new("Special", input.SpecialValue),
        };
        int score = lines.Sum(l => l.Value);

        int index = 0;
        for (int i = 0; i < rules.Labels.Count; i++)
            if (score >= rules.Labels[i].Min) index = i;

        int clamped = Math.Clamp(score, -rules.MultiplierClamp, rules.MultiplierClamp);
        int perMille = 1000 + clamped * rules.MultiplierPerMillePerPoint;
        int percent = Economy.PricingService.RoundDivide((long)clamped * rules.MultiplierPerMillePerPoint, 10);

        bool top = index >= rules.Labels.Count - 1;
        return new CharmResult(score, rules.Labels[index].Label, index, perMille, percent, lines,
            top ? null : rules.Labels[index + 1].Min - score, top ? null : rules.Labels[index + 1].Label);
    }
}
