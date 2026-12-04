using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>
/// The real content/tutorial.json: it teaches the whole game in order: moving, the field, the growth card, harvest, decoration, resting on the
/// bench, the store, an upgrade, fishing, the night and the market.
/// </summary>
public class TutorialContentTests
{
    private static TutorialDef Tutorial => TestContent.Real.Tutorial;

    private static TutorialStepDef Step(string id) => Tutorial.Steps.Single(s => s.Id == id);

    private static int IndexOf(string id) => Tutorial.Steps.ToList().FindIndex(s => s.Id == id);

    /// <summary>The lessons in the order they are taught, each with the signal that ends it.</summary>
    private static readonly (string Id, string Wait)[] Lessons =
    [
        ("cottage", "arrived.building.cottage"), ("card", "card.closed"),
        ("field", "next"), ("tools", "next"), ("tap-plot", "arrived.plot"), ("clear", "plot.cleared"), ("seeds", "tool.seeds"), ("plant", "planted"), ("can", "tool.can"), ("water", "watered"),
        ("details", "panel.plotdetails"), ("growth", "next"),
        ("basket", "tool.basket"), ("harvest", "harvested"), ("satchel", "panel.satchel"),
        ("charm", "next"), ("decor-spot", "arrived.decor"), ("decor-place", "decor.placed"), ("charm-up", "next"),
        ("worn-out", "next"), ("bench-tap", "sat"), ("bench-rest", "rested"), ("bench-up", "stood"),
        ("map", "panel.map"), ("store", "panel.store"), ("counter", "panel.counter"), ("sell", "sold"), ("buy-tab", "counter.tab.buy"), ("buy-add", "counter.added"), ("buy", "bought"), ("shop-back", "screen.farm"),
        ("upgrade-cottage", "arrived.building.cottage"), ("upgrade-open", "panel.upgrades"), ("upgrade-pick", "upgrades.picked.bench"), ("upgrade-book", "upgrade.booked"), ("upgrade-back", "screen.farm"),
        ("pond", "arrived.pond"), ("cast", "cast"), ("bite-wait", "bite"), ("reel", "caught"), ("keep", "fish.kept"),
        ("night", "panel.endofday"), ("sleep", "slept"), ("morning", "next"),
        ("market-map", "panel.map"), ("market-go", "panel.marketstall"), ("stall-fish", "stall.fish"), ("stall-open", "market.opened"), ("market-run", "panel.marketresults"), ("results", "next"), ("results-home", "screen.farm"),
        ("night2", "panel.endofday"), ("sleep2", "slept"), ("done", "next"),
    ];

    [Fact]
    public void TheShippedFile_IsValid()
    {
        Assert.NotEmpty(Tutorial.Steps);
        Assert.Empty(TutorialValidator.Validate(Tutorial, TestContent.Real.Tips, TestContent.Real));
    }

    [Fact]
    public void ItStartsWithAWelcome_ThenTeachesPanAndZoomBeforeAnythingElse()
    {
        var ids = Tutorial.Steps.Select(s => s.Id).ToList();

        Assert.Equal("welcome", ids[0]);
        Assert.Equal(["pan", "zoom-in", "zoom-out"], ids.Skip(1).Take(3));
        Assert.Equal(["pan", "zoom.in", "zoom.out"], Tutorial.Steps.Skip(1).Take(3).Select(s => s.Wait));
    }

    [Fact]
    public void PanAndZoom_SayTheirMessageInTheMiddleOfTheScreen()
    {
        foreach (string id in new[] { "welcome", "pan", "zoom-in", "zoom-out", "done" })
            Assert.Equal("centre", Step(id).Position);
    }

    [Fact]
    public void TheCamera_FliesToTheCottage_AndWaitsForATapOnIt()
    {
        var cottage = Step("cottage");

        Assert.Equal("building:cottage", cottage.Camera);
        Assert.Equal("world:building:cottage", cottage.Focus);
        Assert.Equal("arrived.building.cottage", cottage.Wait);
        Assert.True(IndexOf("cottage") > IndexOf("zoom-out"));
    }

    [Fact]
    public void ItTeachesTheWholeGame_InTheOrderYouMeetIt()
    {
        var positions = Lessons.Select(l => IndexOf(l.Id)).ToList();

        Assert.All(Lessons.Zip(positions), p => Assert.True(p.Second >= 0, p.First.Id));
        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
        Assert.Equal(Lessons.Select(l => l.Wait), Lessons.Select(l => Step(l.Id).Wait));
        Assert.Equal("done", Tutorial.Steps[^1].Id);
    }

