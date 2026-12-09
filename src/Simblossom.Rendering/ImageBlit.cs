using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering;

/// <summary>
/// P30.12 (Finding 4): the one way pictures are put on a canvas. On Android, MAUI's <c>DrawImage</c> makes two Java rectangle
/// objects for every picture drawn, which on a farm frame is several hundred. The app can install a faster drawer
/// (<see cref="Fast"/>) that reuses one; whenever it cannot draw (another kind of canvas, a see-through draw) this falls back to
/// the normal call, so the picture is always drawn the same way.
/// </summary>
public static class ImageBlit
{
    /// <summary>Draws and returns true, or returns false to leave the drawing to <see cref="ICanvas.DrawImage"/>. Set once at start-up.</summary>
    public static Func<ICanvas, IImage, float, float, float, float, bool>? Fast { get; set; }

    public static void Draw(ICanvas canvas, IImage image, float x, float y, float w, float h)
    {
        var fast = Fast;
        if (fast is not null && fast(canvas, image, x, y, w, h)) return;
        canvas.DrawImage(image, x, y, w, h);
    }
}
