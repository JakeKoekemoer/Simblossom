using Simblossom.Contracts;
using Simblossom.Domain.Farming;

namespace Simblossom.Engine;

/// <summary>Sprinklers (Appendix B28).</summary>
public sealed partial class GameSession
{
    private CommandResult DoPlaceSprinkler(string plotId, string kind)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;
        var result = SprinklerService.Place(State, plot, kind);
        if (result.Ok) { Touch(); RequestAutosave("sprinkler"); }
        return From(result);
    }

    private CommandResult DoPickUpSprinkler(string plotId)
    {
        var result = SprinklerService.PickUp(State, plotId);
        if (result.Ok) { Touch(); RequestAutosave("sprinkler"); }
        return From(result);
    }

    /// <summary>Night step 10, after the weather: every outdoor plot in reach is filled, whichever field it is in.</summary>
    private void RunSprinklers(NightReport report)
    {
        if (World is null) return;
        var heads = SprinklerService.Placed(State)
            .Select(p => (Spot: World.Layout.FindPlot(p.PlotId), Reach: SprinklerService.Reach(Content, p.Kind)))
            .Where(h => h.Spot is not null)
            .ToList();
        if (heads.Count == 0) return;

        int watered = 0;
        foreach (var plot in State.Fields.Values.SelectMany(f => f.Plots).Where(p => !p.Indoor))
        {
            var spot = World.Layout.FindPlot(plot.Id);
            if (spot is null) continue;
            bool covered = heads.Any(h =>
            {
                float x = (spot.X - h.Spot!.X) / FarmLayout.GridStepX, y = (spot.Y - h.Spot.Y) / FarmLayout.GridStepY;
                return SprinklerService.Covers(h.Reach, (x + y) / 2, (y - x) / 2);
            });
            if (!covered) continue;
            plot.Water = Content.Farming.Water.Full;
            watered++;
        }
        if (watered > 0) Raise(new SprinklersRan(watered));
        report.ExtraRows.Add(new MorningRow("props/sprinkler", $"Your sprinklers watered {watered} {(watered == 1 ? "plot" : "plots")}.", "farm"));
    }
}
