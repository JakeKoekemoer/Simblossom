using Simblossom.Domain.Content;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Farming;

/// <summary>Soil fertility in words, and compost (Appendix B8). Harvest wear and rotation live in PlotService.</summary>
public static class SoilService
{
    public const string AlreadyRich = "This soil is already rich and waiting for its next harvest.";
    public const string WeedsInTheWay = "Clear the weeds first.";

    /// <summary>Poor, Fair, Good or Rich.</summary>
    public static string Label(int fertility, GameContent content)
    {
        var soil = content.Farming.Soil;
        return fertility < soil.PoorBelow ? "Poor"
            : fertility < soil.FairBelow ? "Fair"
            : fertility < soil.GoodBelow ? "Good"
            : "Rich";
    }

    public static bool IsPoor(Plot plot, GameContent content) => plot.Fertility < content.Farming.Soil.PoorBelow;

    public static bool IsRich(Plot plot, GameContent content) => plot.Fertility >= content.Farming.Soil.GoodBelow;

    /// <summary>Compost lifts the soil to Rich and promises one more at the next harvest.</summary>
    public static ActionResult Compost(Plot plot, GameContent content)
    {
        if (plot.State == PlotState.Overgrown) return ActionResult.Refused(WeedsInTheWay);
        if (plot.RichBonus && IsRich(plot, content)) return ActionResult.Refused(AlreadyRich);

        plot.Fertility = Math.Max(plot.Fertility, content.Farming.Soil.CompostFloor);
        plot.RichBonus = true;
        return ActionResult.Done;
    }
}

/// <summary>Standard, Fresh or Exceptional, from how the crop was cared for (Appendix B7). No randomness.</summary>
public static class QualityService
{
    /// <summary>The quality score in thousandths.</summary>
    public static int Score(CropInstance crop, GameContent content, Pace pace, int fenceLevel, bool indoor)
    {
        var rules = content.Farming.Quality;
        int score = crop.CareSum / Math.Max(1, crop.CareDays);
        if (pace == Pace.Classic) score -= rules.DrySpellPenalty * crop.DrySpells;
        if (!indoor && fenceLevel >= rules.WalledGardenLevel) score += rules.WalledGardenBonus;
        return score;
    }

    public static Quality Evaluate(CropInstance crop, GameContent content, Pace pace, int fenceLevel, bool indoor)
    {
        var rules = content.Farming.Quality;
        int shift = content.Crop(crop.CropId).Sensitivity switch
        {
            Sensitivity.High => rules.SensitivityShift,
            Sensitivity.Low => -rules.SensitivityShift,
            _ => 0,
        };

        int score = Score(crop, content, pace, fenceLevel, indoor);
        return score >= rules.ExceptionalThreshold + shift ? Quality.Exceptional
            : score >= rules.FreshThreshold + shift ? Quality.Fresh
            : Quality.Standard;
    }

    public static string Words(Quality quality) => quality switch
    {
        Quality.Exceptional => "Exceptional",
        Quality.Fresh => "Fresh",
        _ => "Standard",
    };

    /// <summary>The icon that always goes with the word.</summary>
    public static string IconKey(Quality quality) => $"ui/icons/{Words(quality).ToLowerInvariant()}";
}

/// <summary>What adds to or takes from a harvest (Appendix B14).</summary>
public readonly record struct YieldModifiers(bool RichBonus, bool WalledGarden, bool Beehive, bool GreenhouseBonus, bool Nibbled, bool PoorSoil)
{
    public int Total(YieldRules rules) =>
        (RichBonus ? rules.RichBonus : 0)
        + (WalledGarden ? rules.WalledGardenBonus : 0)
        + (Beehive ? rules.BeehiveBonus : 0)
        + (GreenhouseBonus ? rules.GreenhouseBonus : 0)
        - (PoorSoil ? rules.PoorSoilPenalty : 0);
}

public static class YieldService
{
    /// <summary>The modifiers a plot has right now. Beehive and greenhouse bonuses come from the farm around it.</summary>
    public static YieldModifiers ModifiersFor(Plot plot, GameContent content, int fenceLevel, bool nearBeehive = false, bool greenhouseBonus = false) =>
        new(
            RichBonus: plot.RichBonus,
            WalledGarden: !plot.Indoor && fenceLevel >= content.Farming.Yield.WalledGardenLevel,
            Beehive: nearBeehive && !plot.Indoor,
            GreenhouseBonus: greenhouseBonus && plot.Indoor,
            Nibbled: plot.Crop?.Nibbled ?? false,
            PoorSoil: SoilService.IsPoor(plot, content));

