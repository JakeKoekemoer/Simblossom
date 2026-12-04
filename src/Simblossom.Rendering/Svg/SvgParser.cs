using System.Globalization;
using System.Numerics;
using System.Xml.Linq;

namespace Simblossom.Rendering.Svg;

/// <summary>
/// Reads the SVG subset the design uses (Appendix E3) into an immutable <see cref="SvgDocument"/>.
/// Anything it does not understand is skipped and counted in the <see cref="SvgParseReport"/>, never silently lost.
/// </summary>
public static class SvgParser
{
    private static readonly HashSet<string> IgnoredAttributes = new(StringComparer.Ordinal)
    {
        "xmlns", "id", "width", "height", "viewBox", "preserveAspectRatio", "version", "stroke-miterlimit",
    };

    private static readonly HashSet<string> StyleAttributes = new(StringComparer.Ordinal)
    {
        "fill", "stroke", "stroke-width", "stroke-linejoin", "stroke-linecap", "fill-opacity", "stroke-opacity",
        "stroke-dasharray", "paint-order", "fill-rule",
    };

    public static SvgDocument Parse(string svgText, out SvgParseReport report)
    {
        report = new SvgParseReport();
        XElement root;
        try
        {
            root = XDocument.Parse(svgText).Root ?? throw new FormatException("The SVG has no root element.");
        }
        catch (System.Xml.XmlException e)
        {
            throw new FormatException($"The SVG is not well-formed XML: {e.Message}", e);
        }

        if (root.Name.LocalName != "svg") throw new FormatException($"Root element is <{root.Name.LocalName}>, not <svg>.");

        var gradients = new Dictionary<string, SvgGradient>(StringComparer.Ordinal);
        var patterns = new Dictionary<string, SvgPattern>(StringComparer.Ordinal);
        var ctx = new Context(report, gradients, patterns);

        // Defs can appear anywhere; collect them first so references resolve whatever the order.
        foreach (var e in root.Descendants())
        {
            switch (e.Name.LocalName)
            {
                case "linearGradient" or "radialGradient": ReadGradient(e, ctx); break;
                case "pattern": ReadPattern(e, ctx); break;
            }
        }

        var viewBox = ReadViewBox(root, report);
        CheckAttributes(root, ctx, "transform", "opacity");
        var group = new SvgGroup
        {
            Transform = ReadTransform(root, report),
            Opacity = ReadOpacity(root, "opacity", report),
            Children = ReadChildren(root, ReadStyle(root, SvgStyle.Default, ctx), ctx),
        };

        return new SvgDocument { ViewBox = viewBox, Root = group, Gradients = gradients, Patterns = patterns };
    }

    public static SvgDocument Parse(string svgText) => Parse(svgText, out _);

    private sealed record Context(SvgParseReport Report, Dictionary<string, SvgGradient> Gradients, Dictionary<string, SvgPattern> Patterns);

