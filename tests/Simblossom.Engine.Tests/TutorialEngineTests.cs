using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Domain.Tips;
using Simblossom.Engine;

namespace Simblossom.Engine.Tests;

/// <summary>The guided walkthrough as the app drives it: signals from the screen, events from the game, Next and Skip.</summary>
public class TutorialEngineTests
{
    /// <summary>A real player's farm starts the walkthrough; the debug and test farms (Chapter 1) do not.</summary>
    private static Farm NewPlayerFarm()
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, StartChapter: 0));
        return new Farm(state);
    }

    private static void GoToStep(Farm farm, string id)
    {
        int n = Farm.Content.Tutorial.Steps.ToList().FindIndex(s => s.Id == id) + 1;
        Assert.True(n > 0, id);
        farm.State.Flags[TutorialService.StepFlag] = n;
    }

    private static string Current(Farm farm) => farm.Session.TutorialStep?.Id ?? "(none)";

    [Fact]
    public void ANewPlayersFarm_StartsTheWalkthrough_ButAChapterOneFarmDoesNot()
    {
        Assert.Equal("welcome", Current(NewPlayerFarm()));
        Assert.Null(new Farm().Session.TutorialStep);
    }

    [Fact]
    public void TheStepSaysWhereItIs_AndWhatToHighlight()
    {
        var farm = NewPlayerFarm();
        GoToStep(farm, "zoom-in");

        var step = farm.Session.TutorialStep!;

        Assert.Equal(3, step.Number);
        Assert.Equal(Farm.Content.Tutorial.Steps.Count, step.Total);
        Assert.Equal("zoom.in", step.Wait);
        Assert.Equal("hud:farm.hud.zoomin", step.Focus);
        Assert.False(step.IsInfo);
        Assert.True(NewPlayerFarm().Session.TutorialStep!.IsInfo);
    }

    [Fact]
    public void NextAndTheScreensSignals_WalkThroughPanAndZoom_AndEachMoveIsAnnounced()
    {
        var farm = NewPlayerFarm();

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
    public void TheGamesOwnEvents_MoveItOn_ClearingPlantingWateringAndTheNight()
    {
        var farm = NewPlayerFarm();

        GoToStep(farm, "clear");
        Assert.True(farm.Do(new ClearPlot("A1")).Ok);
        Assert.Equal("seeds", Current(farm));

        farm.Do(new SelectTool(Tool.Seeds));
        Assert.Equal("plant", Current(farm));

        Assert.True(farm.Do(new PlantSeed("A1", "lettuce")).Ok);
        Assert.Equal("can", Current(farm));

        farm.Do(new SelectTool(Tool.WateringCan));
        Assert.Equal("water", Current(farm));

        Assert.True(farm.Do(new WaterPlot("A1")).Ok);
        Assert.Equal("stamina", Current(farm));
    }

    [Fact]
    public void Sleeping_AdvancesTheSleepStep()
    {
        var farm = NewPlayerFarm();
        GoToStep(farm, "sleep");

        Assert.True(farm.Do(new Sleep()).Ok);

        Assert.Equal("done", Current(farm));
    }

    [Fact]
    public void ReachingTheCottage_AdvancesTheCottageStep()
    {
        var farm = NewPlayerFarm();
        GoToStep(farm, "cottage");

        farm.Session.Signal("arrived.building.cottage");

        Assert.Equal("card", Current(farm));
    }

    [Fact]
    public void Finishing_MarksTheWalkthroughDone_AndTheTipsItTaughtAsRead()
    {
        var farm = NewPlayerFarm();
        GoToStep(farm, "done");

        Assert.True(farm.Do(new TutorialNext()).Ok);

        Assert.Null(farm.Session.TutorialStep);
        Assert.True(TutorialService.IsDone(farm.State.Flags));
        foreach (string tip in Farm.Content.Tutorial.CompletesTips) Assert.True(TipService.IsSeen(farm.State.Flags, tip), tip);
        Assert.DoesNotContain(farm.Session.NextTip("farm")?.Id, new[] { "farm-basics", "farm-tools", "farm-stamina" });
        Assert.IsType<TutorialChanged>(farm.Events.Last(e => e is TutorialChanged));
        Assert.Null(farm.Events.OfType<TutorialChanged>().Last().Step);
    }

    [Fact]
    public void Skipping_EndsItAtOnce_AndReplayStartsItAgain()
    {
        var farm = NewPlayerFarm();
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
        var farm = NewPlayerFarm();
        Assert.Null(farm.Session.NextTip("farm"));
        Assert.Null(farm.Session.NextTip("satchel"));

        farm.Do(new TutorialSkip());

        Assert.NotNull(farm.Session.NextTip("satchel"));
    }

    [Fact]
    public void TheWrongSignal_ChangesNothing()
    {
        var farm = NewPlayerFarm();
        string before = NightRunner.Digest(farm.State);

        farm.Session.Signal("planted");
        farm.Session.Signal("not-a-signal");

        Assert.Equal(before, NightRunner.Digest(farm.State));
    }
}
