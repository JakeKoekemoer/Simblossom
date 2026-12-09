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

/// <summary>P30.19: the bars over the crops show only while the farmer is in a field or near it, so a farm in the distance stays clean.</summary>
public static class CropBars
{
    /// <summary>How far outside a field's edge the farmer can be and still see its bars, in world units.</summary>
    public const float Radius = 90f;

    public static bool Show(float farmerX, float farmerY, FieldLayout field, float radius)
    {
        var plots = field.Plots;
        if (plots.Count == 0) return false;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i < plots.Count; i++)
        {
            var p = plots[i];
            if (p.X < minX) minX = p.X;
            if (p.X > maxX) maxX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.Y > maxY) maxY = p.Y;
        }
        return farmerX >= minX - radius && farmerX <= maxX + radius && farmerY >= minY - radius && farmerY <= maxY + radius;
    }
}
