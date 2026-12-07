using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Construction;

/// <summary>Either/or ingredients (SPEC 23.2, Appendix B24): Pickles is one recipe, made with carrots or with turnips, never a mix.</summary>
public class RecipeChoiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState Kitchen()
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
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels[Buildings.Farmhouse] = 4;
        Domain.Kitchen.KitchenService.Learn(state, "pickles");
        return state;
    }

    private static void Give(GameState s, string item, int n) => InventoryService.Add(s.Inventory, item, Quality.Standard, n);

    [Fact]
    public void Pickles_IsOneRecipe_WithCarrotsOrTurnips()
    {
        var pickles = Content.Recipe("pickles");

        Assert.Equal(["carrot", "turnip"], pickles.Choices!.Select(c => c.Id));
        Assert.Equal(["With carrots", "With turnips"], pickles.Choices!.Select(c => c.Name));
        Assert.False(Content.Recipes.ContainsKey("pickles_carrot"));
        Assert.False(Content.Recipes.ContainsKey("pickles_turnip"));
    }

    [Theory]
    [InlineData("carrot", "turnip")]
    [InlineData("turnip", "carrot")]
    public void TheChosenIngredient_IsTheOnlyOneTaken(string chosen, string other)
    {
        var s = Kitchen();
        Give(s, "carrot", 4);
        Give(s, "turnip", 4);

        Assert.True(CraftingService.Start(s, Content, "pickles", 1, chosen).Ok);

        Assert.Equal(0, s.Inventory.CountEverywhere(chosen));
        Assert.Equal(4, s.Inventory.CountEverywhere(other));
        Assert.Equal(1, s.Inventory.CountEverywhere("pickles"));
    }

    [Fact]
    public void WithNoChoiceGiven_TheOneThatCanBeMadeIsUsed()
    {
        var s = Kitchen();
        Give(s, "turnip", 4);

        Assert.Null(CraftingService.Blocker(s, Content, Content.Recipe("pickles"), 1));
        Assert.True(CraftingService.Start(s, Content, "pickles", 1).Ok);
        Assert.Equal(0, s.Inventory.CountEverywhere("turnip"));
    }

    [Fact]
    public void TwoCarrotsAndTwoTurnips_DoNotMakePickles()
    {
        var s = Kitchen();
        Give(s, "carrot", 2);
        Give(s, "turnip", 2);

        var result = CraftingService.Start(s, Content, "pickles", 1);

        Assert.False(result.Ok);
        Assert.Equal(2, s.Inventory.CountEverywhere("carrot"));
        Assert.Equal(2, s.Inventory.CountEverywhere("turnip"));
    }

    [Fact]
    public void AnUnknownChoice_IsRefused()
    {
        var s = Kitchen();
        Give(s, "carrot", 4);

        Assert.False(CraftingService.Start(s, Content, "pickles", 1, "potato").Ok);
        Assert.Equal(4, s.Inventory.CountEverywhere("carrot"));
    }
}
