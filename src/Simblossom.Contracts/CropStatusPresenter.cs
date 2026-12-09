namespace Simblossom.Contracts;

public enum CropState { Growing, NeedsWater, Ready, Resting }

/// <summary>
/// What a crop's two bars show (P30.18): how far it has grown (0..1) and how much water the soil holds (0..1), the state in a word, and
/// the whole meaning in words for a screen reader. Progress only: there are no days left, no countdown. The view gives each bar an icon
/// (sprout, droplet), so colour is never the only cue.
/// </summary>
public sealed record CropStatus(CropState State, float Growth, float Water, string StageWords, string Words);

public static class CropStatusPresenter
{
    /// <summary>
    /// The two fractions without any allocation, for the farm draw, which asks for every crop every frame. False when nothing grows in the plot.
    /// </summary>
    public static bool Fractions(PlotSnapshot plot, int waterFull, out float growth, out float water)
    {
        growth = water = 0f;
        if (plot.CropId is null || plot.Status is PlotStatus.Empty or PlotStatus.Overgrown) return false;
        growth = plot.GrowthDays <= 0 ? 0f : Math.Clamp(plot.Progress / (float)plot.GrowthDays, 0f, 1f);
        water = waterFull <= 0 ? 0f : Math.Clamp(plot.Water / (float)waterFull, 0f, 1f);
        return true;
    }

    /// <summary>The bars for a plot, or null when nothing grows in it (empty soil, an overgrown plot).</summary>
    /// <param name="waterFull">What a full plot holds (the content's water "full"), so the bar is a fraction of it.</param>
    public static CropStatus? Present(PlotSnapshot plot, int waterFull)
    {
        if (plot.CropId is null || plot.Status is PlotStatus.Empty or PlotStatus.Overgrown) return null;

        Fractions(plot, waterFull, out float growth, out float water);

        var state = plot.Status switch
        {
            PlotStatus.Ready => CropState.Ready,
            PlotStatus.Resting => CropState.Resting,
            _ => plot.Watered ? CropState.Growing : CropState.NeedsWater,
        };

        string name = plot.CropName ?? plot.CropId;
        string words = state switch
        {
            CropState.Ready => $"{name}, ready to pick",
            CropState.Resting => $"{name}, {plot.StageWords}",
            CropState.NeedsWater => $"{name}, {plot.StageWords.ToLowerInvariant()}, needs water",
            _ => $"{name}, {plot.StageWords.ToLowerInvariant()}, watered",
        };
        return new CropStatus(state, growth, water, plot.StageWords, words);
    }
}

/// <summary>
/// 31.4: the bars over the crops show only while the farmer is inside a field's fence (they used to show within 90 units of it, which the
/// play-testers found distracting). "Inside" is the fence's own diamond, so it agrees with what the player can see.
/// </summary>
public static class CropBars
{
    /// <summary>True when the point is inside the fence round the field: the plots' extent on the iso grid plus <see cref="FarmLayout.FenceMargin"/>.</summary>
    public static bool InField(float x, float y, FieldLayout field)
    {
        var plots = field.Plots;
        if (plots.Count == 0) return false;

        // Plots sit on an iso grid: u runs right-down, v runs left-down (the same maths the fence is built from).
        float ox = plots[0].X, oy = plots[0].Y;
        float uMin = 0, uMax = 0, vMin = 0, vMax = 0;
        for (int i = 1; i < plots.Count; i++)
        {
            float dx = (plots[i].X - ox) / FarmLayout.GridStepX, dy = (plots[i].Y - oy) / FarmLayout.GridStepY;
            float pu = (dx + dy) / 2, pv = (dy - dx) / 2;
            if (pu < uMin) uMin = pu;
            if (pu > uMax) uMax = pu;
            if (pv < vMin) vMin = pv;
            if (pv > vMax) vMax = pv;
        }

        float fx = (x - ox) / FarmLayout.GridStepX, fy = (y - oy) / FarmLayout.GridStepY;
        float u = (fx + fy) / 2, v = (fy - fx) / 2;
        const float m = FarmLayout.FenceMargin;
        return u >= uMin - m && u <= uMax + m && v >= vMin - m && v <= vMax + m;
    }
}
