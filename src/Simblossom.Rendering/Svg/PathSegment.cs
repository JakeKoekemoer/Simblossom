using System.Numerics;

namespace Simblossom.Rendering.Svg;

public enum PathSegmentKind : byte
{
    MoveTo,
    LineTo,
    QuadTo,
    CubicTo,
    Close,
}

/// <summary>
/// One absolute path command. MoveTo/LineTo use <see cref="P1"/> as the end point; QuadTo uses P1 (control) and
/// P2 (end); CubicTo uses P1, P2 (controls) and P3 (end). Arcs never appear here: the parser turns them into cubics.
/// </summary>
public readonly record struct PathSegment(PathSegmentKind Kind, Vector2 P1, Vector2 P2, Vector2 P3)
{
    public static PathSegment Move(Vector2 p) => new(PathSegmentKind.MoveTo, p, default, default);

    public static PathSegment Line(Vector2 p) => new(PathSegmentKind.LineTo, p, default, default);

    public static PathSegment Quad(Vector2 control, Vector2 end) => new(PathSegmentKind.QuadTo, control, end, default);

    public static PathSegment Cubic(Vector2 c1, Vector2 c2, Vector2 end) => new(PathSegmentKind.CubicTo, c1, c2, end);

    public static readonly PathSegment ClosePath = new(PathSegmentKind.Close, default, default, default);

    /// <summary>The point the pen is at after this segment (not meaningful for Close).</summary>
    public Vector2 End => Kind switch
    {
        PathSegmentKind.QuadTo => P2,
        PathSegmentKind.CubicTo => P3,
        _ => P1,
    };

    public PathSegment Transform(in Matrix3x2 m) => Kind switch
    {
        PathSegmentKind.Close => this,
        PathSegmentKind.MoveTo or PathSegmentKind.LineTo => this with { P1 = Vector2.Transform(P1, m) },
        PathSegmentKind.QuadTo => this with { P1 = Vector2.Transform(P1, m), P2 = Vector2.Transform(P2, m) },
        _ => new PathSegment(Kind, Vector2.Transform(P1, m), Vector2.Transform(P2, m), Vector2.Transform(P3, m)),
    };
}
