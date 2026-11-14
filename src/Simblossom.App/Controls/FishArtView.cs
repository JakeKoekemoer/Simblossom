using Simblossom.Contracts;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.App.Controls;

/// <summary>
/// A caught fish drawn from its own colour (SB-11). The shape follows the species' family; the colour is the fish's HSL, so no two look
/// quite alike. SB-12 replaces the body with the tintable SVG art; the interface stays the same.
/// </summary>
public sealed class FishArtView : GraphicsView, IDrawable
{
    private readonly FishRow _fish;

    public FishArtView(FishRow fish, double size)
    {
        _fish = fish;
        Drawable = this;
        WidthRequest = size * 1.5;
        HeightRequest = size;
        InputTransparent = true;
    }

    public static Color BodyColour(FishRow fish) => fish.FixedColours
        ? Color.FromArgb("#D9B25E")
        : Color.FromHsla(fish.Hue / 360.0, fish.Saturation / 100.0, fish.Lightness / 100.0);

    /// <summary>An ink-only outline for a fish not caught yet (the almanac).</summary>
    public bool Silhouette { get; init; }

    public void Draw(ICanvas canvas, RectF dirty)
    {
        if (Silhouette)
        {
            DrawSilhouette(canvas, dirty);
            return;
        }
        if (TryDrawArt(canvas, dirty)) return;
        DrawFallback(canvas, dirty);
    }

    /// <summary>The tintable SVG body from the bitmap cache: one bitmap per colour bucket and pattern (SB-12).</summary>
    private bool TryDrawArt(ICanvas canvas, RectF dirty)
    {
        if (_fish.ArtKey.Length == 0 || Ui.Catalog is null || Ui.Cache is null) return false;
        var doc = Ui.Catalog.GetDocument(_fish.ArtKey);
        if (doc is null) return false;

        bool tintable = doc.TintSlots.Count > 0;
        int bucket = tintable ? TintMath.Bucket(_fish.Hue, _fish.Saturation, _fish.Lightness) : 0;
        int pattern = doc.Variants.Count > 0 ? doc.Variants[_fish.PatternSeed % doc.Variants.Count] : -1;
        var vb = doc.ViewBox;
        float fit = Math.Min(dirty.Width / vb.Width, dirty.Height / vb.Height);
        if (fit <= 0) return true;
        float pixelScale = fit * Ui.Density;
        var image = Ui.Cache.GetTinted(_fish.ArtKey, vb,
            () => DrawListCompiler.Compile(doc, tintable ? TintMath.TintsForBucket(bucket) : null, pattern), bucket, pattern, pixelScale);
        float w = vb.Width * fit, h = vb.Height * fit;
        canvas.DrawImage(image, (dirty.Width - w) / 2, (dirty.Height - h) / 2, w, h);
        return true;
    }

    private void DrawSilhouette(ICanvas canvas, RectF dirty)
    {
        float w = dirty.Width, h = dirty.Height;
        float cx = w * 0.46f, cy = h / 2;
        var (fw, fh) = Family(_fish.Shape);
        float bodyW = w * 0.62f * fw, bodyH = h * 0.5f * fh;
        canvas.FillColor = Palette.Ink.WithAlpha(0.22f);
        canvas.FillEllipse(cx - bodyW / 2, cy - bodyH / 2, bodyW, bodyH);
        var tail = new PathF();
        tail.MoveTo(cx + bodyW * 0.42f, cy);
        tail.LineTo(cx + bodyW * 0.42f + w * 0.2f, cy - bodyH * 0.55f);
        tail.LineTo(cx + bodyW * 0.42f + w * 0.2f, cy + bodyH * 0.55f);
        tail.Close();
        canvas.FillPath(tail);
    }

    private void DrawFallback(ICanvas canvas, RectF dirty)
    {
        float w = dirty.Width, h = dirty.Height;
        float cx = w * 0.46f, cy = h / 2;
        float bodyW = w * 0.62f * Family(_fish.Shape).Width, bodyH = h * 0.5f * Family(_fish.Shape).Height;
        var body = BodyColour(_fish);
        var belly = body.WithLuminosity(Math.Min(1f, body.GetLuminosity() + 0.18f));

        // Tail
        var tail = new PathF();
        tail.MoveTo(cx + bodyW * 0.42f, cy);
        tail.LineTo(cx + bodyW * 0.42f + w * 0.2f, cy - bodyH * 0.55f);
        tail.LineTo(cx + bodyW * 0.42f + w * 0.2f, cy + bodyH * 0.55f);
        tail.Close();
        canvas.FillColor = _fish.FixedColours ? Color.FromArgb("#EE97A3") : belly;
        canvas.FillPath(tail);
        canvas.StrokeColor = Palette.Ink;
        canvas.StrokeSize = 1.4f;
        canvas.DrawPath(tail);

        // Body and belly
        canvas.FillColor = body;
        canvas.FillEllipse(cx - bodyW / 2, cy - bodyH / 2, bodyW, bodyH);
        canvas.FillColor = belly;
        canvas.FillEllipse(cx - bodyW * 0.42f, cy + bodyH * 0.06f, bodyW * 0.84f, bodyH * 0.36f);
        canvas.StrokeColor = Palette.Ink;
        canvas.StrokeSize = 1.6f;
        canvas.DrawEllipse(cx - bodyW / 2, cy - bodyH / 2, bodyW, bodyH);

        // Pattern: plain, spots or stripes from the seed.
        canvas.StrokeColor = Palette.Ink.WithAlpha(0.55f);
        canvas.FillColor = Palette.Ink.WithAlpha(0.45f);
        switch (_fish.PatternSeed % 3)
        {
            case 1:
                for (int i = 0; i < 3; i++) canvas.FillCircle(cx - bodyW * 0.15f + i * bodyW * 0.17f, cy - bodyH * 0.12f + (i % 2) * bodyH * 0.14f, h * 0.035f);
                break;
            case 2:
                for (int i = 0; i < 3; i++) canvas.DrawLine(cx - bodyW * 0.12f + i * bodyW * 0.16f, cy - bodyH * 0.32f, cx - bodyW * 0.12f + i * bodyW * 0.16f, cy + bodyH * 0.28f);
                break;
        }

        // Eye
        canvas.FillColor = Palette.Page;
        canvas.FillCircle(cx - bodyW * 0.3f, cy - bodyH * 0.1f, h * 0.06f);
        canvas.FillColor = Palette.Ink;
        canvas.FillCircle(cx - bodyW * 0.31f, cy - bodyH * 0.1f, h * 0.032f);
    }

    private static (float Width, float Height) Family(string shape) => shape switch
    {
        "slim" => (1.0f, 0.62f),
        "long" => (1.2f, 0.5f),
        "big" => (1.0f, 1.0f),
        _ => (0.9f, 0.85f),
    };
}
