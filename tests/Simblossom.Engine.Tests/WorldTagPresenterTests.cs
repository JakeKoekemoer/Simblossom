using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>SB-6: the farm's world tags ("Home Field Lv 1", "For sale · 600", "+ Build") can show icons only.</summary>
public class WorldTagPresenterTests
{
    [Fact]
    public void WithWords_TheTagReadsAsBefore()
    {
        var tag = WorldTagPresenter.Present("Home Field Lv 1", iconsOnly: false);
        Assert.Equal("Home Field Lv 1", tag.Visible);
        Assert.Equal("Home Field Lv 1", tag.Words);
    }

    [Fact]
    public void WithWords_AnUpgradeArrowFollowsTheText()
    {
        var tag = WorldTagPresenter.Present("Home Field Lv 1", iconsOnly: false, upgrade: true);
        Assert.Equal("Home Field Lv 1 ↑", tag.Visible);
    }

    [Theory]
    [InlineData("Home Field Lv 1")]
    [InlineData("For sale · 600")]
    [InlineData("+ Build")]
    public void IconsOnly_ShowsNoWords(string words)
    {
        var tag = WorldTagPresenter.Present(words, iconsOnly: true);
        Assert.Equal("", tag.Visible);
        Assert.False(tag.ShowsText);
    }

    [Fact]
    public void IconsOnly_StillSaysTheWordsToAScreenReader()
    {
        var tag = WorldTagPresenter.Present("For sale · 600", iconsOnly: true);
        Assert.Equal("For sale · 600", tag.Words);
    }

    [Fact]
    public void IconsOnly_KeepsTheUpgradeArrow_SoAnUpgradeIsNeverOnlyInTheWords()
    {
        var tag = WorldTagPresenter.Present("Home Field Lv 1", iconsOnly: true, upgrade: true);
        Assert.Equal("↑", tag.Visible);
        Assert.True(tag.ShowsText);
        Assert.Equal("Home Field Lv 1, upgrade available", tag.Words);
    }

    [Fact]
    public void WithWords_TheArrowIsInTheSpokenWordsToo()
    {
        var tag = WorldTagPresenter.Present("Home Field Lv 1", iconsOnly: false, upgrade: true);
        Assert.Equal("Home Field Lv 1, upgrade available", tag.Words);
    }
}
