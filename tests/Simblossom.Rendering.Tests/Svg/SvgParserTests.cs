using System.Numerics;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Svg;

public class SvgParserTests
{
    private const string Ns = "xmlns=\"http://www.w3.org/2000/svg\"";

    private static SvgDocument Parse(string body, out SvgParseReport report, string rootAttributes = "viewBox=\"0 0 100 50\"") =>
        SvgParser.Parse($"<svg {Ns} {rootAttributes}>{body}</svg>", out report);

    private static T Single<T>(SvgDocument doc) where T : SvgNode => Assert.IsType<T>(Assert.Single(doc.Root.Children));

    [Fact]
    public void ViewBox_IsRead_IncludingNegativeOrigins()
    {
        var doc = Parse("", out _, "viewBox=\"-48 -130 96 156\" width=\"96\" height=\"156\"");

        Assert.Equal(new SvgViewBox(-48, -130, 96, 156), doc.ViewBox);
    }

    [Fact]
    public void ViewBox_Missing_FallsBackToWidthAndHeight()
    {
        var doc = Parse("", out _, "width=\"64\" height=\"32\"");

        Assert.Equal(new SvgViewBox(0, 0, 64, 32), doc.ViewBox);
    }

    [Fact]
    public void Path_IsReadWithItsStyle()
    {
        var doc = Parse("<path d=\"M0 0 L10 0\" fill=\"none\" stroke=\"#5A4334\" stroke-width=\"1.6\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>", out var report);

        var shape = Single<SvgShape>(doc);
        Assert.True(report.IsClean, report.ToString());
        Assert.Equal(SvgShapeKind.Path, shape.Kind);
        Assert.Equal(2, shape.Segments.Count);
        Assert.Equal(SvgPaint.None, shape.Style.Fill);
        Assert.Equal(SvgPaint.Solid(new SvgColor(0x5A, 0x43, 0x34)), shape.Style.Stroke);
        Assert.Equal(1.6f, shape.Style.StrokeWidth);
        Assert.Equal(SvgLineJoin.Round, shape.Style.LineJoin);
        Assert.Equal(SvgLineCap.Round, shape.Style.LineCap);
    }

    [Fact]
    public void Defaults_AreBlackFillNoStroke()
    {
        var shape = Single<SvgShape>(Parse("<circle cx=\"5\" cy=\"6\" r=\"2\"/>", out _));

        Assert.Equal(SvgPaint.Solid(SvgColor.Black), shape.Style.Fill);
        Assert.Equal(SvgPaint.None, shape.Style.Stroke);
        Assert.Equal(1f, shape.Style.StrokeWidth);
        Assert.Equal(SvgLineJoin.Miter, shape.Style.LineJoin);
        Assert.Equal(SvgLineCap.Butt, shape.Style.LineCap);
    }

    [Fact]
    public void Circle_BecomesAnEllipseWithEqualRadii()
    {
        var shape = Single<SvgShape>(Parse("<circle cx=\"5\" cy=\"6\" r=\"2.5\" fill=\"#fff\"/>", out _));

        Assert.Equal(SvgShapeKind.Ellipse, shape.Kind);
        Assert.Equal((5f, 6f, 2.5f, 2.5f), (shape.Cx, shape.Cy, shape.Rx, shape.Ry));
        Assert.Equal(SvgPaint.Solid(new SvgColor(255, 255, 255)), shape.Style.Fill);
    }

    [Fact]
    public void Ellipse_AndRect_AreRead()
    {
        var doc = Parse("<ellipse cx=\"1\" cy=\"2\" rx=\"3\" ry=\"4\"/><rect x=\"1\" y=\"2\" width=\"30\" height=\"20\" rx=\"4\"/>", out var report);

        Assert.True(report.IsClean, report.ToString());
        var ellipse = Assert.IsType<SvgShape>(doc.Root.Children[0]);
        var rect = Assert.IsType<SvgShape>(doc.Root.Children[1]);
        Assert.Equal((1f, 2f, 3f, 4f), (ellipse.Cx, ellipse.Cy, ellipse.Rx, ellipse.Ry));
        Assert.Equal(SvgShapeKind.Rect, rect.Kind);
        Assert.Equal((1f, 2f, 30f, 20f), (rect.X, rect.Y, rect.Width, rect.Height));
        Assert.Equal((4f, 4f), (rect.Rx, rect.Ry)); // ry defaults to rx
    }

    [Fact]
    public void ZeroSizedShapes_AreDropped()
    {
        var doc = Parse("<circle cx=\"1\" cy=\"1\" r=\"0\"/><rect width=\"0\" height=\"5\"/><path d=\"\"/>", out var report);

        Assert.Empty(doc.Root.Children);
        Assert.True(report.IsClean, report.ToString());
    }

