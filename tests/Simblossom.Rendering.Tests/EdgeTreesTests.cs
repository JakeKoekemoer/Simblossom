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
    public void AnUnbrokenRowOfBushes_CoversTheTopEdge()
    {
        // The map art's own trees are cut flat at y = 0, and a tree's trunk is too narrow to hide that.
        var xs = Everything().Where(t => t.Asset == EdgeTrees.Bush && t.Y > 0 && t.Y <= Edge.Inset).Select(t => t.X).Order().ToList();

        Assert.True(xs[0] <= 20 && xs[^1] >= Width - 20, $"{xs[0]}..{xs[^1]}");
        Assert.All(xs.Zip(xs.Skip(1)), pair => Assert.True(pair.Second - pair.First <= 40, $"gap at {pair.First}"));
    }

    private static readonly EdgeLayout Deep = new(24, 60, 220, 36, 340);

    private static List<EdgeTree> DeepSouth() => EdgeTrees.Around(Width, Height, Deep, new RectF(-400, -400, Width + 800, Height + 900));

    /// <summary>How far each picture reaches above the place it stands, from the art's viewBox.</summary>
    private static float ArtHeight(string asset) => asset == "props/oak" ? 153f : asset == "props/pine" ? 124.6f : 33.1f;

    [Fact]
    public void NothingBelowTheFarm_ReachesAboveWhereTheFarmerStops() =>
        Assert.All(DeepSouth().Where(t => t.Y > Height), t => Assert.True(t.Y - ArtHeight(t.Asset) * t.Scale >= Height - Deep.SouthStop, $"{t}"));

    [Fact]
    public void TheSouthernBorder_IsDeeperThanTheOtherSides()
    {
        var trees = DeepSouth();

        Assert.Contains(trees, t => t.Y > Height + 280 && t.Asset != EdgeTrees.Bush);
        Assert.DoesNotContain(trees, t => t.Y > Height + Deep.SouthReach);
        Assert.DoesNotContain(trees, t => t.Y < -Deep.Depth - 20 || t.X < -Deep.Depth - 20 || t.X > Width + Deep.Depth + 20);
    }

    [Fact]
    public void TheyComeInDrawingOrder_BackToFront()
    {
        var trees = Everything();

        Assert.Equal(trees.OrderBy(t => t.Y).Select(t => t.Y), trees.Select(t => t.Y));
    }
}
