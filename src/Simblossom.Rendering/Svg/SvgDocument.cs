using System.Numerics;

namespace Simblossom.Rendering.Svg;

public readonly record struct SvgColor(byte R, byte G, byte B)
{
    public static readonly SvgColor Black = new(0, 0, 0);

    public override string ToString() => $"#{R:X2}{G:X2}{B:X2}";
}

public enum SvgPaintKind : byte
{
    None,
    Color,
    /// <summary>url(#id): a gradient or pattern in the document's defs.</summary>
    Reference,
    /// <summary>A placeholder fill (#TINT1, #TINT2) that takes its colour when the document is compiled (SB-12).</summary>
    Tint,
}

public readonly record struct SvgPaint(SvgPaintKind Kind, SvgColor Color, string? ReferenceId)
{
    public static readonly SvgPaint None = new(SvgPaintKind.None, default, null);

    public static SvgPaint Solid(SvgColor color) => new(SvgPaintKind.Color, color, null);

    public static SvgPaint Reference(string id) => new(SvgPaintKind.Reference, default, id);

    /// <summary>A tint slot, 1 or 2. The slot number is kept in ReferenceId.</summary>
    public static SvgPaint TintSlot(int slot) => new(SvgPaintKind.Tint, default, slot.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public int Slot => Kind == SvgPaintKind.Tint ? int.Parse(ReferenceId!, System.Globalization.CultureInfo.InvariantCulture) : 0;
}

public enum SvgLineJoin : byte { Miter, Round, Bevel }

public enum SvgLineCap : byte { Butt, Round, Square }

/// <summary>Presentation attributes after inheritance. SVG defaults: black fill, no stroke, width 1, miter joins, butt caps.</summary>
public sealed record SvgStyle
{
    public static readonly SvgStyle Default = new();

    public SvgPaint Fill { get; init; } = SvgPaint.Solid(SvgColor.Black);
    public SvgPaint Stroke { get; init; } = SvgPaint.None;
    public float StrokeWidth { get; init; } = 1f;
    public float FillOpacity { get; init; } = 1f;
    public float StrokeOpacity { get; init; } = 1f;
    public SvgLineJoin LineJoin { get; init; } = SvgLineJoin.Miter;
    public SvgLineCap LineCap { get; init; } = SvgLineCap.Butt;
    public float[]? DashArray { get; init; }
    /// <summary>paint-order="stroke": the stroke is drawn first, under the fill.</summary>
    public bool StrokeFirst { get; init; }
    public bool EvenOdd { get; init; }
}

public abstract class SvgNode
{
    /// <summary>This element's own transform (not including its parents').</summary>
    public Matrix3x2 Transform { get; init; } = Matrix3x2.Identity;

    /// <summary>This element's own opacity attribute (0–1).</summary>
    public float Opacity { get; init; } = 1f;
}

public sealed class SvgGroup : SvgNode
{
    /// <summary>The N of a group with the id "pattern_N" (an optional overlay chosen when compiling), or -1.</summary>
    public int Variant { get; init; } = -1;

    public required IReadOnlyList<SvgNode> Children { get; init; }
}

public enum SvgShapeKind : byte { Path, Ellipse, Rect }

public sealed class SvgShape : SvgNode
{
    public required SvgShapeKind Kind { get; init; }
    public required SvgStyle Style { get; init; }

    /// <summary>Path segments (Kind = Path).</summary>
    public IReadOnlyList<PathSegment> Segments { get; init; } = [];

    /// <summary>Ellipse centre and radii (Kind = Ellipse; a circle has equal radii).</summary>
    public float Cx { get; init; }
    public float Cy { get; init; }
    public float Rx { get; init; }
    public float Ry { get; init; }

    /// <summary>Rectangle (Kind = Rect). Rx/Ry double as the corner radii.</summary>
    public float X { get; init; }
    public float Y { get; init; }
    public float Width { get; init; }
    public float Height { get; init; }
}

public readonly record struct SvgGradientStop(float Offset, SvgColor Color, float Opacity);

public sealed class SvgGradient
{
    public required string Id { get; init; }
    public required bool IsRadial { get; init; }
    /// <summary>True (the SVG default): coordinates are fractions of the painted shape's bounding box.</summary>
    public bool ObjectBoundingBox { get; init; } = true;
    public float X1 { get; init; }
    public float Y1 { get; init; }
    public float X2 { get; init; } = 1f;
    public float Y2 { get; init; }
    public float Cx { get; init; } = 0.5f;
    public float Cy { get; init; } = 0.5f;
    public float R { get; init; } = 0.5f;
    public required IReadOnlyList<SvgGradientStop> Stops { get; init; }
}

/// <summary>Patterns are not tiled: a shape filled with one takes the pattern's first child's fill colour (Appendix E3).</summary>
public sealed class SvgPattern
{
    public required string Id { get; init; }
    public required SvgPaint Fallback { get; init; }
    public float FallbackOpacity { get; init; } = 1f;
}

public readonly record struct SvgViewBox(float X, float Y, float Width, float Height)
{
    public bool IsEmpty => Width <= 0 || Height <= 0;
}

/// <summary>The immutable result of parsing one SVG file.</summary>
public sealed class SvgDocument
{
    public required SvgViewBox ViewBox { get; init; }
    public required SvgGroup Root { get; init; }
    public required IReadOnlyDictionary<string, SvgGradient> Gradients { get; init; }
    public required IReadOnlyDictionary<string, SvgPattern> Patterns { get; init; }

    /// <summary>The tint slots (1 and 2) the art uses: the placeholder fills #TINT1 and #TINT2 (SB-12).</summary>
    public IReadOnlySet<int> TintSlots => _tintSlots ??= FindTintSlots(Root);

    /// <summary>The numbers of the optional "pattern_N" groups, in order.</summary>
    public IReadOnlyList<int> Variants => _variants ??= FindVariants(Root).Distinct().Order().ToList();

    private IReadOnlySet<int>? _tintSlots;
    private IReadOnlyList<int>? _variants;

    private static HashSet<int> FindTintSlots(SvgNode node)
    {
        var slots = new HashSet<int>();
        void Walk(SvgNode n)
        {
            switch (n)
            {
                case SvgShape s:
                    if (s.Style.Fill.Kind == SvgPaintKind.Tint) slots.Add(s.Style.Fill.Slot);
                    if (s.Style.Stroke.Kind == SvgPaintKind.Tint) slots.Add(s.Style.Stroke.Slot);
                    break;
                case SvgGroup g:
                    foreach (var c in g.Children) Walk(c);
                    break;
            }
        }
        Walk(node);
        return slots;
    }

    private static IEnumerable<int> FindVariants(SvgNode node)
    {
        if (node is not SvgGroup g) yield break;
        if (g.Variant >= 0) yield return g.Variant;
        foreach (var c in g.Children)
            foreach (int v in FindVariants(c)) yield return v;
    }

    public int CountShapes() => Count(Root);

    private static int Count(SvgNode node) => node switch
    {
        SvgShape => 1,
        SvgGroup g => g.Children.Sum(Count),
        _ => 0,
    };
}

/// <summary>What the parser could not use. The asset tests assert this stays empty for every file in assets/.</summary>
public sealed class SvgParseReport
{
    public Dictionary<string, int> UnknownElements { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> UnknownAttributes { get; } = new(StringComparer.Ordinal);
    public List<string> Errors { get; } = [];

    public bool IsClean => UnknownElements.Count == 0 && UnknownAttributes.Count == 0 && Errors.Count == 0;

    internal void Element(string name) => UnknownElements[name] = UnknownElements.GetValueOrDefault(name) + 1;

    internal void Attribute(string element, string name)
    {
        string key = $"{element}@{name}";
        UnknownAttributes[key] = UnknownAttributes.GetValueOrDefault(key) + 1;
    }

    public override string ToString() =>
        IsClean
            ? "clean"
            : $"elements: [{string.Join(", ", UnknownElements.Select(p => $"{p.Key}×{p.Value}"))}] " +
              $"attributes: [{string.Join(", ", UnknownAttributes.Select(p => $"{p.Key}×{p.Value}"))}] " +
              $"errors: [{string.Join("; ", Errors.Take(5))}]";
}
