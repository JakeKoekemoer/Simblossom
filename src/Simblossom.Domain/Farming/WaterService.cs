using Simblossom.Domain.Content;

namespace Simblossom.Domain.Farming;

/// <summary>Water on plots and beds (Appendix B4). Water is a whole number from 0 to 100.</summary>
public static class WaterService
{
    public const string WeedsInTheWay = "Clear the weeds first.";
    public const string AlreadyFull = "The soil is already soaked.";

    /// <summary>Watering fills the plot to the brim.</summary>
    public static ActionResult Water(Plot plot, GameContent content)
    {
        if (plot.State == PlotState.Overgrown) return ActionResult.Refused(WeedsInTheWay);
        if (plot.Water >= content.Farming.Water.Full) return ActionResult.Refused(AlreadyFull);

        plot.Water = content.Farming.Water.Full;
        return ActionResult.Done;
    }

    /// <summary>What the plot needs each day: its crop's thirst, or the empty-plot threshold.</summary>
    public static int Needed(Plot plot, GameContent content) =>
        plot.Crop is not null ? content.Crop(plot.Crop.CropId).WaterPerDay : content.Farming.Water.EmptyPlotThreshold;

    /// <summary>A plot counts as watered when it holds at least what its crop drinks in a day.</summary>
    public static bool IsWatered(Plot plot, GameContent content) => plot.Water >= Needed(plot, content);

    /// <summary>The card's words: colour is never the only cue.</summary>
    public static string Words(Plot plot, GameContent content) => IsWatered(plot, content) ? "Watered" : "Needs water";

    /// <summary>
    /// The nightly drain. A field with a picket fence or better loses half as much; a hot day costs extra.
    /// Indoor beds drain like an unfenced plot (and are never hot).
    /// </summary>
    public static void Drain(Plot plot, GameContent content, int fenceLevel, bool hotDay)
    {
        var rules = content.Farming.Water;
        int drain = !plot.Indoor && fenceLevel >= rules.FenceDrainLevel ? rules.DrainBehindFence : rules.Drain;
        if (hotDay && !plot.Indoor) drain += rules.HotExtraDrain;
        plot.Water = Math.Max(0, plot.Water - drain);
    }

    /// <summary>Rain fills every outdoor plot. Beds under glass stay as they are.</summary>
    public static void Rain(Plot plot, GameContent content)
    {
        if (!plot.Indoor) plot.Water = content.Farming.Water.Full;
    }

    /// <summary>How many more nights the plot stays watered if nobody waters it (for the card: "holds for 2 nights").</summary>
    public static int NightsItHolds(Plot plot, GameContent content, int fenceLevel)
    {
        var rules = content.Farming.Water;
        int drain = !plot.Indoor && fenceLevel >= rules.FenceDrainLevel ? rules.DrainBehindFence : rules.Drain;
        int needed = Needed(plot, content);
        int water = plot.Water, nights = 0;
        while (water >= needed && nights < 100)
        {
            nights++;
            water -= drain;
        }
        return nights;
    }
}
