using AndroidPaint = Android.Graphics.Paint;
using AndroidRectF = Android.Graphics.RectF;
using Android.Graphics;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using Simblossom.Rendering;

namespace Simblossom.App;

/// <summary>
/// P30.12: draws a picture straight onto the Android canvas with one reused rectangle and paint, instead of MAUI's
/// <c>DrawImage</c>, which makes two Java rectangles per picture. Used only when the canvas is the usual one (a scaling canvas
/// over MAUI's platform canvas, checked in the MAUI Graphics 10.0.110 assembly) and nothing but plain drawing is asked for;
/// the caller keeps the normal call for see-through or mirrored draws (their state is in the canvas); anything else, or any exception, returns false and the normal call draws it.
/// </summary>
internal static class AndroidImageBlitter
{
    [ThreadStatic] private static AndroidRectF? _target;
    [ThreadStatic] private static AndroidPaint? _paint;
    private static volatile bool _broken;

    public static void Install() => ImageBlit.Fast = TryDraw;

    private static bool TryDraw(ICanvas canvas, Microsoft.Maui.Graphics.IImage image, float x, float y, float w, float h)
    {
        if (_broken) return false;
        try
        {
            if (canvas is not ScalingCanvas scaling || scaling.Wrapped is not PlatformCanvas platform || image is not PlatformImage picture) return false;

            var bitmap = picture.PlatformRepresentation;
            var native = platform.Canvas;
            if (bitmap is null || native is null || bitmap.IsRecycled) return false;

            float s = scaling.DisplayScale;
            var target = _target ??= new AndroidRectF();
            var paint = _paint ??= new AndroidPaint(PaintFlags.FilterBitmap);
            target.Set(x * s, y * s, (x + w) * s, (y + h) * s);
            native.DrawBitmap(bitmap, null, target, paint);
            return true;
        }
        catch (Exception ex)
        {
            _broken = true;   // never try again this run: the normal call takes over
            Diagnostics.Error("Fast image draw", ex);
            return false;
        }
    }
}
