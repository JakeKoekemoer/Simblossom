using Simblossom.Domain.Content;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Farming;

/// <summary>
/// Sprinklers (Appendix B28). Two kinds, named like their art. Spares are a count and take no room; a placed one is
/// remembered by its plot.
/// </summary>
public static class SprinklerService
{
    public const string Basic = "sprinkler", Fine = "sprinkler_quality";
    public const string InTheWay = "A sprinkler stands here.";
    private const string PlacedPrefix = "sprinkler.";

    public static string SpareKey(string kind) => "spare." + kind;

    public static int Spare(GameState state, string kind) => state.Flags.GetValueOrDefault(SpareKey(kind));

    public static void AddSpare(GameState state, string kind) => state.Flags[SpareKey(kind)] = Spare(state, kind) + 1;

    /// <summary>The kind standing on a plot, or null.</summary>
    public static string? At(GameState state, string plotId) => state.Notes.GetValueOrDefault(PlacedPrefix + plotId);

    public static IEnumerable<(string PlotId, string Kind)> Placed(GameState state) => state.Notes
        .Where(n => n.Key.StartsWith(PlacedPrefix, StringComparison.Ordinal))
        .OrderBy(n => n.Key, StringComparer.Ordinal)
        .Select(n => (n.Key[PlacedPrefix.Length..], n.Value));

    public static int Reach(GameContent content, string kind) =>
        kind == Fine ? content.Farming.Sprinklers.QualityReach : content.Farming.Sprinklers.Reach;

    /// <summary>Whether a plot this many steps away along the two directions of the slanted grid gets water.</summary>
    public static bool Covers(int reach, float across, float down) => Math.Abs(across) < reach + 0.5f && Math.Abs(down) < reach + 0.5f;

    public static ActionResult Place(GameState state, Plot plot, string kind)
    {
        if (plot.Indoor) return ActionResult.Refused("Sprinklers are for outdoor plots.");
        if (At(state, plot.Id) is not null) return ActionResult.Refused(InTheWay);
        if (plot.State != PlotState.Empty) return ActionResult.Refused("It needs empty, cleared soil.");
        if (Spare(state, kind) <= 0) return ActionResult.Refused("You have none to place. The workshop makes them.");

        state.Flags[SpareKey(kind)] = Spare(state, kind) - 1;
        state.Notes[PlacedPrefix + plot.Id] = kind;
        return ActionResult.Done;
    }

    public static ActionResult PickUp(GameState state, string plotId)
    {
        if (At(state, plotId) is not { } kind) return ActionResult.Refused("There is no sprinkler there.");
        state.Notes.Remove(PlacedPrefix + plotId);
        AddSpare(state, kind);
        return ActionResult.Done;
    }
}
