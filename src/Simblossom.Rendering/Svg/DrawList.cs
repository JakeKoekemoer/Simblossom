using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Svg;

public enum DrawOpKind : byte { Path, Ellipse, Rect }

/// <summary>
/// One compiled primitive: geometry with every parent transform already applied, colours with every opacity
/// already multiplied in, and MAUI Graphics objects built once so painting allocates nothing.
/// </summary>
public sealed class DrawOp
{
    public required DrawOpKind Kind { get; init; }

    /// <summary>The absolute segments (Kind = Path). Kept for tests and hit-testing.</summary>
    public IReadOnlyList<PathSegment> Segments { get; init; } = [];

    /// <summary>The ready-to-draw path (Kind = Path).</summary>
    public PathF? Path { get; init; }

    /// <summary>The ellipse's or rectangle's box (Kind = Ellipse or Rect).</summary>
    public RectF Rect { get; init; }

    public float CornerRadius { get; init; }

    /// <summary>Solid fill colour, or null when there is no solid fill.</summary>
    public Color? FillColor { get; init; }

    /// <summary>Gradient fill, or null. Drawn inside <see cref="GradientRect"/>.</summary>
    public Paint? FillGradient { get; init; }

    public RectF GradientRect { get; init; }

    public WindingMode Winding { get; init; } = WindingMode.NonZero;

    public Color? StrokeColor { get; init; }

    public float StrokeWidth { get; init; }

    public LineJoin Join { get; init; }

    public LineCap Cap { get; init; }

    /// <summary>Dash lengths in stroke widths (how MAUI Graphics measures them), or null for a solid line.</summary>
    public float[]? Dash { get; init; }

    public bool StrokeFirst { get; init; }

    /// <summary>The box that contains everything this op paints, stroke included.</summary>
    public RectF Bounds { get; init; }

    public bool HasFill => FillColor is not null || FillGradient is not null;

    public bool HasStroke => StrokeColor is not null && StrokeWidth > 0;
}

/// <summary>A compiled SVG: a flat list of primitives in paint order, in the document's own coordinates.</summary>
public sealed class DrawList
{
    public required IReadOnlyList<DrawOp> Ops { get; init; }

    public required SvgViewBox ViewBox { get; init; }

    /// <summary>The box that contains every op (may be larger or smaller than the viewBox).</summary>
    public required RectF Bounds { get; init; }
}
