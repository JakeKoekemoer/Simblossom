using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;

namespace Simblossom.Domain.Tests.Farming;

public class WaterServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void Watering_FillsToAHundred()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 30;

        Assert.True(WaterService.Water(plot, Content).Ok);
        Assert.Equal(100, plot.Water);
    }

    [Fact]
    public void Watering_AFullPlot_IsRefused()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 100;

        var result = WaterService.Water(plot, Content);

        Assert.False(result.Ok);
        Assert.Equal("The soil is already soaked.", result.Reason);
    }

    [Fact]
    public void Watering_Weeds_IsRefused()
    {
        var result = WaterService.Water(Plots.Overgrown(), Content);

        Assert.False(result.Ok);
        Assert.Equal("Clear the weeds first.", result.Reason);
    }

    [Fact]
    public void AnEmptyClearedPlot_CanBeWatered()
    {
        var plot = Plots.Cleared();

        Assert.True(WaterService.Water(plot, Content).Ok);
        Assert.Equal(100, plot.Water);
    }

    [Theory]
    [InlineData(25, true)]  // lettuce drinks 25 a day
    [InlineData(24, false)]
    [InlineData(0, false)]
    [InlineData(100, true)]
    public void Watered_MeansAtLeastTheCropsDailyNeed(int water, bool expected)
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = water;

        Assert.Equal(expected, WaterService.IsWatered(plot, Content));
        Assert.Equal(expected ? "Watered" : "Needs water", WaterService.Words(plot, Content));
    }

    [Fact]
    public void Watered_UsesEachCropsOwnNeed()
    {
        var potato = Plots.Planted(TestContent.Potato);   // 20 a day
        var pumpkin = Plots.Planted(TestContent.Pumpkin, Simblossom.Domain.Calendar.Season.Autumn); // 30 a day
        potato.Water = 20;
        pumpkin.Water = 25;

        Assert.True(WaterService.IsWatered(potato, Content));
        Assert.False(WaterService.IsWatered(pumpkin, Content));
    }

    [Fact]
    public void AnEmptyPlot_UsesTwentyFive()
    {
        var plot = Plots.Cleared();

        plot.Water = 25;
        Assert.True(WaterService.IsWatered(plot, Content));
        plot.Water = 24;
        Assert.False(WaterService.IsWatered(plot, Content));
    }

    [Fact]
    public void NightlyDrain_IsFifty()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 100;

        WaterService.Drain(plot, Content, fenceLevel: 1, hotDay: false);

        Assert.Equal(50, plot.Water);
    }

    [Fact]
    public void Drain_NeverGoesBelowZero()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 30;

        WaterService.Drain(plot, Content, 1, false);

        Assert.Equal(0, plot.Water);
    }

    [Theory]
    [InlineData(1, 50)]
    [InlineData(2, 50)]
    [InlineData(3, 75)]
    [InlineData(4, 75)]
    [InlineData(5, 75)]
    public void APicketFenceOrBetter_HalvesTheDrain(int fenceLevel, int expectedLeft)
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 100;

        WaterService.Drain(plot, Content, fenceLevel, false);

        Assert.Equal(expectedLeft, plot.Water);
    }

    [Fact]
    public void AHotDay_DrainsFifteenMore()
    {
        var plain = Plots.Planted(TestContent.Tomato, Simblossom.Domain.Calendar.Season.Summer);
        var fenced = Plots.Planted(TestContent.Tomato, Simblossom.Domain.Calendar.Season.Summer);
        plain.Water = fenced.Water = 100;

        WaterService.Drain(plain, Content, 1, hotDay: true);
        WaterService.Drain(fenced, Content, 3, hotDay: true);

        Assert.Equal(35, plain.Water);
        Assert.Equal(60, fenced.Water);
    }

    [Fact]
    public void WateredOnce_LastsAboutTwoNights_OnAnUnfencedField()
    {
        // The owner confirmed "water lasts ~2 nights": 100 → 50 → 0; watered on the first two growth checks.
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 100;

        Assert.Equal(2, WaterService.NightsItHolds(plot, Content, fenceLevel: 1));
        Assert.Equal(4, WaterService.NightsItHolds(plot, Content, fenceLevel: 3)); // "holds water an extra day" and more
    }

    [Fact]
    public void Rain_FillsOutdoorPlots_ButNotIndoorBeds()
    {
        var outdoor = Plots.Planted(TestContent.Lettuce);
        var indoor = Plots.Planted(TestContent.Lettuce, indoor: true);
        outdoor.Water = indoor.Water = 10;

        WaterService.Rain(outdoor, Content);
        WaterService.Rain(indoor, Content);

        Assert.Equal(100, outdoor.Water);
        Assert.Equal(10, indoor.Water);
    }

    [Fact]
    public void Rain_AlsoFillsEmptyAndOvergrownOutdoorPlots()
    {
        var empty = Plots.Cleared();
        var weeds = Plots.Overgrown();

        WaterService.Rain(empty, Content);
        WaterService.Rain(weeds, Content);

        Assert.Equal(100, empty.Water);
        Assert.Equal(100, weeds.Water);
    }

    [Fact]
    public void IndoorBeds_DrainFifty_WhateverTheFenceOrHeat()
    {
        var bed = Plots.Planted(TestContent.Lettuce, indoor: true);
        bed.Water = 100;

        WaterService.Drain(bed, Content, fenceLevel: 5, hotDay: true);

        Assert.Equal(50, bed.Water);
    }
}
