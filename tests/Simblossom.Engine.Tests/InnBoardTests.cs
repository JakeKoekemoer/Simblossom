using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>The Inn board and the Tasting menu (SPEC 23.12, Appendix B26).</summary>
public class InnBoardTests
{
    private static GameSession Inn(int level = 2, ulong seed = 2026)
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(seed, "Rowan"));
        state.Flags[StoryService.ChapterFlag] = 3;
        state.Flags["chefs_notebook"] = 1;
        state.BuildingLevels[Buildings.Inn] = level;
        state.Inventory.Satchel.Restore([]);
        state.Inventory.Storage.Capacity = 2000;
        state.Date = new GameDate(1, Season.Spring, 1); // Sunday: the next morning is Monday
        return new GameSession(state, Farm.Content);
    }

    private static IReadOnlyList<InnRequest> Board(GameSession s) => InnBoardService.Waiting(s.State);

    private static void Fill(GameSession s, InnRequest request, Quality quality = Quality.Exceptional)
    {
        foreach (var line in request.Lines)
            s.State.Inventory.Storage.AddUpTo(Farm.Content.Recipe(line.Dish).Item!, quality, line.Quantity);
    }

    [Fact]
    public void TwoRequestsAreThere_AsSoonAsTheInnReopens()
    {
        var session = Inn(level: 1);
        session.State.Wallet.Coins = 5000;
        foreach (string item in new[] { "timber", "stone", "paint" }) session.State.Inventory.Storage.AddUpTo(item, Quality.Standard, 60);
        foreach (string item in new[] { "timber", "stone", "paint", "coins" }) session.Execute(new GiveToInn(item));

        session.Execute(new ReopenInn());

        Assert.Equal(2, Board(session).Count);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(5, 4)]
    public void MondayFillsTheEmptyPlaces_ForTheInnsLevel(int level, int places)
    {
        var session = Inn(level);

        NightRunner.Run(session);

        Assert.Equal(places, Board(session).Count(r => !r.Tasting));
        Assert.Equal(level >= 5 ? 1 : 0, Board(session).Count(r => r.Tasting));
    }

    [Fact]
    public void UnfinishedRequestsStay_AndOtherDaysChangeNothing()
    {
        var session = Inn();
        NightRunner.Run(session);
        var first = Board(session).Select(r => r.Id).ToList();

        for (int day = 0; day < 7; day++) NightRunner.Run(session);

        Assert.Equal(first, Board(session).Select(r => r.Id));
    }

    [Fact]
    public void TheDishes_AreWithinOneKitchenLevel_AndAreLearnedWhenAsked()
    {
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var session = Inn(4, seed);
            NightRunner.Run(session);

            foreach (var line in Board(session).SelectMany(r => r.Lines))
            {
                var recipe = Farm.Content.Recipe(line.Dish);
                Assert.True(recipe.MinLevel <= 2, $"{line.Dish} is too far for a hearth"); // level 1 now, level 2 next
                Assert.True(KitchenService.IsLearned(session.State, Farm.Content, recipe), line.Dish);
                Assert.InRange(line.Quantity, 1, 4);
            }
        }
    }

    [Fact]
    public void AboutOneRequestInThree_HasACondition_ThatFitsItsDish()
    {
        int total = 0, conditioned = 0;
        for (ulong seed = 1; seed <= 150; seed++)
        {
            var session = Inn(4, seed);
            session.State.BuildingLevels[Buildings.Kitchen] = 4;
            NightRunner.Run(session);
            foreach (var request in Board(session))
            {
                total++;
                if (request.Condition == InnCondition.None) continue;
                conditioned++;
                Assert.Contains(request.Condition, InnBoardService.Fitting(Farm.Content.Recipe(request.Lines[0].Dish)));
            }
        }

        Assert.InRange(conditioned * 100 / total, 25, 42);
    }

    [Theory]
    [InlineData("lettuce_salad", new[] { InnCondition.Fresh, InnCondition.Exceptional })]
    [InlineData("apple_pie", new[] { InnCondition.Fresh, InnCondition.Exceptional, InnCondition.Foraged, InnCondition.Oven })]
    [InlineData("smoked_mushrooms", new[] { InnCondition.Fresh, InnCondition.Exceptional, InnCondition.Foraged, InnCondition.Smokehouse })]
    [InlineData("smoked_fish", new[] { InnCondition.Smokehouse })] // fish has no quality
    public void EachDish_TakesOnlyTheConditionsThatFit(string dish, InnCondition[] expected) =>
        Assert.Equal(expected, InnBoardService.Fitting(Farm.Content.Recipe(dish)));

    private static InnRequest Pin(GameSession s, InnCondition condition, int quantity = 2)
    {
        var request = new InnRequest("i99", [new InnLine("lettuce_salad", quantity)], condition);
        InnBoardService.Save(s.State, [request]);
        return request;
    }

    [Theory]
    [InlineData(2, InnCondition.None, 1)]
    [InlineData(4, InnCondition.None, 1)]
    [InlineData(2, InnCondition.Exceptional, 2)]
    public void Sending_PaysDouble_AQuarterMoreFromTheGardenTables_AndEarnsStars(int level, InnCondition condition, int stars)
    {
        var session = Inn(level);
        Fill(session, Pin(session, condition));
        int coins = session.State.Wallet.Coins;
        int expected = Farm.Content.Item("lettuce_salad").Wholesale * 2 * 2;
        if (level >= 4) expected = (expected * 125 + 50) / 100;

        var result = session.Execute(new SendInnRequest("i99"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(coins + expected, session.State.Wallet.Coins);
        Assert.Equal(stars, InnService.Stars(session.State));
        Assert.Equal(40, session.State.Resident("chef").Points);
        Assert.Empty(Board(session));
    }

    [Fact]
    public void AQualityCondition_RefusesPlainerDishes()
    {
        var session = Inn();
        Fill(session, Pin(session, InnCondition.Fresh), Quality.Standard);

        var result = session.Execute(new SendInnRequest("i99"));

        Assert.False(result.Ok);
        Assert.Equal("You need 2 more lettuce salad, Fresh or better.", result.Reason);
        Assert.Equal(2, session.State.Inventory.CountEverywhere("lettuce_salad"));
    }

    [Fact]
    public void TheBonus_ComesAboutOneTimeInSeven_AsSeedsARecipeOrADecoration()
    {
        var kinds = new Dictionary<InnBonus, int> { [InnBonus.Seeds] = 0, [InnBonus.Recipe] = 0, [InnBonus.Decoration] = 0 };
        int sends = 1500, bonuses = 0;
        var session = Inn();
        var rng = session.State.Rng.Get(RngStreams.Requests);
        for (int i = 0; i < sends; i++)
        {
            // Forget the taught dishes so there is always a recipe card left to give.
            foreach (string key in session.State.Flags.Keys.Where(k => k.StartsWith("dish.", StringComparison.Ordinal)).ToList())
                session.State.Flags.Remove(key);
            Fill(session, Pin(session, InnCondition.None, 1));

            Assert.True(InnBoardService.Send(session.State, Farm.Content, "i99", rng, out var sent).Ok);

            if (sent.Bonus is not { } bonus) continue;
            bonuses++;
            kinds[bonus]++;
        }

        Assert.InRange(bonuses * 100 / sends, 11, 19);
        Assert.InRange(kinds[InnBonus.Seeds] * 100 / bonuses, 50, 70);
        Assert.InRange(kinds[InnBonus.Recipe] * 100 / bonuses, 17, 33);
        Assert.InRange(kinds[InnBonus.Decoration] * 100 / bonuses, 8, 22);
    }

    [Fact]
    public void TheTastingMenu_IsThreeDifferentDishes_WorthThreeStars()
    {
        var session = Inn(5);
        NightRunner.Run(session);
        var tasting = Board(session).Single(r => r.Tasting);
        Assert.Equal(3, tasting.Lines.Select(l => l.Dish).Distinct().Count());
        Assert.All(tasting.Lines, l => Assert.Equal(1, l.Quantity));
        Fill(session, tasting);

        Assert.True(session.Execute(new SendInnRequest(tasting.Id)).Ok);

        Assert.Equal(3, InnService.Stars(session.State));
    }

    [Fact]
    public void TheBoardScreen_SaysWhatEachCardNeeds()
    {
        var session = Inn();
        Pin(session, InnCondition.Fresh);

        var board = session.BuildInnBoard();
        var card = Assert.Single(board.Cards);

        Assert.Equal("2 × Lettuce salad", card.Title);
        Assert.Equal("Fresh or better", card.Condition);
        Assert.EndsWith("coins · 1 ★ · +40 Chef", card.Reward);
        Assert.False(card.CanSend);
        Assert.Equal("lettuce_salad", card.CookDishId);
        Assert.Equal(0, board.Stars);
    }

    [Fact]
    public void ANewBoard_IsMentionedInTheMorning()
    {
        var session = Inn();

        var report = NightRunner.Run(session);

        Assert.Contains(report.ExtraRows, r => r.Shortcut == "inn");
    }
}
