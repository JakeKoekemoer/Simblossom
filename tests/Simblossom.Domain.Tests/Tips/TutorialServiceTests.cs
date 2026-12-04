using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>The guided walkthrough: a short list of steps, each waiting for the player to do one thing.</summary>
public class TutorialServiceTests
{
    private static TutorialStepDef Step(string id, string wait, string position = "top", string? focus = null, string? camera = null) =>
        new(id, $"Title {id}", $"Text for {id}.", wait, focus, camera, position);

    private static readonly IReadOnlyList<TutorialStepDef> Steps =
    [
        Step("welcome", "next", "centre"),
        Step("pan", "pan", "centre"),
        Step("zoom-in", "zoom.in", "centre", focus: "hud:farm.hud.zoomin"),
        Step("zoom-out", "zoom.out", "centre", focus: "hud:farm.hud.zoomout"),
        Step("cottage", "arrived.building.cottage", camera: "building:cottage", focus: "world:building:cottage"),
        Step("explain", "next"),
        Step("clear", "plot.cleared", focus: "hud:farm.action"),
    ];

    private static Dictionary<string, int> Flags(int step = 0) => step == 0 ? [] : new() { [TutorialService.StepFlag] = step };

    [Fact]
    public void ANewWalkthrough_StartsAtTheFirstStep()
    {
        var flags = Flags();
        Assert.Null(TutorialService.Current(Steps, flags));

        TutorialService.Start(flags);

        Assert.Equal("welcome", TutorialService.Current(Steps, flags)?.Id);
        Assert.Equal(1, TutorialService.Number(flags));
    }

    [Fact]
    public void OnlyTheRightSignalMovesOn()
    {
        var flags = Flags(2); // pan

        Assert.False(TutorialService.Signal(Steps, flags, "watered")); // nothing waits for this
        Assert.False(TutorialService.Signal(Steps, flags, "next")); // a signal step does not wait for Next
        Assert.Equal("pan", TutorialService.Current(Steps, flags)?.Id);

        Assert.True(TutorialService.Signal(Steps, flags, "pan"));
        Assert.Equal("zoom-in", TutorialService.Current(Steps, flags)?.Id);
    }

    [Fact]
    public void AnInfoStep_WaitsForNext_AndIgnoresEverythingElse()
    {
        var flags = Flags(1);

        Assert.False(TutorialService.Signal(Steps, flags, "plot.cleared"));
        Assert.True(TutorialService.Signal(Steps, flags, "next"));
        Assert.Equal("pan", TutorialService.Current(Steps, flags)?.Id);
    }

    [Fact]
    public void ADoneSignalThatComesEarly_JumpsAheadOverStepsThatOnlyWaitForSignals()
    {
        var flags = Flags(2); // pan; the player reaches the cottage first, without looking around or zooming

        Assert.True(TutorialService.Signal(Steps, flags, "arrived.building.cottage"));

        Assert.Equal("explain", TutorialService.Current(Steps, flags)?.Id);
    }

    [Fact]
    public void ASignalDoesNotJumpOverAStepTheNextButtonHasToPass()
    {
        var flags = Flags(5); // cottage; "explain" is an info step, so a clear signal must not skip it

        Assert.False(TutorialService.Signal(Steps, flags, "plot.cleared"));
        Assert.Equal("cottage", TutorialService.Current(Steps, flags)?.Id);
    }

    [Fact]
    public void PassingTheLastStep_EndsTheWalkthroughForGood()
    {
        var flags = Flags(7);

        Assert.True(TutorialService.Signal(Steps, flags, "plot.cleared"));

        Assert.Null(TutorialService.Current(Steps, flags));
        Assert.Equal(0, TutorialService.Number(flags));
        Assert.True(TutorialService.IsDone(flags));
    }

    [Fact]
    public void Skipping_EndsItAtOnce_AndStartingAgainReplaysIt()
    {
        var flags = Flags(3);

        TutorialService.Skip(flags);
        Assert.Null(TutorialService.Current(Steps, flags));
        Assert.True(TutorialService.IsDone(flags));

        TutorialService.Start(flags);
        Assert.Equal("welcome", TutorialService.Current(Steps, flags)?.Id);
        Assert.False(TutorialService.IsDone(flags));
    }

    [Fact]
    public void AGoodFile_HasNoProblems()
    {
        Assert.Empty(TutorialValidator.Validate(new TutorialDef(Steps, []), []));
    }

    [Fact]
    public void BadFiles_AreNamedProblemByProblem()
    {
        static IReadOnlyList<string> Check(params TutorialStepDef[] steps) => TutorialValidator.Validate(new TutorialDef(steps, []), []);

        Assert.Contains(Check(Step("a", "next"), Step("a", "pan")), p => p.Contains("'a'") && p.Contains("twice"));
        Assert.Contains(Check(Step("a", "fly")), p => p.Contains("fly"));
        Assert.Contains(Check(Step("a", "next", "middle")), p => p.Contains("position"));
        Assert.Contains(Check(Step("a", "next", focus: "button:x")), p => p.Contains("focus"));
        Assert.Contains(Check(Step("a", "next", focus: "world:plot-ripe,button:x")), p => p.Contains("focus") && p.Contains("button:x")); // each one is checked
        Assert.Empty(Check(Step("a", "next", focus: "hud:a,hud:b,hud:c")));                       // the way back through three screens names one control on each
        Assert.Contains(Check(Step("a", "next", focus: "hud:a,hud:b,hud:c,hud:d")), p => p.Contains("at most three"));
        Assert.Empty(Check(Step("a", "next", focus: "world:plot-ripe,hud:farm.action")));
        Assert.Equal(["world:plot-ripe", "hud:farm.action"], Step("a", "next", focus: "world:plot-ripe, hud:farm.action").Foci);
        Assert.Empty(Step("a", "next").Foci);
        Assert.Contains(Check(Step("a", "next", camera: "moon")), p => p.Contains("camera"));
        Assert.Contains(Check(new TutorialStepDef("a", "", "Text.", "next")), p => p.Contains("title"));
        Assert.Contains(Check(new TutorialStepDef("a", "Title", " ", "next")), p => p.Contains("text"));
        Assert.Contains(Check(new TutorialStepDef("a", "Title", new string('x', 400), "next")), p => p.Contains("long"));
        Assert.Contains(Check(new TutorialStepDef("a", "Title", "Hurry up!", "next")), p => p.Contains("timed"));
        Assert.Contains(TutorialValidator.Validate(new TutorialDef([], []), []), p => p.Contains("no steps"));
        Assert.Contains(TutorialValidator.Validate(new TutorialDef(Steps, ["nope"]), []), p => p.Contains("nope"));
    }
}
