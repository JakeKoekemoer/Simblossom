using System.Numerics;
using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Svg;

/// <summary>Flattens an <see cref="SvgDocument"/> into a <see cref="DrawList"/> (SPEC §3.4).</summary>
public static class DrawListCompiler
{
    /// <summary>Control-point distance for a quarter circle drawn as one cubic.</summary>
    private const float Kappa = 0.5522848f;

    public static DrawList Compile(SvgDocument document) => Compile(document, null, -1);

    /// <summary>
    /// Compiles with the placeholder fills filled in (SB-12): the same document gives differently coloured lists. Only the "pattern_N" group
    /// that matches <paramref name="pattern"/> is drawn (none when it is -1). With no tints the placeholders are a neutral grey.
    /// </summary>
    public static DrawList Compile(SvgDocument document, TintSet? tints, int pattern, IReadOnlyDictionary<SvgColor, SvgColor>? swap = null)
    {
        var ops = new List<DrawOp>();
        _tints = tints;
        _swap = swap;
        Walk(document.Root, Matrix3x2.Identity, 1f, document, ops, pattern);

        RectF bounds = default;
        for (int i = 0; i < ops.Count; i++) bounds = i == 0 ? ops[i].Bounds : bounds.Union(ops[i].Bounds);

        return new DrawList { Ops = ops, ViewBox = document.ViewBox, Bounds = bounds };
    }

    [ThreadStatic]
    private static TintSet? _tints;

    /// <summary>Colours to put in place of others while drawing (the character creator recolours clothing this way); null draws the art as it is.</summary>
    [ThreadStatic]
    private static IReadOnlyDictionary<SvgColor, SvgColor>? _swap;

    private static SvgColor Swapped(SvgColor c) => _swap is { } map && map.TryGetValue(c, out var replacement) ? replacement : c;

    private static void Walk(SvgNode node, Matrix3x2 parent, float parentOpacity, SvgDocument doc, List<DrawOp> ops, int pattern)
    {
        if (node is SvgGroup { Variant: >= 0 } variant && variant.Variant != pattern) return;
        // Row vectors: a point goes through the element's own transform first, then its parents'.
        Matrix3x2 world = node.Transform * parent;
        float opacity = parentOpacity * node.Opacity;
        if (opacity <= 0) return;

        switch (node)
        {
            case SvgGroup group:
                foreach (var child in group.Children) Walk(child, world, opacity, doc, ops, pattern);
                break;
            case SvgShape shape:
                var op = CompileShape(shape, world, opacity, doc);
                if (op is not null) ops.Add(op);
                break;
        }
    }