    [Fact]
    public void TheStory_RunsFarmGrowthHarvestDecorRestStoreUpgradeFishNightMarket()
    {
        string[] parts = ["clear", "details", "harvest", "decor-place", "bench-rest", "sell", "upgrade-book", "keep", "sleep", "stall-open", "sleep2"];
        var positions = parts.Select(IndexOf).ToList();

        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
        Assert.All(positions, p => Assert.True(p >= 0));
    }

    [Fact]
    public void EveryStepThatWaitsForADeed_PointsAtTheThingToUse()
    {
        string[] noPointer = ["pan", "sleep", "sleep2"];
        foreach (var step in Tutorial.Steps.Where(s => s.Wait != "next" && !noPointer.Contains(s.Id)))
            Assert.False(string.IsNullOrEmpty(step.Focus), step.Id);
    }

    [Fact]
    public void ThePickingLesson_PointsAtARipePlot_AndAtTheHarvestButtonItTellsThePlayerToPress()
    {
        // SB-5: the text says "then press the green Harvest button", so the button must be lit as well as the plot.
        Assert.Equal(["world:plot-ripe", "hud:farm.action"], Step("harvest").Foci);
        Assert.Equal("world:plot-overgrown", Step("tap-plot").Focus);
    }

    [Fact]
    public void AFarmStepThatNamesTheGreenButton_LightsIt()
    {
        foreach (var step in Tutorial.Steps.Where(s => s.Screens.SequenceEqual(["farm"]) && System.Text.RegularExpressions.Regex.IsMatch(s.Text, @"green( \w+)? button", System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            Assert.Contains("hud:farm.action", step.Foci);
    }

    [Fact]
    public void AStepOnAnotherScreen_NamesThatScreen_AndPointsAtThatScreensControls()
    {
        (string Id, string Screen, string Focus)[] expected =
        [
            ("growth", "plotdetails", "hud:plotdetails.bar.growth"),
            ("store", "map", "hud:map.building.store"),
            ("counter", "store", "hud:store.seeds"),
            ("sell", "counter", "hud:counter.tab.sell"),
            ("buy-tab", "counter", "hud:counter.tab.buy"),
            ("buy-add", "counter", "hud:counter.item.seed.carrot"),
            ("buy", "counter", "hud:counter.buy"),
            ("upgrade-pick", "upgrades", "hud:upgrades.building.bench"),
            ("upgrade-book", "upgrades", "hud:upgrades.book"),
            ("upgrade-back", "upgrades", "hud:upgrades.back"),
            ("market-run", "marketscene", "hud:marketscene.skip"),
            ("market-go", "map", "hud:map.building.market"),
            ("stall-fish", "marketstall", "hud:stall.space*"),
            ("stall-open", "marketstall", "hud:stall.open"),
            ("results", "marketresults", "hud:results.total"),
            ("results-home", "marketresults", "hud:results.home"),
        ];
        foreach (var (id, screen, focus) in expected)
        {
            Assert.Equal([screen], Step(id).Screens);
            Assert.Equal(focus, Step(id).Foci[0]);
        }
        Assert.Equal(["counter", "store", "map"], Step("shop-back").Screens);
        Assert.Equal(["morning", "farm"], Step("done").Screens);
        Assert.Equal(["morning", "farm"], Step("morning").Screens);
    }

    [Fact]
    public void TheFirstHarvest_IsFollowedByMoreCropsToSell()
    {
        var satchel = Step("satchel");

        Assert.Equal(IndexOf("harvest") + 1, IndexOf("satchel"));
        Assert.Contains(satchel.Grants!, g => g.Type == "item" && g.Item == "lettuce" && g.Amount >= 6);
        Assert.Contains(satchel.Grants!, g => g.Type == "item" && g.Item == "turnip" && g.Amount >= 4);
    }

    [Fact]
    public void ADecorationIsGiven_ThenPlaced_BeforeTheBenchLesson()
    {
        Assert.Contains(Step("charm").Grants!, g => g.Type == "item" && g.Item == "bird_bath");
        Assert.Contains("farm.decor.place.bird_bath", Step("decor-place").Focus);
        Assert.True(IndexOf("decor-place") < IndexOf("worn-out"));
    }

    [Fact]
    public void TheFarmerIsWornOut_JustBeforeTheBench()
    {
        var wornOut = Step("worn-out");

        Assert.Equal(IndexOf("worn-out") + 1, IndexOf("bench-tap"));
        var grant = Assert.Single(wornOut.Grants!);
        Assert.Equal("stamina", grant.Type);
        Assert.InRange(grant.Amount, 1, 20);
    }

    [Fact]
    public void TheUpgradeLesson_GivesEnoughToPayForTheBench()
    {
        var bench = TestContent.Real.Building("bench").Next(1)!;
        var grants = Step("upgrade-cottage").Grants!;

        Assert.True(grants.Where(g => g.Type == "item" && g.Item == "timber").Sum(g => g.Amount) >= bench.Needs["timber"]);
        Assert.True(grants.Where(g => g.Type == "coins").Sum(g => g.Amount) >= bench.Coins);
    }

    [Fact]
    public void TheRestLesson_LightsGetUpToo_SoItIsNotHiddenByTheVeil()
    {
        Assert.Equal(["hud:farm.bench.bar", "hud:farm.bench.getup"], Step("bench-rest").Foci);
    }

    [Fact]
    public void TheRodIsGiven_WhenFishingIsIntroduced()
    {
        Assert.Contains(Step("pond").Grants!, g => g is { Type: "tool", Name: "rod" });
        Assert.True(IndexOf("pond") < IndexOf("cast"));
    }

    [Fact]
    public void AStepAfterAGrant_NeverNeedsWhatItGave_BeforeItHasBeenGiven()
    {
        // The goods arrive when their step is entered, so the step that uses them comes after it.
        Assert.True(IndexOf("satchel") < IndexOf("sell"));
        Assert.True(IndexOf("upgrade-cottage") < IndexOf("upgrade-book"));
        Assert.True(IndexOf("pond") < IndexOf("keep"));
    }

    [Fact]
    public void TheMarketComesAfterTheNight_SoItIsASaturday()
    {
        Assert.True(IndexOf("sleep") < IndexOf("market-map"));
        Assert.Contains("Saturday", Step("night").Text);
    }

    [Fact]
    public void ASignalThatComesTwice_IsAlwaysSeparatedByAStepWaitingForNext()
    {
        // Otherwise a player who does the later thing early would skip a whole lesson (TutorialService.Signal never jumps over a Next step).
        // Looking around, zooming and coming back to the farm never jump ahead at all, so they may come as often as they like.
        var steps = Tutorial.Steps.ToList();
        foreach (var group in steps.Select((s, i) => (s.Wait, i)).Where(p => p.Wait != "next" && !TutorialService.NeverJump.Contains(p.Wait)).GroupBy(p => p.Wait).Where(g => g.Count() > 1))
        {
            var indices = group.Select(p => p.i).ToList();
            for (int a = 0; a + 1 < indices.Count; a++)
                Assert.Contains(steps.Skip(indices[a] + 1).Take(indices[a + 1] - indices[a] - 1), s => s.Wait == "next");
        }
    }

    [Fact]
    public void EveryStepThatWaitsForTheWayHome_LightsABackButton_SoThePlayerKnowsWhereToTap()
    {
        foreach (var step in Tutorial.Steps.Where(s => s.Wait == "screen.farm"))
            Assert.NotEmpty(step.Foci);
        Assert.Equal(["hud:counter.back", "hud:store.leave", "hud:map.close"], Step("shop-back").Foci);
        Assert.Equal(["hud:upgrades.back"], Step("upgrade-back").Foci);
        Assert.Equal(["hud:results.home"], Step("results-home").Foci);
    }

    [Fact]
    public void TheShopAndUpgradeSteps_EachLightOneThing_InTheOrderTheyAreDone()
    {
        // One highlight at a time: pick the tab, add the seeds, press Buy; pick the bench, press the green button.
        Assert.Equal(["buy-tab", "buy-add", "buy"], new[] { "buy-tab", "buy-add", "buy" }.OrderBy(IndexOf));
        Assert.All(new[] { "buy-tab", "buy-add", "buy", "upgrade-pick", "upgrade-book", "upgrade-back" }, id => Assert.Single(Step(id).Foci));
        Assert.True(IndexOf("buy-add") == IndexOf("buy-tab") + 1 && IndexOf("buy") == IndexOf("buy-add") + 1);
        Assert.True(IndexOf("upgrade-book") == IndexOf("upgrade-pick") + 1);
    }

    [Fact]
    public void TheFirstStepOnTheStoreAndTheUpgradesScreens_StartsMinimised()
    {
        Assert.True(Step("counter").Minimise);
        Assert.True(Step("upgrade-pick").Minimise);
        Assert.False(Step("cottage").Minimise);
    }

    [Fact]
    public void FishingIsExplained_TheWaitTheBiteAndHoldingTheZoneOverTheFish()
    {
        Assert.True(IndexOf("cast") + 1 == IndexOf("bite-wait") && IndexOf("bite-wait") + 1 == IndexOf("reel"));
        Assert.Contains("bite", Step("bite-wait").Text);
        var reel = Step("reel").Text;
        Assert.Contains("Hold", reel);
        Assert.Contains("green zone", reel);
        Assert.Contains("fish", reel);
        Assert.Contains("bar", reel);
    }

    [Fact]
    public void TheMarketRunIsExplained_VisitorsComeOneByOne_AndSkipJumpsToTheResults()
    {
        var run = Step("market-run");

        Assert.True(IndexOf("stall-open") + 1 == IndexOf("market-run") && IndexOf("market-run") + 1 == IndexOf("results"));
        Assert.Contains("Neighbours", run.Text);
        Assert.Contains("Skip", run.Text);
        Assert.Equal(["marketscene"], run.Screens);
        Assert.Contains("one at a time", Step("stall-open").Text);
    }

    [Fact]
    public void ItEndsWithGrandpaSayingGoodbye_AndSendingTheChildBackToSchool()
    {
        // P19 (OWN G29 to G33): the last step used to say "Go to my farm"; now the child says goodbye, and the storybook (school, then twenty-five years later) follows.
        var last = Tutorial.Steps[^1];

        Assert.Equal("done", last.Id);
        Assert.Equal("next", last.Wait);
        Assert.Equal("Say goodbye", last.Button);
        Assert.Equal(TutorialSpeakers.Grandpa, last.Speaker);
        Assert.Contains("school", last.Text);
        Assert.Contains("{name}", last.Text);
    }

    [Fact]
    public void ItIsAConversation_ItOpensWithNarration_AndGrandpaDoesMostOfTheTalking()
    {
        var steps = Tutorial.Steps;

        Assert.Equal(TutorialSpeakers.Narration, steps[0].Speaker);
        Assert.Contains("Grandpa", steps[0].Text);
        Assert.Contains("skip", steps[0].Text);                          // practice, nothing kept, skip whenever (Appendix C1b)
        Assert.Contains("nothing here is kept", steps[0].Text);
        Assert.All(steps.Skip(1), s => Assert.NotEqual(TutorialSpeakers.Narration, s.Speaker));
        Assert.True(steps.Count(s => s.Speaker == TutorialSpeakers.Grandpa) >= steps.Count * 9 / 10);
        Assert.Contains(steps, s => s.Text.Contains("{name}"));
        Assert.True(steps.Count(s => s.Text.Contains("{name}")) <= steps.Count / 6, "He says the child's name now and then, not in every line");
    }

    [Fact]
    public void TheChildAnswersSometimes_AboutOneStepInFour_AndOnlyUnderGrandpa()
    {
        var steps = Tutorial.Steps;
        var replies = steps.Where(s => s.Reply is not null).ToList();

        Assert.InRange(replies.Count, steps.Count / 8, steps.Count / 3);
        Assert.All(replies, s => Assert.Equal(TutorialSpeakers.Grandpa, s.Speaker));
        Assert.All(replies, s => Assert.True(s.Reply!.Length <= TutorialValidator.MaxReplyLength, s.Id));
        Assert.DoesNotContain(steps.Take(1), s => s.Reply is not null);
    }

    [Fact]
    public void WhenItEnds_TheCardsItAlreadyTaughtAreMarkedRead()
    {
        foreach (string tip in new[] { "farm-basics", "farm-tools", "farm-stamina", "farm-charm", "plot-card", "satchel", "end-of-day", "morning", "map", "store", "counter", "upgrades", "market-stall" })
            Assert.Contains(tip, Tutorial.CompletesTips);
    }
}
