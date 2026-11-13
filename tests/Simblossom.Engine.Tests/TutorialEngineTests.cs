using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Domain.Tips;
using Simblossom.Engine;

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
    public void OnlyTheTwoStepsThatWaitForAnArrival_EverMinimise()
    {
        var steps = Farm.Content.Tutorial.Steps;

        Assert.Equal(["cottage", "tap-plot"], steps.Where(s => s.Wait.StartsWith("arrived.")).Select(s => s.Id));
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

        Assert.Equal("Go to my farm", farm.Session.TutorialStep!.Button);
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
        Assert.Equal("basket", Current(farm));

        farm.Do(new SelectTool(Tool.Basket));
        Assert.Equal("harvest", Current(farm));

        Assert.True(farm.Do(new HarvestPlot("A1")).Ok); // the first ripe lettuce
        Assert.Equal("satchel", Current(farm));

        farm.Session.Signal("panel.satchel");
        Assert.Equal("stamina", Current(farm));
    }

    [Fact]
    public void Sleeping_AdvancesTheSleepStep()
    {
        var farm = Practice();
        GoToStep(farm, "sleep");

        Assert.True(farm.Do(new Sleep()).Ok);

        Assert.Equal("done", Current(farm));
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
        Assert.Null(farm.Session.NextTip("store"));

        farm.Do(new TutorialSkip());

        Assert.NotNull(farm.Session.NextTip("store"));
    }

    [Fact]
    public void TheWrongSignal_ChangesNothing()
    {
        var farm = Practice();
        string before = NightRunner.Digest(farm.State);

        farm.Session.Signal("planted");
        farm.Session.Signal("not-a-signal");

        Assert.Equal(before, NightRunner.Digest(farm.State));
    }

    [Fact]
    public void EveryStepOfTheShippedWalkthrough_CanBeDoneInOrder_OnThePracticeFarm()
    {
        var farm = Practice();
        var ids = Farm.Content.Tutorial.Steps.Select(s => s.Id).ToList();

        // The player does what each step asks, through the same commands and signals the screens use.
        farm.Do(new TutorialNext());                       // welcome
        farm.Session.Signal("pan");
        farm.Session.Signal("zoom.in");
        farm.Session.Signal("zoom.out");
        farm.Session.Signal("arrived.building.cottage");
        farm.Session.Signal("card.closed");
        farm.Do(new TutorialNext());                       // field
        farm.Do(new TutorialNext());                       // tools
        farm.Session.Signal("arrived.plot");
        farm.Do(new ClearPlot("A3"));
        farm.Do(new SelectTool(Tool.Seeds));
        farm.Do(new PlantSeed("A3", "lettuce"));
        farm.Do(new SelectTool(Tool.WateringCan));
        farm.Do(new WaterPlot("A3"));
        farm.Do(new SelectTool(Tool.Basket));
        farm.Do(new HarvestPlot("A1"));
        farm.Session.Signal("panel.satchel");
        farm.Do(new TutorialNext());                       // stamina
        farm.Do(new TutorialNext());                       // village
        farm.Session.Signal("panel.endofday");
        farm.Do(new Sleep());
        Assert.Equal(ids[^1], Current(farm));              // done
        farm.Do(new TutorialNext());

        Assert.Null(farm.Session.TutorialStep);
        Assert.True(TutorialService.IsDone(farm.State.Flags));
    }
}
