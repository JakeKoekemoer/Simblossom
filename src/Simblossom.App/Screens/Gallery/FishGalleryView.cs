using Simblossom.App.Controls;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.App.Screens.Gallery;

/// <summary>
/// Debug-only (SB-12): every fish body in six sample tints and all three patterns, drawn through the tintable renderer and the bitmap cache.
/// Each row is one body; the columns are six tints, with the pattern cycling plain, spots, stripes. The last row is the Golden Blossom Carp, which ignores the tint.
/// </summary>
public sealed class FishGalleryView : GraphicsView, IDrawable
{
    private static readonly string[] Bodies = ["fish/body_slim", "fish/body_round", "fish/body_long", "fish/body_big", "fish/blossom_carp"];
    private static readonly (int H, int S, int L)[] Tints = [(200, 25, 60), (95, 35, 50), (38, 60, 56), (8, 55, 52), (280, 30, 55), (45, 62, 63)];

    public FishGalleryView()
    {
        Drawable = this;
        BackgroundColor = Color.FromArgb("#F7EEDB");
    }

    public void Draw(ICanvas canvas, RectF dirty)
    {
        if (Ui.Catalog is null || Ui.Cache is null) return;
        float cellW = dirty.Width / Tints.Length, cellH = (dirty.Height - 24) / Bodies.Length;
        canvas.FontColor = Palette.Text;
        canvas.FontSize = 11;
        canvas.DrawString("Fish gallery: six tints x three patterns (plain, spots, stripes)", 8, 2, dirty.Width - 16, 18, HorizontalAlignment.Left, VerticalAlignment.Center);

        for (int row = 0; row < Bodies.Length; row++)
        {
            var doc = Ui.Catalog.GetDocument(Bodies[row]);
            if (doc is null) continue;
            for (int col = 0; col < Tints.Length; col++)
            {
                var (h, s, l) = Tints[col];
                bool tintable = doc.TintSlots.Count > 0;
                int bucket = tintable ? TintMath.Bucket(h, s, l) : 0;
                int pattern = doc.Variants.Count > 0 ? doc.Variants[col % doc.Variants.Count] : -1;
                var vb = doc.ViewBox;
                float fit = Math.Min((cellW - 8) / vb.Width, (cellH - 6) / vb.Height);
                float pixelScale = fit * Ui.Density;
                var image = Ui.Cache.GetTinted(Bodies[row], vb,
                    () => DrawListCompiler.Compile(doc, tintable ? TintMath.TintsForBucket(bucket) : null, pattern), bucket, pattern, pixelScale);
                float w = vb.Width * fit, hh = vb.Height * fit;
                canvas.DrawImage(image, col * cellW + (cellW - w) / 2, 24 + row * cellH + (cellH - hh) / 2, w, hh);
            }
        }
    }
}
