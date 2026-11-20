using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>
/// A player who does a lesson before the walkthrough asks for it must not be stuck waiting for something they can no longer do
/// (every weed already cleared, every plot already watered): the walkthrough remembers what was done and passes those steps.
/// </summary>
public class TutorialSeenTests
{
    private static TutorialStepDef Step(string id, string wait) => new(id, $"Title {id}", $"Text for {id}.", wait);

    private static Dictionary<string, int> Running() => new() { [TutorialService.StepFlag] = 1 };

    [Fact]
    public void ASignalDoneEarly_PassesItsStepWhenTheWalkthroughGetsThere()
    {
        var steps = new[] { Step("a", "next"), Step("b", "planted"), Step("c", "watered"), Step("d", "next") };
        var flags = Running();

        Assert.False(TutorialService.Signal(steps, flags, "planted")); // too early: nothing moves, but it is remembered
        Assert.Equal(1, TutorialService.Number(flags));

        Assert.True(TutorialService.Signal(steps, flags, TutorialService.Next));

        Assert.Equal(3, TutorialService.Number(flags)); // b was already done: on to c
    }

    [Fact]
    public void SeveralLessonsDoneEarly_AreAllPassed()
    {
        var steps = new[] { Step("a", "next"), Step("b", "planted"), Step("c", "watered"), Step("d", "next") };
        var flags = Running();

        TutorialService.Signal(steps, flags, "planted");
        TutorialService.Signal(steps, flags, "watered");
        TutorialService.Signal(steps, flags, TutorialService.Next);

        Assert.Equal(4, TutorialService.Number(flags));
    }

    [Fact]
    public void WhenTheLastStepWasAlreadyDone_TheWalkthroughEnds()
    {
        var steps = new[] { Step("a", "next"), Step("b", "slept") };
        var flags = Running();

        TutorialService.Signal(steps, flags, "slept");
        TutorialService.Signal(steps, flags, TutorialService.Next);

        Assert.Equal(0, TutorialService.Number(flags));
        Assert.True(TutorialService.IsDone(flags));
    }

    [Fact]
    public void ASignalSeenAtTheStepThatWantedIt_DoesNotPassALaterStepWaitingForTheSameThing()
    {
        // Sleeping at the first Sleep step must not pass the second one.
        var steps = new[] { Step("a", "slept"), Step("b", "next"), Step("c", "slept") };
        var flags = Running();

        TutorialService.Signal(steps, flags, "slept");
        Assert.Equal(2, TutorialService.Number(flags));
        TutorialService.Signal(steps, flags, TutorialService.Next);

        Assert.Equal(3, TutorialService.Number(flags));
    }

    [Fact]
    public void ASignalDoneBetweenTwoStepsThatWaitForIt_PassesTheSecond()
    {
        var steps = new[] { Step("a", "slept"), Step("b", "next"), Step("c", "slept") };
        var flags = Running();

        TutorialService.Signal(steps, flags, "slept"); // a
        TutorialService.Signal(steps, flags, "slept"); // done again while on b
        TutorialService.Signal(steps, flags, TutorialService.Next);

        Assert.Equal(0, TutorialService.Number(flags));
        Assert.True(TutorialService.IsDone(flags));
    }

    [Theory]
    [InlineData("panel.map")]
    [InlineData("panel.satchel")]
    [InlineData("screen.farm")]
    public void PanelsAndScreens_AreNeverRemembered_BecauseTheyCanAlwaysBeDoneAgain(string signal)
    {
        var steps = new[] { Step("a", "next"), Step("b", signal), Step("c", "next") };
        var flags = Running();

        TutorialService.Signal(steps, flags, signal);
        TutorialService.Signal(steps, flags, TutorialService.Next);

        Assert.DoesNotContain(flags.Keys, k => k.StartsWith(TutorialService.SeenPrefix, StringComparison.Ordinal));
        Assert.Equal(2, TutorialService.Number(flags)); // b still waits for the player
    }

