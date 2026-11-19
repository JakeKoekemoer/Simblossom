using System.Globalization;
using System.Text.RegularExpressions;
using Simblossom.Contracts;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>
/// P15.6: anything baked into the base map is drawn before every sprite, so a baked object that stands in front of a building
/// is cut off by it (the bee skep at the greenhouse, the barrel at the tool shed, the crates by the cottage, the order box by the coop).
/// Such objects are sprites now. This reads the real base map and holds the line: nothing baked may overlap a building's hit box
/// unless it lies wholly inside it, is behind the building, or is a flat patch of ground.
/// </summary>
public class BakedMapPropTests
{
    private const float OriginX = 760, OriginY = 200;

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "assets", "scenes"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }

    private static double Num(string el, string name)
    {
        var m = Regex.Match(el, $@"\s{name}=""(-?[\d.]+)""");
        return m.Success ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
    }

    private static (double X0, double Y0, double X1, double Y1)? PathBox(string d)
    {
        var tokens = Regex.Matches(d, @"[a-zA-Z]|-?\d*\.?\d+(?:e-?\d+)?").Select(t => t.Value).ToArray();
        int i = 0; char cmd = ' '; double x = 0, y = 0, sx = 0, sy = 0;
        var xs = new List<double>(); var ys = new List<double>();
        double Next() => double.Parse(tokens[i++], CultureInfo.InvariantCulture);
        void Add(double px, double py) { xs.Add(px); ys.Add(py); }
        while (i < tokens.Length)
        {
            if (char.IsLetter(tokens[i][0])) cmd = tokens[i++][0];
            bool rel = char.IsLower(cmd);
            switch (char.ToUpperInvariant(cmd))
            {
                case 'M': { double nx = Next(), ny = Next(); x = rel ? x + nx : nx; y = rel ? y + ny : ny; sx = x; sy = y; Add(x, y); cmd = rel ? 'l' : 'L'; break; }
                case 'L': { double nx = Next(), ny = Next(); x = rel ? x + nx : nx; y = rel ? y + ny : ny; Add(x, y); break; }
                case 'H': { double nx = Next(); x = rel ? x + nx : nx; Add(x, y); break; }
                case 'V': { double ny = Next(); y = rel ? y + ny : ny; Add(x, y); break; }
                case 'Q': { double cx = Next(), cy = Next(), nx = Next(), ny = Next(); Add(rel ? x + cx : cx, rel ? y + cy : cy); x = rel ? x + nx : nx; y = rel ? y + ny : ny; Add(x, y); break; }
                case 'C': { double a = Next(), b = Next(), c = Next(), e = Next(), nx = Next(), ny = Next(); Add(rel ? x + a : a, rel ? y + b : b); Add(rel ? x + c : c, rel ? y + e : e); x = rel ? x + nx : nx; y = rel ? y + ny : ny; Add(x, y); break; }
                case 'A': { double rx = Next(); Next(); Next(); Next(); Next(); double nx = Next(), ny = Next(); x = rel ? x + nx : nx; y = rel ? y + ny : ny; Add(x - rx, y); Add(x + rx, y); Add(x, y); break; }
                case 'Z': x = sx; y = sy; break;
                default: i++; break;
            }
        }
        return xs.Count == 0 ? null : (xs.Min(), ys.Min(), xs.Max(), ys.Max());
    }

    private static (double X0, double Y0, double X1, double Y1)? BoxOf(string el)
    {
        if (el.StartsWith("<ellipse")) return (Num(el, "cx") - Num(el, "rx"), Num(el, "cy") - Num(el, "ry"), Num(el, "cx") + Num(el, "rx"), Num(el, "cy") + Num(el, "ry"));
        if (el.StartsWith("<circle")) return (Num(el, "cx") - Num(el, "r"), Num(el, "cy") - Num(el, "r"), Num(el, "cx") + Num(el, "r"), Num(el, "cy") + Num(el, "r"));
        var d = Regex.Match(el, @"\sd=""([^""]+)""");
        return el.StartsWith("<path") && d.Success ? PathBox(d.Groups[1].Value) : null;
    }

    [Fact]
    public void NothingBakedIntoTheMap_IsCutOffByABuilding()
    {
        string svg = File.ReadAllText(Path.Combine(RepoRoot(), "assets", "scenes", "farm_world_map_nobuildings.svg"));
        svg = svg[(svg.IndexOf("</defs>", StringComparison.Ordinal) + 7)..];
        var layout = WalkingFarm.Layout;
        var problems = new List<string>();
        foreach (Match m in Regex.Matches(svg, @"<(path|ellipse|circle)\b[^>]*>"))
        {
            string el = m.Value;
            if (el.Contains("81955f")) continue; // grass tufts
            if (el.Contains("#b4ca8a") || el.Contains("fill-opacity") || el.Contains("#b5966a")) continue; // flat ground tints, shadows and the dirt paths
            var box = BoxOf(el);
            if (box is null) continue;
            var (x0, y0, x1, y1) = box.Value;
            x0 += OriginX; x1 += OriginX; y0 += OriginY; y1 += OriginY;
            if ((x1 - x0) * (y1 - y0) > 12000) continue; // roads and fields: ground
            foreach (var b in layout.Buildings.Values)
            {
                var h = b.HitBox;
                bool overlap = x0 < h.Right && x1 > h.X && y0 < h.Bottom && y1 > h.Y;
                bool inside = x0 >= h.X && x1 <= h.Right && y0 >= h.Y && y1 <= h.Bottom;
                bool behind = y1 <= DrawOrder.Building(b);
                if (overlap && !inside && !behind) problems.Add($"{b.Id}: {el[..Math.Min(el.Length, 70)]} box {x0:0},{y0:0},{x1:0},{y1:0}");
            }
        }
        Assert.Empty(problems);
    }

    [Fact]
    public void EveryLiftedProp_HasItsArtOnDisk_AndStandsInFrontOfTheBuildingItOverlaps()
    {
        var layout = WalkingFarm.Layout;
        Assert.NotEmpty(layout.MapProps);
        foreach (var prop in layout.MapProps)
        {
            Assert.True(File.Exists(Path.Combine(RepoRoot(), "assets", prop.Asset + ".svg")), prop.Asset);
            // The building it belongs beside is the one its art overlaps most (a few transparent pixels of another's box do not count).
            var owner = layout.Buildings.Values
                .Select(b => (b, area: Math.Max(0, Math.Min(prop.Rect.Right, b.HitBox.Right) - Math.Max(prop.Rect.X, b.HitBox.X)) * Math.Max(0, Math.Min(prop.Rect.Bottom, b.HitBox.Bottom) - Math.Max(prop.Rect.Y, b.HitBox.Y))))
                .MaxBy(t => t.area);
            Assert.True(owner.area > 0, prop.Asset + " stands beside no building");
            Assert.True(DrawOrder.FromMap(prop) > DrawOrder.Building(owner.b), $"{prop.Asset} against {owner.b.Id}");
        }
    }
}
