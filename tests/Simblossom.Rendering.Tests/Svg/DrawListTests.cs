using System.Numerics;
using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Svg;

public class DrawListTests
{
    private const string Ns = "xmlns=\"http://www.w3.org/2000/svg\"";

    private static DrawList Compile(string body, string viewBox = "0 0 100 100") =>
        DrawListCompiler.Compile(SvgParser.Parse($"<svg {Ns} viewBox=\"{viewBox}\">{body}</svg>"));

    private static RecordingCanvas Paint(DrawList list, Matrix3x2? transform = null)
    {
        var canvas = new RecordingCanvas();
        SvgPainter.Draw(canvas, list, transform ?? Matrix3x2.Identity);
        return canvas;
    }

    private static void AssertColor(Color expected, Color? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Red, actual!.Red, 2);
        Assert.Equal(expected.Green, actual.Green, 2);
        Assert.Equal(expected.Blue, actual.Blue, 2);
        Assert.Equal(expected.Alpha, actual.Alpha, 2);
    }

    [Fact]
    public void Ops_KeepDocumentOrder()
    {
        var list = Compile("<circle cx=\"1\" cy=\"1\" r=\"1\" fill=\"#ff0000\"/><rect width=\"4\" height=\"4\" fill=\"#00ff00\"/><path d=\"M0 0L5 5L0 5Z\" fill=\"#0000ff\"/>");

        Assert.Equal([DrawOpKind.Ellipse, DrawOpKind.Rect, DrawOpKind.Path], list.Ops.Select(o => o.Kind));
        Assert.Equal(["FillEllipse", "FillRectangle", "FillPath"], Paint(list).Names);
    }

    [Fact]
    public void FillThenStroke_ByDefault()
    {
        var canvas = Paint(Compile("<circle cx=\"5\" cy=\"5\" r=\"2\" fill=\"#ff0000\" stroke=\"#5A4334\" stroke-width=\"1.6\"/>"));

        Assert.Equal(["FillEllipse", "DrawEllipse"], canvas.Names);
        AssertColor(Color.FromArgb("#FF0000"), canvas.Calls[0].Color);
        AssertColor(Color.FromArgb("#5A4334"), canvas.Calls[1].Color);
        Assert.Equal(1.6f, canvas.Calls[1].StrokeSize, 3);
        Assert.Equal("3,3,4,4", canvas.Calls[0].Detail);
    }

    [Fact]
    public void PaintOrderStroke_DrawsTheStrokeFirst()
    {
        var canvas = Paint(Compile("<path d=\"M0 0L5 5L0 5Z\" fill=\"#ff0000\" stroke=\"#000000\" paint-order=\"stroke\"/>"));

        Assert.Equal(["DrawPath", "FillPath"], canvas.Names);
    }

    [Fact]
    public void NoFill_NoStroke_DrawsNothing_AndIsLeftOutOfTheList()
    {
        var list = Compile("<circle r=\"3\" fill=\"none\"/>");

        Assert.Empty(list.Ops);
    }

    [Fact]
    public void StrokeJoinCapAndDash_ReachTheCanvas()
    {
        var canvas = Paint(Compile("<path d=\"M0 0L10 0\" fill=\"none\" stroke=\"#000\" stroke-width=\"2\" stroke-linejoin=\"round\" stroke-linecap=\"round\" stroke-dasharray=\"10 22\"/>"));

        var call = Assert.Single(canvas.Calls);
        Assert.Equal(LineJoin.Round, call.Join);
        Assert.Equal(LineCap.Round, call.Cap);
        // MAUI Graphics measures dashes in stroke widths, so 10 22 at width 2 is sent as 5 11.
        Assert.Equal([5f, 11f], call.Dash!);
    }

    [Fact]
    public void Dash_IsClearedForTheNextSolidStroke()
    {
        var canvas = Paint(Compile("<path d=\"M0 0L10 0\" fill=\"none\" stroke=\"#000\" stroke-dasharray=\"3 3\"/><path d=\"M0 5L10 5\" fill=\"none\" stroke=\"#000\"/>"));

        Assert.NotNull(canvas.Calls[0].Dash);
        Assert.Null(canvas.Calls[1].Dash);
    }

    [Fact]
    public void Opacity_MultipliesDownTheTree_IntoTheColours()
    {
        var canvas = Paint(Compile("<g opacity=\"0.5\"><circle r=\"3\" fill=\"#ffffff\" fill-opacity=\"0.5\" opacity=\"0.8\" stroke=\"#000000\" stroke-opacity=\"0.25\"/></g>"));

        Assert.Equal(0.5f * 0.5f * 0.8f, canvas.Calls[0].Color!.Alpha, 3);
        Assert.Equal(0.5f * 0.25f * 0.8f, canvas.Calls[1].Color!.Alpha, 3);
    }

    [Fact]
    public void GroupTranslate_IsBakedIntoTheGeometry()
    {
        var list = Compile("<g transform=\"translate(10 20)\"><circle cx=\"1\" cy=\"2\" r=\"3\" fill=\"#000\"/></g>");

        var op = Assert.Single(list.Ops);
        Assert.Equal(DrawOpKind.Ellipse, op.Kind);
        Assert.Equal(new RectF(8, 19, 6, 6), op.Rect);
    }

    [Fact]
    public void NestedTransforms_ComposeInnerFirst()
    {
        var list = Compile("<g transform=\"translate(100 0)\"><g transform=\"scale(2)\"><path d=\"M1 1L2 1\" stroke=\"#000\" fill=\"none\" stroke-width=\"1.5\"/></g></g>");

        var op = Assert.Single(list.Ops);
        var first = op.Segments[0].P1;
        Assert.Equal(new Vector2(102, 2), first);
        Assert.Equal(3f, op.StrokeWidth, 3); // scaled with the geometry
    }

    [Fact]
    public void RotatedEllipse_BecomesAPath()
    {
        var list = Compile("<ellipse cx=\"10\" cy=\"10\" rx=\"6\" ry=\"2\" transform=\"rotate(90 10 10)\" fill=\"#000\"/>");

        var op = Assert.Single(list.Ops);
        Assert.Equal(DrawOpKind.Path, op.Kind);
        // Rotated a quarter turn, the ellipse is now 4 wide and 12 tall.
        Assert.Equal(8f, op.Bounds.Left, 1);
        Assert.Equal(12f, op.Bounds.Right, 1);
        Assert.Equal(4f, op.Bounds.Top, 1);
        Assert.Equal(16f, op.Bounds.Bottom, 1);
    }

    [Fact]
    public void RoundedRect_UsesTheCornerRadius()
    {
        var canvas = Paint(Compile("<rect x=\"1\" y=\"2\" width=\"30\" height=\"20\" rx=\"4\" fill=\"#000\"/>"));

        Assert.Equal("FillRoundedRectangle", canvas.Calls[0].Name);
        Assert.Equal("1,2,30,20,4", canvas.Calls[0].Detail);
    }

    [Fact]
    public void RadialGradient_BoundingBoxUnits_UseTheShapesBounds()
    {
        var canvas = Paint(Compile("<defs><radialGradient id=\"g\"><stop offset=\"0\" stop-color=\"#ffffff\" stop-opacity=\"0.5\"/><stop offset=\"1\" stop-color=\"#000000\"/></radialGradient></defs><circle cx=\"50\" cy=\"40\" r=\"10\" fill=\"url(#g)\"/>"));

        var call = Assert.Single(canvas.Calls);
        var paint = Assert.IsType<RadialGradientPaint>(call.Paint);
        Assert.Equal(new RectF(40, 30, 20, 20), call.PaintRect);
        Assert.Equal(0.5, paint.Center.X, 3);
        Assert.Equal(0.5, paint.Center.Y, 3);
        Assert.Equal(0.5, paint.Radius, 3);
        Assert.Equal(2, paint.GradientStops.Length);
        Assert.Equal(0.5f, paint.GradientStops[0].Color.Alpha, 3);
    }

    [Fact]
    public void LinearGradient_TopToBottom()
    {
        var canvas = Paint(Compile("<defs><linearGradient id=\"l\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"#5F8A50\"/><stop offset=\"1\" stop-color=\"#B5D08F\"/></linearGradient></defs><rect width=\"10\" height=\"40\" fill=\"url(#l)\"/>"));

        var paint = Assert.IsType<LinearGradientPaint>(Assert.Single(canvas.Calls).Paint);
        Assert.Equal(new Point(0, 0), paint.StartPoint);
        Assert.Equal(new Point(0, 1), paint.EndPoint);
    }

    [Fact]
    public void GradientOpacity_MultipliesIntoTheStops()
    {
        var canvas = Paint(Compile("<defs><radialGradient id=\"g\"><stop offset=\"0\" stop-color=\"#ffffff\" stop-opacity=\"0.5\"/></radialGradient></defs><circle r=\"10\" fill=\"url(#g)\" opacity=\"0.5\"/>"));

        var paint = Assert.IsType<RadialGradientPaint>(canvas.Calls[0].Paint);
        Assert.Equal(0.25f, paint.GradientStops[0].Color.Alpha, 3);
    }

    [Fact]
    public void GradientFill_DoesNotLeakIntoTheNextSolidFill()
    {
        var canvas = Paint(Compile("<defs><radialGradient id=\"g\"><stop offset=\"0\" stop-color=\"#fff\"/></radialGradient></defs><circle r=\"10\" fill=\"url(#g)\"/><circle r=\"5\" fill=\"#ff0000\"/>"));

        Assert.NotNull(canvas.Calls[0].Paint);
        Assert.Null(canvas.Calls[1].Paint);
        AssertColor(Color.FromArgb("#FF0000"), canvas.Calls[1].Color);
    }

    [Fact]
    public void PatternFill_UsesTheFallbackColourAndOpacity()
    {
        var canvas = Paint(Compile("<defs><pattern id=\"dots\" width=\"36\" height=\"36\" patternUnits=\"userSpaceOnUse\"><circle r=\"2\" fill=\"#D9B25E\" opacity=\"0.35\"/></pattern></defs><rect width=\"10\" height=\"10\" fill=\"url(#dots)\"/>"));

        var call = Assert.Single(canvas.Calls);
        AssertColor(Color.FromArgb("#D9B25E").WithAlpha(0.35f), call.Color);
    }

    [Fact]
    public void MissingPaintReference_DrawsNothingForThatPaint()
    {
        var list = Compile("<circle r=\"3\" fill=\"url(#nope)\"/>");

        Assert.Empty(list.Ops);
    }

    [Fact]
    public void Painter_AppliesTheGivenTransform_AndBalancesSaveAndRestore()
    {
        var m = Matrix3x2.CreateScale(2) * Matrix3x2.CreateTranslation(30, 40);

        var canvas = Paint(Compile("<circle r=\"3\" fill=\"#000\"/><circle r=\"2\" fill=\"#fff\"/>"), m);

        Assert.All(canvas.Calls, c => Assert.Equal(m, c.Transform));
        Assert.Equal(canvas.SaveCount, canvas.RestoreCount);
        Assert.True(canvas.SaveCount >= 1);
    }

    [Fact]
    public void Painter_WithACullBox_SkipsOpsOutsideIt()
    {
        var list = Compile("<circle cx=\"10\" cy=\"10\" r=\"5\" fill=\"#f00\"/><circle cx=\"90\" cy=\"90\" r=\"5\" fill=\"#0f0\"/><circle cx=\"52\" cy=\"10\" r=\"5\" fill=\"#00f\"/>");
        var canvas = new RecordingCanvas();

        SvgPainter.Draw(canvas, list, Matrix3x2.Identity, new RectF(0, 0, 50, 50));

        // The first circle is inside, the second is far away, the third pokes in over the right edge.
        Assert.Equal(2, canvas.Calls.Count);
        AssertColor(Color.FromArgb("#FF0000"), canvas.Calls[0].Color);
        AssertColor(Color.FromArgb("#0000FF"), canvas.Calls[1].Color);
    }

    [Fact]
    public void Bounds_CoverEveryOp_IncludingStrokeWidth()
    {
        var list = Compile("<circle cx=\"10\" cy=\"10\" r=\"5\" fill=\"#000\" stroke=\"#000\" stroke-width=\"2\"/><rect x=\"40\" y=\"40\" width=\"10\" height=\"10\" fill=\"#000\"/>");

        Assert.Equal(4f, list.Bounds.Left, 3);
        Assert.Equal(4f, list.Bounds.Top, 3);
        Assert.Equal(50f, list.Bounds.Right, 3);
        Assert.Equal(50f, list.Bounds.Bottom, 3);
    }

    [Fact]
    public void ViewBox_IsCarriedOver()
    {
        var list = Compile("<circle r=\"3\" fill=\"#000\"/>", "-48 -130 96 156");

        Assert.Equal(new SvgViewBox(-48, -130, 96, 156), list.ViewBox);
    }

    [Fact]
    public void EveryAsset_CompilesToANonEmptyDrawList_ThatPaints()
    {
        var problems = new List<string>();
        foreach (string file in RepoPaths.AllSvgFiles())
        {
            var list = DrawListCompiler.Compile(SvgParser.Parse(File.ReadAllText(file)));
            if (list.Ops.Count == 0)
            {
                problems.Add($"{RepoPaths.Relative(file)}: empty draw list");
                continue;
            }
            var canvas = Paint(list);
            if (canvas.Calls.Count < list.Ops.Count) problems.Add($"{RepoPaths.Relative(file)}: {canvas.Calls.Count} calls for {list.Ops.Count} ops");
            if (canvas.SaveCount != canvas.RestoreCount) problems.Add($"{RepoPaths.Relative(file)}: unbalanced save/restore");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(20)));
    }
}
