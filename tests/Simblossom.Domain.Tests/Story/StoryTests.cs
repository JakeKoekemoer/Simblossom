using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Tests.Story;

public class StoryTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int chapter = 0)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 500),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.Flags[StoryService.ChapterFlag] = chapter;
        return state;
    }

    // ---- the predicate types ----

    [Theory]
    [InlineData("ClearPlots", Stats.Cleared, 6)]
    [InlineData("PlantCount", Stats.Planted, 6)]
    [InlineData("WaterCount", Stats.Watered, 6)]
    [InlineData("DayEnded", Stats.Nights, 1)]
    [InlineData("RecurringSlipsDelivered", Stats.Recurring, 3)]
    [InlineData("CompostUses", Stats.Compost, 2)]
    [InlineData("OpinionsHeard", Stats.Opinions, 2)]
    [InlineData("StallDistinctItems", Stats.StallDistinct, 6)]
    public void CountingPredicates_ReportProgress_AndFinishAtTheTarget(string type, string flag, int count)
    {
        var s = NewState();
        var p = new PredicateDef(type, Count: count);

        Assert.Equal((0, count), ObjectiveEvaluator.Progress(s, p));
        s.Flags[flag] = count - 1;
        Assert.Equal((count - 1, count), ObjectiveEvaluator.Progress(s, p));
        Assert.False(ObjectiveEvaluator.IsDone(s, p));
        s.Flags[flag] = count + 5;
        Assert.Equal((count, count), ObjectiveEvaluator.Progress(s, p)); // never shows more than the target
        Assert.True(ObjectiveEvaluator.IsDone(s, p));
    }

    [Fact]
    public void ArriveAt_HarvestAny_Harvest_SellToStore_OpenChat_AreEachTheirOwnCounter()
    {
        var s = NewState();
        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("ArriveAt", Target: "building:cottage")));
        Stats.Bump(s, Stats.Arrived("building:cottage"));
        Assert.True(ObjectiveEvaluator.IsDone(s, new PredicateDef("ArriveAt", Target: "building:cottage")));
        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("ArriveAt", Target: "building:shed")));

        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("HarvestAny")));
        Stats.Bump(s, Stats.Harvest);
        Assert.True(ObjectiveEvaluator.IsDone(s, new PredicateDef("HarvestAny")));

        var carrots = new PredicateDef("Harvest", Item: "carrot", Count: 3);
        Stats.Bump(s, Stats.HarvestOf("carrot"), 2);
        Assert.Equal((2, 3), ObjectiveEvaluator.Progress(s, carrots));

        var anySale = new PredicateDef("SellToStore", Count: 1);
        var lettuce = new PredicateDef("SellToStore", Item: "lettuce", Count: 6);
        Stats.Bump(s, Stats.Sold, 2);
        Stats.Bump(s, Stats.SoldOf("lettuce"), 2);
        Assert.True(ObjectiveEvaluator.IsDone(s, anySale));
        Assert.Equal((2, 6), ObjectiveEvaluator.Progress(s, lettuce));

        var chat = new PredicateDef("OpenChat", Resident: "shopkeeper");
        Assert.False(ObjectiveEvaluator.IsDone(s, chat));
        Stats.Bump(s, Stats.Chat("shopkeeper"));
        Assert.True(ObjectiveEvaluator.IsDone(s, chat));
        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("OpenChat", Resident: "cafe_owner")));
    }

    [Fact]
    public void BuildingLevel_ReadsTheLevelDirectly()
    {
        var s = NewState();
        var p = new PredicateDef("BuildingLevel", Building: "cottage", Level: 2);

        Assert.Equal((1, 2), ObjectiveEvaluator.Progress(s, p));
        s.BuildingLevels["cottage"] = 3;
        Assert.Equal((2, 2), ObjectiveEvaluator.Progress(s, p));
    }

    [Fact]
    public void SlipLeaseMarketSceneFlagSupplier_Predicates()
    {
        var s = NewState();

        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("DeliverSlip", Id: "13")));
        s.Flags[Stats.SlipDelivered(13)] = 1;
        Assert.True(ObjectiveEvaluator.IsDone(s, new PredicateDef("DeliverSlip", Id: "13")));
        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("DeliverSlip", Id: "14")));

        var lease = new PredicateDef("PayLease", Amount: 400);
        s.Flags[Stats.Lease] = 250;
        Assert.Equal((250, 400), ObjectiveEvaluator.Progress(s, lease));
        s.Flags[Stats.Lease] = 400;
        Assert.True(ObjectiveEvaluator.IsDone(s, lease));

        var market = new PredicateDef("MarketRun", Count: 3);
        s.Flags[Stats.MarketRunsChapter] = 1;
        s.Flags[Stats.MarketDistinctChapter] = 2;
        Assert.False(ObjectiveEvaluator.IsDone(s, market));
        s.Flags[Stats.MarketDistinctChapter] = 3;
        Assert.True(ObjectiveEvaluator.IsDone(s, market));

        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("SceneSeen", Id: "p1_cottage")));
        StoryService.MarkSeen(s, "p1_cottage");
        Assert.True(ObjectiveEvaluator.IsDone(s, new PredicateDef("SceneSeen", Id: "p1_cottage")));

        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("SupplierGoodSold")));
        s.Flags[Stats.Supplier] = 1;
        Assert.True(ObjectiveEvaluator.IsDone(s, new PredicateDef("SupplierGoodSold")));

        var flag = new PredicateDef("Flag", Name: "greenhouse.open");
        Assert.False(ObjectiveEvaluator.IsDone(s, flag));
        s.Flags["greenhouse.open"] = 1;
        Assert.True(ObjectiveEvaluator.IsDone(s, flag));
    }

    [Fact]
    public void EveryKnownType_IsHandled_AndAnUnknownOneNeverCompletes()
    {
        var s = NewState();

        Assert.All(ObjectiveEvaluator.KnownTypes, t => Assert.True(ObjectiveEvaluator.Progress(s, new PredicateDef(t, Count: 1, Amount: 1, Level: 2)).Target >= 1));
        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("Nonsense")));
        Assert.Equal(25, ObjectiveEvaluator.KnownTypes.Count); // + ClutterCleared (SB-22), + the three of 0.2.0 (C11)
    }

    // ---- the runner ----

    [Fact]
    public void ThePrologue_ShowsOneObjectiveAtATime()
    {
        var s = NewState(0);

        Assert.Equal(["p1"], StoryService.Showing(s, Content.Story).Select(o => o.Id));
        Assert.Equal("Open up the cottage", StoryService.TaskText(s, Content.Story));

        Stats.Bump(s, Stats.Arrived("building:cottage"));
        var update = StoryService.Evaluate(s, Content);

        Assert.Equal(["p1"], update.Completed.Select(o => o.Id));
        Assert.Equal(["p2"], StoryService.Showing(s, Content.Story).Select(o => o.Id));
        Assert.Equal("Clear the first field", StoryService.TaskText(s, Content.Story));
    }

    [Fact]
    public void ASequentialChapter_CompletesSeveralInOneGo_WhenTheyAreAlreadyTrue()
    {
        var s = NewState(0);
        Stats.Bump(s, Stats.Arrived("building:cottage"));
        s.Flags[Stats.Cleared] = 6;
        s.Flags[Stats.Planted] = 6;

        var update = StoryService.Evaluate(s, Content);

        Assert.Equal(["p1", "p2", "p3"], update.Completed.Select(o => o.Id));
        Assert.Equal("Water them", StoryService.TaskText(s, Content.Story));
    }

    [Fact]
    public void FinishingThePrologue_UnlocksChapterOne_WithAMorningNote()
    {
        var s = NewState(0);
        Stats.Bump(s, Stats.Arrived("building:cottage"));
        s.Flags[Stats.Cleared] = 6;
        s.Flags[Stats.Planted] = 6;
        s.Flags[Stats.Watered] = 6;
        s.Flags[Stats.Nights] = 1;

        var update = StoryService.Evaluate(s, Content);

        Assert.Equal(1, StoryService.Chapter(s));
        Assert.Equal(["prologue"], update.ChaptersCompleted.Select(c => c.Id));
        Assert.Equal(["The shop left you a welcome note."], update.Notes);
        Assert.Equal(7, StoryService.Showing(s, Content.Story).Count); // chapter 1's objectives are all showing
    }

    [Fact]
    public void AChapterWithParallelObjectives_ShowsAllOfThem_AndDropsDoneOnes()
    {
        var s = NewState(1);
        s.Flags[Stats.Harvest] = 1;

        StoryService.Evaluate(s, Content);

        Assert.DoesNotContain(StoryService.Showing(s, Content.Story), o => o.Id == "c1a");
        Assert.Equal(6, StoryService.Showing(s, Content.Story).Count);
        Assert.True(StoryService.IsDone(s, "c1a"));
    }

    [Fact]
    public void ChapterOne_NeedsEveryObjective_BeforeChapterTwoOpens()
    {
        var s = NewState(1);
        s.Flags[Stats.Harvest] = 1;
        Stats.Bump(s, Stats.Chat("shopkeeper"));
        s.Flags[Stats.Sold] = 1;
        s.BuildingLevels["cottage"] = 2;
        s.Flags["greenhouse.open"] = 1;
        s.Flags[Stats.SlipDelivered(13)] = 1;

        StoryService.Evaluate(s, Content);
        Assert.Equal(1, StoryService.Chapter(s)); // the lease is still unpaid

        s.Flags[Stats.Lease] = 400;
        var update = StoryService.Evaluate(s, Content);

        Assert.Equal(2, StoryService.Chapter(s));
        Assert.Equal(["ch1"], update.ChaptersCompleted.Select(c => c.Id));
        Assert.Contains("ch1_end", StoryService.Pending(s));
    }

    [Fact]
    public void Evaluating_AgainChangesNothing()
    {
        var s = NewState(0);
        Stats.Bump(s, Stats.Arrived("building:cottage"));
        StoryService.Evaluate(s, Content);

        var again = StoryService.Evaluate(s, Content);

        Assert.False(again.Changed);
    }

    [Fact]
    public void ScenesTriggered_AfterAnObjective_AreQueuedOnce_AndLeaveTheQueueWhenSeen()
    {
        var s = NewState(0);
        Stats.Bump(s, Stats.Arrived("building:cottage"));

        var update = StoryService.Evaluate(s, Content);

        Assert.Contains("p1_cottage", update.ScenesQueued);
        Assert.Equal(["p1_cottage"], StoryService.Pending(s));
        StoryService.Evaluate(s, Content);
        Assert.Equal(["p1_cottage"], StoryService.Pending(s)); // not queued twice

        var scene = Content.Story.Scene("p1_cottage")!;
        string? note = StoryService.Finish(s, Content, scene);

        Assert.Empty(StoryService.Pending(s));
        Assert.True(StoryService.Seen(s, "p1_cottage"));
        Assert.Equal("You found a battered rod", note); // SB-9: the scene now gives the rod (it was null before)
    }

    [Fact]
    public void ChapterStartSlips_AndScenes_FollowTheirTrigger()
    {
        var s = NewState(1);
        s.Flags[Stats.Harvest] = 1;
        Stats.Bump(s, Stats.Chat("shopkeeper"));
        s.Flags[Stats.Sold] = 1;
        s.BuildingLevels["cottage"] = 2;
        s.Flags["greenhouse.open"] = 1;
        s.Flags[Stats.SlipDelivered(13)] = 1;
        s.Flags[Stats.Lease] = 400;

        StoryService.Evaluate(s, Content);

        Assert.Equal(2, StoryService.Chapter(s));
        Assert.Equal(14, Content.Story.Slips.Single(x => x.Arrives is { On: "chapterStart", Id: "ch2" }).Id);
    }

    [Fact]
    public void OpeningThePlace_FindsTheSceneForThisChapter_OnlyUntilItIsSeen()
    {
        var s = NewState(1);

        Assert.Equal("ch1_shop_first", StoryService.SceneOnOpen(s, Content.Story, "store"));
        Assert.Null(StoryService.SceneOnOpen(s, Content.Story, "market"));

        StoryService.MarkSeen(s, "ch1_shop_first");
        Assert.Null(StoryService.SceneOnOpen(s, Content.Story, "store"));

        s.Flags[StoryService.ChapterFlag] = 2;
        Assert.Equal("ch2_shop_slips", StoryService.SceneOnOpen(s, Content.Story, "store"));
    }

    [Fact]
    public void OnceOnlyChoices_AreRememberedPerScene()
    {
        var s = NewState(2);

        Assert.False(StoryService.ChoiceUsed(s, "ch2_shop_slips", 0, 0));
        StoryService.UseChoice(s, "ch2_shop_slips", 0, 0);

        Assert.True(StoryService.ChoiceUsed(s, "ch2_shop_slips", 0, 0));
        Assert.False(StoryService.ChoiceUsed(s, "ch2_shop_slips", 0, 1));
        Assert.False(StoryService.ChoiceUsed(s, "ch1_shop_first", 0, 0));
    }

    // ---- effects ----

    [Fact]
    public void Effects_GiveCoinsItemsSeedsFriendshipFlagsAndAHen()
    {
        var s = NewState();
        InventoryService.AddSeeds(s.Inventory, "lettuce", 0);

        string? note = StoryService.Apply(s, Content,
        [
            new EffectDef("coins", Amount: 50),
            new EffectDef("item", Item: "timber", Amount: 3),
            new EffectDef("seeds", Item: "carrot", Amount: 4),
            new EffectDef("friendship", Resident: "shopkeeper", Amount: 40),
            new EffectDef("flag", Name: "greenhouse.open"),
            new EffectDef("bump", Name: Stats.Opinions),
            new EffectDef("hen"),
        ]);

        Assert.Equal(50, s.Wallet.Coins);
        Assert.Equal(3, s.Inventory.CountEverywhere("timber"));
        Assert.Equal(4, s.Inventory.SeedCount("carrot"));
        Assert.Equal(40, s.Resident("shopkeeper").Points);
        Assert.Equal(1, s.Flags["greenhouse.open"]);
        Assert.Equal(1, s.Flags[Stats.Opinions]);
        Assert.Equal(1, s.Flags["hens.arrived"]);
        Assert.Equal("+50 coins · +3 timber · +4 carrot seeds · a hen has arrived", note);
    }

    [Fact]
    public void NoEffects_SaysNothing()
    {
        Assert.Null(StoryService.Apply(NewState(), Content, null));
        Assert.Null(StoryService.Apply(NewState(), Content, []));
    }

    // ---- the content itself ----

    [Fact]
    public void TheStoryFiles_AreValid_AndHaveAllSixChapters()
    {
        Assert.Empty(StoryValidator.Validate(Content));
        Assert.Equal(["prologue", "ch1", "ch2", "ch3", "ch4", "ch5"], Content.Story.Chapters.Select(c => c.Id));
        Assert.Equal([7, 6, 3], [Content.Story.Chapter(3)!.Objectives.Count, Content.Story.Chapter(4)!.Objectives.Count, Content.Story.Chapter(5)!.Objectives.Count]);
        Assert.Equal(6, Content.Story.Chapter(0)!.Objectives.Count); // five steps + the optional "Tidy the yard" (SB-22)
        Assert.Equal(7, Content.Story.Chapter(1)!.Objectives.Count);
        Assert.Equal(4, Content.Story.Chapter(2)!.Objectives.Count);
        Assert.Equal([13, 14, 20], Content.Story.Slips.Select(x => x.Id));
        Assert.Equal(180, Content.Story.Slip(13)!.RewardCoins);
        Assert.Equal(210, Content.Story.Slip(14)!.RewardCoins);
    }

    private static IReadOnlyList<string> ValidateWith(Func<StoryContent, StoryContent> change) =>
        StoryValidator.Validate(Content with { Story = change(Content.Story) });

    [Fact]
    public void TheValidator_CatchesBrokenReferences_WithAUsefulMessage()
    {
        var badObjective = new ObjectiveDef("zz", "Do a thing", "", new PredicateDef("Harvest", Item: "unobtainium", Count: 1));
        var errors = ValidateWith(s => s with { Chapters = [s.Chapters[0] with { Objectives = [.. s.Chapters[0].Objectives, badObjective] }, .. s.Chapters.Skip(1)] });
        Assert.Contains(errors, e => e.Contains("objective 'zz'") && e.Contains("real item"));

        errors = ValidateWith(s => s with { Chapters = [s.Chapters[0], s.Chapters[2] with { Number = 2 }] });
        Assert.Contains(errors, e => e.Contains("numbered 0, 1, 2"));

        errors = ValidateWith(s => s with { Slips = [s.Slips[0] with { Lines = [new SlipLineDef("lettuce", 1, "nobody")] }] });
        Assert.Contains(errors, e => e.Contains("slip #13") && e.Contains("'nobody' is not a resident"));

        errors = ValidateWith(s => s with { Chapters = [s.Chapters[0] with { Objectives = [new ObjectiveDef("q", "x", "", new PredicateDef("Teleport"))] }, .. s.Chapters.Skip(1)] });
        Assert.Contains(errors, e => e.Contains("'Teleport' is not one of the known types"));
    }

    [Fact]
    public void TheValidator_CatchesBadScenesAndTriggers()
    {
        var scenes = Content.Story.Scenes.ToDictionary(p => p.Key, p => p.Value);
        scenes["bad"] = new SceneDef("bad", "farm", new TriggerDef("afterObjective", "nope"), [new LineDef("ghost", "Boo")]);

        var errors = StoryValidator.Validate(Content with { Story = Content.Story with { Scenes = scenes } });

        Assert.Contains(errors, e => e.Contains("scene 'bad'") && e.Contains("objective 'nope', which does not exist"));
        Assert.Contains(errors, e => e.Contains("speaker 'ghost'"));
    }

    [Fact]
    public void EveryChapter_IsReachable_BecauseEachOneUnlocksTheNext()
    {
        var chapters = Content.Story.Chapters;

        for (int i = 0; i < chapters.Count; i++) Assert.Equal(i, chapters[i].Number);
        Assert.All(chapters, c => Assert.NotEmpty(c.Objectives));
    }
}

