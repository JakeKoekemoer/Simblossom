using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Farming;

public class SoilServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Theory]
    [InlineData(0, "Poor")]
    [InlineData(29, "Poor")]
    [InlineData(30, "Fair")]
    [InlineData(49, "Fair")]
    [InlineData(50, "Good")]
    [InlineData(60, "Good")]
    [InlineData(84, "Good")]
    [InlineData(85, "Rich")]
    [InlineData(100, "Rich")]
    public void Labels_AreWords(int fertility, string label)
    {
        Assert.Equal(label, SoilService.Label(fertility, Content));
    }

    [Fact]
    public void Harvest_OfANormalCrop_CostsEightFertility()
    {
        var plot = Plots.Ready(TestContent.Lettuce);

        PlotService.CompleteHarvest(plot, Content);

        Assert.Equal(52, plot.Fertility);
    }

    [Fact]
    public void Harvest_OfARegrowingCrop_CostsThree()
    {
        var plot = Plots.Ready(TestContent.Strawberry);

        PlotService.CompleteHarvest(plot, Content);

        Assert.Equal(57, plot.Fertility);
    }

    [Fact]
    public void Fertility_NeverDropsBelowTen()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        plot.Fertility = 12;

        PlotService.CompleteHarvest(plot, Content);

        Assert.Equal(10, plot.Fertility);
    }

    [Fact]
    public void Rotation_PlantingADifferentCrop_AddsFive()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        PlotService.CompleteHarvest(plot, Content); // 52

        PlotService.Plant(plot, TestContent.Potato, Season.Spring, Content);

        Assert.Equal(57, plot.Fertility);
    }

    [Fact]
    public void Rotation_PlantingTheSameCropAgain_AddsNothing()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        PlotService.CompleteHarvest(plot, Content);

        PlotService.Plant(plot, TestContent.Lettuce, Season.Spring, Content);

        Assert.Equal(52, plot.Fertility);
    }

    [Fact]
    public void Rotation_OnFreshSoil_AddsNothing_AndNeverPassesAHundred()
    {
        var fresh = Plots.Cleared();
        PlotService.Plant(fresh, TestContent.Lettuce, Season.Spring, Content);
        Assert.Equal(60, fresh.Fertility);

        var rich = Plots.Cleared();
        rich.Fertility = 98;
        rich.LastHarvestedCrop = "potato";
        PlotService.Plant(rich, TestContent.Lettuce, Season.Spring, Content);
        Assert.Equal(100, rich.Fertility);
    }

    [Fact]
    public void Compost_MakesTheSoilRich_AndPromisesOneMore()
    {
        var plot = Plots.Planted(TestContent.Strawberry);

        var result = SoilService.Compost(plot, Content);

        Assert.True(result.Ok);
        Assert.Equal(85, plot.Fertility);
        Assert.Equal("Rich", SoilService.Label(plot.Fertility, Content));
        Assert.True(plot.RichBonus);
    }

    [Fact]
    public void Compost_NeverLowersAlreadyBetterSoil()
    {
        var plot = Plots.Cleared();
        plot.Fertility = 95;

        SoilService.Compost(plot, Content);

        Assert.Equal(95, plot.Fertility);
        Assert.True(plot.RichBonus);
    }

    [Fact]
    public void Compost_OnRichSoilWithTheBonusPending_IsRefused()
    {
        var plot = Plots.Cleared();
        SoilService.Compost(plot, Content);

        var again = SoilService.Compost(plot, Content);

        Assert.False(again.Ok);
        Assert.Equal("This soil is already rich and waiting for its next harvest.", again.Reason);
    }

    [Fact]
    public void Compost_WorksAgain_AfterTheBonusWasHarvested()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        SoilService.Compost(plot, Content);
        PlotService.CompleteHarvest(plot, Content);

        Assert.True(SoilService.Compost(plot, Content).Ok);
    }

    [Fact]
    public void Compost_OnWeeds_IsRefused()
    {
        Assert.False(SoilService.Compost(Plots.Overgrown(), Content).Ok);
    }

    [Fact]
    public void PoorSoil_NeverBlocksPlanting()
    {
        var plot = Plots.Cleared();
        plot.Fertility = 10;

        Assert.True(PlotService.Plant(plot, TestContent.Lettuce, Season.Spring, Content).Ok);
    }
}

