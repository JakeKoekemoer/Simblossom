using System.Numerics;
using Microsoft.Maui.Graphics.Platform;
using Simblossom.Rendering;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.App;

/// <summary>
/// Fills the bitmap cache on Android: draws a draw list into an off-screen bitmap with MAUI Graphics'
/// own export context, so no extra graphics package is needed (SPEC §6.5 finding 4).
/// </summary>
public sealed class AndroidBitmapFactory : IBitmapFactory
{
    public Microsoft.Maui.Graphics.IImage Render(GroundScene scene, RectF source, int pixelWidth, int pixelHeight)
    {
        long drawing = Debugging.Perf.Start();
        using var context = new PlatformBitmapExportContext(pixelWidth, pixelHeight, 1f, 72, false, true);
        var canvas = context.Canvas;
        canvas.Antialias = true;
        GroundScene.Paint(canvas, scene.Layers, scene.Background, source, pixelWidth, pixelHeight);
        var image = context.Image;
        if (Microsoft.Maui.ApplicationModel.MainThread.IsMainThread) Debugging.Perf.Add("art: draw a ground tile", drawing);
        return image;
    }

    /// <summary>Decodes a painting no larger than the given size. The decoder skips whole pixels while reading (inSampleSize), so the full-size picture is never held.</summary>
    public Microsoft.Maui.Graphics.IImage Decode(Stream stream, int maxWidth, int maxHeight)
    {
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        var bytes = copy.GetBuffer();
        int length = (int)copy.Length;

        var bounds = new Android.Graphics.BitmapFactory.Options { InJustDecodeBounds = true };
        Android.Graphics.BitmapFactory.DecodeByteArray(bytes, 0, length, bounds);
        int sample = 1;
        while (bounds.OutWidth / (sample * 2) >= maxWidth && bounds.OutHeight / (sample * 2) >= maxHeight) sample *= 2;

        var options = new Android.Graphics.BitmapFactory.Options { InSampleSize = sample, InPreferredConfig = Android.Graphics.Bitmap.Config.Argb8888! };
        var bitmap = Android.Graphics.BitmapFactory.DecodeByteArray(bytes, 0, length, options)
            ?? throw new InvalidOperationException("The painting could not be decoded.");
        Microsoft.Maui.Graphics.IImage image = new PlatformImage(bitmap);
        if (image.Width > maxWidth || image.Height > maxHeight) image = image.Downsize(maxWidth, maxHeight, disposeOriginal: true);
        return image;
    }

    public Microsoft.Maui.Graphics.IImage Render(DrawList list, RectF source, int pixelWidth, int pixelHeight)
    {
        long drawing = Debugging.Perf.Start();
        // disposeBitmap: false — the bitmap outlives the context; the cache disposes the image when it evicts it.
        using var context = new PlatformBitmapExportContext(pixelWidth, pixelHeight, 1f, 72, false, true);

        float sx = pixelWidth / source.Width, sy = pixelHeight / source.Height;
        var transform = Matrix3x2.CreateTranslation(-source.X, -source.Y) * Matrix3x2.CreateScale(sx, sy);

        var canvas = context.Canvas;
        canvas.Antialias = true;
        SvgPainter.Draw(canvas, list, transform, source); // shapes outside the region are skipped
        var image = context.Image;
        if (Microsoft.Maui.ApplicationModel.MainThread.IsMainThread) Debugging.Perf.Add("art: draw a bitmap for the cache", drawing);
        return image;
    }
}
