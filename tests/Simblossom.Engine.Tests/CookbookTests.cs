using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>Stars, the Cookbook and the new story conditions (SPEC 23.13, Appendix B26, C11).</summary>
public class CookbookTests
{
    private static GameSession Cook()
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, "Rowan"));
        state.Flags[StoryService.ChapterFlag] = 3;
        state.Inventory.Satchel.Restore([]);
        state.Inventory.Storage.Capacity = 2000;
        return new GameSession(state, Farm.Content);
    }

    private static void Stock(GameSession s, Quality quality, int n = 20)
    {
        s.State.Inventory.Satchel.Restore([]);
        s.State.Inventory.Storage.AddUpTo("lettuce", quality, n);
        s.State.BuildingLevels[Buildings.Kitchen] = 2; // the Pantry reaches the shed
    }

    private static CookbookRow Row(GameSession s, string item) => s.BuildCookbook().Rows.Single(r => r.ItemId == item);

    [Fact]
    public void ADish_IsHidden_UntilItHasBeenCookedOnce()
    {
        var session = Cook();

        var row = Row(session, "lettuce_salad");
        var book = session.BuildCookbook();

        Assert.False(row.Cooked);
        Assert.Equal("? ? ?", row.Name);
        Assert.Equal("Not cooked yet", row.Meta);
        Assert.Equal((0, 23, 1000), (book.Cooked, book.Total, book.Reward));
    }

    [Fact]
    public void OnceCooked_ItShowsHowOften_AndTheBestQuality()
    {
        var session = Cook();
        Stock(session, Quality.Exceptional);
        Assert.True(session.Execute(new Craft("lettuce_salad")).Ok);
        Stock(session, Quality.Standard);
        Assert.True(session.Execute(new Craft("lettuce_salad")).Ok);

        var row = Row(session, "lettuce_salad");

        Assert.True(row.Cooked);
        Assert.Equal("Lettuce salad", row.Name);
        Assert.Equal("Cooked 2 · Exceptional", row.Meta);
        Assert.Equal(1, session.BuildCookbook().Cooked);
    }

    [Fact]
    public void TheLastDish_PaysTheCookbookRewardOnce()
    {
        var session = Cook();
        foreach (var recipe in Farm.Content.Recipes.Values.Where(r => r.Place == KitchenService.Place && r.Id != "lettuce_salad"))
            KitchenService.RecordCooked(session.State, recipe.Item!, 1, Quality.Standard);
        Stock(session, Quality.Standard);
        int coins = session.State.Wallet.Coins;

        var first = session.Execute(new Craft("lettuce_salad"));
        Stock(session, Quality.Standard);
        var second = session.Execute(new Craft("lettuce_salad"));

        Assert.Contains("The Chef wants to borrow it. You say no.", first.Note);
        Assert.DoesNotContain("Chef", second.Note);
        Assert.Equal(coins + 1000, session.State.Wallet.Coins);
    }

    [Fact]
    public void KitchenRequestsDone_CountsWhatWasSent()
    {
        var session = Cook();
        var predicate = new PredicateDef("KitchenRequestsDone", Count: 1);
        NightRunner.Run(session);
        var request = KitchenRequestService.Waiting(session.State).First();
        session.State.Inventory.Storage.AddUpTo(Farm.Content.Recipe(request.Dish!).Item!, Quality.Standard, request.Quantity);
        Assert.Equal((0, 1), ObjectiveEvaluator.Progress(session.State, predicate));

        Assert.True(session.Execute(new SendRequest(request.Id)).Ok);

        Assert.Equal((1, 1), ObjectiveEvaluator.Progress(session.State, predicate));
    }

    [Fact]
    public void DishCooked_TakesOneDish_OrAnyDish()
    {
        var session = Cook();
        var any = new PredicateDef("DishCooked");
        var soup = new PredicateDef("DishCooked", Item: "hearty_soup");
        Stock(session, Quality.Standard);

        Assert.False(ObjectiveEvaluator.IsDone(session.State, any));
        Assert.True(session.Execute(new Craft("lettuce_salad")).Ok);

        Assert.True(ObjectiveEvaluator.IsDone(session.State, any));
        Assert.False(ObjectiveEvaluator.IsDone(session.State, soup));
    }

    [Fact]
    public void StarsEarned_ReadsTheInnsStars()
    {
        var session = Cook();
        session.State.Flags[InnService.StarsFlag] = 3;

        Assert.Equal((3, 5), ObjectiveEvaluator.Progress(session.State, new PredicateDef("StarsEarned", Count: 5)));
        Assert.True(ObjectiveEvaluator.IsDone(session.State, new PredicateDef("StarsEarned", Count: 3)));
    }

    [Theory]
    [InlineData("KitchenRequestsDone", null)]
    [InlineData("DishCooked", null)]
    [InlineData("DishCooked", "hearty_soup")]
    [InlineData("StarsEarned", null)]
    public void TheNewConditions_PassValidation(string type, string? dish) => Assert.Empty(Check(new PredicateDef(type, Item: dish)));

    [Fact]
    public void DishCooked_RefusesSomethingThatIsNotADish() => Assert.NotEmpty(Check(new PredicateDef("DishCooked", Item: "lettuce")));

    private static List<string> Check(PredicateDef predicate)
    {
        var errors = new List<string>();
        StoryValidator.ValidatePredicate(Farm.Content, Farm.Content.Story, predicate, "test", errors);
        return errors;
    }
}