public class QualityServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static CropInstance Cared(string cropId, int careDays, int scorePerDay, int drySpells = 0) =>
        new() { CropId = cropId, CareDays = careDays, CareSum = careDays * scorePerDay, DrySpells = drySpells };

    private static Quality Evaluate(CropInstance crop, Pace pace = Pace.Relaxed, int fence = 1, bool indoor = false) =>
        QualityService.Evaluate(crop, Content, pace, fence, indoor);

    [Theory] // strawberry: Medium sensitivity, thresholds 0.70 and 0.90
    [InlineData(699, Quality.Standard)]
    [InlineData(700, Quality.Fresh)]
    [InlineData(899, Quality.Fresh)]
    [InlineData(900, Quality.Exceptional)]
    [InlineData(1000, Quality.Exceptional)]
    public void Thresholds_ForAMediumCrop(int score, Quality expected)
    {
        Assert.Equal(expected, Evaluate(Cared("strawberry", 8, score)));
    }

    [Theory] // lettuce: High sensitivity, thresholds +0.05
    [InlineData(749, Quality.Standard)]
    [InlineData(750, Quality.Fresh)]
    [InlineData(949, Quality.Fresh)]
    [InlineData(950, Quality.Exceptional)]
    public void Thresholds_ShiftUp_ForASensitiveCrop(int score, Quality expected)
    {
        Assert.Equal(expected, Evaluate(Cared("lettuce", 4, score)));
    }

    [Theory] // potato: Low sensitivity, thresholds −0.05
    [InlineData(649, Quality.Standard)]
    [InlineData(650, Quality.Fresh)]
    [InlineData(849, Quality.Fresh)]
    [InlineData(850, Quality.Exceptional)]
    public void Thresholds_ShiftDown_ForAHardyCrop(int score, Quality expected)
    {
        Assert.Equal(expected, Evaluate(Cared("potato", 6, score)));
    }

    [Fact]
    public void Score_IsTheAverageCarePerWateredNight()
    {
        var crop = new CropInstance { CropId = "strawberry", CareDays = 4, CareSum = 880 + 880 + 955 + 955 };

        Assert.Equal(917, QualityService.Score(crop, Content, Pace.Relaxed, 1, false));
    }

    [Fact]
    public void NewSoil_WateredEveryNight_GivesFreshLettuce()
    {
        // Fertility 60 → 0.88 a night: Fresh for lettuce (needs 0.75), not Exceptional (0.95).
        var plot = Plots.Planted(TestContent.Lettuce);
        for (int i = 0; i < 4; i++)
        {
            plot.Water = 100;
            GrowthService.Night(plot, Content, Season.Spring, Pace.Relaxed, 1);
        }

        Assert.Equal(Quality.Fresh, Evaluate(plot.Crop!));
    }

    [Fact]
    public void CompostedSoil_GivesExceptionalLettuce()
    {
        // Fertility 85 → 0.955 a night: Exceptional even for sensitive lettuce.
        var plot = Plots.Planted(TestContent.Lettuce);
        SoilService.Compost(plot, Content);
        for (int i = 0; i < 4; i++)
        {
            plot.Water = 100;
            GrowthService.Night(plot, Content, Season.Spring, Pace.Relaxed, 1);
        }

        Assert.Equal(Quality.Exceptional, Evaluate(plot.Crop!));
    }

    [Fact]
    public void DrySpells_CostQuality_OnClassicOnly()
    {
        var crop = Cared("strawberry", 8, 920, drySpells: 1); // 0.92 − 0.05 = 0.87

        Assert.Equal(Quality.Exceptional, Evaluate(crop, Pace.Relaxed));
        Assert.Equal(Quality.Fresh, Evaluate(crop, Pace.Classic));
    }

    [Fact]
    public void ManyDrySpells_CanDropToStandard_ButNeverBelow()
    {
        var crop = Cared("strawberry", 8, 920, drySpells: 30);

        Assert.Equal(Quality.Standard, Evaluate(crop, Pace.Classic));
    }

    [Theory]
    [InlineData(4, Quality.Fresh)]
    [InlineData(5, Quality.Exceptional)]
    public void AWalledGarden_AddsATenthToTheScore(int fenceLevel, Quality expected)
    {
        var crop = Cared("strawberry", 8, 820); // 0.82, or 0.92 in a walled garden

        Assert.Equal(expected, Evaluate(crop, fence: fenceLevel));
    }

    [Fact]
    public void TheWalledGardenBonus_DoesNotApplyIndoors()
    {
        var crop = Cared("strawberry", 8, 820);

        Assert.Equal(Quality.Fresh, Evaluate(crop, fence: 5, indoor: true));
    }

    [Fact]
    public void ACropWithNoCareDays_IsStandard()
    {
        Assert.Equal(Quality.Standard, Evaluate(new CropInstance { CropId = "lettuce" }));
    }

    [Fact]
    public void Quality_IsAWordAndAnIcon()
    {
        Assert.Equal("Fresh", QualityService.Words(Quality.Fresh));
        Assert.Equal("ui/icons/exceptional", QualityService.IconKey(Quality.Exceptional));
    }

    [Fact]
    public void Quality_HasNoRandomness()
    {
        var crop = Cared("strawberry", 8, 880);

        var results = Enumerable.Range(0, 20).Select(_ => Evaluate(crop)).Distinct();

        Assert.Single(results);
    }
}

