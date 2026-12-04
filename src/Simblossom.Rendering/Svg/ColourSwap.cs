namespace Simblossom.Rendering.Svg;

/// <summary>What a recolourable piece of art is made of: its main colour, and the shade colours drawn with it (a darker line, a fold).</summary>
/// <param name="Main">The colour of the body of the piece, exactly as it is in the art.</param>
/// <param name="Shades">The other colours of the same piece that should follow the main one. The outline and any accent colours are left out, so they never change.</param>
public sealed record SwapRule(SvgColor Main, IReadOnlyList<SvgColor> Shades);

/// <summary>
/// Recolouring a piece without changing the approved art: the compiler swaps colours as it draws (see
/// <see cref="DrawListCompiler.Compile(SvgDocument, TintSet?, int, IReadOnlyDictionary{SvgColor, SvgColor}?)"/>), and this works out which
/// colour goes where. The main colour becomes the chosen colour; each shade becomes the chosen colour moved by the same amount of
/// lightness that it was away from the main colour, so a darker line stays a darker line.
/// </summary>
public static class ColourSwap
{
    /// <summary>Shades never get closer than this to black or white, so a very dark or very light choice still shows its lines.</summary>
    private const double Margin = 0.06;

    public static IReadOnlyDictionary<SvgColor, SvgColor> Build(SwapRule rule, SvgColor target)
    {
        var swap = new Dictionary<SvgColor, SvgColor> { [rule.Main] = target };
        var (_, _, mainLightness) = ToHsl(rule.Main);
        var (targetHue, targetSaturation, targetLightness) = ToHsl(target);

        foreach (var shade in rule.Shades)
        {
            if (swap.ContainsKey(shade)) continue;
            var (_, _, shadeLightness) = ToHsl(shade);
            double lightness = Math.Clamp(targetLightness + (shadeLightness - mainLightness), Margin, 1 - Margin);
            // A shade of the target itself (the target is the main colour) is left exactly as it was.
            swap[shade] = target == rule.Main ? shade : FromHsl(targetHue, targetSaturation, lightness);
        }
        return swap;
    }

    private static (double H, double S, double L) ToHsl(SvgColor c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        double l = (max + min) / 2;
        if (d < 1e-9) return (0, 0, l);
        double s = d / (1 - Math.Abs(2 * l - 1));
        double h = max == r ? ((g - b) / d) % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return ((h * 60 + 360) % 360, s, l);
    }

    private static SvgColor FromHsl(double hue, double saturation, double lightness)
    {
        double c = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        double hp = hue / 60.0;
        double x = c * (1 - Math.Abs(hp % 2 - 1));
        (double r, double g, double b) = (int)hp switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        double m = lightness - c / 2;
        static byte B(double v) => (byte)Math.Clamp((int)Math.Round(v * 255), 0, 255);
        return new SvgColor(B(r + m), B(g + m), B(b + m));
    }
}
