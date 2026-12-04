using System.Numerics;
using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Svg;

/// <summary>
/// Paints a <see cref="DrawList"/> onto any <see cref="ICanvas"/>. It only reads the list: nothing here changes
/// game state, and nothing is allocated per call. Used when filling the bitmap cache, not every frame.
/// </summary>
public static class SvgPainter
{
    public static void Draw(ICanvas canvas, DrawList list, in Matrix3x2 transform) =>
        Draw(canvas, list, transform, null);

    /// <summary>
    /// Draws the list, leaving out every op whose bounds miss <paramref name="cull"/> (document coordinates).
    /// Map tiles use this so a tile only pays for the shapes that touch it.
    /// </summary>
    public static void Draw(ICanvas canvas, DrawList list, in Matrix3x2 transform, RectF? cull)
    {
        canvas.SaveState();
        ApplyTransform(canvas, transform);

        var ops = list.Ops;
        for (int i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            if (cull is { } box)
            {
                var b = op.Bounds;
                if (b.Right < box.Left || b.Left > box.Right || b.Bottom < box.Top || b.Top > box.Bottom) continue;
            }
            if (op.StrokeFirst)
            {
                if (op.HasStroke) Stroke(canvas, op);
                if (op.HasFill) Fill(canvas, op);
            }
            else
            {
                if (op.HasFill) Fill(canvas, op);
                if (op.HasStroke) Stroke(canvas, op);
            }
        }

        canvas.RestoreState();
    }

    /// <summary>
    /// Placement transforms are a scale and a move, so they are sent as Translate + Scale. On Android,
    /// ICanvas.ConcatenateTransform applied the scale twice (seen on the emulator in P2.6), so it is only used for
    /// the rare matrix with rotation or skew.
    /// </summary>
    public static void ApplyTransform(ICanvas canvas, in Matrix3x2 m)
    {
        if (m.IsIdentity) return;
        if (MathF.Abs(m.M12) < 1e-6f && MathF.Abs(m.M21) < 1e-6f)
        {
            if (m.M31 != 0 || m.M32 != 0) canvas.Translate(m.M31, m.M32);
            if (m.M11 != 1 || m.M22 != 1) canvas.Scale(m.M11, m.M22);
        }
        else
        {
            canvas.ConcatenateTransform(m);
        }
    }

    private static void Fill(ICanvas canvas, DrawOp op)
    {
        bool gradient = op.FillGradient is not null;
        if (gradient)
        {
            // A gradient shader stays on the canvas until the state is restored, so keep it inside its own save.
            canvas.SaveState();
            canvas.SetFillPaint(op.FillGradient!, op.GradientRect);
        }
        else
        {
            canvas.FillColor = op.FillColor!;
        }

        switch (op.Kind)
        {
            case DrawOpKind.Path:
                canvas.FillPath(op.Path!, op.Winding);
                break;
            case DrawOpKind.Ellipse:
                canvas.FillEllipse(op.Rect.X, op.Rect.Y, op.Rect.Width, op.Rect.Height);
                break;
            case DrawOpKind.Rect:
                if (op.CornerRadius > 0) canvas.FillRoundedRectangle(op.Rect.X, op.Rect.Y, op.Rect.Width, op.Rect.Height, op.CornerRadius);
                else canvas.FillRectangle(op.Rect.X, op.Rect.Y, op.Rect.Width, op.Rect.Height);
                break;
        }

        if (gradient) canvas.RestoreState();
    }

    private static void Stroke(ICanvas canvas, DrawOp op)
    {
        canvas.StrokeColor = op.StrokeColor!;
        canvas.StrokeSize = op.StrokeWidth;
        canvas.StrokeLineJoin = op.Join;
        canvas.StrokeLineCap = op.Cap;
        canvas.StrokeDashPattern = op.Dash!; // null clears the dash

        switch (op.Kind)
        {
            case DrawOpKind.Path:
                canvas.DrawPath(op.Path!);
                break;
            case DrawOpKind.Ellipse:
                canvas.DrawEllipse(op.Rect.X, op.Rect.Y, op.Rect.Width, op.Rect.Height);
                break;
            case DrawOpKind.Rect:
                if (op.CornerRadius > 0) canvas.DrawRoundedRectangle(op.Rect.X, op.Rect.Y, op.Rect.Width, op.Rect.Height, op.CornerRadius);
                else canvas.DrawRectangle(op.Rect.X, op.Rect.Y, op.Rect.Width, op.Rect.Height);
                break;
        }
    }
}