    private static DrawOp? CompileShape(SvgShape shape, Matrix3x2 world, float opacity, SvgDocument doc)
    {
        var style = shape.Style;
        float scale = MathF.Sqrt(MathF.Abs(world.GetDeterminant()));
        bool axisAligned = MathF.Abs(world.M12) < 1e-6f && MathF.Abs(world.M21) < 1e-6f;

        // Geometry.
        DrawOpKind kind;
        List<PathSegment>? segments = null;
        RectF rect = default;
        float corner = 0;
        RectF geometryBounds;

        if (shape.Kind == SvgShapeKind.Path)
        {
            kind = DrawOpKind.Path;
            segments = Transform(shape.Segments, world);
            geometryBounds = BoundsOf(segments);
        }
        else if (shape.Kind == SvgShapeKind.Ellipse && axisAligned)
        {
            kind = DrawOpKind.Ellipse;
            rect = TransformBox(shape.Cx - shape.Rx, shape.Cy - shape.Ry, shape.Rx * 2, shape.Ry * 2, world);
            geometryBounds = rect;
        }
        else if (shape.Kind == SvgShapeKind.Rect && axisAligned && MathF.Abs(MathF.Abs(world.M11) - MathF.Abs(world.M22)) < 1e-4f)
        {
            kind = DrawOpKind.Rect;
            rect = TransformBox(shape.X, shape.Y, shape.Width, shape.Height, world);
            corner = Math.Min(shape.Rx, shape.Ry) * scale;
            geometryBounds = rect;
        }
        else
        {
            kind = DrawOpKind.Path;
            var local = shape.Kind == SvgShapeKind.Ellipse
                ? EllipseSegments(shape.Cx, shape.Cy, shape.Rx, shape.Ry)
                : RectSegments(shape.X, shape.Y, shape.Width, shape.Height);
            segments = Transform(local, world);
            geometryBounds = BoundsOf(segments);
        }

        // Fill.
        Color? fillColor = null;
        Paint? fillGradient = null;
        RectF gradientRect = default;
        float fillAlpha = style.FillOpacity * opacity;
        if (fillAlpha > 0)
        {
            switch (style.Fill.Kind)
            {
                case SvgPaintKind.Color:
                    fillColor = ToColor(Swapped(style.Fill.Color), fillAlpha);
                    break;
                case SvgPaintKind.Tint:
                    fillColor = ToColor(TintColor(style.Fill.Slot), fillAlpha);
                    break;
                case SvgPaintKind.Reference when doc.Gradients.TryGetValue(style.Fill.ReferenceId!, out var gradient):
                    gradientRect = geometryBounds;
                    fillGradient = BuildGradient(gradient, geometryBounds, world, scale, fillAlpha);
                    break;
                case SvgPaintKind.Reference when doc.Patterns.TryGetValue(style.Fill.ReferenceId!, out var pattern):
                    if (pattern.Fallback.Kind == SvgPaintKind.Color)
                        fillColor = ToColor(pattern.Fallback.Color, fillAlpha * pattern.FallbackOpacity);
                    break;
            }
        }

        // Stroke (solid only; a gradient stroke takes its first stop's colour).
        Color? strokeColor = null;
        float strokeAlpha = style.StrokeOpacity * opacity;
        float strokeWidth = style.StrokeWidth * scale;
        if (strokeAlpha > 0 && strokeWidth > 0)
        {
            switch (style.Stroke.Kind)
            {
                case SvgPaintKind.Color:
                    strokeColor = ToColor(Swapped(style.Stroke.Color), strokeAlpha);
                    break;
                case SvgPaintKind.Tint:
                    strokeColor = ToColor(TintColor(style.Stroke.Slot), strokeAlpha);
                    break;
                case SvgPaintKind.Reference when doc.Gradients.TryGetValue(style.Stroke.ReferenceId!, out var gradient):
                    strokeColor = ToColor(gradient.Stops[0].Color, strokeAlpha * gradient.Stops[0].Opacity);
                    break;
            }
        }

        if (fillColor is null && fillGradient is null && strokeColor is null) return null;

        float[]? dash = null;
        if (strokeColor is not null && style.DashArray is { Length: > 0 } source)
        {
            // SVG dashes are lengths in user units; MAUI Graphics multiplies its pattern by the stroke width.
            dash = new float[source.Length];
            for (int i = 0; i < source.Length; i++) dash[i] = source[i] * scale / strokeWidth;
        }

        RectF bounds = geometryBounds;
        if (strokeColor is not null) bounds = bounds.Inflate(strokeWidth / 2, strokeWidth / 2);

        return new DrawOp
        {
            Kind = kind,
            Segments = segments ?? (IReadOnlyList<PathSegment>)[],
            Path = segments is null ? null : BuildPath(segments),
            Rect = rect,
            CornerRadius = corner,
            FillColor = fillColor,
            FillGradient = fillGradient,
            GradientRect = gradientRect,
            Winding = style.EvenOdd ? WindingMode.EvenOdd : WindingMode.NonZero,
            StrokeColor = strokeColor,
            StrokeWidth = strokeColor is null ? 0 : strokeWidth,
            Join = style.LineJoin switch { SvgLineJoin.Round => LineJoin.Round, SvgLineJoin.Bevel => LineJoin.Bevel, _ => LineJoin.Miter },
            Cap = style.LineCap switch { SvgLineCap.Round => LineCap.Round, SvgLineCap.Square => LineCap.Square, _ => LineCap.Butt },
            Dash = dash,
            StrokeFirst = style.StrokeFirst,
            Bounds = bounds,
        };
    }

    private static SvgColor TintColor(int slot) =>
        _tints is { } t ? (slot == 2 ? t.Tint2 : t.Tint1) : new SvgColor(176, 176, 176);

