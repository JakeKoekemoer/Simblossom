using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;

namespace Simblossom.Domain.Tests.Farming;

public class GrowthServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GrowthOutcome Night(Plot plot, Season season = Season.Spring, Pace pace = Pace.Relaxed, int fence = 1) =>
        GrowthService.Night(plot, Content, season, pace, fence);

    [Fact]
    public void Lettuce_GrowsOneStagePerWateredNight()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        for (int night = 1; night <= 3; night++)
        {
            plot.Water = 100;
            Assert.Equal(GrowthOutcome.Grew, Night(plot));
            Assert.Equal(night, plot.Crop!.Progress);
            Assert.Equal(night, TestContent.Lettuce.StageFor(plot.Crop.Progress));
        }

        plot.Water = 100;
        Assert.Equal(GrowthOutcome.BecameReady, Night(plot));
        Assert.True(plot.IsReady(Content));
    }

    [Fact]
    public void GrowthService_DoesNotDrainWater_ThatIsTheNextStep()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 100;

        Night(plot);

        Assert.Equal(100, plot.Water);
    }

    [Fact]
    public void DryNight_Classic_AddsDrySpell_RelaxedDoesNot()
    {
        var relaxed = Plots.Planted(TestContent.Lettuce);
        var classic = Plots.Planted(TestContent.Lettuce);

        Assert.Equal(GrowthOutcome.Dry, Night(relaxed, pace: Pace.Relaxed));
        Assert.Equal(GrowthOutcome.Dry, Night(classic, pace: Pace.Classic));

        Assert.Equal((0, 0), (relaxed.Crop!.Progress, relaxed.Crop.DrySpells));
        Assert.Equal((0, 1), (classic.Crop!.Progress, classic.Crop.DrySpells));
    }

    [Fact]
    public void DryNight_RecordsNoCareDay()
    {
        var plot = Plots.Planted(TestContent.Lettuce);

        Night(plot, pace: Pace.Classic);

        Assert.Equal((0, 0), (plot.Crop!.CareDays, plot.Crop.CareSum));
    }

    [Fact]
    public void WaterJustAtTheCropsNeed_CountsAsWatered()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 25;

        Assert.Equal(GrowthOutcome.Grew, Night(plot));
    }

    [Fact]
    public void OutOfSeasonOutdoors_Rests_NoGrowthNoQualityChange_EvenWhenWatered()
    {
        var plot = Plots.Planted(TestContent.Lettuce, Season.Summer);
        plot.Water = 100;

        var outcome = Night(plot, Season.Summer, Pace.Classic);

        Assert.Equal(GrowthOutcome.Resting, outcome);
        Assert.Equal((0, 0, 0, 0), (plot.Crop!.Progress, plot.Crop.CareDays, plot.Crop.CareSum, plot.Crop.DrySpells));
    }

    [Fact]
    public void OutOfSeasonAndDry_OnClassic_StillAddsNoDrySpell()
    {
        var plot = Plots.Planted(TestContent.Lettuce, Season.Summer);

        Night(plot, Season.Summer, Pace.Classic);

        Assert.Equal(0, plot.Crop!.DrySpells);
    }

    [Fact]
    public void ARestingCrop_PicksUpAgain_WhenItsSeasonReturns()
    {
        var plot = Plots.Planted(TestContent.Lettuce, Season.Spring);
        plot.Water = 100;
        Night(plot, Season.Spring);
        plot.Water = 100;
        Assert.Equal(GrowthOutcome.Resting, Night(plot, Season.Summer));

        plot.Water = 100;
        Assert.Equal(GrowthOutcome.Grew, Night(plot, Season.Autumn));
        Assert.Equal(2, plot.Crop!.Progress);
    }

    [Fact]
    public void IndoorBeds_GrowAnyCropInAnySeason()
    {
        var bed = Plots.Planted(TestContent.Tomato, Season.Winter, indoor: true);
        bed.Water = 100;

        Assert.Equal(GrowthOutcome.Grew, Night(bed, Season.Winter));
        Assert.Equal(1, bed.Crop!.Progress);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(5, 2)]
    public void ADryStoneWallOrBetter_GrowsADayFaster(int fenceLevel, int expectedProgress)
    {
        var plot = Plots.Planted(TestContent.Potato);
        plot.Water = 100;

        Night(plot, fence: fenceLevel);

        Assert.Equal(expectedProgress, plot.Crop!.Progress);
    }

    [Fact]
    public void TheFenceBonus_NeverGoesPastReady_AndCountsOneCareDay()
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Crop!.Progress = 3;
        plot.Water = 100;

        var outcome = Night(plot, fence: 4);

        Assert.Equal(GrowthOutcome.BecameReady, outcome);
        Assert.Equal(4, plot.Crop.Progress);
        Assert.Equal(1, plot.Crop.CareDays);
    }

    [Fact]
    public void TheFenceBonus_DoesNotApplyIndoors()
    {
        var bed = Plots.Planted(TestContent.Potato, indoor: true);
        bed.Water = 100;

        Night(bed, fence: 5);

        Assert.Equal(1, bed.Crop!.Progress);
    }

    [Fact]
    public void AReadyCrop_StaysReadyForever_WateredOrNot()
    {
        var plot = Plots.Ready(TestContent.Lettuce);

        for (int i = 0; i < 60; i++)
            Assert.Equal(GrowthOutcome.WaitingToBePicked, Night(plot, (Season)(i / 15 % 4), Pace.Classic));

        Assert.True(plot.IsReady(Content));
        Assert.Equal(0, plot.Crop!.DrySpells);
    }

    [Fact]
    public void CareSum_FollowsTheFormula_AtFertilitySixty()
    {
        var plot = Plots.Planted(TestContent.Lettuce); // new soil: fertility 60
        plot.Water = 100;

        Night(plot);

        // 0.5 + 0.3 × 0.60 + 0.2 = 0.88
        Assert.Equal(1, plot.Crop!.CareDays);
        Assert.Equal(880, plot.Crop.CareSum);
    }

    [Theory]
    [InlineData(0, 700)]
    [InlineData(100, 1000)]
    [InlineData(85, 955)]
    public void CareSum_RisesWithFertility(int fertility, int expected)
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Fertility = fertility;
        plot.Water = 100;

        Night(plot);

        Assert.Equal(expected, plot.Crop!.CareSum);
    }

    [Fact]
    public void Indoors_CountsAsInSeason_ForCare()
    {
        var bed = Plots.Planted(TestContent.Tomato, Season.Winter, indoor: true);
        bed.Water = 100;

        Night(bed, Season.Winter);

        Assert.Equal(880, bed.Crop!.CareSum);
    }

    [Fact]
    public void NothingPlanted_NothingHappens()
    {
        Assert.Equal(GrowthOutcome.NothingPlanted, Night(Plots.Cleared()));
        Assert.Equal(GrowthOutcome.NothingPlanted, Night(Plots.Overgrown()));
    }

    [Theory]
    [InlineData(Pace.Relaxed)]
    [InlineData(Pace.Classic)]
    public void MissedThirtyDays_NothingIsDestroyed(Pace pace)
    {
        // A lettuce planted on Spring 20 and then ignored for 30 nights, across the change into Summer.
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Water = 100;
        var date = new GameDate(1, Season.Spring, 20);
        Night(plot, date.Season, pace);
        WaterService.Drain(plot, Content, 1, false);

        for (int i = 0; i < 30; i++)
        {
            date = date.Next();
            Night(plot, date.Season, pace);
            WaterService.Drain(plot, Content, 1, false);
        }

        Assert.Equal(PlotState.Planted, plot.State);
        Assert.Equal("lettuce", plot.Crop!.CropId);
        Assert.True(plot.Crop.Progress >= 1);                  // what it had grown, it keeps
        Assert.Equal(Season.Summer, date.Season);
        Assert.Equal("Resting until Autumn", GrowthService.StageWords(plot, Content, date.Season));
        if (pace == Pace.Relaxed) Assert.Equal(0, plot.Crop.DrySpells);
    }

    [Fact]
    public void MissedThirtyDays_AReadyCropIsStillReady()
    {
        var plot = Plots.Ready(TestContent.Pumpkin);
        var date = new GameDate(1, Season.Autumn, 25);

        for (int i = 0; i < 30; i++)
        {
            date = date.Next();
            Night(plot, date.Season, Pace.Classic);
            WaterService.Drain(plot, Content, 1, false);
        }

        Assert.True(plot.IsReady(Content));
        Assert.Equal("Ready to pick", GrowthService.StageWords(plot, Content, date.Season));
    }

    [Theory]
    [InlineData(0, "Just planted")]
    [InlineData(1, "Sprouting")]
    [InlineData(2, "Growing")]
    [InlineData(3, "Nearly ready")]
    [InlineData(4, "Ready to pick")]
    public void StageWords_ForLettuce(int progress, string words)
    {
        var plot = Plots.Planted(TestContent.Lettuce);
        plot.Crop!.Progress = progress;

        Assert.Equal(words, GrowthService.StageWords(plot, Content, Season.Spring));
    }

    [Theory]
    [InlineData(0, 1, 6)]
    [InlineData(2, 1, 4)]
    [InlineData(0, 4, 3)]
    [InlineData(5, 4, 1)]
    [InlineData(6, 1, 0)]
    public void NightsLeft_ForPotato(int progress, int fenceLevel, int expected)
    {
        var plot = Plots.Planted(TestContent.Potato);
        plot.Crop!.Progress = progress;

        Assert.Equal(expected, GrowthService.NightsLeft(plot, Content, fenceLevel));
    }

    [Fact]
    public void FullLettuceRun_WateredEveryOtherDay_TakesFourNights()
    {
        // Water lasts two nights (100 → 50 → 0), so watering on nights 1 and 3 is enough for a 4-day lettuce.
        var plot = Plots.Planted(TestContent.Lettuce);
        int nights = 0;
        while (!plot.IsReady(Content) && nights < 20)
        {
            if (nights % 2 == 0) WaterService.Water(plot, Content);
            Night(plot);
            WaterService.Drain(plot, Content, 1, false);
            nights++;
        }

        Assert.Equal(4, nights);
    }
}
