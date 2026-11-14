using Simblossom.Contracts;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Player;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>What the upgraded tools reach (Appendix B16): the hoe two plots, the can a row of three, the basket a row.</summary>
public sealed partial class GameSession
{
    /// <summary>
    /// Plots of the same field and the same row, in order along the row. Plot ids are a column letter and a row
    /// number ("A1", "B1", "C1", "D1" are the first row), so a row shares the number.
    /// </summary>
    public static IReadOnlyList<Plot> RowOf(FieldState field, Plot plot)
    {
        string row = plot.Id.Length > 1 ? plot.Id[1..] : "";
        return field.Plots.Where(p => p.Id.Length > 1 && p.Id[1..] == row)
            .OrderBy(p => p.Id[0]).ToList();
    }

    /// <summary>The plots that follow this one along its row, at most <paramref name="count"/>.</summary>
    public static IReadOnlyList<Plot> Following(FieldState field, Plot plot, int count)
    {
        var row = RowOf(field, plot);
        int at = row.ToList().FindIndex(p => p.Id == plot.Id);
        return at < 0 ? [] : row.Skip(at + 1).Take(count).ToList();
    }

    /// <summary>After the tool has done its job on the chosen plot, the upgraded reach does the same next to it.</summary>
    private void ApplyToolReach(string plotId)
    {
        var plot = State.FindPlot(plotId, out var field);
        if (plot is null || field is null) return;

        switch (State.Tools.Selected)
        {
            case ToolKind.Hoe when State.Tools.HoeLevel >= 2:
                foreach (var next in Following(field, plot, 1))
                    if (next.State == PlotState.Overgrown) DoClear(next.Id);
                break;

            case ToolKind.WateringCan when State.Tools.CanLevel >= 3:
            {
                int watered = 0;
                foreach (var next in Following(field, plot, 2))
                {
                    if (next.State == PlotState.Overgrown || next.Water >= Content.Farming.Water.Full) continue;
                    WaterService.Water(next, Content);
                    Raise(new Watered(next.Id));
                    watered++;
                }
                if (watered > 0)
                {
                    // One cost for the whole row: the first plot already paid the Lv2 price.
                    int extra = StaminaService.Cost(StaminaAction.WaterRow, State.Pace, Content, State.Tools.CanLevel)
                                - StaminaService.Cost(StaminaAction.Water, State.Pace, Content, State.Tools.CanLevel);
                    if (extra > 0) StaminaService.SpendRest(State.Player.Stamina, extra, Content);
                    RaiseStamina();
                }
                break;
            }

            case ToolKind.Basket when State.Tools.BasketLevel >= 2:
                foreach (var other in RowOf(field, plot))
                    if (other.Id != plot.Id && other.State == PlotState.Planted && other.IsReady(Content)) DoHarvest(other.Id);
                break;
        }
    }
}
