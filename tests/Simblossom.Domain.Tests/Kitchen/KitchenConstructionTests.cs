using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Kitchen;

/// <summary>Kitchen Lv3 to Lv5 are built like any upgrade (SPEC 23.5, Appendix B24).</summary>
public class KitchenConstructionTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState Rich(int farmhouse = 1)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(100_000),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels[Buildings.Farmhouse] = farmhouse;
        foreach (string m in new[] { "stone", "iron", "timber", "paint" }) state.Inventory.Storage.AddUpTo(m, Quality.Standard, 200);
        return state;
    }

    private static void BuildAndSleep(GameState s)
    {
        Assert.True(ConstructionService.Book(s, Content, Buildings.Kitchen, 1).Ok);
        ConstructionService.Night(s, Content);
        ConstructionService.Night(s, Content);
    }

    [Fact]
    public void TheKitchen_HasFiveNamedLevels_AndTheirPrices()
    {
        var kitchen = Content.Buildings[Buildings.Kitchen];

        Assert.Equal(["Hearth", "Pantry", "Oven", "Smokehouse", "Chef's range"], kitchen.Levels.Select(l => l.Name));
        Assert.Equal([0, 0, 1200, 2500, 4500], kitchen.Levels.Select(l => l.Coins));
        Assert.Equal(20, kitchen.Levels[2].Needs["stone"]);
        Assert.Equal(4, kitchen.Levels[2].Needs["iron"]);
        Assert.Equal(6, kitchen.Levels[4].Needs["paint"]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void TheOven_CanBeBoughtWithOrWithoutThePantry(int farmhouse)
    {
        var s = Rich(farmhouse);

        Assert.Equal(3, ConstructionService.NextLevel(s, Content, Buildings.Kitchen));
        BuildAndSleep(s);

        Assert.Equal(3, KitchenService.Level(s, Content));
        Assert.Equal(100_000 - 1200, s.Wallet.Coins);
    }

    [Fact]
    public void TheLevelsComeInOrder_AndStopAtFive()
    {
        var s = Rich();

        BuildAndSleep(s);
        BuildAndSleep(s);
        Assert.Equal(4, KitchenService.Level(s, Content));
        BuildAndSleep(s);
        Assert.Equal(5, KitchenService.Level(s, Content));

        Assert.Equal(ConstructionService.BestLevel, ConstructionService.Book(s, Content, Buildings.Kitchen, 1).Reason);
    }

    [Fact]
    public void ItTakesTwoNights_OrOneWithTheBuildersYard()
    {
        var s = Rich();
        s.BuildingLevels[Buildings.Workshop] = 5;

        ConstructionService.Book(s, Content, Buildings.Kitchen, 1);
        ConstructionService.Night(s, Content);

        Assert.Equal(3, KitchenService.Level(s, Content));
    }
}