    private static Paint BuildGradient(SvgGradient g, RectF box, Matrix3x2 world, float scale, float alpha)
    {
        var stops = new PaintGradientStop[g.Stops.Count];
        for (int i = 0; i < stops.Length; i++)
            stops[i] = new PaintGradientStop(g.Stops[i].Offset, ToColor(g.Stops[i].Color, g.Stops[i].Opacity * alpha));

        float w = Math.Max(box.Width, 1e-3f), h = Math.Max(box.Height, 1e-3f);

        if (g.IsRadial)
        {
            if (g.ObjectBoundingBox)
                return new RadialGradientPaint(stops, new Point(g.Cx, g.Cy), g.R);

            // User-space values become fractions of the shape's box, which is how MAUI Graphics places gradients.
            var centre = Vector2.Transform(new Vector2(g.Cx, g.Cy), world);
            return new RadialGradientPaint(stops,
                new Point((centre.X - box.X) / w, (centre.Y - box.Y) / h), g.R * scale / Math.Max(w, h));
        }

        if (g.ObjectBoundingBox)
            return new LinearGradientPaint(stops, new Point(g.X1, g.Y1), new Point(g.X2, g.Y2));

        var p1 = Vector2.Transform(new Vector2(g.X1, g.Y1), world);
        var p2 = Vector2.Transform(new Vector2(g.X2, g.Y2), world);
        return new LinearGradientPaint(stops,
            new Point((p1.X - box.X) / w, (p1.Y - box.Y) / h), new Point((p2.X - box.X) / w, (p2.Y - box.Y) / h));
    }

    private static Color ToColor(SvgColor c, float alpha) =>
        new(c.R / 255f, c.G / 255f, c.B / 255f, Math.Clamp(alpha, 0f, 1f));

    private static List<PathSegment> Transform(IReadOnlyList<PathSegment> source, in Matrix3x2 m)
    {
        var result = new List<PathSegment>(source.Count);
        bool identity = m.IsIdentity;
        for (int i = 0; i < source.Count; i++) result.Add(identity ? source[i] : source[i].Transform(m));
        return result;
    }

    private static RectF TransformBox(float x, float y, float w, float h, in Matrix3x2 m)
    {
        var a = Vector2.Transform(new Vector2(x, y), m);
        var b = Vector2.Transform(new Vector2(x + w, y + h), m);
        return new RectF(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), MathF.Abs(b.X - a.X), MathF.Abs(b.Y - a.Y));
    }

    public static List<PathSegment> EllipseSegments(float cx, float cy, float rx, float ry)
    {
        float kx = rx * Kappa, ky = ry * Kappa;
        return
        [
            PathSegment.Move(new Vector2(cx + rx, cy)),
            PathSegment.Cubic(new Vector2(cx + rx, cy + ky), new Vector2(cx + kx, cy + ry), new Vector2(cx, cy + ry)),
            PathSegment.Cubic(new Vector2(cx - kx, cy + ry), new Vector2(cx - rx, cy + ky), new Vector2(cx - rx, cy)),
            PathSegment.Cubic(new Vector2(cx - rx, cy - ky), new Vector2(cx - kx, cy - ry), new Vector2(cx, cy - ry)),
            PathSegment.Cubic(new Vector2(cx + kx, cy - ry), new Vector2(cx + rx, cy - ky), new Vector2(cx + rx, cy)),
            PathSegment.ClosePath,
        ];
    }

    private static List<PathSegment> RectSegments(float x, float y, float w, float h) =>
    [
        PathSegment.Move(new Vector2(x, y)),
        PathSegment.Line(new Vector2(x + w, y)),
        PathSegment.Line(new Vector2(x + w, y + h)),
        PathSegment.Line(new Vector2(x, y + h)),
        PathSegment.ClosePath,
    ];

    /// <summary>The box around every end and control point: never smaller than the true curve bounds.</summary>
    public static RectF BoundsOf(IReadOnlyList<PathSegment> segments)
    {
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        void Add(Vector2 p)
        {
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }

        foreach (var s in segments)
        {
            switch (s.Kind)
            {
                case PathSegmentKind.MoveTo or PathSegmentKind.LineTo: Add(s.P1); break;
                case PathSegmentKind.QuadTo: Add(s.P1); Add(s.P2); break;
                case PathSegmentKind.CubicTo: Add(s.P1); Add(s.P2); Add(s.P3); break;
            }
        }
        return minX > maxX ? default : new RectF(minX, minY, maxX - minX, maxY - minY);
    }

    public static PathF BuildPath(IReadOnlyList<PathSegment> segments)
    {
        var path = new PathF();
        foreach (var s in segments)
        {
            switch (s.Kind)
            {
                case PathSegmentKind.MoveTo: path.MoveTo(s.P1.X, s.P1.Y); break;
                case PathSegmentKind.LineTo: path.LineTo(s.P1.X, s.P1.Y); break;
                case PathSegmentKind.QuadTo: path.QuadTo(s.P1.X, s.P1.Y, s.P2.X, s.P2.Y); break;
                case PathSegmentKind.CubicTo: path.CurveTo(s.P1.X, s.P1.Y, s.P2.X, s.P2.Y, s.P3.X, s.P3.Y); break;
                case PathSegmentKind.Close: path.Close(); break;
            }
        }
        return path;
    }
}