public class YieldServiceTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static readonly YieldModifiers None = default;

    [Fact]
    public void Roll_StaysInsideTheCropsRange_AndCoversIt()
    {
        var rng = Pcg32.Seeded(1, 1);
        var seen = new HashSet<int>();

        for (int i = 0; i < 300; i++) seen.Add(YieldService.Roll(TestContent.Potato, None, Content, rng));

        Assert.Equal([3, 4, 5], seen.Order());
    }

    [Fact]
    public void Roll_IsDeterministic_ForTheSameStreamState()
    {
        var a = Pcg32.Seeded(42, 7);
        var b = Pcg32.Seeded(42, 7);

        for (int i = 0; i < 50; i++)
            Assert.Equal(YieldService.Roll(TestContent.Potato, None, Content, a), YieldService.Roll(TestContent.Potato, None, Content, b));
    }

    [Fact]
    public void EachBonus_AddsOne()
    {
        var lettuce = TestContent.Lettuce; // 2–3

        Assert.Equal((2, 3), YieldService.Range(lettuce, None, Content));
        Assert.Equal((3, 4), YieldService.Range(lettuce, None with { RichBonus = true }, Content));
        Assert.Equal((3, 4), YieldService.Range(lettuce, None with { WalledGarden = true }, Content));
        Assert.Equal((3, 4), YieldService.Range(lettuce, None with { Beehive = true }, Content));
        Assert.Equal((3, 4), YieldService.Range(lettuce, None with { GreenhouseBonus = true }, Content));
        Assert.Equal((6, 7), YieldService.Range(lettuce, new YieldModifiers(true, true, true, true, false, false), Content));
    }

    [Fact]
    public void NibblingAndPoorSoil_EachTakeOne_ButNeverBelowOne()
    {
        var sunflower = Content.Crop("sunflower"); // 1–2

        Assert.Equal((1, 1), YieldService.Range(sunflower, None with { Nibbled = true }, Content));
        Assert.Equal((1, 1), YieldService.Range(sunflower, None with { Nibbled = true, PoorSoil = true }, Content));

        var rng = Pcg32.Seeded(3, 3);
        for (int i = 0; i < 100; i++)
            Assert.Equal(1, YieldService.Roll(sunflower, None with { Nibbled = true, PoorSoil = true }, Content, rng));
    }

    [Fact]
    public void ModifiersFor_ReadsThePlot()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        plot.RichBonus = true;
        plot.Crop!.Nibbled = true;
        plot.Fertility = 20;

        var mods = YieldService.ModifiersFor(plot, Content, fenceLevel: 5, nearBeehive: true, greenhouseBonus: true);

        Assert.Equal(new YieldModifiers(RichBonus: true, WalledGarden: true, Beehive: true, GreenhouseBonus: false, Nibbled: true, PoorSoil: true), mods);
    }

    [Fact]
    public void ModifiersFor_AnIndoorBed_GetsTheGreenhouseBonus_NotTheOutdoorOnes()
    {
        var bed = Plots.Ready(TestContent.Tomato, indoor: true);

        var mods = YieldService.ModifiersFor(bed, Content, fenceLevel: 5, nearBeehive: true, greenhouseBonus: true);

        Assert.Equal(new YieldModifiers(false, false, false, true, false, false), mods);
    }

    [Fact]
    public void Words_FollowTheDesign()
    {
        Assert.Equal("Yields 2–3 · about 12 coins each", YieldService.Words(TestContent.Lettuce, None, Content));
        Assert.Equal("Yields 1 · about 38 coins each", YieldService.Words(Content.Crop("sunflower"), None with { Nibbled = true }, Content));
    }
}

