using System.Text;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Infrastructure.Tests.Content;

public class ContentLoaderTests
{
    /// <summary>The real files, with some replaced or removed.</summary>
    private sealed class PatchedSource(Dictionary<string, string?> patches) : IContentSource
    {
        private readonly DirectoryContentSource _real = DirectoryContentSource.ForRepo();

        public Stream? Open(string name)
        {
            if (patches.TryGetValue(name, out var text))
                return text is null ? null : new MemoryStream(Encoding.UTF8.GetBytes(text));
            return _real.Open(name);
        }
    }

    private static ContentException LoadBroken(string file, string? text) =>
        Assert.Throws<ContentException>(() => ContentLoader.Load(new PatchedSource(new() { [file] = text })));

    private static readonly GameContent Real = ContentLoader.Load(DirectoryContentSource.ForRepo());

    [Fact]
    public void TheRealContent_LoadsAndValidates()
    {
        Assert.Equal(10, Real.Crops.Count);
        Assert.Equal(5, Real.Fences.Count);
        Assert.Empty(ContentValidator.Validate(Real));
    }

    [Theory] // Appendix B3
    [InlineData("lettuce", 10, 4, 25, 2, 3, 12, 11, 14, 0)]
    [InlineData("potato", 12, 6, 20, 3, 5, 13, 10, 13, 0)]
    [InlineData("strawberry", 30, 8, 25, 2, 3, 28, 24, 32, 4)]
    [InlineData("sunflower", 24, 9, 20, 1, 2, 38, 32, 44, 0)]
    [InlineData("blueberry", 40, 11, 25, 2, 4, 32, 30, 40, 5)]
    [InlineData("turnip", 8, 5, 20, 2, 4, 11, 9, 12, 0)]
    [InlineData("carrot", 12, 6, 20, 2, 4, 15, 11, 15, 0)]
    [InlineData("tomato", 20, 10, 25, 2, 4, 18, 15, 21, 4)]
    [InlineData("pumpkin", 45, 13, 30, 1, 2, 60, 51, 69, 0)]
    [InlineData("corn", 18, 12, 25, 2, 4, 22, 19, 25, 0)]
    public void Crops_HaveTheNumbersOfTheSpec(string id, int seed, int days, int water, int yMin, int yMax, int basePrice, int wholesale, int market, int regrow)
    {
        var c = Real.Crop(id);

        Assert.Equal((seed, days, water, yMin, yMax, basePrice, wholesale, market, regrow),
            (c.SeedCost, c.GrowthDays, c.WaterPerDay, c.YieldMin, c.YieldMax, c.BasePrice, c.Wholesale, c.MarketBase, c.RegrowDays));
    }

    [Fact]
    public void Crops_HaveTheSeasonsAndSensitivitiesOfTheSpec()
    {
        Assert.Equal([Season.Spring, Season.Autumn], Real.Crop("lettuce").Seasons);
        Assert.Equal([Season.Spring, Season.Autumn, Season.Winter], Real.Crop("turnip").Seasons);
        Assert.Equal([Season.Summer], Real.Crop("tomato").Seasons);
        Assert.Equal([Season.Autumn], Real.Crop("pumpkin").Seasons);
        Assert.Equal(Sensitivity.High, Real.Crop("lettuce").Sensitivity);
        Assert.Equal(Sensitivity.Low, Real.Crop("potato").Sensitivity);
        Assert.Equal(Sensitivity.Medium, Real.Crop("strawberry").Sensitivity);
    }

    [Fact]
    public void WinterCrops_AreOnlyTurnipAndCarrot()
    {
        var winter = Real.Crops.Values.Where(c => c.InSeason(Season.Winter)).Select(c => c.Id).Order();

        Assert.Equal(["carrot", "turnip"], winter);
    }

    [Fact]
    public void RegrowingCrops_AreStrawberryBlueberryTomato()
    {
        Assert.Equal(["blueberry", "strawberry", "tomato"], Real.Crops.Values.Where(c => c.Regrows).Select(c => c.Id).Order());
    }

