using System.Globalization;
using System.Numerics;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Text;

namespace Simblossom.Rendering.Tests;

/// <summary>A fake <see cref="ICanvas"/> that writes down every drawing call with the state it was made in.</summary>
public sealed class RecordingCanvas : ICanvas
{
    public sealed record Call(string Name, string Detail, Color? Color, Matrix3x2 Transform, float StrokeSize,
        LineJoin Join, LineCap Cap, float[]? Dash, Paint? Paint, RectF PaintRect)
    {
        public override string ToString() => $"{Name}({Detail})";
    }

    private sealed class State
    {
        public Matrix3x2 Transform = Matrix3x2.Identity;
        public Color Fill = Colors.White;
        public Color Stroke = Colors.Black;
        public float StrokeSize = 1;
        public LineJoin Join = LineJoin.Miter;
        public LineCap Cap = LineCap.Butt;
        public float[]? Dash;
        public Paint? Paint;
        public RectF PaintRect;

        public State Clone() => (State)MemberwiseClone();
    }

    private readonly Stack<State> _stack = new();
    private State _s = new();

    public List<Call> Calls { get; } = [];

    public int SaveCount { get; private set; }

    public int RestoreCount { get; private set; }

    public IEnumerable<string> Names => Calls.Select(c => c.Name);

    private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    private void Fill(string name, string detail) =>
        Calls.Add(new Call(name, detail, _s.Paint is null ? _s.Fill : null, _s.Transform, 0, default, default, null, _s.Paint, _s.PaintRect));

    private void Stroke(string name, string detail) =>
        Calls.Add(new Call(name, detail, _s.Stroke, _s.Transform, _s.StrokeSize, _s.Join, _s.Cap, _s.Dash, null, default));

    public float DisplayScale { get; set; } = 1;
    public float StrokeSize { set => _s.StrokeSize = value; }
    public float MiterLimit { set { } }
    public Color StrokeColor { set => _s.Stroke = value; }
    public LineCap StrokeLineCap { set => _s.Cap = value; }
    public LineJoin StrokeLineJoin { set => _s.Join = value; }
    public float[] StrokeDashPattern { set => _s.Dash = value; }
    public float StrokeDashOffset { set { } }
    public Color FillColor { set { _s.Fill = value; _s.Paint = null; } }
    public Color FontColor { set { } }
    public IFont Font { set { } }
    public float FontSize { set { } }
    public float Alpha { set { } }
    public bool Antialias { set { } }
    public BlendMode BlendMode { set { } }

    public void DrawPath(PathF path) => Stroke("DrawPath", $"{path.Count} pts");
    public void FillPath(PathF path, WindingMode windingMode) => Fill("FillPath", $"{path.Count} pts {windingMode}");
    public void DrawEllipse(float x, float y, float width, float height) => Stroke("DrawEllipse", $"{F(x)},{F(y)},{F(width)},{F(height)}");
    public void FillEllipse(float x, float y, float width, float height) => Fill("FillEllipse", $"{F(x)},{F(y)},{F(width)},{F(height)}");
    public void DrawRectangle(float x, float y, float width, float height) => Stroke("DrawRectangle", $"{F(x)},{F(y)},{F(width)},{F(height)}");
    public void FillRectangle(float x, float y, float width, float height) => Fill("FillRectangle", $"{F(x)},{F(y)},{F(width)},{F(height)}");
    public void DrawRoundedRectangle(float x, float y, float width, float height, float cornerRadius) => Stroke("DrawRoundedRectangle", $"{F(x)},{F(y)},{F(width)},{F(height)},{F(cornerRadius)}");
    public void FillRoundedRectangle(float x, float y, float width, float height, float cornerRadius) => Fill("FillRoundedRectangle", $"{F(x)},{F(y)},{F(width)},{F(height)},{F(cornerRadius)}");
    public void DrawLine(float x1, float y1, float x2, float y2) => Stroke("DrawLine", $"{F(x1)},{F(y1)},{F(x2)},{F(y2)}");
    public void DrawArc(float x, float y, float width, float height, float startAngle, float endAngle, bool clockwise, bool closed) => Stroke("DrawArc", "");
    public void FillArc(float x, float y, float width, float height, float startAngle, float endAngle, bool clockwise) => Fill("FillArc", "");
    public void DrawImage(IImage image, float x, float y, float width, float height)
    {
        OnDrawImage?.Invoke(image);
        Images.Add(image);
        Calls.Add(new Call("DrawImage", $"{F(x)},{F(y)},{F(width)},{F(height)}", null, _s.Transform, 0, default, default, null, null, default));
    }

    /// <summary>Called as each image is drawn, before it is recorded: lets a test look at the image at that moment.</summary>
    public Action<IImage>? OnDrawImage { get; set; }

    /// <summary>The images drawn, in order (one per DrawImage call).</summary>
    public List<IImage> Images { get; } = [];

    public void DrawString(string value, float x, float y, HorizontalAlignment horizontalAlignment) { }
    public void DrawString(string value, float x, float y, float width, float height, HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment, TextFlow textFlow = TextFlow.ClipBounds, float lineSpacingAdjustment = 0) { }
    public void DrawText(IAttributedText value, float x, float y, float width, float height) { }
    public SizeF GetStringSize(string value, IFont font, float fontSize) => default;
    public SizeF GetStringSize(string value, IFont font, float fontSize, HorizontalAlignment horizontalAlignment, VerticalAlignment verticalAlignment) => default;

    public void SubtractFromClip(float x, float y, float width, float height) { }
    public void ClipPath(PathF path, WindingMode windingMode = WindingMode.NonZero) { }
    public void ClipRectangle(float x, float y, float width, float height) { }
    public void SetShadow(SizeF offset, float blur, Color color) { }

    public void SetFillPaint(Paint paint, RectF rectangle)
    {
        _s.Paint = paint;
        _s.PaintRect = rectangle;
    }

    public void Rotate(float degrees, float x, float y) =>
        _s.Transform = Matrix3x2.CreateRotation(degrees * MathF.PI / 180f, new Vector2(x, y)) * _s.Transform;
    public void Rotate(float degrees) => _s.Transform = Matrix3x2.CreateRotation(degrees * MathF.PI / 180f) * _s.Transform;
    public void Scale(float sx, float sy) => _s.Transform = Matrix3x2.CreateScale(sx, sy) * _s.Transform;
    public void Translate(float tx, float ty) => _s.Transform = Matrix3x2.CreateTranslation(tx, ty) * _s.Transform;
    public void ConcatenateTransform(Matrix3x2 transform) => _s.Transform = transform * _s.Transform;

    public void SaveState()
    {
        SaveCount++;
        _stack.Push(_s.Clone());
    }

    public bool RestoreState()
    {
        RestoreCount++;
        if (_stack.Count == 0) return false;
        _s = _stack.Pop();
        return true;
    }

    public void ResetState()
    {
        _stack.Clear();
        _s = new State();
    }
}
