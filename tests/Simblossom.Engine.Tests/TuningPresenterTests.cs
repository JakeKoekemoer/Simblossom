using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>What the Tuning tab and "Every number" say (Appendix B30, D "Every number").</summary>
public class TuningPresenterTests
{
    private static readonly TunableNumber Seed = new("crops.json:crops[carrot].seedCost", "Costs", "Carrot seeds", 10, 1, 2000, 1, "costs");
    private static readonly TunableNumber Fade = new("bench.json:hudFadeSeconds", "Presentation", "Screen buttons fade (s)", 0.15, 0, 2, 0.05);

    [Theory]
    [InlineData(10, "10")]
    [InlineData(0.15, "0.15")]
    [InlineData(0.5, "0.5")]
    [InlineData(-3, "-3")]
    public void Values_AreWrittenPlainly(double value, string text) => Assert.Equal(text, TuningPresenter.Format(value));

    [Fact]
    public void ARow_SaysItsLimits_AndThatItIsStandard() =>
        Assert.Equal("1 to 2000 · standard", TuningPresenter.Detail(Seed, 10, edited: false, dialPercent: 100, dialName: "Buying and building costs"));

    [Fact]
    public void AnEditedRow_SaysChanged_InWords() =>
        Assert.Equal("1 to 2000 · changed, standard is 10", TuningPresenter.Detail(Seed, 30, edited: true, dialPercent: 100, dialName: null));

    [Fact]
    public void ARowMovedByADial_NamesTheDial() =>
        Assert.Equal("1 to 2000 · changed, standard is 10 · Buying and building costs dial 200%",
            TuningPresenter.Detail(Seed, 20, edited: false, dialPercent: 200, dialName: "Buying and building costs"));

    [Theory]
    [InlineData(100, "100% · standard")]
    [InlineData(150, "150% · changed")]
    public void ADial_SaysWhetherItIsChanged(int percent, string text) => Assert.Equal(text, TuningPresenter.DialText(percent));

    [Fact]
    public void AGroupShowsItsRows_AndASearchLooksEverywhere()
    {
        TunableNumber[] all = [Seed, Fade];

        Assert.Equal([Seed], TuningPresenter.Filter(all, "Costs", ""));
        Assert.Equal([Fade], TuningPresenter.Filter(all, "Costs", "  FADE "));
        Assert.Empty(TuningPresenter.Filter(all, "Costs", "pumpkin"));
    }

    [Fact]
    public void AGroupName_CountsWhatYouChanged()
    {
        Assert.Equal("Costs", TuningPresenter.GroupLabel("Costs", 0));
        Assert.Equal("Costs · 2 changed", TuningPresenter.GroupLabel("Costs", 2));
    }

    [Theory]
    [InlineData("crops.json:crops[carrot].seedCost", "crops_crops_carrot_seedCost")]
    [InlineData("audio:cue.Tap.volume", "audio_cue_Tap_volume")]
    public void ARowHasAnIdTheChecksCanUse(string key, string id) => Assert.Equal(id, TuningPresenter.RowId(key));
}