    [Fact]
    public void StoreLevelOne_SellsLettuceTurnipPotatoCarrotSeeds()
    {
        Assert.Equal(["carrot", "lettuce", "potato", "turnip"], Real.Crops.Values.Where(c => c.StoreLevel == 1).Select(c => c.Id).Order());
        Assert.Equal("Blueberry bush", Real.Crop("blueberry").SeedLabel);
        Assert.Equal("Lettuce seeds", Real.Crop("lettuce").SeedLabel);
    }

    [Fact]
    public void EveryCrop_HasAProduceItem_WithItsPrices()
    {
        foreach (var crop in Real.Crops.Values)
        {
            var item = Real.Item(crop.Id);
            Assert.Equal(ItemKind.Produce, item.Kind);
            Assert.Equal((crop.Wholesale, crop.MarketBase, crop.Category), (item.Wholesale, item.Market, item.Category));
            Assert.Equal($"produce/{crop.Id}", item.Asset);
        }
    }

    [Fact]
    public void Fences_HaveTheDesignCosts()
    {
        Assert.Equal([0, 15, 30, 50, 80], Real.Fences.Select(f => f.CostPerPlot));
        Assert.Equal(["Wild hedgerow", "Rail fence", "Picket fence", "Dry-stone wall", "Walled garden"], Real.Fences.Select(f => f.Name));
    }

    [Fact]
    public void Items_HaveTheSpecPrices()
    {
        Assert.Equal((9, 10), (Real.Item("egg").Wholesale, Real.Item("egg").Market));
        Assert.Equal((30, 36), (Real.Item("honey").Wholesale, Real.Item("honey").Market));
        Assert.Equal(15, Real.Item("compost").BuyPrice);
        Assert.Equal(20, Real.Item("fence_panel").BuyPrice);
        Assert.Equal((6, 8, 25, 30, 10), (Real.Item("timber").BuyPrice, Real.Item("stone").BuyPrice, Real.Item("paint").BuyPrice, Real.Item("iron").BuyPrice, Real.Item("wicker").BuyPrice));
        Assert.Equal(2, Real.Item("iron").StoreLevel);
        Assert.Equal(1, Real.Item("timber").StoreLevel);
    }

    [Fact]
    public void InventorySizes_AreTheDesigns()
    {
        Assert.Equal([40, 60, 80], Real.Inventory.SatchelSpaces);
        Assert.Equal([60, 120, 200, 320, 500], Real.Inventory.StorageSpaces);
        Assert.Equal((60, 20), (Real.Inventory.StorageShedBonus, Real.Inventory.HarvestCratesBonus));
    }

    [Fact]
    public void RulesFiles_CarryTheSpecNumbers()
    {
        Assert.Equal((100, 50, 25, 3, 15), (Real.Farming.Water.Full, Real.Farming.Water.Drain, Real.Farming.Water.DrainBehindFence, Real.Farming.Water.FenceDrainLevel, Real.Farming.Water.HotExtraDrain));
        Assert.Equal((700, 900, 50), (Real.Farming.Quality.FreshThreshold, Real.Farming.Quality.ExceptionalThreshold, Real.Farming.Quality.SensitivityShift));
        Assert.Equal((60, 8, 3, 10, 5, 85), (Real.Farming.Soil.NewPlot, Real.Farming.Soil.HarvestLoss, Real.Farming.Soil.RegrowLoss, Real.Farming.Soil.Minimum, Real.Farming.Soil.RotationBonus, Real.Farming.Soil.CompostFloor));
        Assert.Equal(4, Real.Farming.Nibbling.ChancePercent);
        Assert.Equal((100, 10), (Real.Stamina.BaseMax, Real.Stamina.MaxPerFarmhouseLevel)); // SB-34: the bench rate lives in bench.json levels
        Assert.Equal((100, 125, 160), (Real.Pricing.StandardPercent, Real.Pricing.FreshPercent, Real.Pricing.ExceptionalPercent));
        Assert.Equal((85, 100, 120), (Real.Pricing.LowPricePercent, Real.Pricing.FairPricePercent, Real.Pricing.HighPricePercent));
        Assert.Equal(new SeasonWeather(60, 25, 15, 35), Real.Weather.Seasons[Season.Summer]);
    }

    [Fact]
    public void MissingFile_IsNamed()
    {
        var e = LoadBroken("crops.json", null);

        Assert.Contains(e.Problems, p => p == "crops.json: the file is missing.");
    }

