using Microsoft.Maui.Graphics;
using Simblossom.Contracts;

namespace Simblossom.Rendering.Tests;

public class EdgeTreesTests
{
    private const float Width = 2280, Height = 700;
    private static readonly EdgeLayout Edge = new(24, 60, 220);

    private static List<EdgeTree> In(float x, float y, float w, float h) => EdgeTrees.Around(Width, Height, Edge, new RectF(x, y, w, h));

    private static List<EdgeTree> Everything() => In(-400, -400, Width + 800, Height + 800);

    [Fact]
    public void NoTreeStandsWhereTheFarmerCanWalk() =>
        Assert.DoesNotContain(Everything(), t => t.X > Edge.Inset && t.X < Width - Edge.Inset && t.Y > Edge.Inset && t.Y < Height - Edge.Inset);

    [Theory]
    [InlineData(-160, 100, 150, 500)]  // past the left edge
    [InlineData(Width + 10, 100, 150, 500)]
    [InlineData(500, -160, 900, 150)]
    [InlineData(500, Height + 10, 900, 150)]
    public void EverySide_HasTreesPastTheEdge(float x, float y, float w, float h) => Assert.NotEmpty(In(x, y, w, h));

    [Fact]
    public void TheSameView_AlwaysGivesTheSameTrees() => Assert.Equal(In(-200, -200, 900, 600), In(-200, -200, 900, 600));

    [Fact]
    public void ATreeStaysPut_WhenTheViewMoves()
    {
        var first = In(-200, -200, 900, 600);
        var shifted = In(-170, -190, 900, 600);
        var common = new RectF(-100, -150, 500, 300);

        Assert.Equal(first.Where(t => common.Contains(t.X, t.Y)), shifted.Where(t => common.Contains(t.X, t.Y)));
    }

    [Fact]
    public void TheMiddleOfTheFarm_HasNoTrees() => Assert.Empty(In(900, 250, 400, 200));

    [Fact]
    public void OnlyTheBottomTreesAreInFrontOfTheFarm() => Assert.All(Everything(), t => Assert.Equal(t.Y > Height - Edge.Inset, t.InFront));

    [Fact]
    public void TallTreesAlongTheBottom_NeverHideAFarmerStandingAtTheEdge()
    {
        // A tree reaches about 155 units up from its foot; the farmer's feet stop at Height - Inset.
        Assert.All(Everything().Where(t => t.InFront && t.Asset != EdgeTrees.Bush), t => Assert.True(t.Y - 155 * t.Scale >= Height - Edge.Inset - 20, $"{t}"));
    }

    [Fact]
    public void TheyComeInDrawingOrder_BackToFront()
    {
        var trees = Everything();

        Assert.Equal(trees.OrderBy(t => t.Y).Select(t => t.Y), trees.Select(t => t.Y));
    }
}
