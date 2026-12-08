using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests.Movement;

public class StoryEngineTests
{
    private static WalkingFarm Prologue()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 0;
        return w;
    }

    private static void Plant6(WalkingFarm w)
    {
        string[] ids = ["A1", "B1", "C1", "D1", "A2", "B2"];
        foreach (string id in ids) Assert.True(w.Farm.Do(new ClearPlot(id)).Ok);
        foreach (string id in ids) Assert.True(w.Farm.Do(new PlantSeed(id, "lettuce")).Ok);
        foreach (string id in ids) Assert.True(w.Farm.Do(new WaterPlot(id)).Ok);
    }

    [Fact]
    public void ThePrologue_IsPlayedByCommands_AndOpensChapterOne()
    {
        var w = Prologue();
        w.Farm.State.Wallet.Coins = 150;
        Assert.Equal("Open up the cottage", w.Session.CurrentTaskText());

        // p1: walking to the cottage and arriving.
        w.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "cottage")));
        w.WalkUntilStopped();
        Assert.True(StoryService.IsDone(w.Farm.State, "p1"));
        Assert.Contains("p1_cottage", StoryService.Pending(w.Farm.State));
        Assert.Equal("Clear the first field", w.Session.CurrentTaskText());

        Plant6(w);
        Assert.True(StoryService.IsDone(w.Farm.State, "p4"));
        Assert.Equal("Go to bed", w.Session.CurrentTaskText());
        Assert.Contains(w.Farm.Events.OfType<ObjectiveCompleted>(), o => o.Id == "p2");

        w.Farm.Do(new Sleep());

        Assert.Equal(1, StoryService.Chapter(w.Farm.State));
        Assert.Contains(w.Farm.Events, e => e is ChapterUnlocked { Number: 1, Title: "Bare Ground" });
        Assert.Contains(w.Session.LastMorningSummary!.Rows, r => r.Text == "The shop left you a welcome note." && r.Shortcut == "journal");
    }

    [Fact]
    public void ObjectiveToasts_AreShown()
    {
        var w = Prologue();

        w.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "cottage")));
        w.WalkUntilStopped();

        Assert.Contains(w.Farm.Events.OfType<ToastEvent>(), t => t.Text == "Done: Open up the cottage");
    }

    [Fact]
    public void FinishingAScene_AppliesItsEffects_AndRemovesItFromTheQueue()
    {
        var w = Prologue();
        w.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "cottage")));
        w.WalkUntilStopped();
        Assert.Equal("p1_cottage", w.Session.PendingScene);

        var result = w.Farm.Do(new FinishScene("p1_cottage"));

        Assert.True(result.Ok);
        Assert.True(StoryService.Seen(w.Farm.State, "p1_cottage"));
        Assert.Null(w.Session.PendingScene);
    }

    [Fact]
    public void ChoicesInAScene_ApplyTheirEffects_AndDisappearOnceUsed()
    {
        // A scene of the test's own, so the check does not lean on which story choices happen to give something.
        const string counter = "test.choice";
        var choice = new ChoiceDef("Yes", Effects: [new EffectDef("bump", Name: counter)]);
        var scene = new SceneDef("test_choice", "store", null, [new LineDef("shopkeeper", "Well?", [choice])]);
        var story = Farm.Content.Story;
        var scenes = new Dictionary<string, SceneDef>(story.Scenes) { [scene.Id] = scene };
        var w = new WalkingFarm();
        var session = new GameSession(w.Farm.State, Farm.Content with { Story = story with { Scenes = scenes } });

        Assert.True(session.Execute(new PickChoice(scene.Id, 0, 0)).Ok);

        Assert.Equal(1, w.Farm.State.Flags[counter]);
        Assert.True(StoryService.ChoiceUsed(w.Farm.State, scene.Id, 0, 0));
        Assert.False(session.Execute(new PickChoice(scene.Id, 5, 0)).Ok);
    }

    [Fact]
    public void AskingTheShopkeeperAboutTheSlips_IsNotAnOpinionOnTheOffer()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 2;

        Assert.True(w.Farm.Do(new PickChoice("ch2_shop_slips", 0, 0)).Ok);

        Assert.Equal(0, w.Farm.State.Flags.GetValueOrDefault(Stats.Opinions));
        Assert.True(StoryService.ChoiceUsed(w.Farm.State, "ch2_shop_slips", 0, 0));
    }

    [Fact]
    public void OpenChat_CountsAsMeetingTheResident()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 1;

        w.Farm.Do(new OpenChat("shopkeeper"));

        Assert.True(w.Farm.State.Resident("shopkeeper").Met);
        Assert.True(StoryService.IsDone(w.Farm.State, "c1b"));
        Assert.False(w.Farm.Do(new OpenChat("nobody")).Ok);
    }

    [Fact]
    public void TheLease_IsPaidOnceInChapterOne_AndNeedsTheCoins()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 1;
        w.Farm.State.Wallet.Coins = 300;

        Assert.Equal("You need 100 more coins for the instalment.", w.Farm.Do(new PayLease(400)).Reason);
        w.Farm.State.Wallet.Coins = 1000;
        Assert.Equal(GameSession.LeaseAmountMessage, w.Farm.Do(new PayLease(399)).Reason);

        var paid = w.Farm.Do(new PayLease(400));

        Assert.True(paid.Ok);
        Assert.Equal(600, w.Farm.State.Wallet.Coins);
        Assert.True(StoryService.IsDone(w.Farm.State, "c1g"));
        Assert.Contains("ch1_lease", StoryService.Pending(w.Farm.State));
        Assert.False(w.Farm.Do(new PayLease(400)).Ok); // once is enough
    }

    [Fact]
    public void TheGreenhouse_OpensAfterTheFirstSale_AndNotBefore()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 1;

        var early = w.Farm.Do(new VisitGreenhouse());
        Assert.False(early.Ok);
        Assert.StartsWith("The polytunnel is still torn", early.Reason);

        w.Farm.State.Flags[Stats.Sold] = 1;
        w.Farm.Do(new Sleep()); // evaluates the story: c1c is done
        var open = w.Farm.Do(new VisitGreenhouse());

        Assert.True(open.Ok);
        Assert.Equal(3, w.Farm.State.Fields[GameSession.GreenhouseField].Plots.Count);
        Assert.True(StoryService.IsDone(w.Farm.State, "c1e"));
    }

    [Fact]
    public void SellingAtTheStore_CountsTowardChapterTwosLettuce()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 2;
        w.Farm.State.Date = Simblossom.Domain.Calendar.GameDate.Start.AddDays(2); // a weekday
        InventoryService.Add(w.Farm.State.Inventory, "lettuce", Quality.Standard, 6);

        w.Farm.Do(new SellStack("lettuce", QualityLevel.Standard));

        Assert.True(StoryService.IsDone(w.Farm.State, "c2a"));
    }

    [Fact]
    public void TheStoryCountersAndNotes_AreInTheDigest_SoTheyAreSavedAndReplayable()
    {
        var a = new WalkingFarm();
        var b = new WalkingFarm();
        a.Farm.State.Flags[StoryService.ChapterFlag] = 0;
        b.Farm.State.Flags[StoryService.ChapterFlag] = 0;

        a.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "cottage")));
        a.WalkUntilStopped();

        Assert.NotEqual(NightRunner.Digest(a.Farm.State), NightRunner.Digest(b.Farm.State));
    }
}
