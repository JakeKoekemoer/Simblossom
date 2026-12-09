using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

public class GatherPresenterTests
{
    [Fact]
    public void TheStock_IsSaidInWords()
    {
        Assert.Equal("7 of 12 left today", GatherPresenter.LeftWords(7, 12));
        Assert.StartsWith("Nothing left today", GatherPresenter.LeftWords(0, 12));
    }

    [Fact]
    public void TheCost_IsSaidInWords()
    {
        Assert.Equal("Costs 5 stamina", GatherPresenter.CostWords(5));
        Assert.Equal("Costs no stamina", GatherPresenter.CostWords(0));
    }

    [Theory]
    [InlineData(3, 3, 3, 3)]
    [InlineData(1, 3, 1, 3)]
    [InlineData(0, 8, 0, 8)]
    [InlineData(12, 12, 12, 12)]
    [InlineData(10, 24, 5, 12)]
    [InlineData(1, 24, 1, 12)]
    [InlineData(0, 24, 0, 12)]
    public void ThePips_ShowTheStockAndStayOnScreen(int left, int perDay, int lit, int total) =>
        Assert.Equal((lit, total), GatherPresenter.Pips(left, perDay));

    [Fact]
    public void TheTagDescription_SaysWhyAPlaceIsClosed()
    {
        var closed = new GatherRow("quarry", "The old quarry", "stone", "Stone", 8, 8, 4, false, "Opens in chapter 2.");
        var open = new GatherRow("forest", "The forest", "timber", "Timber", 5, 12, 3, true, null);
        Assert.Equal("The old quarry: Opens in chapter 2.", GatherPresenter.TagDescription(closed));
        Assert.Equal("The forest: Timber, 5 of 12 left today", GatherPresenter.TagDescription(open));
    }
}
