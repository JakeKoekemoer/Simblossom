using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Construction;

public class CraftingServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int coins = 0)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(coins),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        return state;
    }

    private static void Give(GameState s, string item, int n, Quality q = Quality.Standard) => InventoryService.Add(s.Inventory, item, q, n);

    [Fact]
    public void Recipes_AreLoaded_AndConsistent()
    {
        Assert.Equal(28, Content.Recipes.Count); // 16 + 10 decoration recipes (SB-19) + Smoked fish (SB-11) + Mended and Fine rod (SB-14)
        Assert.Equal(["basket2", "bird_bath", "bunting", "can2", "can3", "compostbay", "crates", "flower_bed", "garden_bench", "hoe2", "lantern_post", "planter_box", "rail_fence", "rod2", "rod3", "satchel2", "satchel3", "scarecrow", "stepping_stones", "wind_chime"],
            CraftingService.For(Content, "workshop").Select(r => r.Id).Order(StringComparer.Ordinal));
        Assert.Equal(5, CraftingService.For(Content, "kitchen").Count); // SB-11 added Smoked fish; Pickles became one recipe (0.2.0)
        Assert.Empty(ContentValidator.Validate(Content));
    }

    [Fact]
    public void Crates_AreInstant_AndAddTwentyStorage()
    {
        var s = NewState();
        Give(s, "timber", 8);

        var result = CraftingService.Start(s, Content, "crates", 1);

        Assert.True(result.Ok);
        Assert.Equal(1, s.HarvestCrates);
        Assert.Equal(InventoryService.StorageCapacity(1, 0, 0, Content) + 20, s.Inventory.Storage.Capacity);
        Assert.Equal(0, s.Inventory.CountEverywhere("timber"));
    }

    [Fact]
    public void ToolUpgrades_TakeAnIngredientsAndACoinPrice_AndFinishNextMorning()
    {
        var s = NewState(500);
        s.BuildingLevels["workshop"] = 2;
        Give(s, "iron", 2);
        Give(s, "timber", 2);

        var result = CraftingService.Start(s, Content, "can2", 1);

        Assert.True(result.Ok);
        Assert.Equal(350, s.Wallet.Coins);
        Assert.Equal(1, s.Tools.CanLevel);
        Assert.Contains("ready tomorrow", result.Note);

        var done = CraftingService.Night(s, Content);

        Assert.Equal("can2", done.Single().RecipeId);
        Assert.Equal(2, s.Tools.CanLevel);
        Assert.Empty(s.Jobs);
    }

    [Fact]
    public void ToolLevels_MustComeInOrder_AndNeverTwice()
    {
        var s = NewState(2000);
        s.BuildingLevels["workshop"] = 2;
        Give(s, "iron", 20);
        Give(s, "timber", 20);

        Assert.Equal("Make the Lv 2 first.", CraftingService.Start(s, Content, "can3", 1).Reason);
        Assert.True(CraftingService.Start(s, Content, "can2", 1).Ok);
        Assert.Equal("It's already being made.", CraftingService.Start(s, Content, "can2", 1).Reason);
        CraftingService.Night(s, Content);
        Assert.Equal("You already have this.", CraftingService.Start(s, Content, "can2", 1).Reason);
        Assert.True(CraftingService.Start(s, Content, "can3", 1).Ok);
    }

    [Fact]
    public void TheHoeAndBasket_GetTheirLevels()
    {
        var s = NewState(1000);
        s.BuildingLevels["workshop"] = 2;
        Give(s, "iron", 2);
        Give(s, "timber", 2);
        Give(s, "wicker", 6);
        CraftingService.Start(s, Content, "hoe2", 1);
        CraftingService.Start(s, Content, "basket2", 1);

        CraftingService.Night(s, Content);

        Assert.Equal((2, 2), (s.Tools.HoeLevel, s.Tools.BasketLevel));
    }

    [Fact]
    public void SatchelLevels_RaiseTheSatchel()
    {
        var s = NewState(1000);
        s.BuildingLevels["workshop"] = 2;
        Give(s, "wicker", 6);
        CraftingService.Start(s, Content, "satchel2", 1);
        CraftingService.Night(s, Content);

        Assert.Equal(60, s.Inventory.Satchel.Capacity);
    }

    [Fact]
    public void ARecipe_NeedsItsPlaceLevel_ThenItsIngredients_WithWords()
    {
        var s = NewState(0);

        Assert.Equal("Needs Workshop Lv 2.", CraftingService.Start(s, Content, "can2", 1).Reason);

        s.BuildingLevels["workshop"] = 2;
        Assert.Equal("You need 150 more coins, 2 more iron and 2 more timber.", CraftingService.Start(s, Content, "can2", 1).Reason);
        Assert.Equal(0, s.Jobs.Count);
    }

    [Fact]
    public void TheKitchen_ComesWithFarmhouseLevelFour_AndCooksAtOnce()
    {
        var s = NewState();
        Give(s, "strawberry", 3);

        Assert.Equal("The kitchen comes with Farmhouse Lv 4.", CraftingService.Start(s, Content, "jam_strawberry", 1).Reason);

        s.BuildingLevels["cottage"] = 4;
        var result = CraftingService.Start(s, Content, "jam_strawberry", 1);

        Assert.True(result.Ok);
        Assert.Equal("Made 1 strawberry jam.", result.Note);
        Assert.Equal(1, s.Inventory.CountEverywhere("jam_strawberry"));
        Assert.Equal(0, s.Inventory.CountEverywhere("strawberry"));
    }

    [Fact]
    public void Products_AreStandard_UnlessEveryIngredientWasExceptional()
    {
        var mixed = NewState();
        mixed.BuildingLevels["cottage"] = 4;
        Give(mixed, "carrot", 2, Quality.Exceptional);
        Give(mixed, "carrot", 2, Quality.Fresh);
        CraftingService.Start(mixed, Content, "pickles", 1, "carrot");

        var best = NewState();
        best.BuildingLevels["cottage"] = 4;
        Give(best, "carrot", 4, Quality.Exceptional);
        CraftingService.Start(best, Content, "pickles", 1, "carrot");

        Assert.Equal(1, mixed.Inventory.Storage.Count("pickles", Quality.Standard) + mixed.Inventory.Satchel.Count("pickles", Quality.Standard));
        Assert.Equal(1, best.Inventory.Storage.Count("pickles", Quality.Exceptional) + best.Inventory.Satchel.Count("pickles", Quality.Exceptional));
    }

    [Fact]
    public void TheMill_NeedsItsLevelAndTheChapter_AndRunsOneJobOrTwo()
    {
        var s = NewState();
        s.BuildingLevels["mill"] = 2;
        Give(s, "corn", 9);

        Assert.Equal("This opens in Chapter 3.", CraftingService.Start(s, Content, "flour", 2).Reason);
        Assert.True(CraftingService.Start(s, Content, "flour", 3).Ok);
        Assert.Equal("That's all the work there's room for at once. Try again tomorrow.", CraftingService.Start(s, Content, "flour", 3).Reason);

        s.BuildingLevels["mill"] = 3;
        Assert.True(CraftingService.Start(s, Content, "flour", 3).Ok);
        CraftingService.Night(s, Content);
        Assert.Equal(2, s.Inventory.CountEverywhere("flour"));
    }

    [Fact]
    public void Bread_NeedsMillLevelFour_FlourAndAnEgg()
    {
        var s = NewState();
        s.BuildingLevels["mill"] = 3;
        Give(s, "flour", 2);
        Give(s, "egg", 1);

        Assert.Equal("Needs Mill Lv 4.", CraftingService.Start(s, Content, "bread", 3).Reason);

        s.BuildingLevels["mill"] = 4;
        Assert.True(CraftingService.Start(s, Content, "bread", 3).Ok);
        CraftingService.Night(s, Content);
        Assert.Equal(1, s.Inventory.CountEverywhere("bread"));
    }

    [Fact]
    public void TheCompostBay_NeedsBuilding_ThenTurnsFivesOfScrapsIntoCompostOverTwoNights()
    {
        var s = NewState(0);
        Give(s, "crop_scrap", 12);

        Assert.Equal("Build a compost bay at the workshop first.", CraftingService.FeedBay(s, Content).Reason);

        s.Flags[CraftingService.BayFlag] = 1;
        var result = CraftingService.FeedBay(s, Content);

        Assert.True(result.Ok);
        Assert.Equal("2 batches are rotting down: compost in 2 nights.", result.Note);
        Assert.Equal(2, s.Inventory.CountEverywhere("crop_scrap"));
        Assert.Empty(CraftingService.Night(s, Content));
        Assert.Equal(2, CraftingService.Night(s, Content).Count);
        Assert.Equal(2, s.Inventory.CountEverywhere("compost"));
        Assert.Equal("The bay needs 5 crop scraps for a batch. Harvests and dug-up crops leave scraps.", CraftingService.FeedBay(s, Content).Reason);
    }

    [Fact]
    public void BuildingTheBay_NeedsTimberAndStone_AndOnlyOnce()
    {
        var s = NewState();
        s.BuildingLevels["workshop"] = 2;
        Give(s, "timber", 20);
        Give(s, "stone", 8);

        Assert.True(CraftingService.Start(s, Content, "compostbay", 1).Ok);
        Assert.Equal(1, s.Flags[CraftingService.BayFlag]);
        Assert.Equal("You already have a compost bay.", CraftingService.Start(s, Content, "compostbay", 1).Reason);
    }

    [Fact]
    public void ANoRoomRefusal_TakesNothing()
    {
        var s = NewState();
        s.BuildingLevels["cottage"] = 4;
        Give(s, "sunflower", 3);
        s.Inventory.Storage.Capacity = 0;
        s.Inventory.Satchel.Capacity = 3; // exactly the sunflowers, nothing left over

        var result = CraftingService.Start(s, Content, "flower_bundle", 1);

        Assert.False(result.Ok);
        Assert.Equal(3, s.Inventory.CountEverywhere("sunflower"));
    }
}
