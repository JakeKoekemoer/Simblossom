using Simblossom.Contracts;

namespace Simblossom.App.Controls;

/// <summary>
/// P30.28: draws one chart of the Records tab from the presenter's fractions: a coins line (with a marker on every day) or harvest bars
/// (with the number over each tall bar). Labelled ticks, gridlines and season marks, so colour is never the only cue.
/// </summary>
public sealed class RecordsChart : GraphicsView, IDrawable
{
    private static readonly Color Axis = Color.FromRgba(90, 67, 52, 255);
    private static readonly Color Grid = Color.FromRgba(90, 67, 52, 50);
    private static readonly Color LineColor = Color.FromRgba(79, 107, 86, 255);
    private static readonly Color BarColor = Color.FromRgba(217, 178, 94, 255);

    private LineChartModel? _line;
    private BarChartModel? _bars;
    private IReadOnlyList<SeasonMark> _marks = [];
    private string _empty = "";
    private string _start = "", _end = "";

    public RecordsChart()
    {
        Drawable = this;
        InputTransparent = true;
    }

    public void Show(LineChartModel line, IReadOnlyList<SeasonMark> marks, bool isEmpty, string emptyMessage, string start = "", string end = "")
    {
        _line = line;
        _bars = null;
        _marks = marks;
        (_start, _end) = (isEmpty ? "" : start, isEmpty ? "" : end);
        _empty = isEmpty ? emptyMessage : "";
        SemanticProperties.SetDescription(this, isEmpty ? emptyMessage : line.Description);
        Invalidate();
    }

    public void Show(BarChartModel bars, IReadOnlyList<SeasonMark> marks, bool isEmpty, string emptyMessage, string start = "", string end = "")
    {
        _bars = bars;
        _line = null;
        _marks = marks;
        (_start, _end) = (isEmpty ? "" : start, isEmpty ? "" : end);
        _empty = isEmpty ? emptyMessage : "";
        SemanticProperties.SetDescription(this, isEmpty ? emptyMessage : bars.Description);
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        const float left = 40, right = 10, top = 10, bottom = 34;
        var area = new RectF(left, top, rect.Width - left - right, rect.Height - top - bottom);
        if (area.Width <= 10 || area.Height <= 10) return;

        var ticks = _line?.YTicks ?? _bars?.YTicks ?? ["0", "", ""];
        canvas.FontColor = Axis;
        canvas.FontSize = 10;
        for (int i = 0; i < ticks.Count; i++)
        {
            float y = area.Bottom - area.Height * i / Math.Max(1, ticks.Count - 1);
            canvas.StrokeColor = Grid;
            canvas.StrokeSize = 1;
            canvas.DrawLine(area.Left, y, area.Right, y);
            canvas.DrawString(ticks[i], 0, y - 7, left - 6, 14, HorizontalAlignment.Right, VerticalAlignment.Center);
        }
        canvas.StrokeColor = Axis;
        canvas.StrokeSize = 1.5f;
        canvas.DrawLine(area.Left, area.Top, area.Left, area.Bottom);
        canvas.DrawLine(area.Left, area.Bottom, area.Right, area.Bottom);

        if (_empty.Length > 0)
        {
            canvas.FontSize = 12;
            canvas.DrawString(_empty, area.Left + 8, area.Top, area.Width - 16, area.Height, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        if (_start.Length > 0)
        {
            canvas.FontSize = 10;
            canvas.DrawString(_start, area.Left, area.Bottom + 12, 90, 14, HorizontalAlignment.Left, VerticalAlignment.Top);
            canvas.DrawString(_end, area.Right - 90, area.Bottom + 12, 90, 14, HorizontalAlignment.Right, VerticalAlignment.Top);
        }

        foreach (var mark in _marks)
        {
            float x = XFor(mark.X, area, bars: _bars is not null, count: _bars?.Bars.Count ?? _line?.Points.Count ?? 1);
            canvas.StrokeColor = Axis;
            canvas.StrokeSize = 1;
            canvas.StrokeDashPattern = [4, 3];
            canvas.DrawLine(x, area.Top, x, area.Bottom);
            canvas.StrokeDashPattern = null;
            canvas.FontSize = 10;
            canvas.DrawString(mark.Label, x + 3, area.Top + 2, 70, 14, HorizontalAlignment.Left, VerticalAlignment.Top);
        }

        if (_line is { } line && line.Points.Count > 0)
        {
            canvas.StrokeColor = LineColor;
            canvas.StrokeSize = 2.5f;
            var path = new PathF();
            for (int i = 0; i < line.Points.Count; i++)
            {
                var p = line.Points[i];
                float x = area.Left + area.Width * p.X, y = area.Bottom - area.Height * p.Y;
                if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            canvas.DrawPath(path);
            canvas.FillColor = LineColor;
            foreach (var p in line.Points)
                canvas.FillCircle(area.Left + area.Width * p.X, area.Bottom - area.Height * p.Y, line.Points.Count > 40 ? 2f : 3.5f);
        }
        else if (_bars is { } bars && bars.Bars.Count > 0)
        {
            float slot = area.Width / bars.Bars.Count;
            float width = Math.Max(2f, slot * 0.7f);
            canvas.FontSize = 9.5f;
            for (int bi = 0; bi < bars.Bars.Count; bi++)
            {
                var b = bars.Bars[bi];
                float x = area.Left + slot * (bi + 0.5f) - width / 2;
                float h = area.Height * b.Height;
                if (h < 1f) continue;
                canvas.FillColor = BarColor;
                canvas.FillRectangle(x, area.Bottom - h, width, h);
                canvas.StrokeColor = Axis;
                canvas.StrokeSize = 1.2f;
                canvas.DrawRectangle(x, area.Bottom - h, width, h);
                if (bars.Bars.Count <= 16) canvas.DrawString(b.Value.ToString(), x - 6, area.Bottom - h - 14, width + 12, 12, HorizontalAlignment.Center, VerticalAlignment.Bottom);
            }
        }
    }

    // Bars sit in the middle of equal slots; the line runs edge to edge.
    private static float XFor(float fraction, RectF area, bool bars, int count)
    {
        if (!bars || count <= 1) return area.Left + area.Width * fraction;
        float slot = area.Width / count;
        return area.Left + slot * (fraction * (count - 1) + 0.5f) - slot / 2;
    }
}
