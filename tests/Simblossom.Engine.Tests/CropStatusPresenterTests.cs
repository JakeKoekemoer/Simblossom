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

/// <summary>31.4: the bars show only while the farmer is inside the field's fence, not merely near it.</summary>
public class CropBarsTests
{
    private const float OriginX = 500, OriginY = 300;

    // A 2 x 2 field on the iso grid: plots at (u, v) = (0,0) (1,0) (0,1) (1,1).
    private static readonly FieldLayout Field = new("f", "Field", new Pt(0, 0), new Pt(500, 320),
        [Plot("A", 0, 0), Plot("B", 1, 0), Plot("C", 0, 1), Plot("D", 1, 1)], new Dictionary<int, FenceLevelArt>());

    private static (float X, float Y) At(float u, float v) =>
        (OriginX + (u - v) * FarmLayout.GridStepX, OriginY + (u + v) * FarmLayout.GridStepY);

    private static PlotSpot Plot(string id, float u, float v) { var (x, y) = At(u, v); return new PlotSpot(id, x, y); }

    [Theory]
    [InlineData(0.5f, 0.5f, true)]      // the middle
    [InlineData(0f, 0f, true)]          // on a plot
    [InlineData(1.7f, 0.5f, true)]      // inside the fence, just
    [InlineData(1.85f, 0.5f, false)]    // just outside the fence
    [InlineData(-0.7f, 0.5f, true)]
    [InlineData(-0.85f, 0.5f, false)]
    [InlineData(0.5f, 1.85f, false)]
    [InlineData(0.5f, -0.85f, false)]
    [InlineData(5f, 5f, false)]
    public void BarsShow_OnlyInsideTheFence(float u, float v, bool shown)
    {
        var (x, y) = At(u, v);
        Assert.Equal(shown, CropBars.InField(x, y, Field));
    }

    [Fact]
    public void TheCornerOfTheBoundingBox_IsOutsideTheDiamond()
    {
        // Inside the field's bounding box, outside its diamond: near the box's top-right corner.
        var (rx, _) = At(1.78f, -0.78f);
        var (_, ty) = At(-0.78f, -0.78f);
        Assert.False(CropBars.InField(rx - 4, ty + 4, Field));
    }

    [Fact]
    public void WalkingJustPastTheFence_HidesTheBars()
    {
        var (x, y) = At(0.5f, 2.2f);   // a little way south of the field
        Assert.False(CropBars.InField(x, y, Field));
    }

    [Fact]
    public void AFieldWithNoPlots_NeverShows() =>
        Assert.False(CropBars.InField(0, 0, Field with { Plots = [] }));

    [Fact]
    public void TheMargin_IsTheSameOneTheFenceIsDrawnWith() =>
        Assert.Equal(FarmLayout.FenceMargin, Simblossom.Engine.Movement.FarmWorld.FenceMargin);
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
