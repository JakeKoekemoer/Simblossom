using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>P19 (OWN G29 to G33): the walkthrough is a conversation. A step has a speaker and may carry the child's reply.</summary>
public class TutorialSpeakerTests
{
    private static IReadOnlyList<string> Check(params TutorialStepDef[] steps) => TutorialValidator.Validate(new TutorialDef(steps, []), []);

    [Fact]
    public void AStep_IsSpokenByGrandpa_UnlessItSaysOtherwise()
    {
        var step = new TutorialStepDef("a", "A", "Text.", "next");

        Assert.Equal(TutorialSpeakers.Grandpa, step.Speaker);
        Assert.Null(step.Reply);
    }

    [Fact]
    public void TheSpeakers_AreGrandpaTheChildAndNarration()
    {
        Assert.Equal(["grandpa", "child", "narration"], TutorialSpeakers.All);
    }

    [Fact]
    public void Validator_AcceptsEachSpeaker_AndAReplyUnderGrandpa()
    {
        Assert.Empty(Check(
            new TutorialStepDef("a", "A", "Text.", "next", Speaker: "narration"),
            new TutorialStepDef("b", "B", "Text.", "next", Speaker: "child"),
            new TutorialStepDef("c", "C", "Text.", "next", Speaker: "grandpa", Reply: "It's taller than me!")));
    }

    [Fact]
    public void Validator_RejectsAnUnknownSpeaker()
    {
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Speaker: "uncle")), p => p.Contains("uncle") && p.Contains("a"));
    }

    [Fact]
    public void Validator_RejectsAReplyThatIsTooLong_OrThatMakesTheMessageTooLong()
    {
        string longReply = new('r', TutorialValidator.MaxReplyLength + 1);
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Reply: longReply)), p => p.Contains("reply") && p.Contains("too long"));

        string text = new('t', TutorialValidator.MaxTextLength - 10);
        Assert.Contains(Check(new TutorialStepDef("a", "A", text, "next", Reply: new string('r', 20))), p => p.Contains("together") && p.Contains("too long"));

        Assert.Empty(Check(new TutorialStepDef("a", "A", new string('t', TutorialValidator.MaxTextLength - 20), "next", Reply: new string('r', 20))));
    }

    [Fact]
    public void Validator_RejectsAReplyOnAStepThatIsNotGrandpas_AndAnEmptyReply()
    {
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Speaker: "narration", Reply: "Hm.")), p => p.Contains("reply") && p.Contains("Grandpa"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Speaker: "child", Reply: "Hm.")), p => p.Contains("reply") && p.Contains("Grandpa"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Reply: "  ")), p => p.Contains("reply") && p.Contains("empty"));
    }

    [Fact]
    public void Validator_RejectsTimedLanguageInAReply()
    {
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Reply: "Hurry up, there's a countdown!")), p => p.Contains("timed language"));
    }

    // ---- the {name} token ----

    private static GameState State(string name) => new()
    {
        Seed = 1,
        Rng = RngStreams.FromSeed(1),
        Forecast = Forecast.Create(GameDate.Start, TestContent.Real.Weather, Pcg32.Seeded(1, 1)),
        Player = new PlayerState { Name = name, FarmName = "Hedgerow Farm", Stamina = new Domain.Player.Stamina(100, 100) },
        Inventory = new PlayerInventory(40, 500),
        Wallet = new Wallet(0),
    };

    [Fact]
    public void TheNameToken_IsThePlayersName_AndPlayerStillWorks()
    {
        var s = State("Rowan");

        Assert.Equal("Have a look, Rowan.", StoryText.Format("Have a look, {name}.", s));
        Assert.Equal("Rowan and Rowan", StoryText.Format("{name} and {player}", s));
    }
}
