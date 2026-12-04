using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;

namespace Simblossom.Domain.Tests.Content;

public class ContentValidatorTests
{
    private static readonly GameContent Real = TestContent.Real;

    private static GameContent WithCrop(CropDef crop)
    {
        var crops = new Dictionary<string, CropDef>(Real.Crops) { [crop.Id] = crop };
        var items = new Dictionary<string, ItemDef>(Real.Items) { [crop.Id] = GameContent.ProduceItem(crop) };
        return Real with { Crops = crops, Items = items };
    }

    private static void AssertError(GameContent content, string expectedFragment)
    {
        var errors = ContentValidator.Validate(content);
        Assert.True(errors.Any(e => e.Contains(expectedFragment, StringComparison.Ordinal)),
            $"Expected an error containing \"{expectedFragment}\" but got:\n" + string.Join("\n", errors));
    }

    [Fact]
    public void RealContent_HasNoErrors()
    {
        Assert.Empty(ContentValidator.Validate(Real));
    }

    [Fact]
    public void Crop_WithNoSeasons_IsRejected()
    {
        AssertError(WithCrop(TestContent.Lettuce with { Seasons = [] }), "crop 'lettuce': it has no seasons");
    }

    [Fact]
    public void Crop_WithYieldMaxBelowMin_IsRejected()
    {
        AssertError(WithCrop(TestContent.Lettuce with { YieldMin = 4, YieldMax = 3 }), "crop 'lettuce': yieldMax (3) is below yieldMin (4)");
    }

    [Fact]
    public void Crop_WithZeroGrowthDays_IsRejected()
    {
        AssertError(WithCrop(TestContent.Lettuce with { GrowthDays = 0 }), "crop 'lettuce': growthDays must be above 0");
    }

    [Fact]
    public void Crop_ThatRegrowsSlowerThanItGrows_IsRejected()
    {
        AssertError(WithCrop(TestContent.Strawberry with { RegrowDays = 8 }), "crop 'strawberry': regrowDays (8) must be below growthDays (8)");
    }

    [Fact]
    public void Crop_WhoseWholesaleBeatsTheMarket_IsRejected()
    {
        AssertError(WithCrop(TestContent.Lettuce with { Wholesale = 20 }), "wholesale (20) is above marketBase (14)");
    }

    [Fact]
    public void Crop_WithABadId_IsRejected()
    {
        var bad = TestContent.Lettuce with { Id = "Ice Lettuce" };
        AssertError(WithCrop(bad), "id 'Ice Lettuce' may only use lower-case letters, digits and '_'");
    }

    [Fact]
    public void Crop_WithoutACategory_IsRejected()
    {
        AssertError(WithCrop(TestContent.Lettuce with { Category = MarketCategory.None }), "crop 'lettuce': category is missing");
    }

    [Fact]
    public void Crop_WithoutAProduceItem_IsRejected()
    {
        var items = new Dictionary<string, ItemDef>(Real.Items);
        items.Remove("corn");

        AssertError(Real with { Items = items }, "crop 'corn' has no produce item");
    }

    [Fact]
    public void Fences_MustBeFiveLevelsInOrder()
    {
        AssertError(Real with { Fences = Real.Fences.Take(4).ToList() }, "exactly 5 fence levels (found 4)");
        AssertError(Real with { Fences = Real.Fences.Reverse().ToList() }, "levels must run 1, 2, 3");
    }

    [Fact]
    public void Fences_CannotGetCheaperAsTheyImprove()
    {
        var fences = Real.Fences.ToList();
        fences[3] = fences[3] with { CostPerPlot = 5 };

        AssertError(Real with { Fences = fences }, "level 4 costs less per plot than level 3");
    }

    [Fact]
    public void Weather_MustAddUpToAHundred()
    {
        var seasons = new Dictionary<Season, SeasonWeather>(Real.Weather.Seasons) { [Season.Autumn] = new(40, 30, 40, 0) };

        AssertError(Real with { Weather = Real.Weather with { Seasons = seasons } }, "Autumn: sunny + cloudy + rain must add up to 100 (is 110)");
    }

    [Fact]
    public void Weather_NeedsEverySeason()
    {
        var seasons = new Dictionary<Season, SeasonWeather>(Real.Weather.Seasons);
        seasons.Remove(Season.Winter);

        AssertError(Real with { Weather = Real.Weather with { Seasons = seasons } }, "season 'Winter' is missing");
    }

    [Fact]
    public void QualityThresholds_MustRise()
    {
        var quality = Real.Farming.Quality with { FreshThreshold = 950 };

        AssertError(Real with { Farming = Real.Farming with { Quality = quality } }, "quality.freshThreshold (950) must be below quality.exceptionalThreshold (900)");
    }

    [Fact]
    public void CareParts_MustAddUpToOne()
    {
        var quality = Real.Farming.Quality with { CareBase = 600 };

        AssertError(Real with { Farming = Real.Farming with { Quality = quality } }, "must add up to 1000");
    }

    [Fact]
    public void Compost_MustReachRich()
    {
        var soil = Real.Farming.Soil with { CompostFloor = 70 };

        AssertError(Real with { Farming = Real.Farming with { Soil = soil } }, "soil.compostFloor (70) must reach Rich");
    }

    [Fact]
    public void AStaminaCost_LargerThanTheWholeBar_IsRejected()
    {
        AssertError(Real with { Stamina = Real.Stamina with { ClearDebris = 500 } }, "a cost is larger than baseMax (100)");
    }

    [Fact]
    public void PriceSettings_MustRise()
    {
        AssertError(Real with { Pricing = Real.Pricing with { HighPricePercent = 90 } }, "price settings must rise: low < fair < high");
    }

    [Fact]
    public void StorageSizes_MustRise()
    {
        AssertError(Real with { Inventory = Real.Inventory with { StorageSpaces = [60, 120, 100] } }, "inventory.storageSpaces must rise");
    }

    [Fact]
    public void AnItemTheStoreSells_CannotBeSoldBackForAsMuch()
    {
        var items = new Dictionary<string, ItemDef>(Real.Items) { ["compost"] = Real.Item("compost") with { Wholesale = 15, Market = 15 } };

        AssertError(Real with { Items = items }, "the store would buy it back for 15");
    }

    [Fact]
    public void EveryProblem_IsListed_NotJustTheFirst()
    {
        var content = WithCrop(TestContent.Lettuce with { Seasons = [], GrowthDays = 0, SeedCost = 0 });

        Assert.True(ContentValidator.Validate(content).Count >= 3);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(9, 4)]
    public void LettuceStage_FollowsProgress(int progress, int stage)
    {
        // 4 growth days: one picture stage per day, ready (stage 4) at day 4.
        Assert.Equal(stage, TestContent.Lettuce.StageFor(progress));
    }

    [Fact]
    public void StrawberryRegrow_RestartsAtStageTwo()
    {
        var s = TestContent.Strawberry;

        // After harvest progress = growthDays - regrowDays = 4 of 8 → stage 2, as in the design.
        Assert.Equal(2, s.StageFor(s.GrowthDays - s.RegrowDays));
    }
}