public class NibbleServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static int NibbledOutOf(int n, Pace pace, int fence, bool indoor = false)
    {
        var rng = Pcg32.Seeded(2026, 4);
        int nibbled = 0;
        for (int i = 0; i < n; i++)
        {
            var plot = Plots.Planted(TestContent.Lettuce, indoor: indoor);
            if (NibbleService.Night(plot, Content, pace, fence, rng)) nibbled++;
        }
        return nibbled;
    }

    [Fact]
    public void Classic_BehindTheHedgerow_AboutFourInAHundred()
    {
        Assert.InRange(NibbledOutOf(20_000, Pace.Classic, 1), 700, 900);
    }

    [Fact]
    public void Relaxed_NeverNibbles()
    {
        Assert.Equal(0, NibbledOutOf(5_000, Pace.Relaxed, 1));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void ARailFenceOrBetter_KeepsRabbitsOut(int fenceLevel)
    {
        Assert.Equal(0, NibbledOutOf(5_000, Pace.Classic, fenceLevel));
    }

    [Fact]
    public void IndoorBeds_AreNeverNibbled()
    {
        Assert.Equal(0, NibbledOutOf(5_000, Pace.Classic, 1, indoor: true));
    }

    [Fact]
    public void ACrop_IsNibbledAtMostOnce_AndNoRollIsUsedAfterwards()
    {
        var rng = Pcg32.Seeded(5, 5);
        var plot = Plots.Planted(TestContent.Lettuce);
        while (!NibbleService.Night(plot, Content, Pace.Classic, 1, rng)) { }
        var state = rng.State;

        for (int i = 0; i < 100; i++) Assert.False(NibbleService.Night(plot, Content, Pace.Classic, 1, rng));

        Assert.True(plot.Crop!.Nibbled);
        Assert.Equal(state, rng.State);
    }

    [Fact]
    public void EmptyPlots_UseNoRoll()
    {
        var rng = Pcg32.Seeded(5, 5);
        var state = rng.State;

        NibbleService.Night(Plots.Cleared(), Content, Pace.Classic, 1, rng);
        NibbleService.Night(Plots.Overgrown(), Content, Pace.Classic, 1, rng);

        Assert.Equal(state, rng.State);
    }

    [Fact]
    public void ReadyCrops_CanStillBeNibbled()
    {
        var rng = Pcg32.Seeded(8, 1);
        var plot = Plots.Ready(TestContent.Lettuce);
        bool nibbled = false;

        for (int i = 0; i < 2000 && !nibbled; i++) nibbled = NibbleService.Night(plot, Content, Pace.Classic, 1, rng);

        Assert.True(nibbled);
        Assert.True(plot.IsReady(Content)); // still there, just one less at harvest
    }
}

