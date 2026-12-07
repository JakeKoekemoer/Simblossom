using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;
using Simblossom.Engine.Movement;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>The Old Inn: its restoration and levels (SPEC 23.10, Appendix B26).</summary>
public class InnTests
{
    private static GameSession NewFarm(int chapter = 3, bool notebook = true, int coins = 20000)
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, "Rowan"));
        state.Flags[StoryService.ChapterFlag] = chapter;
        if (notebook) state.Flags["chefs_notebook"] = 1;
        state.Wallet.Coins = coins;
        state.Inventory.Storage.Capacity = 2000;
        foreach (string item in new[] { "timber", "stone", "paint", "iron" }) state.Inventory.Storage.AddUpTo(item, Quality.Standard, 200);
        return new GameSession(state, Farm.Content);
    }

    private static void GiveEverything(GameSession s)
    {
        foreach (string item in new[] { "timber", "stone", "paint", "coins" }) Assert.True(s.Execute(new GiveToInn(item)).Ok, item);
    }

    [Fact]
    public void TheInn_StartsBoardedUp_AndAsksForTheAppendixsPieces()
    {
        var inn = NewFarm().BuildInnRestoration();

        Assert.False(inn.Open);
        Assert.True(inn.Unlocked);
        Assert.Equal([("coins", 1000), ("paint", 8), ("stone", 30), ("timber", 50)],
            inn.Bars.Select(b => (b.Item, b.Needed)).OrderBy(b => b.Item, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(2, true, "Opens in Chapter 3", "This opens in Chapter 3.")]
    [InlineData(3, false, "Needs the Chef's notebook", "Needs the Chef's notebook.")]
    public void ItCannotBeRestored_BeforeChapterTwoIsDone_OrWithoutTheNotebook(int chapter, bool notebook, string why, string refusal)
    {
        var session = NewFarm(chapter, notebook);

        var result = session.Execute(new GiveToInn("timber"));

        Assert.False(result.Ok);
        Assert.Equal(refusal, result.Reason);
        Assert.Equal(why, session.BuildInnRestoration().LockedText);
        Assert.False(session.BuildInnRestoration().Unlocked);
    }

    [Fact]
    public void WhenEveryBarIsFull_ItReopens()
    {
        var session = NewFarm();
        Assert.False(session.Execute(new ReopenInn()).Ok);

        GiveEverything(session);
        var result = session.Execute(new ReopenInn());

        Assert.True(result.Ok, result.Reason);
        Assert.Equal("The Old Inn has reopened!", result.Note);
        Assert.Equal(2, session.State.Level(Buildings.Inn));
        Assert.Equal(19000, session.State.Wallet.Coins);
        Assert.True(session.BuildInnRestoration().Open);
    }

    [Fact]
    public void LaterLevels_WaitForStars()
    {
        var session = NewFarm();
        session.State.BuildingLevels[Buildings.Inn] = 2;
        session.State.Flags[InnService.StarsFlag] = 4;

        var row = session.BuildUpgrades().Rows.Single(r => r.Id == Buildings.Inn);
        Assert.Equal("Needs 5 ★ · you have 4", row.Locked);
        Assert.False(session.Execute(new UpgradeBuilding(Buildings.Inn)).Ok);

        session.State.Flags[InnService.StarsFlag] = 5;
        Assert.True(session.Execute(new UpgradeBuilding(Buildings.Inn)).Ok);
    }

    [Fact]
    public void TheValleyRestaurant_WarmsEveryNeighbourByOneHeart_Once()
    {
        var session = NewFarm();
        session.State.BuildingLevels[Buildings.Inn] = 4;
        session.State.Flags[InnService.StarsFlag] = 25;
        int before = session.State.Resident("shopkeeper").Points;
        Assert.True(session.Execute(new UpgradeBuilding(Buildings.Inn)).Ok);

        NightRunner.Run(session);
        NightRunner.Run(session);

        Assert.Equal(5, session.State.Level(Buildings.Inn));
        Assert.Equal(before + Farm.Content.Friendship.PointsPerHeart, session.State.Resident("shopkeeper").Points);
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, null)]
    [InlineData(3, 6)]
    [InlineData(5, 6)]
    public void TheDiningRoom_BringsMoreVisitorsToTheCafe(int level, int? bonus)
    {
        var session = NewFarm();
        session.State.BuildingLevels[Buildings.Inn] = level;

        Assert.Equal(bonus, InnService.CafeVisitorBonus(session.State, Farm.Content));
    }

    [Fact]
    public void TheVillagePaths_ReachTheInn()
    {
        var route = VillagePaths.Route("farm", "inn");

        Assert.Contains("inn", VillagePaths.Places);
        Assert.Equal(new Pt(366, 94), route[^1]);
        Assert.True(route.Count >= 3);
    }
}
