using System.Numerics;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Svg;

public class SvgPathParserTests
{
    private static void AssertPoint(float x, float y, Vector2 actual, float tolerance = 0.001f)
    {
        Assert.True(MathF.Abs(actual.X - x) <= tolerance && MathF.Abs(actual.Y - y) <= tolerance,
            $"Expected ({x}, {y}) but was ({actual.X}, {actual.Y})");
    }

    [Fact]
    public void MoveAndLine_Absolute_GivesTwoSegments()
    {
        var segs = SvgPathParser.Parse("M10 20 L30 40");

        Assert.Equal(2, segs.Count);
        Assert.Equal(PathSegmentKind.MoveTo, segs[0].Kind);
        AssertPoint(10, 20, segs[0].P1);
        Assert.Equal(PathSegmentKind.LineTo, segs[1].Kind);
        AssertPoint(30, 40, segs[1].P1);
    }

    [Fact]
    public void RelativeCommands_AreMadeAbsolute()
    {
        var segs = SvgPathParser.Parse("M10 10 l5 5 m10 0 l0 -5");

        AssertPoint(15, 15, segs[1].P1);
        Assert.Equal(PathSegmentKind.MoveTo, segs[2].Kind);
        AssertPoint(25, 15, segs[2].P1);
        AssertPoint(25, 10, segs[3].P1);
    }

    [Fact]
    public void ImplicitRepeat_AfterMove_IsLineTo()
    {
        var segs = SvgPathParser.Parse("M0 0 10 0 10 10");

        Assert.Equal(3, segs.Count);
        Assert.Equal(PathSegmentKind.LineTo, segs[1].Kind);
        Assert.Equal(PathSegmentKind.LineTo, segs[2].Kind);
        AssertPoint(10, 10, segs[2].P1);
    }

    [Fact]
    public void ImplicitRepeat_AfterRelativeMove_IsRelativeLineTo()
    {
        var segs = SvgPathParser.Parse("m5 5 10 0 0 10");

        AssertPoint(5, 5, segs[0].P1);
        AssertPoint(15, 5, segs[1].P1);
        AssertPoint(15, 15, segs[2].P1);
    }

    [Fact]
    public void ImplicitRepeat_OfCurves_ReusesTheCommand()
    {
        var segs = SvgPathParser.Parse("M0 0 Q1 1 2 0 3 -1 4 0");

        Assert.Equal(3, segs.Count);
        Assert.Equal(PathSegmentKind.QuadTo, segs[2].Kind);
        AssertPoint(3, -1, segs[2].P1);
        AssertPoint(4, 0, segs[2].P2);
    }

    [Fact]
    public void HorizontalAndVertical_KeepTheOtherCoordinate()
    {
        var segs = SvgPathParser.Parse("M5 7 H20 V30 h-5 v-10");

        AssertPoint(20, 7, segs[1].P1);
        AssertPoint(20, 30, segs[2].P1);
        AssertPoint(15, 30, segs[3].P1);
        AssertPoint(15, 20, segs[4].P1);
    }

    [Fact]
    public void Quadratic_AbsoluteAndRelative()
    {
        var segs = SvgPathParser.Parse("M0 0 Q10 10 20 0 q5 -5 10 0");

        Assert.Equal(PathSegmentKind.QuadTo, segs[1].Kind);
        AssertPoint(10, 10, segs[1].P1);
        AssertPoint(20, 0, segs[1].P2);
        AssertPoint(25, -5, segs[2].P1);
        AssertPoint(30, 0, segs[2].P2);
    }

    [Fact]
    public void Cubic_AbsoluteAndRelative()
    {
        var segs = SvgPathParser.Parse("M0 0 C1 2 3 4 5 6 c1 1 2 2 3 3");

        Assert.Equal(PathSegmentKind.CubicTo, segs[1].Kind);
        AssertPoint(1, 2, segs[1].P1);
        AssertPoint(3, 4, segs[1].P2);
        AssertPoint(5, 6, segs[1].P3);
        AssertPoint(6, 7, segs[2].P1);
        AssertPoint(7, 8, segs[2].P2);
        AssertPoint(8, 9, segs[2].P3);
    }

    [Fact]
    public void SmoothCubic_ReflectsThePreviousControlPoint()
    {
        var segs = SvgPathParser.Parse("M0 0 C0 10 10 10 10 0 S20 -10 20 0");

        Assert.Equal(PathSegmentKind.CubicTo, segs[2].Kind);
        AssertPoint(10, -10, segs[2].P1);
        AssertPoint(20, -10, segs[2].P2);
        AssertPoint(20, 0, segs[2].P3);
    }

    [Fact]
    public void SmoothQuadratic_ReflectsThePreviousControlPoint()
    {
        var segs = SvgPathParser.Parse("M0 0 Q5 10 10 0 T20 0");

        Assert.Equal(PathSegmentKind.QuadTo, segs[2].Kind);
        AssertPoint(15, -10, segs[2].P1);
        AssertPoint(20, 0, segs[2].P2);
    }

    [Fact]
    public void Close_ReturnsToTheSubpathStart()
    {
        var segs = SvgPathParser.Parse("M10 10 L20 10 L20 20 Z l5 0");

        Assert.Equal(PathSegmentKind.Close, segs[3].Kind);
        // After Z the current point is the sub-path start, so the relative line starts from (10, 10).
        AssertPoint(15, 10, segs[4].P1);
    }

