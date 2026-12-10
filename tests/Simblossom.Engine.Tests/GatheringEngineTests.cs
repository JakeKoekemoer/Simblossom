using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.State;
using Simblossom.Domain.Content;
using Simblossom.Domain.Gathering;
using Simblossom.Domain.Story;
using Simblossom.Engine;

namespace Simblossom.Engine.Tests;

/// <summary>P30.32: the Gather command, the places panel's rows, the morning refill and the practice farm.</summary>
public class GatheringEngineTests
{
    private static Farm Real(int chapter = 3)
    {
        var farm = new Farm();
        farm.State.Flags[StoryService.ChapterFlag] = chapter;
        farm.State.Tools.AxeLevel = 1;        // 32.1: the places need a tool; these tests are about the stock and the days
        farm.State.Tools.PickaxeLevel = 1;
        return farm;
    }

    [Fact]
    public void Gather_GivesTheMaterial_AndSpendsStamina()
    {
        var farm = Real();
        int before = farm.State.Player.Stamina.Current;

        var result = farm.Do(new Gather("forest"));

        Assert.True(result.Ok);
        Assert.Equal(1, farm.State.Inventory.CountEverywhere("timber"));
        Assert.True(farm.State.Player.Stamina.Current < before);
        Assert.Contains("left today", result.Note);
    }

    [Fact]
    public void TheRows_SayWhatIsLeft_WhatItCosts_AndWhatIsClosed()
    {
        var farm = Real(chapter: 1);
        farm.Do(new Gather("forest"));
        var rows = farm.Session.GatherPlaces().ToDictionary(r => r.Id);

        Assert.Equal(3, rows.Count);
        Assert.Equal((11, 12, true, null), (rows["forest"].Left, rows["forest"].PerDay, rows["forest"].Open, rows["forest"].Closed));
        Assert.False(rows["quarry"].Open);
        Assert.Equal("Opens in chapter 2.", rows["quarry"].Closed);
        Assert.Equal("Timber", rows["forest"].ItemName);
    }

    [Fact]
    public void ANight_FillsThePlacesUpAgain()
    {
        var farm = Real();
        for (int i = 0; i < 3; i++) farm.Do(new Gather("iron_mine"));
        Assert.False(farm.Do(new Gather("iron_mine")).Ok);

        farm.Do(new Sleep());

        Assert.True(farm.Do(new Gather("iron_mine")).Ok);
        Assert.Equal(2, farm.Session.GatherPlaces().Single(r => r.Id == "iron_mine").Left);
    }

    [Fact]
    public void AnUnknownPlace_IsRefused()
    {
        Assert.False(Real().Do(new Gather("moon")).Ok);
    }

    [Fact]
    public void OnThePracticeFarm_NothingCanBeGathered()
    {
        var player = NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan", Pronouns: "she", Look: new FarmerLook(Face: "man"))).Player;
        var farm = new Farm(PracticeFarm.Create(Farm.Content, player));

        var result = farm.Do(new Gather("forest"));

        Assert.False(result.Ok);
        Assert.Equal(GameSession.PracticeGatherRefusal, result.Reason);
        Assert.All(farm.Session.GatherPlaces(), r => Assert.False(r.Open));
        Assert.Equal(12, GatheringService.Left(farm.State, GatheringService.Find(Farm.Content, "forest")!));
    }

    [Fact]
    public void TheDaysTaking_IsSavedWithTheFlags()
    {
        var farm = Real();
        farm.Do(new Gather("forest"));
        Assert.Equal(1, farm.State.Flags[GatheringService.FlagPrefix + "forest"]);
    }

    // ---- 32.1: the axe and the pickaxe ----

    private static Farm NoTools(int coins = 500)
    {
        var farm = new Farm();
        farm.State.Flags[StoryService.ChapterFlag] = 3;
        farm.State.Wallet.Coins = coins;
        return farm;
    }

    [Fact]
    public void WithoutAnAxe_TheForestRefuses_InWords()
    {
        var farm = NoTools();
        var result = farm.Do(new Gather("forest"));
        Assert.False(result.Ok);
        Assert.Contains("axe", result.Reason);
        Assert.Equal(0, farm.State.Inventory.CountEverywhere("timber"));
    }

    [Fact]
    public void BuyTool_TakesTheCoins_AndTheSnapshotShowsTheTool()
    {
        var farm = NoTools(500);
        int price = ToolService.Find(Farm.Content, "pickaxe")!.Price;

        var result = farm.Do(new BuyTool("pickaxe"));

        Assert.True(result.Ok);
        Assert.Equal(500 - price, farm.State.Wallet.Coins);
        Assert.Equal(1, farm.Session.Snapshot.Inventory.Tools.Pickaxe);
        Assert.Equal(0, farm.Session.Snapshot.Inventory.Tools.Axe);
        Assert.True(farm.Do(new Gather("quarry")).Ok);
    }

    [Fact]
    public void BuyTool_WithTooFewCoins_ChangesNothing()
    {
        var farm = NoTools(10);
        Assert.False(farm.Do(new BuyTool("axe")).Ok);
        Assert.Equal(10, farm.State.Wallet.Coins);
        Assert.Equal(0, farm.Session.Snapshot.Inventory.Tools.Axe);
    }

    [Fact]
    public void OnThePracticeFarm_NoToolCanBeBought()
    {
        var player = NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan", Pronouns: "she", Look: new FarmerLook(Face: "man"))).Player;
        var farm = new Farm(PracticeFarm.Create(Farm.Content, player));
        Assert.False(farm.Do(new BuyTool("axe")).Ok);
    }

    [Fact]
    public void TheToolRows_SayWhatEachCosts_AndWhatYouHave()
    {
        var farm = NoTools(500);
        farm.Do(new BuyTool("axe"));
        var rows = farm.Session.ToolShopRows().ToDictionary(r => r.Id);
        Assert.True(rows["axe"].Owned);
        Assert.False(rows["pickaxe"].Owned);
        Assert.Equal(ToolService.Find(Farm.Content, "pickaxe")!.Price, rows["pickaxe"].Price);
        Assert.True(rows["pickaxe"].CanBuy);
    }
}
