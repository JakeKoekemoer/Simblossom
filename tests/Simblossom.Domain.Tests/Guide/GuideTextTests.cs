using Simblossom.Domain.Guide;

namespace Simblossom.Domain.Tests.Guide;

/// <summary>P22.4: the link markup of Field guide text, [[target]] or [[target|label]].</summary>
public class GuideTextTests
{
    [Fact]
    public void PlainText_IsOneTextSegment()
    {
        Assert.Equal([new GuideText.Text("Water every day.")], GuideText.Parse("Water every day."));
    }

    [Fact]
    public void ALink_WithALabel_KeepsBoth()
    {
        Assert.Equal(
            [new GuideText.Text("Buy it at the "), new GuideText.Link("building.store", "General store"), new GuideText.Text(".")],
            GuideText.Parse("Buy it at the [[building.store|General store]]."));
    }

    [Fact]
    public void ALink_WithoutALabel_HasNoLabel()
    {
        Assert.Equal([new GuideText.Link("Wicker", null)], GuideText.Parse("[[Wicker]]"));
    }

    [Fact]
    public void BracketsThatNeverClose_AreJustText()
    {
        Assert.Equal([new GuideText.Text("A "), new GuideText.Text("[[broken link")], GuideText.Parse("A [[broken link"));
    }

    [Fact]
    public void TwoLinks_InARow()
    {
        var parts = GuideText.Parse("[[a|A]] and [[b|B]]");

        Assert.Equal(3, parts.Count);
        Assert.Equal(new GuideText.Link("b", "B"), parts[2]);
    }

    [Fact]
    public void Links_FindsEveryTarget()
    {
        Assert.Equal(["item.timber", "item.stone"], GuideText.Links("Needs [[item.timber|timber]] and [[item.stone]]."));
    }
}