public class HarvestServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void Prepare_OnAReadyPlot_OffersItemQualityAndQuantity_AndChangesNothingElse()
    {
        var plot = Plots.Ready(TestContent.Lettuce);
        plot.Crop!.CareDays = 4;
        plot.Crop.CareSum = 4 * 880;

        var offer = HarvestService.Prepare(plot, Content, Pace.Relaxed, 1, Pcg32.Seeded(1, 1));

        Assert.True(offer.Result.Ok);
        Assert.Equal("lettuce", offer.ItemId);
        Assert.Equal(Quality.Fresh, offer.Quality);
        Assert.InRange(offer.Quantity, 2, 3);
        Assert.Equal(PlotState.Planted, plot.State); // the plot only changes on CompleteHarvest
        Assert.True(plot.IsReady(Content));
    }

    [Fact]
    public void Prepare_Twice_GivesTheSameQuantity_SoARefusedHarvestCannotBeRerolled()
    {
        var rng = Pcg32.Seeded(9, 9);
        var plot = Plots.Ready(TestContent.Potato);

        int first = HarvestService.Prepare(plot, Content, Pace.Relaxed, 1, rng).Quantity;
        var stateAfterFirst = rng.State;

        for (int i = 0; i < 20; i++) Assert.Equal(first, HarvestService.Prepare(plot, Content, Pace.Relaxed, 1, rng).Quantity);
        Assert.Equal(stateAfterFirst, rng.State);
    }

    [Fact]
    public void Prepare_BeforeReady_IsRefused()
    {
        var offer = HarvestService.Prepare(Plots.Planted(TestContent.Lettuce), Content, Pace.Relaxed, 1, Pcg32.Seeded(1, 1));

        Assert.False(offer.Result.Ok);
        Assert.Equal("It isn't ready to pick yet.", offer.Result.Reason);
    }

    [Fact]
    public void Prepare_OnEmptySoil_IsRefused()
    {
        var offer = HarvestService.Prepare(Plots.Cleared(), Content, Pace.Relaxed, 1, Pcg32.Seeded(1, 1));

        Assert.False(offer.Result.Ok);
        Assert.Equal("Nothing is planted here.", offer.Result.Reason);
    }

    [Fact]
    public void Compost_GivesOneMoreAtTheNextHarvest_Once()
    {
        var a = Plots.Ready(TestContent.Strawberry);
        var b = Plots.Ready(TestContent.Strawberry);
        SoilService.Compost(b, Content);

        int plain = HarvestService.Prepare(a, Content, Pace.Relaxed, 1, Pcg32.Seeded(4, 4)).Quantity;
        int composted = HarvestService.Prepare(b, Content, Pace.Relaxed, 1, Pcg32.Seeded(4, 4)).Quantity;
        Assert.Equal(plain + 1, composted);

        // After the harvest the bonus is used up: the regrown strawberries are back to the plain range.
        PlotService.CompleteHarvest(b, Content);
        b.Crop!.Progress = TestContent.Strawberry.GrowthDays;
        Assert.InRange(HarvestService.Prepare(b, Content, Pace.Relaxed, 1, Pcg32.Seeded(4, 4)).Quantity, 2, 3);
    }

    [Fact]
    public void ANibbleAfterTheRoll_MakesANewRoll()
    {
        var plot = Plots.Ready(Content.Crop("corn")); // 2–4
        HarvestService.Prepare(plot, Content, Pace.Classic, 1, Pcg32.Seeded(1, 1));
        Assert.NotNull(plot.Crop!.RolledYield);

        var rng = Pcg32.Seeded(8, 1);
        while (!NibbleService.Night(plot, Content, Pace.Classic, 1, rng)) { }

        Assert.Null(plot.Crop.RolledYield);
        Assert.InRange(HarvestService.Prepare(plot, Content, Pace.Classic, 1, Pcg32.Seeded(1, 1)).Quantity, 1, 3);
    }

    [Fact]
    public void PlantToHarvest_EndToEnd()
    {
        var plot = Plots.Overgrown();
        var rng = Pcg32.Seeded(2026, 1);
        PlotService.Clear(plot, Content);
        PlotService.Plant(plot, TestContent.Turnip, Season.Spring, Content);

        int nights = 0;
        while (!plot.IsReady(Content))
        {
            WaterService.Water(plot, Content);
            GrowthService.Night(plot, Content, Season.Spring, Pace.Classic, 1);
            WaterService.Drain(plot, Content, 1, false);
            nights++;
        }
        var offer = HarvestService.Prepare(plot, Content, Pace.Classic, 1, rng);
        var done = PlotService.CompleteHarvest(plot, Content);

        Assert.Equal(5, nights);
        Assert.Equal("turnip", offer.ItemId);
        Assert.Equal(Quality.Exceptional, offer.Quality); // hardy turnip at 0.88 beats its 0.85 threshold
        Assert.InRange(offer.Quantity, 2, 4);
        Assert.True(done.Result.Ok);
        Assert.Equal(1, done.CropScraps);
        Assert.Equal(PlotState.Empty, plot.State);
        Assert.Equal(52, plot.Fertility);
    }
}
