using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>P30.18: the growth and water bars. Bars show progress, never days left; every bar has a word and the status has words too.</summary>
public class CropStatusPresenterTests
{
    private static PlotSnapshot Plot(PlotStatus status = PlotStatus.Growing, string? crop = "lettuce", int progress = 2, int growth = 4, int water = 2, bool watered = true, int stage = 1, string stageWords = "Sprouting") =>
        new("A1", "field", false, status, crop, crop is null ? null : "Lettuce", stage, stageWords, watered, watered ? "Watered" : "Needs water", water, 0, "", false, false, "", 2, progress, growth);

    [Fact]
    public void AGrowingCrop_ShowsHowFarItHasGrown_AsAFraction()
    {
        var s = CropStatusPresenter.Present(Plot(progress: 1, growth: 4), waterFull: 4)!;
        Assert.Equal(0.25f, s.Growth);
        Assert.Equal(CropState.Growing, s.State);
    }

    [Fact]
    public void Water_IsAFractionOfFull_AndClamped()
    {
        Assert.Equal(0.5f, CropStatusPresenter.Present(Plot(water: 2), 4)!.Water);
        Assert.Equal(1f, CropStatusPresenter.Present(Plot(water: 9), 4)!.Water);
        Assert.Equal(0f, CropStatusPresenter.Present(Plot(water: -1), 4)!.Water);
        Assert.Equal(0f, CropStatusPresenter.Present(Plot(water: 3), 0)!.Water);   // no scale: no bar rather than a crash
    }

    [Fact]
    public void ACropThatNeedsWater_SaysSo()
    {
        var s = CropStatusPresenter.Present(Plot(watered: false, water: 0), 4)!;
        Assert.Equal(CropState.NeedsWater, s.State);
        Assert.Contains("needs water", s.Words);
    }

    [Fact]
    public void AReadyCrop_IsReady_WithAFullGrowthBar()
    {
        var s = CropStatusPresenter.Present(Plot(PlotStatus.Ready, progress: 4, growth: 4, stage: 4, stageWords: "Ready to pick"), 4)!;
        Assert.Equal(CropState.Ready, s.State);
        Assert.Equal(1f, s.Growth);
        Assert.Contains("ready", s.Words, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ACropOutOfSeason_IsResting()
    {
        var s = CropStatusPresenter.Present(Plot(PlotStatus.Resting, stageWords: "Resting until Summer"), 4)!;
        Assert.Equal(CropState.Resting, s.State);
        Assert.Contains("Resting until Summer", s.Words);
    }

    [Theory]
    [InlineData(PlotStatus.Empty)]
    [InlineData(PlotStatus.Overgrown)]
    public void NoCrop_NoBars(PlotStatus status) => Assert.Null(CropStatusPresenter.Present(Plot(status, crop: null), 4));

    [Fact]
    public void TheWords_NameTheCrop_ForAScreenReader()
    {
        var s = CropStatusPresenter.Present(Plot(), 4)!;
        Assert.StartsWith("Lettuce", s.Words);
        Assert.DoesNotContain("day", s.Words, StringComparison.OrdinalIgnoreCase);   // no countdowns
        Assert.DoesNotContain("night", s.Words, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AZeroLengthGrowth_DoesNotDivideByZero()
    {
        var s = CropStatusPresenter.Present(Plot(progress: 0, growth: 0), 4)!;
        Assert.Equal(0f, s.Growth);
    }
}

public class CropBarsTests
{
    private static readonly FieldLayout Field = new("f", "Field", new Pt(0, 0), new Pt(100, 100),
        [new PlotSpot("A", 100, 100), new PlotSpot("B", 200, 100), new PlotSpot("C", 100, 160), new PlotSpot("D", 200, 160)], new Dictionary<int, FenceLevelArt>());

    [Theory]
    [InlineData(150, 130, true)]    // inside the field
    [InlineData(100, 100, true)]    // on a plot
    [InlineData(60, 130, true)]     // within 90 of the edge
    [InlineData(300, 130, false)]   // well outside (edge is at 200, radius 90 => 290)
    [InlineData(150, 400, false)]
    [InlineData(150, 240, true)]    // 80 below the bottom edge
    public void BarsShow_WhenTheFarmerIsInOrNearTheField(float x, float y, bool shown) =>
        Assert.Equal(shown, CropBars.Show(x, y, Field, CropBars.Radius));

    [Fact]
    public void AFieldWithNoPlots_NeverShows() =>
        Assert.False(CropBars.Show(0, 0, Field with { Plots = [] }, CropBars.Radius));
}

public class CropFractionsTests
{
    private static PlotSnapshot Plot(PlotStatus status, string? crop, int progress, int growth, int water) =>
        new("A1", "field", false, status, crop, "Crop", 1, "Growing", true, "Watered", water, 0, "", false, false, "", 2, progress, growth);

    [Fact]
    public void Fractions_MatchThePresenter_AndAllocateNothing()
    {
        var plot = Plot(PlotStatus.Growing, "lettuce", 3, 4, 1);
        Assert.True(CropStatusPresenter.Fractions(plot, 4, out float g, out float w));
        var s = CropStatusPresenter.Present(plot, 4)!;
        Assert.Equal(s.Growth, g);
        Assert.Equal(s.Water, w);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) CropStatusPresenter.Fractions(plot, 4, out _, out _);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void NoCrop_IsFalse() => Assert.False(CropStatusPresenter.Fractions(Plot(PlotStatus.Empty, null, 0, 0, 0), 4, out _, out _));
}
