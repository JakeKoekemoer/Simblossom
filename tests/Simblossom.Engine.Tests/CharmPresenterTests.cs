using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>SB-21: the HUD pill and the Charm sheet are written by a plain presenter, so the words and numbers can be tested.</summary>
public class CharmPresenterTests
{
    private static CharmSnapshot Snap(int score, string label, int index, int percent, int? toNext = null, string? next = null, params (string, int)[] lines) =>
        new(score, label, index, percent, lines.Select(l => new CharmLineSnapshot(l.Item1, l.Item2)).ToList(), toNext, next);

    [Theory]
    [InlineData(-9, "Untidy", "Untidy −9%")]
    [InlineData(6, "Lovely", "Lovely +6%")]
    [InlineData(-20, "Neglected", "Neglected −20%")]
    [InlineData(0, "Plain", "Plain")]
    public void ThePillSaysTheLabelAndThePercent_InWords(int percent, string label, string expected) =>
        Assert.Equal(expected, CharmPresenter.PillText(Snap(0, label, 2, percent)));

    [Fact]
    public void TheSheetRows_EqualTheBreakdown_InOrder_WithSignedValues()
    {
        var charm = Snap(-9, "Untidy", 1, -2, 0, null, ("Clutter", -30), ("Overgrown plots", -4), ("Buildings", 9), ("Fences", 2), ("Decorations", 18), ("Flowers", 3), ("Special", 0));

        var rows = CharmPresenter.Rows(charm);

        Assert.Equal(charm.Lines.Select(l => l.Name), rows.Select(r => r.Name));
        Assert.Equal(["−30", "−4", "+9", "+2", "+18", "+3", "0"], rows.Select(r => r.Value));
    }

    [Fact]
    public void TheSheet_RowsFollowTheRealFarm()
    {
        var farm = new Farm();
        var charm = CharmReader.ToSnapshot(farm.Session.Charm);
        var rows = CharmPresenter.Rows(charm);
        Assert.Equal(7, rows.Count);
        Assert.Equal(charm.Lines.Select(l => l.Name), rows.Select(r => r.Name));
    }

    [Fact]
    public void TheNextLine_SaysHowFarTheNextLabelIs() =>
        Assert.Equal("12 more to Tidy", CharmPresenter.NextLine(Snap(8, "Plain", 2, 2, 12, "Tidy")));

    [Fact]
    public void AtTheTop_TheNextLineSaysSo() =>
        Assert.Equal("Your farm could not look better.", CharmPresenter.NextLine(Snap(120, "Charming", 5, 20)));

    [Fact]
    public void TheHeading_NamesTheLabel() =>
        Assert.Equal("Your farm looks Untidy", CharmPresenter.Heading(Snap(-30, "Untidy", 1, -6)));

    [Fact]
    public void PricesText_SaysWhatHappensToPrices()
    {
        Assert.Equal("prices −19%", CharmPresenter.PricesText(Snap(-95, "Neglected", 0, -19)));
        Assert.Equal("prices +6%", CharmPresenter.PricesText(Snap(30, "Tidy", 3, 6)));
        Assert.Equal("prices unchanged", CharmPresenter.PricesText(Snap(0, "Plain", 2, 0)));
    }

    [Fact]
    public void Signed_UsesAMinusSign_AndAPlus()
    {
        Assert.Equal("+4", CharmPresenter.Signed(4));
        Assert.Equal("−4", CharmPresenter.Signed(-4));
        Assert.Equal("0", CharmPresenter.Signed(0));
    }
}