public class StoryTextTests
{
    private static GameState State(string pronouns)
    {
        var s = new GameState
        {
            Seed = 1,
            Rng = Simblossom.Domain.Rng.RngStreams.FromSeed(1),
            Forecast = Simblossom.Domain.Calendar.Forecast.Create(Simblossom.Domain.Calendar.GameDate.Start, TestContent.Real.Weather, Simblossom.Domain.Rng.Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Name = "Sam", FarmName = "Bramble Farm", Pronouns = pronouns, Stamina = new Simblossom.Domain.Player.Stamina(100, 100) },
            Inventory = new Simblossom.Domain.Inventory.PlayerInventory(40, 60),
            Wallet = new Simblossom.Domain.Economy.Wallet(0),
        };
        return s;
    }

    [Theory]
    [InlineData("she", "I told her so, and she knew. Those are her boots.")]
    [InlineData("he", "I told him so, and he knew. Those are his boots.")]
    [InlineData("they", "I told them so, and they knew. Those are their boots.")]
    public void Pronouns_FollowTheNewFarmChoice(string pronouns, string expected)
    {
        Assert.Equal(expected, StoryText.Format("I told {them} so, and {they} knew. Those are {their} boots.", State(pronouns)));
    }

    [Fact]
    public void NamesFarmSeasonAndWeekday_AreFilledIn()
    {
        string text = StoryText.Format("{player} of {farm}, {weekday} in {season}.", State("they"));

        Assert.Equal("Sam of Bramble Farm, Sunday in Spring.", text);
    }

