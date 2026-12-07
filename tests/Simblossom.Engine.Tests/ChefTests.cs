using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>The Chef (SPEC 23.11, Appendix C1).</summary>
public class ChefTests
{
    private static GameSession NewFarm(bool notebook = true, int inn = 1)
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, "Rowan"));
        state.Flags[StoryService.ChapterFlag] = 2;
        if (notebook) state.Flags["chefs_notebook"] = 1;
        state.BuildingLevels[Buildings.Inn] = inn;
        state.Inventory.Satchel.Restore([]);
        return new GameSession(state, Farm.Content);
    }

    private static ResidentSnapshot? Chef(GameSession s) => s.BuildVillage().Residents.SingleOrDefault(r => r.Id == "chef");

    [Fact]
    public void TheChef_IsNotInTheVillage_WithoutTheNotebook() => Assert.Null(Chef(NewFarm(notebook: false)));

    [Theory]
    [InlineData(1, 1, true)]   // Spring 1 is a Sunday
    [InlineData(1, 2, false)]  // Monday, still boarded up
    [InlineData(2, 2, true)]   // open: every day
    public void TheChef_WaitsOutsideOnSundays_AndIsInEveryDayOnceItOpens(int inn, int day, bool here)
    {
        var session = NewFarm(inn: inn);
        session.State.Date = new GameDate(1, Season.Spring, day);

        var chef = Chef(session)!;

        Assert.Equal(here, chef.HereToday);
        if (here) Assert.Equal(("inn", "Old Inn"), (chef.PlaceKey, chef.Where));
    }

    [Theory]
    [InlineData("tomato", Quality.Standard, 40)]
    [InlineData("turnip", Quality.Standard, 15)]
    [InlineData("turnip", Quality.Exceptional, 40)] // anything Exceptional
    public void TheChef_LikesTomatoes_AndAnythingExceptional(string item, Quality quality, int points)
    {
        var session = NewFarm();
        session.State.Inventory.Satchel.AddUpTo(item, quality, 1);

        Assert.True(session.Execute(new GiveGift("chef", item, (QualityLevel)quality)).Ok);

        Assert.Equal(points, session.State.Resident("chef").Points);
    }

    [Fact]
    public void AtThreeHearts_TheChefTeachesCornbread_AndGivesCompost()
    {
        var session = NewFarm();
        session.State.Resident("chef").Points = 290;

        session.Execute(new ChatWith("chef"));

        Assert.True(KitchenService.IsLearned(session.State, Farm.Content, Farm.Content.Recipe("cornbread")));
        Assert.Equal(5, session.State.Inventory.CountEverywhere("compost"));
    }

    [Fact]
    public void AtFiveHearts_TheChefGivesIronAndCoins()
    {
        var session = NewFarm();
        var chef = session.State.Resident("chef");
        (chef.Points, chef.ThankedHearts) = (490, 3);
        int coins = session.State.Wallet.Coins;

        session.Execute(new ChatWith("chef"));

        Assert.Equal(10, session.State.Inventory.CountEverywhere("iron"));
        Assert.Equal(coins + 400, session.State.Wallet.Coins);
    }

    [Fact]
    public void ThereAreThreeEverydayLines_InEveryChapter() =>
        Assert.All(Enumerable.Range(1, 5), c => Assert.Equal(3, Farm.Content.Resident("chef").Lines["ch" + c].Count));

    [Fact]
    public void MeetingTheChef_PlaysTheFirstMeetingOnce()
    {
        var session = NewFarm();

        session.PlaceOpened("resident.chef");

        Assert.Equal("chef_meet", session.PendingScene);
    }

    [Fact]
    public void ReopeningTheInn_PlaysItsScene()
    {
        var session = NewFarm();
        session.State.Flags[StoryService.ChapterFlag] = 3;
        session.State.Wallet.Coins = 5000;
        session.State.Inventory.Storage.Capacity = 500;
        foreach (string item in new[] { "timber", "stone", "paint" }) session.State.Inventory.Storage.AddUpTo(item, Quality.Standard, 60);
        foreach (string item in new[] { "timber", "stone", "paint", "coins" }) session.Execute(new GiveToInn(item));

        Assert.True(session.Execute(new ReopenInn()).Ok);

        Assert.Contains("inn_reopened", StoryService.Pending(session.State));
    }
}