    [Fact]
    public void BadJson_NamesTheFileAndTheLine()
    {
        var e = LoadBroken("fences.json", "{\n  \"fences\": [\n    { \"level\": 1, \"name\": }\n  ]\n}");

        Assert.Contains(e.Problems, p => p.StartsWith("fences.json: not valid JSON", StringComparison.Ordinal) && p.Contains("line 3"));
    }

    [Fact]
    public void WrongType_NamesTheProperty()
    {
        var e = LoadBroken("stamina.json", "{ \"baseMax\": \"lots\" }");

        Assert.Contains(e.Problems, p => p.StartsWith("stamina.json: not valid JSON", StringComparison.Ordinal) && p.Contains("baseMax"));
    }

    [Fact]
    public void UnknownEnumValue_IsReported()
    {
        var e = LoadBroken("weather.json", "{ \"firstRainNotBeforeDay\": 3, \"seasons\": { \"Monsoon\": { \"sunny\": 50, \"cloudy\": 25, \"rain\": 25, \"hotShare\": 0 } } }");

        Assert.Contains(e.Problems, p => p.StartsWith("weather.json:", StringComparison.Ordinal));
    }

    [Fact]
    public void MissingSection_IsNamed()
    {
        var e = LoadBroken("items.json", "{ \"items\": [] }");

        Assert.Contains(e.Problems, p => p == "items.json: \"inventory\" is missing.");
    }

    [Fact]
    public void DuplicateIds_AreReported()
    {
        string crops = File.ReadAllText(Path.Combine(DirectoryContentSource.ForRepo().Folder, "crops.json")).Replace("\"id\": \"potato\"", "\"id\": \"lettuce\"");

        var e = LoadBroken("crops.json", crops);

        Assert.Contains(e.Problems, p => p == "crops.json: crop id 'lettuce' is used twice.");
    }

    [Fact]
    public void AnItemWithACropsId_IsReported()
    {
        string items = File.ReadAllText(Path.Combine(DirectoryContentSource.ForRepo().Folder, "items.json")).Replace("\"id\": \"egg\"", "\"id\": \"carrot\"");

        var e = LoadBroken("items.json", items);

        Assert.Contains(e.Problems, p => p.Contains("'carrot' has the same id as a crop"));
    }

    [Fact]
    public void ValidatorProblems_ComeThroughTheLoader_AllAtOnce()
    {
        string weather = "{ \"firstRainNotBeforeDay\": 3, \"seasons\": { \"Spring\": { \"sunny\": 50, \"cloudy\": 25, \"rain\": 20, \"hotShare\": 0 }, \"Summer\": { \"sunny\": 60, \"cloudy\": 25, \"rain\": 15, \"hotShare\": 35 }, \"Autumn\": { \"sunny\": 40, \"cloudy\": 30, \"rain\": 30, \"hotShare\": 0 } } }";

        var e = LoadBroken("weather.json", weather);

        Assert.Contains(e.Problems, p => p == "weather.json: Spring: sunny + cloudy + rain must add up to 100 (is 95).");
        Assert.Contains(e.Problems, p => p == "weather.json: season 'Winter' is missing.");
        Assert.Contains("weather.json: season 'Winter' is missing.", e.Message);
    }

    [Fact]
    public void Comments_AndTrailingCommas_AreAllowedInContentFiles()
    {
        string fences = "{ // five levels\n \"fences\": [\n { \"level\": 1, \"name\": \"A\", \"bonus\": \"-\", \"costPerPlot\": 0 },\n { \"level\": 2, \"name\": \"B\", \"bonus\": \"-\", \"costPerPlot\": 15 },\n { \"level\": 3, \"name\": \"C\", \"bonus\": \"-\", \"costPerPlot\": 30 },\n { \"level\": 4, \"name\": \"D\", \"bonus\": \"-\", \"costPerPlot\": 50 },\n { \"level\": 5, \"name\": \"E\", \"bonus\": \"-\", \"costPerPlot\": 80 },\n ] }";

        var content = ContentLoader.Load(new PatchedSource(new() { ["fences.json"] = fences }));

        Assert.Equal("E", content.Fence(5).Name);
    }
}
