using System.Globalization;
using System.Text;
using Simblossom.Contracts;

namespace Simblossom.Rendering;

/// <summary>
/// 32.5: the ground and the cliff of a play space, drawn in code in the design's ink-outline style (a warm brown line round soft flat colour)
/// as SVG text in world units, then compiled like any other art and baked into the ground tiles. The cliff comes from the same
/// <see cref="CliffArc"/> the walking blockers come from, so the face you see is the face that stops you. No new files: nothing to extract, nothing to ship.
/// </summary>
public static class SpaceArt
{
    private const string Ink = "#5A4334";

    /// <summary>The ground colour of a space: soft green for the forest, sandy for the quarry, cool grey for the mine.</summary>
    public static (string Base, string Patch, string Fleck) Palette(string ground) => ground switch
    {
        "forest" => ("#9DB878", "#8DAA69", "#B7CC92"),
        "quarry" => ("#CFC5AC", "#C2B79C", "#DDD4BE"),
        "iron_mine" => ("#B4B1AA", "#A5A29B", "#C6C3BC"),
        _ => ("#A5BF7A", "#97B26D", "#B5CC8C"),
    };

    /// <summary>The meadow colour the canvas shows before a tile is ready.</summary>
    public static string BackgroundOf(string ground) => Palette(ground).Base;

    /// <summary>
    /// The ground: the base colour over the whole map with soft patches and flecks scattered by a hash of their place (never by chance, so a
    /// space looks the same every visit). Covers a margin past the edge, where the trees stand.
    /// </summary>
    public static string GroundSvg(PlaySpace space)
    {
        const float Margin = 600;
        var (back, patch, fleck) = Palette(space.Ground);
        float w = space.Layout.Width, h = space.Layout.Height;
        var sb = Header(-Margin, -Margin, w + 2 * Margin, h + 2 * Margin);
        sb.Append($"<rect x=\"{N(-Margin)}\" y=\"{N(-Margin)}\" width=\"{N(w + 2 * Margin)}\" height=\"{N(h + 2 * Margin)}\" fill=\"{back}\"></rect>");

        int step = 46;
        for (int row = -2; row * step < h + 80; row++)
        {
            for (int col = -2; col * step < w + 80; col++)
            {
                uint hash = Hash(col, row, space.Id.Length * 31 + space.Ground.Length);
                float x = col * step + (hash % 37) - 4, y = row * step + ((hash >> 8) % 37) - 4;
                switch (hash % 5)
                {
                    case 0:
                        sb.Append($"<ellipse cx=\"{N(x)}\" cy=\"{N(y)}\" rx=\"{N(16 + hash % 9)}\" ry=\"{N(7 + (hash >> 5) % 5)}\" fill=\"{patch}\" fill-opacity=\"0.55\"></ellipse>");
                        break;
                    case 1:
                        sb.Append($"<path d=\"M{N(x)} {N(y)} l-3 -5 M{N(x + 3)} {N(y)} l0 -6 M{N(x + 6)} {N(y)} l3 -5\" fill=\"none\" stroke=\"{fleck}\" stroke-width=\"1.4\" stroke-linecap=\"round\"></path>");
                        break;
                }
            }
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>
    /// A half-crescent cliff face: a lighter top where the rock is flat, the dark face below it with the outline of the band, and three strata lines along it.
    /// The band is the <see cref="CliffArc.Outline"/>; the top is the same shape lifted by <see cref="TopLift"/>.
    /// </summary>
    public static string CliffSvg(PlaySpace space)
    {
        var cliff = space.Cliff ?? throw new ArgumentException($"The space '{space.Id}' has no cliff.");
        var (face, top, strata) = space.Ground == "iron_mine" ? ("#6F7078", "#8C8D96", "#565760") : ("#8A8173", "#A89E8C", "#6E6659");
        var outline = cliff.Outline(36);
        float w = space.Layout.Width, h = space.Layout.Height;
        var sb = Header(-100, -100, w + 200, h + 200);

        // The flat top, lifted: it shows over the band's back edge as a ledge.
        sb.Append($"<path d=\"{Polygon(outline, 0, -TopLift)}\" fill=\"{top}\" stroke=\"{Ink}\" stroke-width=\"2.4\" stroke-linejoin=\"round\"></path>");
        // The face.
        sb.Append($"<path d=\"{Polygon(outline, 0, 0)}\" fill=\"{face}\" stroke=\"{Ink}\" stroke-width=\"2.6\" stroke-linejoin=\"round\"></path>");

        // Strata: arcs part-way across the band, so the face reads as layered rock and not a flat shape.
        for (int k = 1; k <= 3; k++)
        {
            float inset = cliff.Thickness * k / 4f;
            var line = new CliffArc(cliff.CentreX, cliff.CentreY, cliff.RadiusX, cliff.RadiusY, 0, cliff.StartDegrees + 6 * k, cliff.EndDegrees - 6 * k).Outline(36);
            var points = new List<Pt>();
            for (int i = 0; i <= 36; i++)
            {
                double degrees = cliff.StartDegrees + 6 * k + (cliff.EndDegrees - cliff.StartDegrees - 12 * k) * i / 36.0;
                double radians = degrees * Math.PI / 180.0;
                points.Add(new Pt(cliff.CentreX + (float)Math.Cos(radians) * (cliff.RadiusX - inset), cliff.CentreY + (float)Math.Sin(radians) * (cliff.RadiusY - inset * cliff.RadiusY / cliff.RadiusX)));
            }
            sb.Append($"<path d=\"{Line(points)}\" fill=\"none\" stroke=\"{strata}\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\" stroke-opacity=\"0.7\"></path>");
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>How far the flat top of the cliff stands above its face, in world units.</summary>
    public const float TopLift = 16;

    private static StringBuilder Header(float x, float y, float w, float h) =>
        new StringBuilder().Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{N(x)} {N(y)} {N(w)} {N(h)}\" width=\"{N(w)}\" height=\"{N(h)}\">");

    private static string Polygon(IReadOnlyList<Pt> points, float dx, float dy)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < points.Count; i++) sb.Append(i == 0 ? 'M' : 'L').Append(N(points[i].X + dx)).Append(' ').Append(N(points[i].Y + dy)).Append(' ');
        return sb.Append('Z').ToString();
    }

    private static string Line(IReadOnlyList<Pt> points)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < points.Count; i++) sb.Append(i == 0 ? 'M' : 'L').Append(N(points[i].X)).Append(' ').Append(N(points[i].Y)).Append(' ');
        return sb.ToString().TrimEnd();
    }

    private static string N(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static uint Hash(int a, int b, int salt)
    {
        uint h = unchecked((uint)(a * 374761393) ^ (uint)(b * 668265263) ^ (uint)(salt * 1442695041));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return h ^ (h >> 16);
    }
}
