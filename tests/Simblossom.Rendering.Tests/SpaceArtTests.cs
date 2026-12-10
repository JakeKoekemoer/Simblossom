using Simblossom.Contracts;
using Simblossom.Rendering;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests;

/// <summary>32.5: the code-drawn ground and cliff parse cleanly (no unknown elements, no errors) and follow the cliff's own numbers.</summary>
public class SpaceArtTests
{
    private static PlaySpace Space(string ground, CliffArc? cliff)
    {
        var layout = new FarmLayout(960, 560, [0.65f, 1f], new Dictionary<string, FieldLayout>(), [], new Dictionary<string, BuildingLayout>(), [], [], 8, new Pt(480, 480), new Pt(0, 0), new Pt(0, 0));
        return new PlaySpace(ground, ground, layout, [], cliff, ground);
    }

    private static readonly CliffArc Cliff = new(480, 360, 456, 250, 70, 180, 360);

    [Theory]
    [InlineData("forest")]
    [InlineData("quarry")]
    [InlineData("iron_mine")]
    public void TheGround_Parses_WithNothingUnknown(string ground)
    {
        var doc = SvgParser.Parse(SpaceArt.GroundSvg(Space(ground, null)), out var report);
        Assert.True(report.IsClean, string.Join(", ", report.UnknownElements.Keys.Concat(report.UnknownAttributes.Keys).Concat(report.Errors)));
        Assert.NotEmpty(DrawListCompiler.Compile(doc).Ops);
    }

    [Theory]
    [InlineData("quarry")]
    [InlineData("iron_mine")]
    public void TheCliff_Parses_WithNothingUnknown(string ground)
    {
        var doc = SvgParser.Parse(SpaceArt.CliffSvg(Space(ground, Cliff)), out var report);
        Assert.True(report.IsClean, string.Join(", ", report.UnknownElements.Keys.Concat(report.UnknownAttributes.Keys).Concat(report.Errors)));
        Assert.NotEmpty(DrawListCompiler.Compile(doc).Ops);
    }

    [Fact]
    public void TheGround_IsTheSameEveryTime() =>
        Assert.Equal(SpaceArt.GroundSvg(Space("forest", null)), SpaceArt.GroundSvg(Space("forest", null)));

    [Fact]
    public void TheGround_DiffersBetweenPlaces() =>
        Assert.NotEqual(SpaceArt.GroundSvg(Space("quarry", null)), SpaceArt.GroundSvg(Space("iron_mine", null)));

    [Fact]
    public void ASpaceWithoutACliff_CannotDrawOne() =>
        Assert.Throws<ArgumentException>(() => SpaceArt.CliffSvg(Space("forest", null)));

    [Fact]
    public void TheCliffFace_IsDrawnFromTheSamePointsAsTheBlockers()
    {
        string svg = SpaceArt.CliffSvg(Space("quarry", Cliff));
        var outline = Cliff.Outline(36);
        // The face path starts at the band's first outline point, exactly where the walking blockers start.
        Assert.Contains($"M{outline[0].X:0.##} {outline[0].Y:0.##}", svg, StringComparison.Ordinal);
        Assert.Equal(37, Cliff.Blockers("c", 36).Count);
    }

    [Fact]
    public void ThePalettesAreDistinct()
    {
        var all = new[] { "forest", "quarry", "iron_mine" }.Select(SpaceArt.BackgroundOf).Distinct();
        Assert.Equal(3, all.Count());
    }
}
