using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;

namespace Simblossom.Domain.Tests.Farming;

/// <summary>Small helpers to set up plots for the farming tests.</summary>
public static class Plots
{
    public static readonly GameContent Content = TestContent.Real;

    public static Plot Overgrown(bool indoor = false) => new() { Id = "home-1", FieldId = "home", Indoor = indoor };

    public static Plot Cleared(bool indoor = false)
    {
        var plot = Overgrown(indoor);
        PlotService.Clear(plot, Content);
        return plot;
    }

    public static Plot Planted(CropDef crop, Season season = Season.Spring, bool indoor = false)
    {
        var plot = Cleared(indoor);
        Assert.True(PlotService.Plant(plot, crop, season, Content).Ok);
        return plot;
    }

    public static Plot Ready(CropDef crop, bool indoor = false)
    {
        var plot = Planted(crop, crop.Seasons[0], indoor);
        plot.Crop!.Progress = crop.GrowthDays;
        return plot;
    }
}

public class PlotServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void ANewPlot_IsOvergrown()
    {
        Assert.Equal(PlotState.Overgrown, Plots.Overgrown().State);
    }

    [Fact]
    public void Clear_TurnsWeedsIntoEmptySoil_AtFertilitySixty()
    {
        var plot = Plots.Overgrown();

        var result = PlotService.Clear(plot, Content);

        Assert.True(result.Ok);
        Assert.Equal(PlotState.Empty, plot.State);
        Assert.Equal(60, plot.Fertility);
    }

    [Fact]
    public void Clear_OnClearedSoil_IsRefusedInWords()
    {
        var plot = Plots.Cleared();

        var result = PlotService.Clear(plot, Content);

        Assert.False(result.Ok);
        Assert.Equal("There are no weeds to clear here.", result.Reason);
    }

    [Fact]
    public void Plant_OnClearedSoil_StartsACropAtProgressZero()
    {
        var plot = Plots.Cleared();

        var result = PlotService.Plant(plot, TestContent.Lettuce, Season.Spring, Content);

        Assert.True(result.Ok);
        Assert.Null(result.Note);
        Assert.Equal(PlotState.Planted, plot.State);
        Assert.Equal("lettuce", plot.Crop!.CropId);
        Assert.Equal(0, plot.Crop.Progress);
        Assert.False(plot.IsReady(Content));
    }

    [Fact]
    public void Plant_OnWeeds_IsRefused()
    {
        var result = PlotService.Plant(Plots.Overgrown(), TestContent.Lettuce, Season.Spring, Content);

        Assert.False(result.Ok);
        Assert.Equal("Clear the weeds first.", result.Reason);
    }

    [Fact]
    public void Plant_OnAPlantedPlot_IsRefused_AndTheCropIsUntouched()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        var result = PlotService.Plant(plot, TestContent.Potato, Season.Spring, Content);

        Assert.False(result.Ok);
        Assert.Equal("Something is already growing here.", result.Reason);
        Assert.Equal("lettuce", plot.Crop!.CropId);
    }

    [Fact]
    public void Plant_OutOfSeasonOutdoors_IsAllowed_WithAWarning()
    {
        var plot = Plots.Cleared();

        // Lettuce grows in Spring and Autumn; planted in Summer it rests until Autumn.
        var result = PlotService.Plant(plot, TestContent.Lettuce, Season.Summer, Content);

        Assert.True(result.Ok);
        Assert.Equal("Out of season: it will rest until Autumn.", result.Note);
        Assert.Equal(PlotState.Planted, plot.State);
    }

    [Theory]
    [InlineData("lettuce", Season.Winter, Season.Spring)]
    [InlineData("lettuce", Season.Summer, Season.Autumn)]
    [InlineData("tomato", Season.Autumn, Season.Summer)]
    [InlineData("pumpkin", Season.Winter, Season.Autumn)]
    [InlineData("turnip", Season.Summer, Season.Autumn)]
    public void OutOfSeasonNote_NamesTheNextSeasonTheCropGrowsIn(string cropId, Season now, Season expected)
    {
        Assert.Equal(expected, PlotService.NextSeasonFor(Content.Crop(cropId), now));
    }

    [Fact]
    public void Plant_OutOfSeasonIndoors_HasNoWarning()
    {
        var plot = Plots.Cleared(indoor: true);

        var result = PlotService.Plant(plot, TestContent.Tomato, Season.Winter, Content);

        Assert.True(result.Ok);
        Assert.Null(result.Note);
    }

    [Fact]
    public void Plant_WithAHeadStart_NeverStartsReady()
    {
        var plot = Plots.Cleared(indoor: true);

        PlotService.Plant(plot, TestContent.Lettuce, Season.Spring, Content, startProgress: 99);

        Assert.Equal(TestContent.Lettuce.GrowthDays - 1, plot.Crop!.Progress);
        Assert.False(plot.IsReady(Content));
    }

    [Fact]
    public void Ready_WhenProgressReachesGrowthDays()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        plot.Crop!.Progress = 3;
        Assert.False(plot.IsReady(Content));
        plot.Crop.Progress = 4;
        Assert.True(plot.IsReady(Content));
    }

    [Fact]
    public void DigUp_AsksFirst_AndChangesNothing()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        var asked = PlotService.DigUp(plot, Content, confirmed: false);

        Assert.False(asked.Result.Ok);
        Assert.True(asked.Result.NeedsConfirmation);
        Assert.Equal("Dig up the lettuce? It will be lost.", asked.Result.Reason);
        Assert.Equal(PlotState.Planted, plot.State);
        Assert.NotNull(plot.Crop);
    }

    [Fact]
    public void DigUp_Confirmed_EmptiesThePlot_AndGivesOneScrap()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        var done = PlotService.DigUp(plot, Content, confirmed: true);

        Assert.True(done.Result.Ok);
        Assert.Equal(1, done.CropScraps);
        Assert.Equal(PlotState.Empty, plot.State);
        Assert.Null(plot.Crop);
    }

    [Fact]
    public void DigUp_WithNothingPlanted_IsRefused()
    {
        var result = PlotService.DigUp(Plots.Cleared(), Content, confirmed: true);

        Assert.False(result.Result.Ok);
        Assert.False(result.Result.NeedsConfirmation);
        Assert.Equal("Nothing is planted here.", result.Result.Reason);
    }

    [Fact]
    public void Harvest_BeforeReady_IsRefused_AndTheCropStays()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        var result = PlotService.CompleteHarvest(plot, Content);

        Assert.False(result.Result.Ok);
        Assert.Equal("It isn't ready to pick yet.", result.Result.Reason);
        Assert.NotNull(plot.Crop);
    }

    [Fact]
    public void Harvest_OfANormalCrop_LeavesEmptySoil_AndAScrap()
    {
        var plot = Plots.Ready(TestContent.Lettuce);

        var result = PlotService.CompleteHarvest(plot, Content);

        Assert.True(result.Result.Ok);
        Assert.Equal(1, result.CropScraps);
        Assert.Equal(PlotState.Empty, plot.State);
        Assert.Null(plot.Crop);
        Assert.Equal("lettuce", plot.LastHarvestedCrop);
    }

    [Fact]
    public void Harvest_OfARegrowingCrop_GoesBackRegrowDays_WithAFreshQualityRecord_AndNoScrap()
    {
        var plot = Plots.Ready(TestContent.Strawberry);
        plot.Crop!.CareDays = 8;
        plot.Crop.CareSum = 6000;
        plot.Crop.DrySpells = 2;
        plot.Crop.Nibbled = true;
        plot.Crop.RolledYield = 3;

        var result = PlotService.CompleteHarvest(plot, Content);

        Assert.True(result.Result.Ok);
        Assert.Equal(0, result.CropScraps);
        Assert.Equal(PlotState.Planted, plot.State);
        Assert.Equal(4, plot.Crop!.Progress); // 8 growth days − 4 regrow days
        Assert.Equal(2, TestContent.Strawberry.StageFor(plot.Crop.Progress));
        Assert.Equal((0, 0, 0, false), (plot.Crop.CareDays, plot.Crop.CareSum, plot.Crop.DrySpells, plot.Crop.Nibbled));
        Assert.Null(plot.Crop.RolledYield);
        Assert.False(plot.IsReady(Content));
    }

    [Fact]
    public void Harvest_UsesUpTheCompostBonus()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        plot.RichBonus = true;

        PlotService.CompleteHarvest(plot, Content);

        Assert.False(plot.RichBonus);
    }

    [Fact]
    public void AfterHarvest_ThePlotCanBePlantedAgain()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        PlotService.CompleteHarvest(plot, Content);

        Assert.True(PlotService.Plant(plot, TestContent.Potato, Season.Spring, Content).Ok);
        Assert.Equal("potato", plot.Crop!.CropId);
    }

    [Fact]
    public void TheWholeLife_OvergrownToHarvestedAndBack()
    {
        var plot = Plots.Overgrown();

        Assert.True(PlotService.Clear(plot, Content).Ok);
        Assert.True(PlotService.Plant(plot, TestContent.Turnip, Season.Spring, Content).Ok);
        plot.Crop!.Progress = TestContent.Turnip.GrowthDays;
        Assert.True(plot.IsReady(Content));
        Assert.True(PlotService.CompleteHarvest(plot, Content).Result.Ok);

        Assert.Equal(PlotState.Empty, plot.State);
    }
}
