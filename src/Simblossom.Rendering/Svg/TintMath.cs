namespace Simblossom.Rendering.Svg;

/// <summary>The two colours a tintable asset takes: slot 1 (#TINT1, the body) and slot 2 (#TINT2, belly and fins).</summary>
public readonly record struct TintSet(SvgColor Tint1, SvgColor Tint2)
{
    /// <summary>Slot 1 from an HSL colour (hue degrees, saturation and lightness in percent); slot 2 is the body lightened by 18 percent.</summary>
    public static TintSet FromHsl(int h, int s, int l)
    {
        var body = TintMath.HslToRgb(h, s, l);
        return new TintSet(body, TintMath.Lighten(body, 0.18f));
    }
}

/// <summary>Colour maths for the per-catch tints (SB-12), and the buckets that keep the bitmap cache bounded.</summary>
public static class TintMath
{
    public const int HueSteps = 24, SaturationSteps = 4, LightnessSteps = 4;

    /// <summary>384 buckets: 24 hues x 4 saturations x 4 lightnesses.</summary>
    public const int BucketCount = HueSteps * SaturationSteps * LightnessSteps;

    /// <summary>HSL to RGB. Hue wraps (360 is 0); saturation and lightness are clamped to 0..100 percent.</summary>
    public static SvgColor HslToRgb(int hueDegrees, int saturationPercent, int lightnessPercent)
    {
        double h = ((hueDegrees % 360) + 360) % 360 / 60.0;
        double s = Math.Clamp(saturationPercent, 0, 100) / 100.0, l = Math.Clamp(lightnessPercent, 0, 100) / 100.0;
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h % 2 - 1));
        double m = l - c / 2;
        (double r, double g, double b) = (int)h switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        static byte B(double v) => (byte)Math.Clamp((int)Math.Round(v * 255), 0, 255);
        return new SvgColor(B(r + m), B(g + m), B(b + m));
    }

    /// <summary>Mixes a colour towards white by the fraction (0.18 is "lightened by 18 percent").</summary>
    public static SvgColor Lighten(SvgColor c, float fraction)
    {
        byte Mix(byte v) => (byte)Math.Clamp((int)Math.Round(v + (255 - v) * fraction), 0, 255);
        return new SvgColor(Mix(c.R), Mix(c.G), Mix(c.B));
    }

    /// <summary>The bucket of a colour: hue in 24 steps of 15 degrees (359 is 23, 360 wraps to 0), saturation and lightness in 4 steps of 25 percent each.</summary>
    public static int Bucket(int hueDegrees, int saturationPercent, int lightnessPercent)
    {
        int hue = ((hueDegrees % 360) + 360) % 360 / (360 / HueSteps);
        int sat = Math.Clamp(Math.Clamp(saturationPercent, 0, 100) * SaturationSteps / 100, 0, SaturationSteps - 1);
        int light = Math.Clamp(Math.Clamp(lightnessPercent, 0, 100) * LightnessSteps / 100, 0, LightnessSteps - 1);
        return (hue * SaturationSteps + sat) * LightnessSteps + light;
    }

    /// <summary>The middle of a bucket as HSL: the colour its cached bitmap is drawn in.</summary>
    public static (int H, int S, int L) BucketCentre(int bucket)
    {
        bucket = Math.Clamp(bucket, 0, BucketCount - 1);
        int light = bucket % LightnessSteps, sat = bucket / LightnessSteps % SaturationSteps, hue = bucket / (LightnessSteps * SaturationSteps);
        return (hue * (360 / HueSteps) + (360 / HueSteps) / 2, sat * (100 / SaturationSteps) + (100 / SaturationSteps) / 2, light * (100 / LightnessSteps) + (100 / LightnessSteps) / 2);
    }

    /// <summary>The tints for a bucket (its centre colour, with slot 2 lightened).</summary>
    public static TintSet TintsForBucket(int bucket)
    {
        var (h, s, l) = BucketCentre(bucket);
        return TintSet.FromHsl(h, s, l);
    }
}