    /// <summary>The range shown on the card before harvest ("Yields 2–3"). Never below 1.</summary>
    public static (int Min, int Max) Range(CropDef crop, YieldModifiers mods, GameContent content)
    {
        int delta = mods.Total(content.Farming.Yield) - (mods.Nibbled ? content.Farming.Nibbling.YieldLoss : 0);
        return (Math.Max(1, crop.YieldMin + delta), Math.Max(1, crop.YieldMax + delta));
    }

    /// <summary>Rolls the harvest from the "yield" stream. Never below 1.</summary>
    public static int Roll(CropDef crop, YieldModifiers mods, GameContent content, Pcg32 yieldRng)
    {
        int rolled = yieldRng.Range(crop.YieldMin, crop.YieldMax);
        int delta = mods.Total(content.Farming.Yield) - (mods.Nibbled ? content.Farming.Nibbling.YieldLoss : 0);
        return Math.Max(1, rolled + delta);
    }

    /// <summary>"Yields 2–3 · about 14 coins each" (the design's wording).</summary>
    public static string Words(CropDef crop, YieldModifiers mods, GameContent content)
    {
        var (min, max) = Range(crop, mods, content);
        string range = min == max ? $"{min}" : $"{min}–{max}";
        return $"Yields {range} · about {crop.BasePrice} coins each";
    }
}

/// <summary>Rabbits (Appendix B6): Classic pace only, behind the wild hedgerow only, at most once per crop.</summary>
public static class NibbleService
{
    public const string CardWords = "Nibbled by rabbits";

    /// <summary>Returns true when the crop was nibbled this night.</summary>
    public static bool Night(Plot plot, GameContent content, Pace pace, int fenceLevel, Pcg32 eventsRng)
    {
        var rules = content.Farming.Nibbling;
        if (pace != Pace.Classic || plot.Indoor || fenceLevel > rules.MaxFenceLevel) return false;
        if (plot.State != PlotState.Planted || plot.Crop is null || plot.Crop.Nibbled) return false;

        if (!eventsRng.Chance(rules.ChancePercent)) return false;
        plot.Crop.Nibbled = true;
        plot.Crop.RolledYield = null; // a roll made before the nibble no longer stands
        return true;
    }
}

/// <summary>What a harvest would give, worked out before anything changes.</summary>
public readonly record struct HarvestOffer(ActionResult Result, string ItemId, Quality Quality, int Quantity)
{
    public static HarvestOffer Refused(string reason) => new(ActionResult.Refused(reason), "", Quality.Standard, 0);
}

/// <summary>
/// Harvest in two steps so that nothing is ever lost (Appendix B15): <see cref="Prepare"/> says what the plot
/// gives; the Engine checks there is room; only then <see cref="PlotService.CompleteHarvest"/> changes the plot.
/// </summary>
public static class HarvestService
{
    public static HarvestOffer Prepare(Plot plot, GameContent content, Pace pace, int fenceLevel, Pcg32 yieldRng,
        bool nearBeehive = false, bool greenhouseBonus = false)
    {
        if (plot.State != PlotState.Planted || plot.Crop is null) return HarvestOffer.Refused(PlotService.NothingPlanted);
        var crop = content.Crop(plot.Crop.CropId);
        if (plot.Crop.Progress < crop.GrowthDays) return HarvestOffer.Refused(PlotService.NotReady);

        // The roll is made once and kept, so a harvest refused for lack of room cannot be retried for a better one.
        plot.Crop.RolledYield ??= YieldService.Roll(crop, YieldService.ModifiersFor(plot, content, fenceLevel, nearBeehive, greenhouseBonus), content, yieldRng);

        var quality = QualityService.Evaluate(plot.Crop, content, pace, fenceLevel, plot.Indoor);
        return new HarvestOffer(ActionResult.Done, crop.Id, quality, plot.Crop.RolledYield.Value);
    }
}
