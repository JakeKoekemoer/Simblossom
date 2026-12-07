using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Infrastructure.Content;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>What the Kitchen screen shows (SPEC 23.6, Appendix D "Kitchen").</summary>
public class KitchenScreenTests
{
    private static GameSession NewKitchen()
    {
        var content = Farm.Content;
        var state = NewGame.Create(content, new NewGameOptions(2026, "Rowan"));
        state.Inventory.Satchel.Restore([]);
        return new GameSession(state, content);
    }

    private static void Give(GameSession s, string item, int n) => s.State.Inventory.Satchel.AddUpTo(item, Quality.Standard, n);

    [Fact]
    public void DishesYouCanCook_ComeFirst_ThenThoseMissingSomething_ThenTheUnknown()
    {
        var session = NewKitchen();
        Give(session, "turnip", 2);

        var kitchen = session.BuildKitchen();

        Assert.Equal(23, kitchen.Dishes.Count);
        Assert.Equal(["turnip_mash", "lettuce_salad"], kitchen.Dishes.Take(2).Select(d => d.Id));
        Assert.Equal([DishState.Ready, DishState.Missing], kitchen.Dishes.Take(2).Select(d => d.State));
        Assert.All(kitchen.Dishes.Skip(2), d => Assert.Equal(DishState.Locked, d.State));
        Assert.Equal("Can cook 1", kitchen.Dishes[0].Status);
        Assert.Equal("Missing 2 lettuce", kitchen.Dishes[1].Status);
    }

    [Theory]
    [InlineData("pickles", "A neighbour might teach you this.")]
    [InlineData("mushroom_fry", "Gather some wild mushrooms to learn this.")]
    [InlineData("apple_pie", "Look out for it on the Inn board.")]
    [InlineData("cornbread", "The Chef might teach you this.")]
    [InlineData("smoked_fish", "Comes with the Smokehouse.")]
    [InlineData("valley_feast", "Comes with the Chef's range.")]
    public void AnUnknownDish_HidesItsName_AndSaysHowItIsLearned(string id, string hint)
    {
        var dish = NewKitchen().BuildKitchen().Dishes.Single(d => d.Id == id);

        Assert.Equal("? ? ?", dish.Name);
        Assert.Equal("Not learned yet", dish.Status);
        Assert.Equal(hint, dish.Hint);
        Assert.Empty(dish.Options);
    }

    [Fact]
    public void TheHearth_OffersOneBatch_AndSaysItsName()
    {
        var kitchen = NewKitchen().BuildKitchen();

        Assert.Equal((1, "Hearth"), (kitchen.Level, kitchen.LevelName));
        Assert.Equal([1], kitchen.Batches);
    }

    [Fact]
    public void Pickles_OffersBothWays_EachWithItsOwnCount()
    {
        var session = NewKitchen();
        Domain.Kitchen.KitchenService.Learn(session.State, "pickles");
        Give(session, "turnip", 9);

        var pickles = session.BuildKitchen().Dishes.Single(d => d.Id == "pickles");

        Assert.Equal(["With carrots", "With turnips"], pickles.Options.Select(o => o.Name));
        Assert.Equal([0, 2], pickles.Options.Select(o => o.CanCook));
        Assert.Equal(DishState.Ready, pickles.State);
    }

    [Fact]
    public void Cooking_ThroughTheCommand_MakesTheDish()
    {
        var session = NewKitchen();
        Give(session, "lettuce", 2);

        var result = session.Execute(new Craft("lettuce_salad"));

        Assert.True(result.Ok);
        Assert.Equal(1, session.State.Inventory.Satchel.Count("lettuce_salad"));
        Assert.Equal(1, session.BuildKitchen().Dishes.Single(d => d.Id == "lettuce_salad").Have);
    }
}
