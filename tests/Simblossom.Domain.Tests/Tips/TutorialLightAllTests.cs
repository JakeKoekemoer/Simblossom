using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>P20 (owner play-test): the one deliberate exception to one highlight at a time: the fishing step lights the bar and the Hold button together.</summary>
public class TutorialLightAllTests
{
    private static IReadOnlyList<string> Check(params TutorialStepDef[] steps) => TutorialValidator.Validate(new TutorialDef(steps, []), []);

    [Fact]
    public void AStep_LightsOneThingAtATime_UnlessItSaysLightAll()
    {
        Assert.False(new TutorialStepDef("a", "A", "Text.", "next").LightAll);
    }

    [Fact]
    public void Validator_AcceptsLightAllOnAStepWithTwoFoci()
    {
        Assert.Empty(Check(new TutorialStepDef("a", "A", "Text.", "next", Focus: "hud:farm.fishing.reel,hud:farm.fishing.hold", LightAll: true)));
    }

    [Fact]
    public void Validator_RejectsLightAllWithoutTwoFoci()
    {
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Focus: "hud:farm.fishing.hold", LightAll: true)), p => p.Contains("lightAll") && p.Contains("two"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", LightAll: true)), p => p.Contains("lightAll") && p.Contains("two"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Focus: "hud:a,hud:b,hud:c", LightAll: true)), p => p.Contains("lightAll") && p.Contains("two"));
    }

    [Fact]
    public void TheShippedWalkthrough_LightsTwoThingsOnTheFishingStepOnly()
    {
        var steps = TestContent.Real.Tutorial.Steps;
        var lit = steps.Where(s => s.LightAll).ToList();

        Assert.Equal(["reel"], lit.Select(s => s.Id));
        Assert.Equal(["hud:farm.fishing.reel", "hud:farm.fishing.hold"], lit[0].Foci);
        Assert.Contains("box", lit[0].Text);
    }
}