    [Fact]
    public void Opacities_AreReadAndClamped()
    {
        var shape = Single<SvgShape>(Parse("<circle r=\"1\" opacity=\"0.5\" fill-opacity=\"0.25\" stroke-opacity=\"3\"/>", out _));

        Assert.Equal(0.5f, shape.Opacity);
        Assert.Equal(0.25f, shape.Style.FillOpacity);
        Assert.Equal(1f, shape.Style.StrokeOpacity);
    }

    [Fact]
    public void Group_CarriesTransformAndOpacity_AndChildrenInheritStyle()
    {
        var doc = Parse("<g transform=\"translate(10 20)\" opacity=\"0.4\" fill=\"#ff0000\"><circle r=\"1\"/></g>", out var report);

        var group = Single<SvgGroup>(doc);
        var child = Assert.IsType<SvgShape>(Assert.Single(group.Children));
        Assert.True(report.IsClean, report.ToString());
        Assert.Equal(0.4f, group.Opacity);
        Assert.Equal(new Vector2(10, 20), Vector2.Transform(Vector2.Zero, group.Transform));
        Assert.Equal(SvgPaint.Solid(new SvgColor(255, 0, 0)), child.Style.Fill);
    }

    [Theory]
    [InlineData("translate(5)", 1, 1, 6, 1)]
    [InlineData("translate(5 -2)", 1, 1, 6, -1)]
    [InlineData("translate(5,-2)", 1, 1, 6, -1)]
    [InlineData("scale(2)", 3, 4, 6, 8)]
    [InlineData("scale(2 -1)", 3, 4, 6, -4)]
    [InlineData("rotate(90)", 1, 0, 0, 1)]
    [InlineData("rotate(90 10 10)", 10, 0, 20, 10)]
    [InlineData("matrix(1 0 0 1 7 8)", 1, 1, 8, 9)]
    public void Transform_SingleItems(string text, float x, float y, float ex, float ey)
    {
        var p = Vector2.Transform(new Vector2(x, y), SvgParser.ParseTransform(text));

        Assert.Equal(ex, p.X, 3);
        Assert.Equal(ey, p.Y, 3);
    }

    [Fact]
    public void Transform_List_AppliesTheRightmostItemFirst()
    {
        // translate(10 0) scale(2): the point is scaled first, then moved.
        var p = Vector2.Transform(new Vector2(1, 1), SvgParser.ParseTransform("translate(10 0) scale(2)"));

        Assert.Equal(12f, p.X, 3);
        Assert.Equal(2f, p.Y, 3);
    }

    [Fact]
    public void Transform_LogoLetterChain_FlipsAndScales()
    {
        // The logo's letters use: translate(a b) rotate(r) translate(c 0) scale(s -s).
        var m = SvgParser.ParseTransform("translate(100 50) rotate(0) translate(-10 0) scale(0.5 -0.5)");
        var p = Vector2.Transform(new Vector2(20, 40), m);

        Assert.Equal(100f, p.X, 3); // 20*0.5 - 10 + 100
        Assert.Equal(30f, p.Y, 3);  // 40*-0.5 + 50
    }

    [Fact]
    public void Transform_Unsupported_IsReported()
    {
        var report = new SvgParseReport();

        var m = SvgParser.ParseTransform("perspective(4)", report);

        Assert.Equal(Matrix3x2.Identity, m);
        Assert.Single(report.Errors);
    }

    [Fact]
    public void RadialGradient_DefaultsToObjectBoundingBoxAndCentre()
    {
        var doc = Parse("<defs><radialGradient id=\"g\"><stop offset=\"0\" stop-color=\"#ffffff\" stop-opacity=\"0.6\"/><stop offset=\"1\" stop-color=\"#000000\"/></radialGradient></defs><circle r=\"5\" fill=\"url(#g)\"/>", out var report);

        Assert.True(report.IsClean, report.ToString());
        var g = doc.Gradients["g"];
        Assert.True(g.IsRadial);
        Assert.True(g.ObjectBoundingBox);
        Assert.Equal((0.5f, 0.5f, 0.5f), (g.Cx, g.Cy, g.R));
        Assert.Equal(2, g.Stops.Count);
        Assert.Equal(new SvgGradientStop(0, new SvgColor(255, 255, 255), 0.6f), g.Stops[0]);
        Assert.Equal(SvgPaint.Reference("g"), Single<SvgShape>(doc).Style.Fill);
    }

    [Fact]
    public void RadialGradient_ExplicitValues()
    {
        var doc = Parse("<defs><radialGradient id=\"sky\" cx=\"0.5\" cy=\"0.32\" r=\"0.8\"><stop offset=\"0\" stop-color=\"#FFF4D2\"/></radialGradient></defs>", out _);

        var g = doc.Gradients["sky"];
        Assert.Equal((0.5f, 0.32f, 0.8f), (g.Cx, g.Cy, g.R));
    }