    [Fact]
    public void Numbers_WithoutSeparators_AreSplitCorrectly()
    {
        // "-" starts a new number, and so does a second "." in the same token.
        var segs = SvgPathParser.Parse("M1.5-2.5L.5.25-3-4");

        AssertPoint(1.5f, -2.5f, segs[0].P1);
        AssertPoint(0.5f, 0.25f, segs[1].P1);
        AssertPoint(-3, -4, segs[2].P1);
    }

    [Fact]
    public void Numbers_WithExponentsAndCommas()
    {
        var segs = SvgPathParser.Parse("M1e1,2E-1 L-1.5e+1 , 3");

        AssertPoint(10, 0.2f, segs[0].P1);
        AssertPoint(-15, 3, segs[1].P1);
    }

    [Fact]
    public void Arc_CompactFlags_AreReadAsSingleDigits()
    {
        // "015 5" is large-arc 0, sweep 1, then x = 5, y = 5.
        var compact = SvgPathParser.Parse("M0 0 a5 5 0 015 5");
        var spaced = SvgPathParser.Parse("M0 0 a5 5 0 0 1 5 5");

        Assert.Equal(spaced.Count, compact.Count);
        for (int i = 0; i < spaced.Count; i++)
        {
            Assert.Equal(spaced[i].Kind, compact[i].Kind);
            AssertPoint(spaced[i].P3.X, spaced[i].P3.Y, compact[i].P3);
        }
        AssertPoint(5, 5, compact[^1].P3);
    }

    [Fact]
    public void Arc_CompactFlags_WithNoSpaceAtAll()
    {
        var segs = SvgPathParser.Parse("M0 0a5 5 0 1010 0");

        // large-arc 1, sweep 0, end (10, 0)
        AssertPoint(10, 0, segs[^1].P3);
    }

    [Fact]
    public void Arc_BecomesCubics_ThatStayOnTheCircle()
    {
        // Half circle of radius 10 from (0,0) to (20,0), centre (10,0).
        var segs = SvgPathParser.Parse("M0 0 A10 10 0 0 1 20 0");

        Assert.All(segs.Skip(1), s => Assert.Equal(PathSegmentKind.CubicTo, s.Kind));
        AssertPoint(20, 0, segs[^1].P3);

        var centre = new Vector2(10, 0);
        var start = segs[0].P1;
        foreach (var s in segs.Skip(1))
        {
            for (float t = 0; t <= 1.0001f; t += 0.125f)
            {
                var p = CubicPoint(start, s.P1, s.P2, s.P3, t);
                Assert.InRange(Vector2.Distance(p, centre), 9.98f, 10.02f);
            }
            start = s.P3;
        }
    }

    [Fact]
    public void Arc_SweepFlag_ChoosesTheSide()
    {
        // In SVG's y-down space, sweep = 1 goes clockwise on screen: from (0,0) to (20,0) it passes over the top (y = -10).
        var sweep1 = SvgPathParser.Parse("M0 0 A10 10 0 0 1 20 0");
        var sweep0 = SvgPathParser.Parse("M0 0 A10 10 0 0 0 20 0");

        var mid1 = Midpoint(sweep1);
        var mid0 = Midpoint(sweep0);
        AssertPoint(10, -10, mid1, 0.05f);
        AssertPoint(10, 10, mid0, 0.05f);
    }

    [Fact]
    public void Arc_QuarterCircle_EndsExactlyOnTheEndPoint()
    {
        var segs = SvgPathParser.Parse("M10 0 A10 10 0 0 1 0 10");

        Assert.Equal(2, segs.Count);
        AssertPoint(0, 10, segs[1].P3);
    }

    [Fact]
    public void Arc_RadiiTooSmall_AreScaledUp()
    {
        // Radius 1 cannot span 20 units; SVG scales the radii up so the arc is a half circle of radius 10.
        var segs = SvgPathParser.Parse("M0 0 A1 1 0 0 1 20 0");

        AssertPoint(20, 0, segs[^1].P3);
        AssertPoint(10, -10, Midpoint(segs), 0.05f);
    }

    [Fact]
    public void Arc_ZeroRadius_IsAStraightLine()
    {
        var segs = SvgPathParser.Parse("M0 0 A0 5 0 0 1 20 0");

        Assert.Equal(PathSegmentKind.LineTo, segs[1].Kind);
        AssertPoint(20, 0, segs[1].P1);
    }

    [Fact]
    public void Arc_RotatedEllipse_EndsOnTheEndPoint()
    {
        var segs = SvgPathParser.Parse("M0 0 A20 10 30 1 1 15 8");

        AssertPoint(15, 8, segs[^1].P3);
    }

    [Fact]
    public void UnknownCommand_Throws()
    {
        Assert.Throws<FormatException>(() => SvgPathParser.Parse("M0 0 X5 5"));
    }

    [Fact]
    public void PathNotStartingWithMove_Throws()
    {
        Assert.Throws<FormatException>(() => SvgPathParser.Parse("L5 5"));
    }

    [Fact]
    public void EmptyPath_GivesNoSegments()
    {
        Assert.Empty(SvgPathParser.Parse("   "));
    }

    private static Vector2 CubicPoint(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1 - t;
        return u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3;
    }

    /// <summary>The point half-way along a path made of a move followed by equal-angle cubics.</summary>
    private static Vector2 Midpoint(IReadOnlyList<PathSegment> segs)
    {
        int curves = segs.Count - 1;
        if (curves % 2 == 0) return segs[curves / 2].P3;
        int mid = curves / 2 + 1;
        var start = mid == 1 ? segs[0].P1 : segs[mid - 1].P3;
        return CubicPoint(start, segs[mid].P1, segs[mid].P2, segs[mid].P3, 0.5f);
    }
}
