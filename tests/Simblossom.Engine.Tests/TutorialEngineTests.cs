using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Domain.Tips;
using Simblossom.Engine;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>The guided walkthrough as the app drives it on the practice farm: signals from the screen, events from the game, Next and Skip.</summary>
public class TutorialEngineTests
{
    /// <summary>The practice farm the walkthrough is played on; its first weedy plot is A3 (rows 1 and 2 are dressed).</summary>
    private static Farm Practice() => new(PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player));

    private static void GoToStep(Farm farm, string id)
    {
        int n = Farm.Content.Tutorial.Steps.ToList().FindIndex(s => s.Id == id) + 1;
        Assert.True(n > 0, id);
        farm.State.Flags[TutorialService.StepFlag] = n;
    }

    private static string Current(Farm farm) => farm.Session.TutorialStep?.Id ?? "(none)";

    [Fact]
    public void ARealNewFarm_WaitsForItsPractice_ButDoesNotRunTheWalkthroughItself()
    {
        var real = new Farm(NewGame.Create(Farm.Content, new NewGameOptions(2026, StartChapter: 0)));

        Assert.Equal(1, real.State.Flags[TutorialService.PendingFlag]);
        Assert.Null(real.Session.TutorialStep);
        Assert.False(real.Session.IsPractice);
    }

    [Fact]
    public void ADebugOrTestFarm_NeedsNoPractice()
    {
        var farm = new Farm();

        Assert.False(farm.State.Flags.ContainsKey(TutorialService.PendingFlag));
        Assert.Null(farm.Session.TutorialStep);
    }

    [Fact]
    public void ThePracticeFarm_StartsTheWalkthrough_AtTheWelcome()
    {
        var farm = Practice();

        Assert.True(farm.Session.IsPractice);
        Assert.Equal("welcome", Current(farm));
    }

    [Fact]
    public void TheStepSaysWhereItIs_AndWhatToHighlight()
    {
        var farm = Practice();
        GoToStep(farm, "zoom-in");

        var step = farm.Session.TutorialStep!;

        Assert.Equal(3, step.Number);
        Assert.Equal(Farm.Content.Tutorial.Steps.Count, step.Total);
        Assert.Equal("zoom.in", step.Wait);
        Assert.Equal("hud:farm.hud.zoomin", step.Focus);
        Assert.False(step.IsInfo);
        Assert.True(Practice().Session.TutorialStep!.IsInfo);
    }

    // ---- SB-3: while the farmer is walking to the thing the player just tapped, the prompt has nothing more to say ----

    [Fact]
    public void ATapStepThatWaitsForTheFarmerToArrive_MinimisesItsPrompt_WhileTheyWalk()
    {
        var farm = Practice();
        GoToStep(farm, "cottage");
        var step = farm.Session.TutorialStep!;

        Assert.True(step.WaitsForArrival);
        Assert.False(step.PromptMinimised(farmerWalking: false));   // standing: "Tap it" is still the message
        Assert.True(step.PromptMinimised(farmerWalking: true));     // already tapped, on the way: just "..." until the next step is ready
    }

    [Fact]
    public void OnlyTheStepsThatWaitForAnArrival_EverMinimise()
    {
        var steps = Farm.Content.Tutorial.Steps;

        Assert.Equal(["cottage", "tap-plot", "cook-cottage", "decor-spot", "upgrade-cottage", "pond"], steps.Where(s => s.Wait.StartsWith("arrived.")).Select(s => s.Id));
        foreach (var def in steps)
        {
            var farm = Practice();
            GoToStep(farm, def.Id);
            var step = farm.Session.TutorialStep!;
            Assert.Equal(def.Wait.StartsWith("arrived."), step.WaitsForArrival);
            // A step that is not waiting for an arrival keeps its message even while the farmer walks (an information step has a button to press).
            if (!step.WaitsForArrival) Assert.False(step.PromptMinimised(farmerWalking: true), def.Id);
        }
    }

    [Fact]
    public void TheNextStepArrives_WithItsPromptShowing_WhenTheFarmerGetsThere()
    {
        var farm = Practice();
        GoToStep(farm, "cottage");

        farm.Session.Signal("arrived.building.cottage");

        var next = farm.Session.TutorialStep!;
        Assert.Equal("card", next.Id);
        Assert.False(next.WaitsForArrival);
        Assert.False(next.PromptMinimised(farmerWalking: false));
    }

    [Fact]
    public void TheLastStep_HandsOverToTheRealFarm_InItsOwnWords()
    {
        var farm = Practice();
        GoToStep(farm, "done");

        Assert.Equal("Say goodbye", farm.Session.TutorialStep!.Button);   // P19: Grandpa says goodbye; the storybook (school, twenty-five years later) follows
    }

    [Fact]
    public void NextAndTheScreensSignals_WalkThroughPanAndZoom_AndEachMoveIsAnnounced()
    {
        var farm = Practice();

        Assert.True(farm.Do(new TutorialNext()).Ok);
        Assert.Equal("pan", Current(farm));
        farm.Session.Signal("pan");
        Assert.Equal("zoom-in", Current(farm));
        farm.Session.Signal("zoom.in");
        Assert.Equal("zoom-out", Current(farm));
        farm.Session.Signal("zoom.out");
        Assert.Equal("cottage", Current(farm));
        Assert.Equal(4, farm.Events.OfType<TutorialChanged>().Count(e => e.Step is not null)); // one announcement per move
    }

    [Fact]
    public void TheGamesOwnEvents_MoveItOn_ClearingPlantingWateringAndHarvesting()
    {
        var farm = Practice();

        GoToStep(farm, "clear");
        Assert.True(farm.Do(new ClearPlot("A3")).Ok);
        Assert.Equal("seeds", Current(farm));

        farm.Do(new SelectTool(Tool.Seeds));
        Assert.Equal("plant", Current(farm));

        Assert.True(farm.Do(new PlantSeed("A3", "lettuce")).Ok);
        Assert.Equal("can", Current(farm));

        farm.Do(new SelectTool(Tool.WateringCan));
        Assert.Equal("water", Current(farm));

        Assert.True(farm.Do(new WaterPlot("A3")).Ok);
        Assert.Equal("details", Current(farm));

        farm.Session.Signal("panel.plotdetails");
        Assert.Equal("growth", Current(farm));
        farm.Do(new TutorialNext());
        Assert.Equal("basket", Current(farm));

        farm.Do(new SelectTool(Tool.Basket));
        Assert.Equal("harvest", Current(farm));

        int lettuce = farm.State.Inventory.CountEverywhere("lettuce");
        Assert.True(farm.Do(new HarvestPlot("A1")).Ok); // the first ripe lettuce
        Assert.Equal("satchel", Current(farm));
        Assert.True(farm.State.Inventory.CountEverywhere("lettuce") >= lettuce + 8, "more crops to sell arrive with the satchel step");
        Assert.Equal(6, farm.State.Inventory.CountEverywhere("turnip"));

        farm.Session.Signal("panel.satchel");
        Assert.Equal("cook-cottage", Current(farm));
        farm.Session.Signal("arrived.building.cottage");
        farm.Session.Signal("panel.kitchen");
        Assert.True(farm.Do(new Craft("lettuce_salad")).Ok);
        farm.Session.Signal("screen.farm");
        Assert.Equal("charm", Current(farm));
        Assert.Equal(1, farm.State.Inventory.CountEverywhere("bird_bath"));
    }

    [Fact]
    public void Sleeping_AdvancesTheSleepStep()
    {
        var farm = Practice();
        GoToStep(farm, "sleep");

        Assert.True(farm.Do(new Sleep()).Ok);

        Assert.Equal("morning", Current(farm));
    }

    [Fact]
    public void ReachingTheCottage_AdvancesTheCottageStep()
    {
        var farm = Practice();
        GoToStep(farm, "cottage");

        farm.Session.Signal("arrived.building.cottage");

        Assert.Equal("card", Current(farm));
    }

    [Fact]
    public void Finishing_MarksTheWalkthroughDone_AndTheTipsItTaughtAsRead()
    {
        var farm = Practice();
        GoToStep(farm, "done");

        Assert.True(farm.Do(new TutorialNext()).Ok);

        Assert.Null(farm.Session.TutorialStep);
        Assert.True(TutorialService.IsDone(farm.State.Flags));
        foreach (string tip in Farm.Content.Tutorial.CompletesTips) Assert.True(TipService.IsSeen(farm.State.Flags, tip), tip);
        Assert.IsType<TutorialChanged>(farm.Events.Last(e => e is TutorialChanged));
        Assert.Null(farm.Events.OfType<TutorialChanged>().Last().Step);
    }

    [Fact]
    public void Skipping_EndsItAtOnce_AndStartingAgainReplaysIt()
    {
        var farm = Practice();
        GoToStep(farm, "pan");

        Assert.True(farm.Do(new TutorialSkip()).Ok);
        Assert.Null(farm.Session.TutorialStep);
        farm.Session.Signal("pan");
        Assert.Null(farm.Session.TutorialStep);

        Assert.True(farm.Do(new TutorialStart()).Ok);
        Assert.Equal("welcome", Current(farm));
    }

    [Fact]
    public void WhileItRuns_NoTipCardsInterrupt_AndAfterwardsTheyReturn()
    {
        var farm = Practice();
        Assert.Null(farm.Session.NextTip("farm"));
        Assert.Null(farm.Session.NextTip("workshop"));

        farm.Do(new TutorialSkip());

        Assert.NotNull(farm.Session.NextTip("workshop"));
    }

    [Fact]
    public void TheWrongSignal_ChangesNothing()
    {
        var farm = Practice();
        farm.Session.Signal("planted");
        farm.Session.Signal("not-a-signal");

        Assert.Equal("welcome", Current(farm));            // the welcome step waits for Next
        Assert.DoesNotContain(farm.State.Flags.Keys, k => k.Contains("not-a-signal"));
    }

    // ---- the whole walkthrough, played through the commands the screens send, on a practice farm with its world ----

    private static Farm PracticeWithAWorld()
    {
        var layout = WalkingFarm.Layout;
        var player = NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player;
        var farm = new Farm(PracticeFarm.Create(Farm.Content, player, layout.Spawn.X, layout.Spawn.Y, layout.Fields[FarmLayout.HomeField].Plots.Select(p => p.Id).ToList()));
        farm.Session.AttachWorld(layout);
        farm.Session.PlaceFarmer(layout.Spawn.X, layout.Spawn.Y);
        farm.Events.Clear();
        return farm;
    }

    private static void Walk(Farm farm)
    {
        for (float t = 0; farm.Session.IsWalking && t < 60; t += 1 / 60f) farm.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
    }

    private static void WalkTo(Farm farm, TargetId target)
    {
        Assert.True(farm.Do(new WalkTo(target)).Ok, target.ToString());
        Walk(farm);
    }

    private static void Expect(Farm farm, string id) => Assert.Equal(id, Current(farm));

    [Fact]
    public void EveryStepOfTheShippedWalkthrough_CanBeDoneInOrder_OnThePracticeFarm()
    {
        var farm = PracticeWithAWorld();
        var layout = WalkingFarm.Layout;
        var state = farm.State;
        Assert.Equal(Weekday.Friday, state.Date.Weekday);
        Expect(farm, "welcome");

        // 1. Move
        farm.Do(new TutorialNext());
        farm.Session.Signal("pan");
        farm.Session.Signal("zoom.in");
        farm.Session.Signal("zoom.out");

        // 2. The cottage
        Expect(farm, "cottage");
        WalkTo(farm, new TargetId(TargetId.Building, "cottage"));
        Expect(farm, "card");
        farm.Session.Signal("card.closed");

        // 3. The field
        farm.Do(new TutorialNext());
        farm.Do(new TutorialNext());
        Expect(farm, "tap-plot");
        WalkTo(farm, TargetId.ForPlot("A3"));
        Expect(farm, "clear");
        Assert.True(farm.Do(new ClearPlot("A3")).Ok);
        farm.Do(new SelectTool(Tool.Seeds));
        Assert.True(farm.Do(new PlantSeed("A3", "lettuce")).Ok);
        farm.Do(new SelectTool(Tool.WateringCan));
        Assert.True(farm.Do(new WaterPlot("A3")).Ok);

        // 4. The growth card
        Expect(farm, "details");
        farm.Session.Signal("panel.plotdetails");
        Expect(farm, "growth");
        farm.Do(new TutorialNext());

        // 5. Harvest, and more crops to sell
        farm.Do(new SelectTool(Tool.Basket));
        Assert.True(farm.Do(new HarvestPlot("A1")).Ok);
        Expect(farm, "satchel");
        farm.Session.Signal("panel.satchel");

        // Grandpa's lettuce salad
        Expect(farm, "cook-cottage");
        WalkTo(farm, new TargetId(TargetId.Building, "cottage"));
        Expect(farm, "cook-open");
        farm.Session.Signal("panel.kitchen");
        Expect(farm, "cook-salad");
        Assert.True(farm.Do(new Craft("lettuce_salad")).Ok);
        Expect(farm, "cook-back");
        farm.Session.Signal("screen.farm");

        // 6. Decoration
        Expect(farm, "charm");
        Assert.Equal(1, state.Inventory.CountEverywhere("bird_bath"));
        farm.Do(new TutorialNext());
        Expect(farm, "decor-spot");
        string spot = layout.DecorSpots.First(d => d.Lot is null && !d.Wall).Id;
        WalkTo(farm, new TargetId(TargetId.Decor, spot));
        Expect(farm, "decor-place");
        Assert.True(farm.Do(new PlaceDecoration(spot, "bird_bath")).Ok);
        Walk(farm);
        Expect(farm, "charm-up");
        Assert.Contains(farm.Events, e => e is DecorationPlaced);
        farm.Do(new TutorialNext());

        // 7. Worn out, the bench, and rest
        Expect(farm, "worn-out");
        Assert.Equal(10, state.Player.Stamina.Current);
        farm.Do(new TutorialNext());
        Expect(farm, "bench-tap");
        farm.Do(new Sit());
        Walk(farm);
        Expect(farm, "bench-rest");
        for (int i = 0; i < 400 && !state.Player.Stamina.IsFull; i++) farm.Session.Tick(TimeSpan.FromSeconds(0.05));
        Expect(farm, "bench-up");
        farm.Do(new StandUp());

        // 8. The village store: sell, then buy
        Expect(farm, "map");
        farm.Session.Signal("panel.map");
        farm.Session.Signal("panel.store");
        farm.Session.Signal("panel.counter");
        Expect(farm, "sell");
        int coins = state.Wallet.Coins;
        Assert.True(farm.Do(new SellStack("lettuce", QualityLevel.Standard)).Ok);
        Assert.True(state.Wallet.Coins > coins, "the store buys on a Friday");
        Expect(farm, "buy-tab");
        farm.Session.Signal("counter.tab.buy");
        Expect(farm, "buy-add");
        farm.Session.Signal("counter.added");
        Expect(farm, "buy");
        Assert.True(farm.Do(new BuyItems([new BasketEntry("carrot", true, 1)])).Ok);
        Expect(farm, "shop-back");
        farm.Session.Signal("screen.farm");

        // 9. Upgrade the bench
        Expect(farm, "upgrade-cottage");
        Assert.True(state.Inventory.CountEverywhere("timber") >= 6);
        WalkTo(farm, new TargetId(TargetId.Building, "cottage"));
        Expect(farm, "upgrade-open");
        farm.Session.Signal("panel.upgrades");
        Expect(farm, "upgrade-pick");
        farm.Session.Signal("upgrades.picked.bench");
        Expect(farm, "upgrade-book");
        Assert.True(farm.Do(new UpgradeBuilding(Buildings.Bench)).Ok);
        Expect(farm, "upgrade-back");
        farm.Session.Signal("screen.farm");

        // 10. Fish
        Expect(farm, "pond");
        Assert.Equal(1, state.Tools.RodLevel);
        WalkTo(farm, new TargetId(TargetId.Pond));
        Expect(farm, "cast");
        Assert.True(farm.Do(new CastLine()).Ok);
        Expect(farm, "bite-wait");
        farm.Session.Signal("bite");
        Expect(farm, "reel");
        Assert.True(farm.Session.DebugCatch("minnow"));
        Expect(farm, "keep");
        Assert.True(farm.Do(new KeepCatch()).Ok);

        // 11. The night
        Expect(farm, "night");
        farm.Session.Signal("panel.endofday");
        Expect(farm, "sleep");
        Assert.True(farm.Do(new Sleep()).Ok);
        Expect(farm, "morning");
        Assert.True(state.Date.IsMarketDay);
        farm.Do(new TutorialNext());

        // 12. The market
        Expect(farm, "market-map");
        farm.Session.Signal("panel.map");
        farm.Session.Signal("panel.marketstall");
        Expect(farm, "stall-fish");
        Assert.True(farm.Do(new StallPutFish(0)).Ok);
        Expect(farm, "stall-open");
        Assert.True(farm.Do(new OpenStall()).Ok);
        Expect(farm, "market-run");
        farm.Session.Signal("panel.marketresults");
        Expect(farm, "results");
        farm.Do(new TutorialNext());
        Expect(farm, "results-home");
        farm.Session.Signal("screen.farm");

        // 13. One more night finishes the bench
        Expect(farm, "night2");
        farm.Session.Signal("panel.endofday");
        Assert.True(farm.Do(new Sleep()).Ok);
        Expect(farm, "done");
        Assert.Equal(2, state.Level(Buildings.Bench));
        farm.Do(new TutorialNext());

        Assert.Null(farm.Session.TutorialStep);
        Assert.True(TutorialService.IsDone(state.Flags));
    }

    // ---- Phase 17: nothing the player does early can leave the walkthrough stuck ----

    [Fact]
    public void SkipStep_MovesOneStepOn_AndGivesTheGrantsOfTheStepEntered()
    {
        var farm = Practice();
        GoToStep(farm, "can");   // the next step after "can" is "water"; use the satchel step, which grants goods
        GoToStep(farm, "harvest");
        int lettuce = farm.State.Inventory.CountEverywhere("lettuce");

        Assert.True(farm.Do(new TutorialSkipStep()).Ok);

        Assert.Equal("satchel", Current(farm));
        Assert.True(farm.State.Inventory.CountEverywhere("lettuce") >= lettuce + 8);
    }

    [Fact]
    public void SkipStep_OnTheLastStep_EndsTheWalkthrough_LikeFinishing()
    {
        var farm = Practice();
        GoToStep(farm, "done");

        Assert.True(farm.Do(new TutorialSkipStep()).Ok);

        Assert.Null(farm.Session.TutorialStep);
        Assert.True(TutorialService.IsDone(farm.State.Flags));
    }

    [Fact]
    public void ClearingEveryWeedAndWateringEveryPlot_BeforeTheLessons_DoesNotStopTheWalkthrough()
    {
        var farm = Practice();
        farm.Do(new TutorialNext());                       // welcome -> pan

        // The player ignores the card and does the whole field at once (walking to a plot is an arrival).
        farm.Session.Signal("arrived.plot");
        foreach (var plot in farm.State.Fields[NewGame.HomeFieldId].Plots)
        {
            if (plot.State == PlotState.Overgrown) farm.Do(new ClearPlot(plot.Id));
            if (plot.State == PlotState.Empty) farm.Do(new PlantSeed(plot.Id, "lettuce"));
            if (plot.State == PlotState.Planted) farm.Do(new WaterPlot(plot.Id));
        }
        foreach (var plot in farm.State.Fields[NewGame.HomeFieldId].Plots.Where(p => p.IsReady(Farm.Content))) farm.Do(new HarvestPlot(plot.Id));
        farm.Do(new SelectTool(Tool.Seeds));
        farm.Do(new SelectTool(Tool.WateringCan));
        farm.Do(new SelectTool(Tool.Basket));

        // Now the lessons come to it in order: every field lesson has been done, so none of them waits.
        farm.Session.Signal("pan");
        farm.Session.Signal("zoom.in");
        farm.Session.Signal("zoom.out");
        farm.Session.Signal("arrived.building.cottage");
        farm.Session.Signal("card.closed");
        farm.Do(new TutorialNext());                       // field
        farm.Do(new TutorialNext());                       // tools

        Assert.Equal("details", Current(farm));            // clear, plant, water, tool picks and arrivals were all done already
    }

    [Fact]
    public void TheGreenButtonsJobs_AreRemembered_WhenDoneBeforeTheirLessons()
    {
        var farm = PracticeWithAWorld();
        GoToStep(farm, "cottage");

        WalkTo(farm, TargetId.ForPlot("A3"));
        Assert.True(farm.Do(new UseTool("A3")).Ok);                 // the hoe: clear

        Assert.Equal(5, farm.State.Flags[TutorialService.SeenPrefix + "plot.cleared"]);
        Assert.Equal(5, farm.State.Flags[TutorialService.SeenPrefix + "arrived.plot"]);
    }

    [Fact]
    public void APinchThatZoomsBothWays_DoesNotSkipTheZoomLessons()
    {
        var farm = Practice();
        GoToStep(farm, "pan");

        farm.Session.Signal("zoom.in");
        farm.Session.Signal("zoom.out");

        Assert.Equal("pan", Current(farm));                // still on the pan lesson
        farm.Session.Signal("pan");
        Assert.Equal("cottage", Current(farm));            // both zoom lessons were done, so they are passed
    }
}