    private static List<SvgNode> ReadChildren(XElement parent, SvgStyle inherited, Context ctx)
    {
        var nodes = new List<SvgNode>();
        foreach (var e in parent.Elements())
        {
            string name = e.Name.LocalName;
            switch (name)
            {
                case "defs":
                    foreach (var d in e.Elements())
                    {
                        if (d.Name.LocalName is not ("linearGradient" or "radialGradient" or "pattern")) ctx.Report.Element(d.Name.LocalName);
                    }
                    break;

                case "linearGradient" or "radialGradient" or "pattern":
                    break; // already collected

                case "g":
                {
                    CheckAttributes(e, ctx, "transform", "opacity");
                    nodes.Add(new SvgGroup
                    {
                        Variant = ReadVariant((string?)e.Attribute("id")),
                        Transform = ReadTransform(e, ctx.Report),
                        Opacity = ReadOpacity(e, "opacity", ctx.Report),
                        Children = ReadChildren(e, ReadStyle(e, inherited, ctx), ctx),
                    });
                    break;
                }

                case "path":
                {
                    CheckAttributes(e, ctx, "transform", "opacity", "d");
                    List<PathSegment> segments;
                    try
                    {
                        segments = SvgPathParser.Parse((string?)e.Attribute("d") ?? "");
                    }
                    catch (FormatException ex)
                    {
                        ctx.Report.Errors.Add($"path: {ex.Message}");
                        break;
                    }
                    if (segments.Count == 0) break;
                    nodes.Add(new SvgShape
                    {
                        Kind = SvgShapeKind.Path,
                        Style = ReadStyle(e, inherited, ctx),
                        Transform = ReadTransform(e, ctx.Report),
                        Opacity = ReadOpacity(e, "opacity", ctx.Report),
                        Segments = segments,
                    });
                    break;
                }

                case "circle":
                {
                    CheckAttributes(e, ctx, "transform", "opacity", "cx", "cy", "r");
                    float r = Number(e, "r", 0, ctx.Report);
                    if (r <= 0) break;
                    nodes.Add(new SvgShape
                    {
                        Kind = SvgShapeKind.Ellipse,
                        Style = ReadStyle(e, inherited, ctx),
                        Transform = ReadTransform(e, ctx.Report),
                        Opacity = ReadOpacity(e, "opacity", ctx.Report),
                        Cx = Number(e, "cx", 0, ctx.Report), Cy = Number(e, "cy", 0, ctx.Report), Rx = r, Ry = r,
                    });
                    break;
                }

                case "ellipse":
                {
                    CheckAttributes(e, ctx, "transform", "opacity", "cx", "cy", "rx", "ry");
                    float rx = Number(e, "rx", 0, ctx.Report), ry = Number(e, "ry", 0, ctx.Report);
                    if (rx <= 0 || ry <= 0) break;
                    nodes.Add(new SvgShape
                    {
                        Kind = SvgShapeKind.Ellipse,
                        Style = ReadStyle(e, inherited, ctx),
                        Transform = ReadTransform(e, ctx.Report),
                        Opacity = ReadOpacity(e, "opacity", ctx.Report),
                        Cx = Number(e, "cx", 0, ctx.Report), Cy = Number(e, "cy", 0, ctx.Report), Rx = rx, Ry = ry,
                    });
                    break;
                }

                case "rect":
                {
                    CheckAttributes(e, ctx, "transform", "opacity", "x", "y", "rx", "ry");
                    float w = Number(e, "width", 0, ctx.Report), h = Number(e, "height", 0, ctx.Report);
                    if (w <= 0 || h <= 0) break;
                    float rx = Number(e, "rx", -1, ctx.Report), ry = Number(e, "ry", -1, ctx.Report);
                    if (rx < 0) rx = Math.Max(ry, 0);
                    if (ry < 0) ry = rx;
                    nodes.Add(new SvgShape
                    {
                        Kind = SvgShapeKind.Rect,
                        Style = ReadStyle(e, inherited, ctx),
                        Transform = ReadTransform(e, ctx.Report),
                        Opacity = ReadOpacity(e, "opacity", ctx.Report),
                        X = Number(e, "x", 0, ctx.Report), Y = Number(e, "y", 0, ctx.Report), Width = w, Height = h,
                        Rx = Math.Min(rx, w / 2), Ry = Math.Min(ry, h / 2),
                    });
                    break;
                }

                default:
                    ctx.Report.Element(name);
                    break;
            }
        }
        return nodes;
    }

    private static void CheckAttributes(XElement e, Context ctx, params string[] known)
    {
        foreach (var a in e.Attributes())
        {
            if (a.IsNamespaceDeclaration) continue;
            string name = a.Name.LocalName;
            if (IgnoredAttributes.Contains(name) || StyleAttributes.Contains(name) || Array.IndexOf(known, name) >= 0) continue;
            ctx.Report.Attribute(e.Name.LocalName, name);
        }
    }