    [Fact]
    public void LinearGradient_IsRead_AndPercentagesWork()
    {
        var doc = Parse("<defs><linearGradient id=\"l\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"100%\"><stop offset=\"0\" stop-color=\"#5F8A50\"/><stop offset=\"55%\" stop-color=\"#86A86C\"/></linearGradient></defs>", out var report);

        Assert.True(report.IsClean, report.ToString());
        var g = doc.Gradients["l"];
        Assert.False(g.IsRadial);
        Assert.Equal((0f, 0f, 0f, 1f), (g.X1, g.Y1, g.X2, g.Y2));
        Assert.Equal(0.55f, g.Stops[1].Offset, 3);
    }

    [Fact]
    public void Gradient_UserSpaceUnits_AreRecognised()
    {
        var doc = Parse("<defs><linearGradient id=\"l\" gradientUnits=\"userSpaceOnUse\" x1=\"0\" y1=\"0\" x2=\"10\" y2=\"0\"><stop offset=\"0\" stop-color=\"#000\"/></linearGradient></defs>", out _);

        Assert.False(doc.Gradients["l"].ObjectBoundingBox);
    }

    [Fact]
    public void Pattern_FallsBackToItsFirstChildsFill()
    {
        var doc = Parse("<defs><pattern id=\"dots\" width=\"36\" height=\"36\" patternUnits=\"userSpaceOnUse\"><circle cx=\"18\" cy=\"18\" r=\"2.4\" fill=\"#D9B25E\" opacity=\"0.35\"/></pattern></defs><rect width=\"10\" height=\"10\" fill=\"url(#dots)\"/>", out var report);

        Assert.True(report.IsClean, report.ToString());
        var pattern = doc.Patterns["dots"];
        Assert.Equal(SvgPaint.Solid(new SvgColor(0xD9, 0xB2, 0x5E)), pattern.Fallback);
        Assert.Equal(0.35f, pattern.FallbackOpacity);
        Assert.Single(doc.Root.Children); // the pattern's own circle is not drawn
    }

    [Fact]
    public void DashArray_IsRead_AndOddListsRepeat()
    {
        var even = Single<SvgShape>(Parse("<path d=\"M0 0L5 5\" stroke=\"#000\" stroke-dasharray=\"10 22\"/>", out _));
        var odd = Single<SvgShape>(Parse("<path d=\"M0 0L5 5\" stroke=\"#000\" stroke-dasharray=\"3\"/>", out _));

        Assert.Equal([10f, 22f], even.Style.DashArray!);
        Assert.Equal([3f, 3f], odd.Style.DashArray!);
    }

    [Fact]
    public void PaintOrderStroke_IsRead()
    {
        var shape = Single<SvgShape>(Parse("<path d=\"M0 0L5 5\" paint-order=\"stroke\"/>", out _));

        Assert.True(shape.Style.StrokeFirst);
    }

    [Fact]
    public void UnknownElement_IsSkippedAndCounted()
    {
        var doc = Parse("<text x=\"1\" y=\"2\">hi</text><circle r=\"1\"/><filter id=\"f\"/>", out var report);

        Assert.Single(doc.Root.Children);
        Assert.False(report.IsClean);
        Assert.Equal(1, report.UnknownElements["text"]);
        Assert.Equal(1, report.UnknownElements["filter"]);
    }

    [Fact]
    public void UnknownAttribute_IsCounted()
    {
        Parse("<circle r=\"1\" filter=\"url(#f)\" mask=\"url(#m)\"/>", out var report);

        Assert.Equal(1, report.UnknownAttributes["circle@filter"]);
        Assert.Equal(1, report.UnknownAttributes["circle@mask"]);
    }

    [Fact]
    public void BadPathData_IsReportedAndTheShapeDropped()
    {
        var doc = Parse("<path d=\"M0 0 X1 1\"/>", out var report);

        Assert.Empty(doc.Root.Children);
        Assert.Single(report.Errors);
    }

    [Fact]
    public void UnknownColour_IsReported()
    {
        Parse("<circle r=\"1\" fill=\"chartreuse\"/>", out var report);

        Assert.Single(report.Errors);
    }

    [Theory]
    [InlineData("#abc", 0xAA, 0xBB, 0xCC)]
    [InlineData("#5A4334", 0x5A, 0x43, 0x34)]
    [InlineData("rgb(1, 2, 3)", 1, 2, 3)]
    [InlineData("white", 255, 255, 255)]
    public void Colours_AreParsed(string text, int r, int g, int b)
    {
        Assert.True(SvgParser.TryParseColor(text, out var c));
        Assert.Equal(new SvgColor((byte)r, (byte)g, (byte)b), c);
    }

    [Fact]
    public void NotXml_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => SvgParser.Parse("<svg><path"));
    }

    [Fact]
    public void WrongRoot_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => SvgParser.Parse("<html/>"));
    }
}
