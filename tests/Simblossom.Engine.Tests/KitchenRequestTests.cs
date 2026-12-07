using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>The starter chain of kitchen requests (SPEC 23.8, Appendix B25 and C13).</summary>
public class KitchenRequestTests
{
    private static GameSession NewFarm(int chapter = 1, int sent = 0)
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, "Rowan"));
        state.Inventory.Satchel.Restore([]);
        state.Flags[StoryService.ChapterFlag] = chapter;
        if (sent > 0) state.Flags[KitchenRequestService.ChainFlag] = sent;
        return new GameSession(state, Farm.Content);
    }

    private static void Give(GameSession s, string item, int n, Quality quality = Quality.Standard) =>
        s.State.Inventory.Satchel.AddUpTo(item, quality, n);

    private static NightReport Night(GameSession s) => NightRunner.Run(s);

    private static IReadOnlyList<RequestRow> Waiting(GameSession s) => s.BuildRequests().Waiting;

    [Fact]
    public void ContentWithAnUnknownDishOrNeighbour_IsRejected()
    {
        var bad = Farm.Content with { Requests = new RequestRules(160, 40, [new ChainRequestDef("k1", "nobody", 1, "Hello.", "moon_pie")]) };

        var problems = ContentValidator.Validate(bad);

        Assert.Contains(problems, p => p.Contains("kitchen-requests.json") && p.Contains("nobody"));
        Assert.Contains(problems, p => p.Contains("kitchen-requests.json") && p.Contains("moon_pie"));
    }

    [Fact]
    public void NothingIsPinned_DuringThePrologue()
    {
        var session = NewFarm(chapter: 0);

        Night(session);

        Assert.Empty(Waiting(session));
    }

    [Fact]
    public void TheNightAfterThePrologue_TheShopkeeperPinsTheFirstRequest()
    {
        var session = NewFarm();

        var report = Night(session);

        var row = Assert.Single(Waiting(session));
        Assert.Equal(("k1", "Shopkeeper"), (row.Id, row.Who));
        Assert.Equal("You've a kitchen in that shack? Prove it. Something green, if you please.", row.Line);
        Assert.Equal("1 × Lettuce salad", row.Ask);
        Assert.EndsWith("coins · +40 friendship · teaches a new recipe", row.Reward);
        Assert.False(row.CanSend);
        Assert.Equal("Missing 2 lettuce", row.State);
        Assert.Contains(report.ExtraRows, r => r.Shortcut == "journal:requests");
    }

    [Fact]
    public void WithTheIngredientsButNoDish_TheRowSaysTheyAreReady()
    {
        var session = NewFarm();
        Night(session);
        Give(session, "lettuce", 2);

        Assert.Equal("Ingredients ready", Waiting(session)[0].State);
    }

    [Fact]
    public void OnlyOneChainRequestWaitsAtATime()
    {
        var session = NewFarm();

        Night(session);
        Night(session);

        Assert.Single(Waiting(session));
    }

    [Fact]
    public void Sending_TakesTheDish_PaysMoreThanWholesale_TeachesTheRecipe_AndPinsTheNextTheFollowingMorning()
    {
        var session = NewFarm();
        Night(session);
        Give(session, "lettuce_salad", 1);
        int coins = session.State.Wallet.Coins;
        int reward = (Farm.Content.Item("lettuce_salad").Wholesale * 160 + 50) / 100;

        var result = session.Execute(new SendRequest("k1"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(coins + reward, session.State.Wallet.Coins);
        Assert.Equal(40, session.State.Resident("shopkeeper").Points);
        Assert.Equal(0, session.State.Inventory.CountEverywhere("lettuce_salad"));
        Assert.True(KitchenService.IsLearned(session.State, Farm.Content, Farm.Content.Recipe("pickles")));
        Assert.Empty(Waiting(session));

        Night(session);

        Assert.Equal("k2", Assert.Single(Waiting(session)).Id);
    }

    [Fact]
    public void Sending_WithoutTheDishes_IsRefused()
    {
        var session = NewFarm(sent: 1);
        Night(session);
        Give(session, "turnip_mash", 1);

        var result = session.Execute(new SendRequest("k2"));

        Assert.False(result.Ok);
        Assert.Equal("You need 1 more turnip mash first.", result.Reason);
        Assert.Single(Waiting(session));
    }

    [Fact]
    public void DishesInTheShed_CanBeSent()
    {
        var session = NewFarm();
        Night(session);
        session.State.Inventory.Storage.AddUpTo("lettuce_salad", Quality.Standard, 1);

        Assert.True(Waiting(session)[0].CanSend);
        Assert.True(session.Execute(new SendRequest("k1")).Ok);
    }

    [Fact]
    public void ARequestWaits_UntilItsCropsCanBeGrown()
    {
        var session = NewFarm(sent: 4); // K5 asks for strawberry jam
        session.State.Date = new GameDate(1, Season.Winter, 3);

        Night(session);
        Assert.Empty(Waiting(session));

        session.State.Flags[Stats.HarvestOf("strawberry")] = 3;
        Night(session);
        Assert.Equal("k5", Assert.Single(Waiting(session)).Id);
    }

    [Theory]
    [InlineData(1, "I can't open yet, but I can practise. Bring me something in a jar.")]
    [InlineData(2, "The chairs are out and the shelves are bare. Bring me something in a jar.")]
    public void TheCafeOwnersLine_FollowsWhetherTheCafeIsOpen(int cafeLevel, string line)
    {
        var session = NewFarm(chapter: 2, sent: 2);
        session.State.BuildingLevels[Buildings.Cafe] = cafeLevel;

        Night(session);

        Assert.Equal(line, Assert.Single(Waiting(session)).Line);
    }

    [Fact]
    public void TheLastRequest_WantsAnExceptionalDish_AndGivesTheNotebook()
    {
        var session = NewFarm(sent: 7);
        Night(session);
        Give(session, "lettuce_salad", 1); // a Standard one will not do
        Assert.False(session.Execute(new SendRequest("k8")).Ok);

        Give(session, "pumpkin_soup", 1, Quality.Exceptional);
        Give(session, "turnip_mash", 1, Quality.Exceptional);
        var result = session.Execute(new SendRequest("k8"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(1, session.State.Inventory.CountEverywhere("pumpkin_soup")); // the cheaper one went
        Assert.Equal(0, session.State.Inventory.CountEverywhere("turnip_mash"));
        Assert.Equal(1, session.State.Inventory.CountEverywhere("lettuce_salad"));
        Assert.Equal(1, session.State.Flags["chefs_notebook"]);

        Night(session);
        Assert.DoesNotContain(Waiting(session), r => r.Id.StartsWith('k'));
    }
}