    private static SvgStyle ReadStyle(XElement e, SvgStyle parent, Context ctx)
    {
        var style = parent;
        foreach (var a in e.Attributes())
        {
            string value = a.Value.Trim();
            switch (a.Name.LocalName)
            {
                case "fill": style = style with { Fill = ReadPaint(value, ctx.Report) }; break;
                case "stroke": style = style with { Stroke = ReadPaint(value, ctx.Report) }; break;
                case "stroke-width": style = style with { StrokeWidth = ParseFloat(value, 1, "stroke-width", ctx.Report) }; break;
                case "fill-opacity": style = style with { FillOpacity = Clamp01(ParseFloat(value, 1, "fill-opacity", ctx.Report)) }; break;
                case "stroke-opacity": style = style with { StrokeOpacity = Clamp01(ParseFloat(value, 1, "stroke-opacity", ctx.Report)) }; break;
                case "stroke-linejoin":
                    style = style with
                    {
                        LineJoin = value switch
                        {
                            "round" => SvgLineJoin.Round,
                            "bevel" => SvgLineJoin.Bevel,
                            "miter" => SvgLineJoin.Miter,
                            _ => Unknown(style.LineJoin, $"stroke-linejoin '{value}'", ctx.Report),
                        },
                    };
                    break;
                case "stroke-linecap":
                    style = style with
                    {
                        LineCap = value switch
                        {
                            "round" => SvgLineCap.Round,
                            "square" => SvgLineCap.Square,
                            "butt" => SvgLineCap.Butt,
                            _ => Unknown(style.LineCap, $"stroke-linecap '{value}'", ctx.Report),
                        },
                    };
                    break;
                case "stroke-dasharray":
                    style = style with { DashArray = ReadDashArray(value, ctx.Report) };
                    break;
                case "paint-order":
                    style = style with { StrokeFirst = value.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == "stroke" };
                    break;
                case "fill-rule":
                    style = style with { EvenOdd = value == "evenodd" };
                    break;
            }
        }
        return style;
    }

    private static T Unknown<T>(T fallback, string what, SvgParseReport report)
    {
        report.Errors.Add($"unsupported {what}");
        return fallback;
    }

    private static float[]? ReadDashArray(string value, SvgParseReport report)
    {
        if (value is "none" or "") return null;
        var parts = value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        var dashes = new List<float>(parts.Length);
        foreach (var p in parts) dashes.Add(ParseFloat(p, 0, "stroke-dasharray", report));
        if (dashes.Count == 0 || dashes.All(d => d <= 0)) return null;
        if (dashes.Count % 2 == 1) dashes.AddRange(dashes.ToArray()); // SVG: an odd list is repeated
        return dashes.ToArray();
    }

    /// <summary>"pattern_2" is variant 2 (an overlay group that is only drawn when it is chosen); anything else is -1.</summary>
    public static int ReadVariant(string? id) =>
        id is not null && id.StartsWith("pattern_", StringComparison.Ordinal) && int.TryParse(id.AsSpan(8), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int n) ? n : -1;

    internal static SvgPaint ReadPaint(string value, SvgParseReport report)
    {
        if (value is "none" or "transparent") return SvgPaint.None;
        if (value.StartsWith("url(", StringComparison.Ordinal))
        {
            int hash = value.IndexOf('#'), close = value.IndexOf(')');
            if (hash > 0 && close > hash) return SvgPaint.Reference(value[(hash + 1)..close].Trim('"', '\'', ' '));
            report.Errors.Add($"bad paint reference '{value}'");
            return SvgPaint.None;
        }
        if (value.Equals("#TINT1", StringComparison.OrdinalIgnoreCase)) return SvgPaint.TintSlot(1);
        if (value.Equals("#TINT2", StringComparison.OrdinalIgnoreCase)) return SvgPaint.TintSlot(2);
        if (TryParseColor(value, out var color)) return SvgPaint.Solid(color);
        report.Errors.Add($"unknown colour '{value}'");
        return SvgPaint.None;
    }

