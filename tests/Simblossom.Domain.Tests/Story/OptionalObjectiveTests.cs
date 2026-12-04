using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Tests.Story;

/// <summary>SB-22: the optional "Tidy the yard" task, the ClutterCleared predicate, and chapters never waiting for optional tasks.</summary>
public class OptionalObjectiveTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState()
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 60),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        return state;
    }

    private static void FinishPrologue(GameState s)
    {
        s.Flags[StoryService.ChapterFlag] = 0;
        s.Notes[StoryService.DoneNote] = "p1,p2,p3,p4,p5";
    }

    [Fact]
    public void ThePredicate_IsKnown_AndCountsClearedClutter()
    {
        Assert.Contains("ClutterCleared", ObjectiveEvaluator.KnownTypes);
        var s = NewState();
        var p = new PredicateDef("ClutterCleared", Count: 12);
        Assert.Equal((0, 12), ObjectiveEvaluator.Progress(s, p));
        s.Flags[Stats.Clutter] = 5;
        Assert.Equal((5, 12), ObjectiveEvaluator.Progress(s, p));
        s.Flags[Stats.Clutter] = 40;
        Assert.Equal((12, 12), ObjectiveEvaluator.Progress(s, p));
        Assert.True(ObjectiveEvaluator.IsDone(s, p));
    }

    [Fact]
    public void TheTidyTask_IsOptional_AndComesAfterTheCottage()
    {
        var tidy = Content.Story.Chapters[0].Objectives.Single(o => o.Id == "x_tidy");
        Assert.True(tidy.Optional);
        Assert.Equal("p1", tidy.After);
        Assert.Equal("ClutterCleared", tidy.Predicate.Type);
        Assert.Equal(12, tidy.Predicate.Count);
    }

    [Fact]
    public void TheTidyTask_IsNeverShownAsTheCurrentStep()
    {
        var s = NewState();
        s.Notes[StoryService.DoneNote] = "p1";
        Assert.DoesNotContain(StoryService.Showing(s, Content.Story), o => o.Id == "x_tidy");
        Assert.Contains(StoryService.Extras(s, Content.Story), o => o.Id == "x_tidy");
    }

    [Fact]
    public void TheTidyTask_IsHiddenUntilTheCottageIsOpened()
    {
        var s = NewState();
        Assert.Empty(StoryService.Extras(s, Content.Story));
    }

    [Fact]
    public void Chapter1Unlocks_WithTheYardUntouched()
    {
        var s = NewState();
        FinishPrologue(s);

        var update = StoryService.Evaluate(s, Content);

        Assert.Equal(1, StoryService.Chapter(s));
        Assert.Contains(update.ChaptersCompleted, c => c.Number == 0);
        Assert.False(StoryService.IsDone(s, "x_tidy"));
    }

    [Fact]
    public void ClearingTwelveSpots_CompletesTheTask_PaysTheShopkeeper_AndSaysSo()
    {
        var s = NewState();
        s.Notes[StoryService.DoneNote] = "p1";
        s.Flags[Stats.Clutter] = 11;
        Assert.False(StoryService.Evaluate(s, Content).Completed.Any(o => o.Id == "x_tidy"));
        int before = s.Resident("shopkeeper").Points;

        s.Flags[Stats.Clutter] = 12;
        var update = StoryService.Evaluate(s, Content);

        Assert.Contains(update.Completed, o => o.Id == "x_tidy");
        Assert.True(StoryService.IsDone(s, "x_tidy"));
        Assert.Equal(before + 20, s.Resident("shopkeeper").Points);
        Assert.Contains("The yard looks like someone lives here.", update.Toasts);
    }

    [Fact]
    public void TheTidyTask_PaysOnlyOnce()
    {
        var s = NewState();
        s.Notes[StoryService.DoneNote] = "p1";
        s.Flags[Stats.Clutter] = 12;
        StoryService.Evaluate(s, Content);
        int after = s.Resident("shopkeeper").Points;

        StoryService.Evaluate(s, Content);
        s.Flags[Stats.Clutter] = 20;
        StoryService.Evaluate(s, Content);

        Assert.Equal(after, s.Resident("shopkeeper").Points);
    }

    [Fact]
    public void TheTask_StillCompletesAfterTheNextChapterBegins()
    {
        var s = NewState();
        FinishPrologue(s);
        StoryService.Evaluate(s, Content);
        Assert.Equal(1, StoryService.Chapter(s));

        s.Flags[Stats.Clutter] = 12;
        var update = StoryService.Evaluate(s, Content);

        Assert.Contains(update.Completed, o => o.Id == "x_tidy");
    }

    [Fact]
    public void TheMarketRegular_HasABuntingLine_ThatOnlyShowsWhenBuntingStands()
    {
        var regular = Content.Resident("market_regular");
        var without = FriendshipService.LinesFor(regular, 3);
        var with = FriendshipService.LinesFor(regular, 3, bunting: true);

        Assert.DoesNotContain(without, l => l.Contains("bunting", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(with, l => l == "Walked past your place. The bunting's a nice touch.");
        Assert.Equal(without.Count + 1, with.Count);
    }

    [Fact]
    public void TheFarmCharmTip_Exists_AndIsInTheGuide()
    {
        var tip = Content.Tips.Single(t => t.Id == "farm-charm");
        Assert.Contains("prices", tip.Text, StringComparison.OrdinalIgnoreCase);
        Assert.True(tip.Text.Length <= Simblossom.Domain.Tips.TipValidator.MaxTextLength);
    }

    [Fact]
    public void TheShopkeepersFirstVisit_AsksYouToClearTheRubbish()
    {
        var scene = Content.Story.Scene("ch1_shop_first")!;
        Assert.Contains(scene.Lines, l => l.Speaker == "shopkeeper" && l.Text.StartsWith("And clear that rubbish by the gate.", StringComparison.Ordinal));
    }
}