    [Theory]
    [InlineData("pan")]
    [InlineData("zoom.in")]
    [InlineData("zoom.out")]
    public void LookingAroundAndZooming_NeverSkipsALessonAhead(string view)
    {
        var steps = new[] { Step("a", "planted"), Step("b", view), Step("c", "next") };
        var flags = Running();

        Assert.False(TutorialService.Signal(steps, flags, view));
        Assert.Equal(1, TutorialService.Number(flags)); // still on a

        TutorialService.Signal(steps, flags, "planted");

        Assert.Equal(3, TutorialService.Number(flags)); // b was already done, so the walkthrough lands on c
    }

    [Fact]
    public void ComingBackToTheFarm_NeverSkipsALessonAhead_ButStillMovesOnWhenItIsWaitedFor()
    {
        var steps = new[] { Step("a", "planted"), Step("b", "screen.farm"), Step("c", "next") };
        var flags = Running();

        Assert.False(TutorialService.Signal(steps, flags, "screen.farm")); // the player left early: the lesson is still there to do
        Assert.Equal(1, TutorialService.Number(flags));

        TutorialService.Signal(steps, flags, "planted");
        Assert.Equal(2, TutorialService.Number(flags));
        Assert.True(TutorialService.Signal(steps, flags, "screen.farm"));
        Assert.Equal(3, TutorialService.Number(flags));
    }

    [Fact]
    public void OtherSignals_StillGetAhead_OverStepsThatOnlyWaitForSignals()
    {
        var steps = new[] { Step("a", "planted"), Step("b", "watered"), Step("c", "harvested"), Step("d", "next") };
        var flags = Running();

        Assert.True(TutorialService.Signal(steps, flags, "harvested"));

        Assert.Equal(4, TutorialService.Number(flags));
    }

    [Fact]
    public void StartingAgain_ForgetsWhatWasDone()
    {
        var steps = new[] { Step("a", "next"), Step("b", "planted"), Step("c", "next") };
        var flags = Running();
        TutorialService.Signal(steps, flags, "planted");

        TutorialService.Start(flags);
        TutorialService.Signal(steps, flags, TutorialService.Next);

        Assert.Equal(2, TutorialService.Number(flags)); // b waits again
    }

    [Fact]
    public void NothingIsRemembered_WhenTheWalkthroughIsNotRunning()
    {
        var steps = new[] { Step("a", "next"), Step("b", "planted") };
        var flags = new Dictionary<string, int>();

        Assert.False(TutorialService.Signal(steps, flags, "planted"));

        Assert.Empty(flags);
    }

    // ---- Skip step ----

    [Fact]
    public void SkipStep_MovesOneStepOn_AndPassesWhatWasAlreadyDone()
    {
        var steps = new[] { Step("a", "planted"), Step("b", "watered"), Step("c", "harvested"), Step("d", "next") };
        var flags = Running();
        TutorialService.Signal(steps, flags, "watered"); // remembered (it also gets ahead to c; put the player back on a)
        flags[TutorialService.StepFlag] = 1;

        Assert.True(TutorialService.SkipStep(steps, flags));

        Assert.Equal(3, TutorialService.Number(flags)); // a skipped, b already done
    }

    [Fact]
    public void SkipStep_OnTheLastStep_EndsTheWalkthrough()
    {
        var steps = new[] { Step("a", "next"), Step("b", "slept") };
        var flags = new Dictionary<string, int> { [TutorialService.StepFlag] = 2 };

        Assert.True(TutorialService.SkipStep(steps, flags));

        Assert.True(TutorialService.IsDone(flags));
        Assert.Equal(0, TutorialService.Number(flags));
    }

    [Fact]
    public void SkipStep_DoesNothing_WhenNotRunning()
    {
        var steps = new[] { Step("a", "next") };
        var flags = new Dictionary<string, int>();

        Assert.False(TutorialService.SkipStep(steps, flags));
        Assert.Empty(flags);
    }
}
