using System.Globalization;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Assets;

/// <summary>
/// The safety net of Appendix E4: if an asset ever fails to load, draw a simple shape in the Hedgerow Tales style
/// (ink outline 1.6 units, round joins, a palette fill) sized to the footprint its family of keys uses.
/// </summary>
public static class FallbackArt
{
    private const string Ink = "#5A4334";
    private const string Leaf = "#5E8050";
    private const string Thatch = "#D9B25E";
    private const string Meadow = "#A5BF7A";
    private const string Soil = "#8A6A4E";
    private const string Timber = "#9C7650";

    public static DrawList Create(string key)
    {
        string family = key.Contains('/') ? key[..key.IndexOf('/')] : key;
        bool fence = key.Contains("fence", StringComparison.Ordinal);

        (float x, float y, float w, float h) = family switch
        {
            "crops" => (-48f, -130f, 96f, 156f),
            "farmer" => (-54f, -110f, 110f, 122f),
            "ui" => (0f, 0f, 48f, 48f),
            "produce" or "portraits" => (0f, 0f, 64f, 64f),
            "tiles" => (-47.4f, -10.2f, 94.6f, 70.4f),
            "buildings" => (-75f, -187f, 169.2f, 214f),
            "scenes" => (0f, 0f, 1024f, 1024f),
            _ => (-40f, -70f, 80f, 90f),
        };

        string shape;
        if (fence)
        {
            // A low rail across the footprint.
            shape = Rect(x + w * 0.08f, y + h * 0.62f, w * 0.84f, h * 0.14f, 3, Timber);
        }
        else if (family == "tiles")
        {
            // A ground diamond.
            float cx = x + w / 2, cy = y + h / 2;
            shape = Path($"M{N(cx)} {N(y + 2)} L{N(x + w - 2)} {N(cy)} L{N(cx)} {N(y + h - 2)} L{N(x + 2)} {N(cy)} Z",
                key.Contains("soil", StringComparison.Ordinal) ? Soil : Meadow);
        }
        else if (family == "scenes")
        {
            shape = Rect(x, y, w, h, 0, Meadow);
        }
        else
        {
            // A soft blob standing on the anchor point.
            string fill = family is "crops" or "props" ? Leaf : Thatch;
            float rx = w * 0.3f, ry = h * 0.3f;
            float cx = x + w / 2, cy = y + h * 0.6f;
            shape = $"<ellipse cx=\"{N(cx)}\" cy=\"{N(cy)}\" rx=\"{N(rx)}\" ry=\"{N(ry)}\" fill=\"{fill}\" {Outline}/>";
        }

        string svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{N(x)} {N(y)} {N(w)} {N(h)}\">{shape}</svg>";
        return DrawListCompiler.Compile(SvgParser.Parse(svg));
    }

    private static string Outline => $"stroke=\"{Ink}\" stroke-width=\"1.6\" stroke-linejoin=\"round\" stroke-linecap=\"round\"";

    private static string Rect(float x, float y, float w, float h, float r, string fill) =>
        $"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\" rx=\"{N(r)}\" fill=\"{fill}\" {Outline}/>";

    private static string Path(string d, string fill) => $"<path d=\"{d}\" fill=\"{fill}\" {Outline}/>";

    private static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}
