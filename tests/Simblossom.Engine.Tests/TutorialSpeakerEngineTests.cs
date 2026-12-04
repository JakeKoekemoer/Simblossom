using Simblossom.Domain.Tips;
using Simblossom.Engine;

namespace Simblossom.Engine.Tests;

/// <summary>P19: the step the app is told about carries who speaks and the child's reply, with {name} filled in.</summary>
public class TutorialSpeakerEngineTests
{
    private static GameSession SessionWith(params TutorialStepDef[] steps)
    {
        var state = PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player);
        var content = Farm.Content with { Tutorial = new TutorialDef(steps, []) };
        state.Flags[TutorialService.StepFlag] = 1;
        return new GameSession(state, content);
    }

    [Fact]
    public void TheStepInfo_CarriesTheSpeakerAndTheReply_WithTheNameFilledIn()
    {
        var session = SessionWith(new TutorialStepDef("a", "Look around", "Have a look, {name}.", "next", Speaker: "grandpa", Reply: "Thanks, Grandpa!"));

        var info = session.TutorialStep!;

        Assert.Equal("grandpa", info.Speaker);
        Assert.Equal("Have a look, Rowan.", info.Text);
        Assert.Equal("Thanks, Grandpa!", info.Reply);
        Assert.Equal("Rowan", info.ChildName);
    }

    [Fact]
    public void AStepWithoutAReply_HasNone_AndANarrationStepSaysSo()
    {
        var session = SessionWith(new TutorialStepDef("a", "Holidays", "Every spring.", "next", Speaker: "narration"));

        var info = session.TutorialStep!;

        Assert.Equal("narration", info.Speaker);
        Assert.Null(info.Reply);
    }

    [Fact]
    public void EveryStepOfTheShippedWalkthrough_ReportsItsOwnSpeaker()
    {
        var steps = Farm.Content.Tutorial.Steps;
        for (int n = 1; n <= steps.Count; n++)
        {
            var state = PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player);
            state.Flags[TutorialService.StepFlag] = n;
            var session = new GameSession(state, Farm.Content);

            Assert.Equal(steps[n - 1].Speaker, session.TutorialStep!.Speaker);
        }
    }
}

/// <summary>P20: the step info says when a step lights everything it points at.</summary>
public class TutorialLightAllEngineTests
{
    [Fact]
    public void TheFishingStep_ReportsLightAll_AndTheFirstStepDoesNot()
    {
        int n = Farm.Content.Tutorial.Steps.ToList().FindIndex(s => s.Id == "reel") + 1;
        Assert.True(n > 0);

        var state = PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player);
        state.Flags[TutorialService.StepFlag] = n;
        Assert.True(new GameSession(state, Farm.Content).TutorialStep!.LightAll);

        state.Flags[TutorialService.StepFlag] = 1;
        Assert.False(new GameSession(state, Farm.Content).TutorialStep!.LightAll);
    }
}
