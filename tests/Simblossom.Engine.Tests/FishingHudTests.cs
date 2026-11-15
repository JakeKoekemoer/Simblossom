using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>SB-33: while fishing the tap button is always shown; it is greyed (and says so in words) until there is something to do.</summary>
public class FishingHudTests
{
    [Theory]
    [InlineData(FishingPhase.Casting, "Casting the line")]
    [InlineData(FishingPhase.Waiting, "Waiting for a bite · the button at the bottom right lights up when one bites")]
    [InlineData(FishingPhase.Bite, "A bite! Tap the button")]
    [InlineData(FishingPhase.Reeling, "Hold the button to lift the green zone")]
    public void TheHint_MatchesWhatTheButtonIsDoing(FishingPhase phase, string expected) => Assert.Equal(expected, FishingHud.Hint(phase));

    [Theory]
    [InlineData(FishingPhase.Casting, "Wait")]
    [InlineData(FishingPhase.Waiting, "Wait")]
    [InlineData(FishingPhase.Bite, "Tap!")]
    [InlineData(FishingPhase.Reeling, "Hold")]
    public void TheButtonLabel_SaysWhatIsHappening(FishingPhase phase, string expected) => Assert.Equal(expected, FishingHud.ButtonLabel(phase));

    [Theory]
    [InlineData(FishingPhase.Casting, false)]
    [InlineData(FishingPhase.Waiting, false)]
    [InlineData(FishingPhase.Bite, true)]
    [InlineData(FishingPhase.Reeling, true)]
    public void TheButtonIsOnlyEnabled_WhenThereIsSomethingToDo(FishingPhase phase, bool enabled) => Assert.Equal(enabled, FishingHud.ButtonEnabled(phase));

    [Fact]
    public void TheButtonIsShown_ForTheWholeSession()
    {
        foreach (var phase in new[] { FishingPhase.Casting, FishingPhase.Waiting, FishingPhase.Bite, FishingPhase.Reeling })
            Assert.True(FishingHud.ButtonShown(phase), phase.ToString());
        Assert.False(FishingHud.ButtonShown(FishingPhase.Idle));
    }

    [Theory]
    [InlineData(FishingPhase.Casting, "Tap button, waiting")]
    [InlineData(FishingPhase.Waiting, "Tap button, waiting for a bite")]
    [InlineData(FishingPhase.Bite, "Tap button, tap now")]
    [InlineData(FishingPhase.Reeling, "Tap button, hold to reel in")]
    public void TheScreenReaderAndTheProbe_GetTheStateInWords(FishingPhase phase, string expected) => Assert.Equal(expected, FishingHud.ButtonDescription(phase));
}
