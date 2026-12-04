using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;

namespace Simblossom.Domain.Farming;

public enum GrowthOutcome
{
    /// <summary>No crop on the plot.</summary>
    NothingPlanted,
    /// <summary>Already ready: it waits to be picked, forever if need be.</summary>
    WaitingToBePicked,
    /// <summary>Out of season outdoors: no growth, no quality change, never destroyed.</summary>
    Resting,
    /// <summary>Watered: it grew.</summary>
    Grew,
    /// <summary>Watered: it grew and is now ready to pick.</summary>
    BecameReady,
    /// <summary>Not watered: no growth (and on Classic pace a dry spell is recorded).</summary>
    Dry,
}

/// <summary>What happens to one plot or bed in the night (Appendix B5.1). Runs before the water drains.</summary>
public static class GrowthService
{
    public static GrowthOutcome Night(Plot plot, GameContent content, Season season, Pace pace, int fenceLevel)
    {
        if (plot.State != PlotState.Planted || plot.Crop is null) return GrowthOutcome.NothingPlanted;

        var instance = plot.Crop;
        var crop = content.Crop(instance.CropId);
        if (instance.Progress >= crop.GrowthDays) return GrowthOutcome.WaitingToBePicked;

        // 1. Out of season outdoors: resting. Nothing is ever destroyed.
        bool inSeason = plot.Indoor || crop.InSeason(season);
        if (!inSeason) return GrowthOutcome.Resting;

        // 3. Dry.
        if (!WaterService.IsWatered(plot, content))
        {
            if (pace == Pace.Classic) instance.DrySpells++;
            return GrowthOutcome.Dry;
        }

        // 2. Watered: grow, a day faster behind a dry-stone wall or better, but never past ready.
        var rules = content.Farming;
        int step = 1;
        if (!plot.Indoor && fenceLevel >= rules.Growth.FenceBonusLevel) step += rules.Growth.FenceBonus;
        instance.Progress = Math.Min(crop.GrowthDays, instance.Progress + step);

        // A care day for quality (B7): 0.5 + 0.3 × fertility/100 + 0.2 when in season, in thousandths.
        instance.CareDays++;
        instance.CareSum += rules.Quality.CareBase
                            + rules.Quality.CareFertility * Math.Clamp(plot.Fertility, 0, 100) / 100
                            + rules.Quality.CareInSeason; // in season is certain here: out-of-season crops rest

        // 4. Ready?
        return instance.Progress >= crop.GrowthDays ? GrowthOutcome.BecameReady : GrowthOutcome.Grew;
    }

    /// <summary>The card's words for a planted plot: its stage, or that it is resting or ready.</summary>
    public static string StageWords(Plot plot, GameContent content, Season season)
    {
        if (plot.Crop is null) return "";
        var crop = content.Crop(plot.Crop.CropId);
        if (plot.Crop.Progress >= crop.GrowthDays) return "Ready to pick";
        if (!plot.Indoor && !crop.InSeason(season)) return $"Resting until {PlotService.NextSeasonFor(crop, season)}";
        return crop.StageFor(plot.Crop.Progress) switch
        {
            0 => "Just planted",
            1 => "Sprouting",
            2 => "Growing",
            _ => "Nearly ready",
        };
    }

    /// <summary>Watered growth nights still needed, assuming it is watered every night.</summary>
    public static int NightsLeft(Plot plot, GameContent content, int fenceLevel)
    {
        if (plot.Crop is null) return 0;
        var crop = content.Crop(plot.Crop.CropId);
        int left = Math.Max(0, crop.GrowthDays - plot.Crop.Progress);
        int step = 1;
        if (!plot.Indoor && fenceLevel >= content.Farming.Growth.FenceBonusLevel) step += content.Farming.Growth.FenceBonus;
        return (left + step - 1) / step;
    }
}