    [Fact]
    public void TextWithoutTokens_IsReturnedAsItIs()
    {
        Assert.Equal("Plain words.", StoryText.Format("Plain words.", State("he")));
    }

    [Fact]
    public void NoLineInTheStory_UsesAnUnknownToken()
    {
        var s = State("they");
        var all = TestContent.Real.Story.Scenes.Values.SelectMany(x => Flatten(x.Lines)).ToList();

        foreach (string text in all) Assert.DoesNotContain("{", StoryText.Format(text, s));
    }

    private static IEnumerable<string> Flatten(IReadOnlyList<LineDef> lines)
    {
        foreach (var l in lines)
        {
            yield return l.Text;
            foreach (var c in l.Choices ?? [])
            {
                yield return c.Text;
                foreach (string t in Flatten(c.Reply ?? [])) yield return t;
            }
        }
    }
}

public class LateChapterTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int chapter)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = Simblossom.Domain.Rng.RngStreams.FromSeed(1),
            Forecast = Simblossom.Domain.Calendar.Forecast.Create(Simblossom.Domain.Calendar.GameDate.Start, Content.Weather, Simblossom.Domain.Rng.Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Simblossom.Domain.Player.Stamina(100, 100) },
            Inventory = new Simblossom.Domain.Inventory.PlayerInventory(40, 500),
            Wallet = new Simblossom.Domain.Economy.Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.Flags[StoryService.ChapterFlag] = chapter;
        return state;
    }

    [Fact]
    public void AllOf_NeedsEveryPart_AndShowsHowManyAreDone()
    {
        var s = NewState(4);
        var p = new PredicateDef("AllOf", All: [new PredicateDef("DeliverSlip", Id: "20"), new PredicateDef("MarketRun", Count: 4)]);

        Assert.Equal((0, 2), ObjectiveEvaluator.Progress(s, p));
        s.Flags[Stats.SlipDelivered(20)] = 1;
        Assert.Equal((1, 2), ObjectiveEvaluator.Progress(s, p));
        Assert.False(ObjectiveEvaluator.IsDone(s, p));
        s.Flags[Stats.MarketRunsChapter] = 1;
        s.Flags[Stats.MarketDistinctChapter] = 4;
        Assert.True(ObjectiveEvaluator.IsDone(s, p));
    }

    [Fact]
    public void RecurringSlips_CountFromTheStartOfTheChapter()
    {
        var s = NewState(3);
        s.Flags[Stats.Recurring] = 5;
        s.Flags[Stats.RecurringBase] = 4;
        var p = new PredicateDef("RecurringSlipsDelivered", Count: 3);

        Assert.Equal((1, 3), ObjectiveEvaluator.Progress(s, p));
    }

    [Fact]
    public void MarketRuns_CountWithinTheChapter_AndResetWhenAChapterOpens()
    {
        var s = NewState(2);
        s.Flags[Stats.MarketRunsChapter] = 2;
        s.Flags[Stats.MarketDistinctChapter] = 6;
        Assert.True(ObjectiveEvaluator.IsDone(s, new PredicateDef("MarketRun", Count: 6)));

        // Finish chapter two: everything it asked for is done.
        s.BuildingLevels["cafe"] = 2;
        s.Flags[Stats.SlipDelivered(14)] = 1;
        s.Flags[Stats.Sold] = 6;
        s.Flags[Stats.SoldOf("lettuce")] = 6;
        StoryService.Evaluate(s, Content);

        Assert.Equal(3, StoryService.Chapter(s));
        Assert.Equal(0, s.Flags[Stats.MarketRunsChapter]);
        Assert.False(ObjectiveEvaluator.IsDone(s, new PredicateDef("MarketRun", Count: 6)));
    }

    [Fact]
    public void ASceneGivesItsEffectsOnce_EvenWhenReadAgain()
    {
        var s = NewState(4);
        var scene = Content.Story.Scene("ch4_op_shopkeeper")!;

        Assert.Null(StoryService.Finish(s, Content, scene));
        Assert.Equal(1, s.Flags[Stats.Opinions]);
        StoryService.Finish(s, Content, scene);

        Assert.Equal(1, s.Flags[Stats.Opinions]);
    }

    [Fact]
    public void OnlyTheOfferScenes_CountAsOpinionsHeard()
    {
        var counting = Content.Story.Scenes.Values
            .Where(scene => (scene.Effects ?? [])
                .Concat(scene.Lines.SelectMany(l => l.Choices ?? []).SelectMany(c => c.Effects ?? []))
                .Any(e => e.Name == Stats.Opinions))
            .Select(scene => scene.Id);

        Assert.All(counting, id => Assert.StartsWith("ch4_op_", id));
    }

    [Fact]
    public void ChapterFour_AsksSevenResidentsOpinions_AndThreeIsEnough()
    {
        var s = NewState(4);
        s.Flags[Stats.Opinions] = 3;

        StoryService.Evaluate(s, Content);

        Assert.True(StoryService.IsDone(s, "c4f"));
        Assert.Equal(7, Content.Story.Scenes.Keys.Count(k => k.StartsWith("ch4_op_", StringComparison.Ordinal)));
    }

    [Fact]
    public void TheFinale_Chain_RunsFromChapterFive_ToTheBigMarketFlag()
    {
        var s = NewState(5);
        StoryService.MarkSeen(s, "ch5_reveal");
        StoryService.MarkSeen(s, "ch5_meeting");
        s.Flags[Stats.MarketRunsChapter] = 1;
        s.Flags[Stats.MarketDistinctChapter] = 8;

        var update = StoryService.Evaluate(s, Content);

        Assert.Equal(["ch5"], update.ChaptersCompleted.Select(c => c.Id));
        Assert.Equal(1, s.Flags[StoryService.EndedFlag]);
        Assert.Contains("ch5_end", StoryService.Pending(s));

        StoryService.Finish(s, Content, Content.Story.Scene("ch5_end")!);
        Assert.Equal(1, s.Flags["finale.bigmarket"]);
    }
}
