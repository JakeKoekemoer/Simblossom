using System.Numerics;
using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Svg;

/// <summary>
/// Paints a <see cref="DrawList"/> onto any <see cref="ICanvas"/>. It only reads the list: nothing here changes
/// game state, and nothing is allocated per call. Used when filling the bitmap cache, not every frame.
/// </summary>
public static class SvgPainter
{
    public static void Draw(ICanvas canvas, DrawList list, in Matrix3x2 transform)
    {
        canvas.SaveState();
        canvas.ConcatenateTransform(transform);

        var ops = list.Ops;
        for (int i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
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