    public static bool TryParseColor(string value, out SvgColor color)
    {
        color = default;
        value = value.Trim();
        if (value.StartsWith('#'))
        {
            var hex = value.AsSpan(1);
            if (hex.Length == 3
                && TryHex(hex[..1], out int r) && TryHex(hex.Slice(1, 1), out int g) && TryHex(hex.Slice(2, 1), out int b))
            {
                color = new SvgColor((byte)(r * 17), (byte)(g * 17), (byte)(b * 17));
                return true;
            }
            if (hex.Length == 6
                && TryHex(hex[..2], out r) && TryHex(hex.Slice(2, 2), out g) && TryHex(hex.Slice(4, 2), out b))
            {
                color = new SvgColor((byte)r, (byte)g, (byte)b);
                return true;
            }
            return false;
        }
        if (value.StartsWith("rgb(", StringComparison.Ordinal) && value.EndsWith(')'))
        {
            var parts = value[4..^1].Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3
                && byte.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte r)
                && byte.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte g)
                && byte.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte b))
            {
                color = new SvgColor(r, g, b);
                return true;
            }
            return false;
        }
        switch (value)
        {
            case "black" or "currentColor": color = SvgColor.Black; return true;
            case "white": color = new SvgColor(255, 255, 255); return true;
            default: return false;
        }

        static bool TryHex(ReadOnlySpan<char> s, out int v) =>
            int.TryParse(s, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out v);
    }

    private static void ReadGradient(XElement e, Context ctx)
    {
        bool radial = e.Name.LocalName == "radialGradient";
        string? id = (string?)e.Attribute("id");
        foreach (var a in e.Attributes())
        {
            string n = a.Name.LocalName;
            bool ok = n is "id" or "gradientUnits" || (radial ? n is "cx" or "cy" or "r" : n is "x1" or "y1" or "x2" or "y2");
            if (!ok && !a.IsNamespaceDeclaration) ctx.Report.Attribute(e.Name.LocalName, n);
        }
        if (string.IsNullOrEmpty(id))
        {
            ctx.Report.Errors.Add("gradient without an id");
            return;
        }

        var stops = new List<SvgGradientStop>();
        foreach (var s in e.Elements())
        {
            if (s.Name.LocalName != "stop")
            {
                ctx.Report.Element(s.Name.LocalName);
                continue;
            }
            foreach (var a in s.Attributes())
            {
                if (a.Name.LocalName is not ("offset" or "stop-color" or "stop-opacity")) ctx.Report.Attribute("stop", a.Name.LocalName);
            }
            float offset = Clamp01(Fraction(s, "offset", 0, ctx.Report));
            if (stops.Count > 0 && offset < stops[^1].Offset) offset = stops[^1].Offset; // SVG: offsets never go backwards
            string colourText = (string?)s.Attribute("stop-color") ?? "black";
            if (!TryParseColor(colourText, out var colour))
            {
                ctx.Report.Errors.Add($"unknown stop colour '{colourText}'");
                colour = SvgColor.Black;
            }
            stops.Add(new SvgGradientStop(offset, colour, Clamp01(Number(s, "stop-opacity", 1, ctx.Report))));
        }
        if (stops.Count == 0)
        {
            ctx.Report.Errors.Add($"gradient '{id}' has no stops");
            return;
        }

        bool bbox = ((string?)e.Attribute("gradientUnits") ?? "objectBoundingBox") != "userSpaceOnUse";
        ctx.Gradients[id] = new SvgGradient
        {
            Id = id,
            IsRadial = radial,
            ObjectBoundingBox = bbox,
            X1 = Fraction(e, "x1", 0, ctx.Report), Y1 = Fraction(e, "y1", 0, ctx.Report),
            X2 = Fraction(e, "x2", 1, ctx.Report), Y2 = Fraction(e, "y2", 0, ctx.Report),
            Cx = Fraction(e, "cx", 0.5f, ctx.Report), Cy = Fraction(e, "cy", 0.5f, ctx.Report), R = Fraction(e, "r", 0.5f, ctx.Report),
            Stops = stops,
        };
    }

    private static void ReadPattern(XElement e, Context ctx)
    {
        string? id = (string?)e.Attribute("id");
        foreach (var a in e.Attributes())
        {
            if (a.Name.LocalName is not ("id" or "width" or "height" or "x" or "y" or "patternUnits") && !a.IsNamespaceDeclaration)
                ctx.Report.Attribute("pattern", a.Name.LocalName);
        }
        if (string.IsNullOrEmpty(id))
        {
            ctx.Report.Errors.Add("pattern without an id");
            return;
        }

        var first = e.Elements().FirstOrDefault();
        var paint = SvgPaint.None;
        float opacity = 1f;
        if (first is not null)
        {
            paint = ReadPaint(((string?)first.Attribute("fill") ?? "black").Trim(), ctx.Report);
            opacity = ReadOpacity(first, "opacity", ctx.Report) * ReadOpacity(first, "fill-opacity", ctx.Report);
        }
        ctx.Patterns[id] = new SvgPattern { Id = id, Fallback = paint, FallbackOpacity = opacity };
    }

    private static SvgViewBox ReadViewBox(XElement root, SvgParseReport report)
    {
        string? vb = (string?)root.Attribute("viewBox");
        if (vb is not null)
        {
            var parts = vb.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 4
                && TryFloat(parts[0], out float x) && TryFloat(parts[1], out float y)
                && TryFloat(parts[2], out float w) && TryFloat(parts[3], out float h))
            {
                return new SvgViewBox(x, y, w, h);
            }
            report.Errors.Add($"bad viewBox '{vb}'");
        }
        return new SvgViewBox(0, 0, Number(root, "width", 0, report), Number(root, "height", 0, report));
    }

    /// <summary>
    /// Reads a transform list. SVG applies the list right to left to a point, so with System.Numerics'
    /// row vectors the combined matrix is built by multiplying each new item on the left.
    /// </summary>
    public static Matrix3x2 ParseTransform(string? text, SvgParseReport? report = null)
    {
        var result = Matrix3x2.Identity;
        if (string.IsNullOrWhiteSpace(text)) return result;

        int i = 0;
        while (i < text.Length)
        {
            while (i < text.Length && (char.IsWhiteSpace(text[i]) || text[i] == ',')) i++;
            if (i >= text.Length) break;
            int open = text.IndexOf('(', i), close = open < 0 ? -1 : text.IndexOf(')', open);
            if (open < 0 || close < 0)
            {
                report?.Errors.Add($"bad transform '{text}'");
                break;
            }
            string name = text[i..open].Trim();
            var args = text[(open + 1)..close].Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
            var a = new float[args.Length];
            bool ok = true;
            for (int k = 0; k < args.Length; k++) ok &= TryFloat(args[k], out a[k]);

            Matrix3x2? m = null;
            if (ok)
            {
                m = name switch
                {
                    "translate" when a.Length is 1 or 2 => Matrix3x2.CreateTranslation(a[0], a.Length == 2 ? a[1] : 0),
                    "scale" when a.Length is 1 or 2 => Matrix3x2.CreateScale(a[0], a.Length == 2 ? a[1] : a[0]),
                    "rotate" when a.Length == 1 => Matrix3x2.CreateRotation(a[0] * MathF.PI / 180f),
                    "rotate" when a.Length == 3 => Matrix3x2.CreateRotation(a[0] * MathF.PI / 180f, new Vector2(a[1], a[2])),
                    "skewX" when a.Length == 1 => Matrix3x2.CreateSkew(a[0] * MathF.PI / 180f, 0),
                    "skewY" when a.Length == 1 => Matrix3x2.CreateSkew(0, a[0] * MathF.PI / 180f),
                    "matrix" when a.Length == 6 => new Matrix3x2(a[0], a[1], a[2], a[3], a[4], a[5]),
                    _ => null,
                };
            }
            if (m is null) report?.Errors.Add($"unsupported transform '{text[i..(close + 1)]}'");
            else result = m.Value * result;
            i = close + 1;
        }
        return result;
    }

    private static Matrix3x2 ReadTransform(XElement e, SvgParseReport report) => ParseTransform((string?)e.Attribute("transform"), report);

    private static float ReadOpacity(XElement e, string name, SvgParseReport report) => Clamp01(Number(e, name, 1, report));

    private static float Number(XElement e, string name, float fallback, SvgParseReport report)
    {
        string? text = (string?)e.Attribute(name);
        return text is null ? fallback : ParseFloat(text, fallback, name, report);
    }

    /// <summary>A number that may be written as a percentage ("50%" = 0.5).</summary>
    private static float Fraction(XElement e, string name, float fallback, SvgParseReport report)
    {
        string? text = ((string?)e.Attribute(name))?.Trim();
        if (text is null) return fallback;
        if (text.EndsWith('%')) return ParseFloat(text[..^1], fallback * 100, name, report) / 100f;
        return ParseFloat(text, fallback, name, report);
    }

    private static float ParseFloat(string text, float fallback, string what, SvgParseReport report)
    {
        text = text.Trim();
        if (text.EndsWith("px", StringComparison.Ordinal)) text = text[..^2];
        if (TryFloat(text, out float v)) return v;
        report.Errors.Add($"bad number '{text}' for {what}");
        return fallback;
    }

    private static bool TryFloat(string text, out float value) =>
        float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && float.IsFinite(value);

    private static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
}
