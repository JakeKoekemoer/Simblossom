using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Market;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Market;

/// <summary>P22.3: the crowd only asks for a kind of goods the player can sell at their point in the story.</summary>
public class MarketAvailabilityTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(Season season = Season.Spring)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(0),
        };
        state.Date = GameDate.Start.AddDays((int)season * GameDate.DaysPerSeason);
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        return state;
    }

    private static IReadOnlySet<MarketCategory> Categories(GameState state, params string[] otherSources) =>
        MarketAvailability.Categories(state, Content, chapter: 1, otherSources);

    [Fact]
    public void AnEarlyFarm_CanOnlySellVegetables()
    {
        Assert.Equal([MarketCategory.Vegetables], Categories(NewState()));
    }

    [Fact]
    public void Vegetables_AreAlwaysThere_EvenInSummerWithNoSeedsAtAll()
    {
        Assert.Contains(MarketCategory.Vegetables, Categories(NewState(Season.Summer)));
    }

    [Fact]
    public void HoldingASunflower_MakesFlowersPossible()
    {
        var state = NewState();
        state.Inventory.Storage.AddUpTo("sunflower", Quality.Standard, 1);

        Assert.Contains(MarketCategory.Flowers, Categories(state));
    }

    [Fact]
    public void SunflowerSeeds_OrAPlantedSunflower_MakeFlowersPossible()
    {
        var seeds = NewState();
        seeds.Inventory.Seeds["sunflower"] = 2;
        Assert.Contains(MarketCategory.Flowers, Categories(seeds));
    }

    [Fact]
    public void ARestockedStore_InSpring_SellsFruitAndFlowerSeeds()
    {
        var state = NewState();
        state.BuildingLevels[Buildings.Store] = 2;

        var categories = Categories(state);

        Assert.Contains(MarketCategory.Fruit, categories);
        Assert.Contains(MarketCategory.Flowers, categories);
        Assert.DoesNotContain(MarketCategory.Preserves, categories); // jam needs the kitchen
    }

    [Fact]
    public void TheKitchen_MakesPreserves_OnlyWhenItsIngredientsCanBeHad()
    {
        var kitchenOnly = NewState();
        kitchenOnly.BuildingLevels[Buildings.Farmhouse] = 4;
        Assert.Contains(MarketCategory.Preserves, Categories(kitchenOnly)); // pickles from carrots and turnips the store sells

        var winterNoKitchen = NewState(Season.Winter);
        Assert.DoesNotContain(MarketCategory.Preserves, Categories(winterNoKitchen));
    }

    [Fact]
    public void ARod_MakesFishPossible()
    {
        var state = NewState();
        Assert.DoesNotContain(MarketCategory.Fish, Categories(state));

        state.Tools.RodLevel = 1;
        Assert.Contains(MarketCategory.Fish, Categories(state));
    }

    [Fact]
    public void TheSupplierBoard_CountsAsASource()
    {
        Assert.Contains(MarketCategory.Flowers, Categories(NewState(), "neighbour_flowers"));
    }

    [Fact]
    public void ThePreference_IsOnlyEverOneThePlayerCanSell()
    {
        IReadOnlySet<MarketCategory> available = new HashSet<MarketCategory> { MarketCategory.Vegetables, MarketCategory.Fish };
        for (ulong seed = 0; seed < 1000; seed++)
            Assert.Contains(MarketSimulator.RollPreference(Pcg32.Seeded(seed, 1), Content.Market, available), available);
    }

    [Fact]
    public void ThePreference_WithOnlyVegetables_IsVegetables_AndTakesExactlyOneDraw()
    {
        var rng = Pcg32.Seeded(5, 5);
        var copy = Pcg32.Seeded(5, 5);

        Assert.Equal(MarketCategory.Vegetables, MarketSimulator.RollPreference(rng, Content.Market, new HashSet<MarketCategory> { MarketCategory.Vegetables }));
        copy.NextInt(100);
        Assert.Equal(copy.NextInt(1000), rng.NextInt(1000));
    }

    [Fact]
    public void ThePreference_WithNothingAvailable_FallsBackToVegetables()
    {
        Assert.Equal(MarketCategory.Vegetables, MarketSimulator.RollPreference(Pcg32.Seeded(1, 1), Content.Market, new HashSet<MarketCategory>()));
    }

    [Fact]
    public void WithEveryCategoryAvailable_TheRollIsTheSameAsBefore()
    {
        var all = new HashSet<MarketCategory> { MarketCategory.Vegetables, MarketCategory.Fruit, MarketCategory.Flowers, MarketCategory.Preserves, MarketCategory.Fish };
        for (ulong seed = 0; seed < 200; seed++)
            Assert.Equal(MarketSimulator.RollPreference(Pcg32.Seeded(seed, 1), Content.Market), MarketSimulator.RollPreference(Pcg32.Seeded(seed, 1), Content.Market, all));
    }
}
