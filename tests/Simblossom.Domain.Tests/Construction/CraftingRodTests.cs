using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Construction;

/// <summary>SB-14: the Mended rod and the Fine rod are workshop recipes, like the watering can and the hoe.</summary>
public class CraftingRodTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState State(int coins, int workshop = 2, int rod = 1)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(80, 500),
            Wallet = new Wallet(coins),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels[Buildings.Workshop] = workshop;
        state.Tools.RodLevel = rod;
        return state;
    }

    private static void Give(GameState s, string item, int n) => InventoryService.Add(s.Inventory, item, Quality.Standard, n);

    [Fact]
    public void TheRecipes_AreTheOnesInTheTicket()
    {
        var two = Content.Recipe("rod2");
        var three = Content.Recipe("rod3");
        Assert.Equal((4, 1, 200, 1), (two.Needs["timber"], two.Needs["iron"], two.Coins, two.Nights));
        Assert.Equal((6, 3, 2, 500, 1), (three.Needs["timber"], three.Needs["iron"], three.Needs["wicker"], three.Coins, three.Nights));
        Assert.Equal("tool:rod:2", two.Effect);
        Assert.Equal("Mended rod", two.Name);
        Assert.Equal("Fine rod", three.Name);
    }

    [Fact]
    public void RodTwo_TakesTheMaterialsAndCoins_AndIsReadyAfterOneNight()
    {
        var s = State(coins: 250);
        Give(s, "timber", 4);
        Give(s, "iron", 1);

        var result = CraftingService.Start(s, Content, "rod2", 1);

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(50, s.Wallet.Coins);
        Assert.Equal(0, s.Inventory.CountEverywhere("timber"));
        Assert.Equal(0, s.Inventory.CountEverywhere("iron"));
        Assert.Equal(1, s.Tools.RodLevel);          // not yet
        Assert.Single(s.Jobs);

        var done = CraftingService.Night(s, Content);

        Assert.Single(done);
        Assert.Equal(2, s.Tools.RodLevel);
        Assert.Empty(s.Jobs);
    }

    [Fact]
    public void TheWorkshopMustBeLevelTwo()
    {
        var s = State(coins: 500, workshop: 1);
        Give(s, "timber", 4);
        Give(s, "iron", 1);
        Assert.Equal("Needs Workshop Lv 2.", CraftingService.Blocker(s, Content, Content.Recipe("rod2"), 1));
    }

    [Fact]
    public void RodThree_CannotBeMadeBeforeRodTwo()
    {
        var s = State(coins: 900, rod: 1);
        Give(s, "timber", 6);
        Give(s, "iron", 3);
        Give(s, "wicker", 2);
        Assert.Equal("Make the Lv 2 first.", CraftingService.Blocker(s, Content, Content.Recipe("rod3"), 1));

        s.Tools.RodLevel = 2;
        Assert.Null(CraftingService.Blocker(s, Content, Content.Recipe("rod3"), 1));
        Assert.True(CraftingService.Start(s, Content, "rod3", 1).Ok);
        CraftingService.Night(s, Content);
        Assert.Equal(3, s.Tools.RodLevel);
        Assert.Equal(400, s.Wallet.Coins);
    }

    [Fact]
    public void WithoutTheBatteredRod_NothingCanBeUpgraded()
    {
        var s = State(coins: 900, rod: 0);
        Give(s, "timber", 4);
        Give(s, "iron", 1);
        Assert.Equal("Find the battered rod first.", CraftingService.Blocker(s, Content, Content.Recipe("rod2"), 1));
    }

    [Fact]
    public void ShortOfMaterials_ItSaysWhatIsMissing_AndTakesNothing()
    {
        var s = State(coins: 100);
        Give(s, "timber", 2);
        var result = CraftingService.Start(s, Content, "rod2", 1);
        Assert.False(result.Ok);
        Assert.Equal(100, s.Wallet.Coins);
        Assert.Equal(2, s.Inventory.CountEverywhere("timber"));
    }

    [Fact]
    public void AnUpgradeAlreadyHeld_IsRefused()
    {
        var s = State(coins: 900, rod: 2);
        Give(s, "timber", 4);
        Give(s, "iron", 1);
        Assert.Equal("You already have this.", CraftingService.Blocker(s, Content, Content.Recipe("rod2"), 1));
    }
}
