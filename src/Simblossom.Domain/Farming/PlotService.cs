using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;

namespace Simblossom.Domain.Farming;

/// <summary>What digging up or harvesting leaves behind.</summary>
public readonly record struct PlotYield(ActionResult Result, int CropScraps = 0);

/// <summary>
/// The life of a plot (Appendix B3, B5.3): overgrown → cleared → planted → ready → harvested (back to empty) or
/// regrowing. Nothing here costs stamina or touches the inventory; the Engine combines those.
/// </summary>
public static class PlotService
{
    public const string NoWeeds = "There are no weeds to clear here.";
    public const string ClearFirst = "Clear the weeds first.";
    public const string AlreadyPlanted = "Something is already growing here.";
    public const string NothingPlanted = "Nothing is planted here.";
    public const string NotReady = "It isn't ready to pick yet.";

    /// <summary>Clears the weeds. The new soil starts at the "new plot" fertility.</summary>
    public static ActionResult Clear(Plot plot, GameContent content)
    {
        if (plot.State != PlotState.Overgrown) return ActionResult.Refused(NoWeeds);

        plot.State = PlotState.Empty;
        plot.Fertility = content.Farming.Soil.NewPlot;
        plot.Water = 0;
        return ActionResult.Done;
    }

    /// <summary>
    /// Plants a seed on cleared, empty soil. Out-of-season seeds may be planted outdoors: the result carries a
    /// note that the crop will rest until its season.
    /// </summary>
    public static ActionResult Plant(Plot plot, CropDef crop, Season season, GameContent content, int startProgress = 0)
    {
        switch (plot.State)
        {
            case PlotState.Overgrown: return ActionResult.Refused(ClearFirst);
            case PlotState.Planted: return ActionResult.Refused(AlreadyPlanted);
        }

        // Rotation: a different crop from the last one harvested here feeds the soil a little.
        if (plot.LastHarvestedCrop is not null && plot.LastHarvestedCrop != crop.Id)
            plot.Fertility = Math.Min(100, plot.Fertility + content.Farming.Soil.RotationBonus);

        plot.State = PlotState.Planted;
        plot.Crop = new CropInstance
        {
            CropId = crop.Id,
            // Seedlings may start ahead (Greenhouse Lv4), but never already ready.
            Progress = Math.Clamp(startProgress, 0, crop.GrowthDays - 1),
        };

        return !plot.Indoor && !crop.InSeason(season)
            ? ActionResult.DoneWithNote(OutOfSeasonNote(crop, season))
            : ActionResult.Done;
    }

    /// <summary>"Out of season: it will rest until Autumn."</summary>
    public static string OutOfSeasonNote(CropDef crop, Season season) =>
        $"Out of season: it will rest until {NextSeasonFor(crop, season)}.";

    /// <summary>The next season, after <paramref name="from"/>, in which the crop grows.</summary>
    public static Season NextSeasonFor(CropDef crop, Season from)
    {
        for (int i = 1; i <= GameDate.SeasonsPerYear; i++)
        {
            var candidate = (Season)(((int)from + i) % GameDate.SeasonsPerYear);
            if (crop.InSeason(candidate)) return candidate;
        }
        return from;
    }

    /// <summary>Digging up loses the crop, so it asks first. Confirmed: the plot is empty again and gives one crop scrap.</summary>
    public static PlotYield DigUp(Plot plot, GameContent content, bool confirmed)
    {
        if (plot.State != PlotState.Planted || plot.Crop is null) return new PlotYield(ActionResult.Refused(NothingPlanted));

        if (!confirmed)
        {
            string name = content.Crop(plot.Crop.CropId).Name.ToLowerInvariant();
            return new PlotYield(ActionResult.Confirm($"Dig up the {name}? It will be lost."));
        }

        plot.Crop = null;
        plot.State = PlotState.Empty;
        return new PlotYield(ActionResult.Done, CropScraps: 1);
    }

    /// <summary>
    /// The plot's side of a harvest: a regrowing crop goes back a few days and starts a fresh quality record;
    /// any other crop leaves empty soil and one crop scrap. Soil wear is applied here too (Appendix B8).
    /// </summary>
    public static PlotYield CompleteHarvest(Plot plot, GameContent content)
    {
        if (plot.State != PlotState.Planted || plot.Crop is null) return new PlotYield(ActionResult.Refused(NothingPlanted));
        var crop = content.Crop(plot.Crop.CropId);
        if (plot.Crop.Progress < crop.GrowthDays) return new PlotYield(ActionResult.Refused(NotReady));

        var soil = content.Farming.Soil;
        plot.LastHarvestedCrop = crop.Id;
        plot.RichBonus = false;

        if (crop.Regrows)
        {
            plot.Fertility = Math.Max(soil.Minimum, plot.Fertility - soil.RegrowLoss);
            plot.Crop = new CropInstance { CropId = crop.Id, Progress = crop.GrowthDays - crop.RegrowDays };
            return new PlotYield(ActionResult.Done);
        }

        plot.Fertility = Math.Max(soil.Minimum, plot.Fertility - soil.HarvestLoss);
        plot.Crop = null;
        plot.State = PlotState.Empty;
        return new PlotYield(ActionResult.Done, CropScraps: 1);
    }
}
