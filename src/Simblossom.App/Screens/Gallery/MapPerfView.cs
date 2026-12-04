using System.Diagnostics;
using System.Globalization;
using Simblossom.App.Debugging;
using Simblossom.App.World;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Screens.Gallery;

/// <summary>
/// Debug-only performance gate (SPEC §5 step 2.7): draws the farm map full-screen from cached tiles at each of the
/// five zoom steps, panning a little every frame, and writes the timings to logcat (tag SBUI, "note mapperf …").
/// </summary>
public sealed class MapPerfView : GraphicsView, IDrawable
{
    private const int FramesPerStep = 60;

    private readonly MapTileRenderer _tiles;
    private readonly BitmapCache _cache;
    private readonly float _density;
    private readonly Stopwatch _clock = new();
    private readonly double[] _times = new double[FramesPerStep];

    private int _step = -1, _frame;
    private double _fillMs;
    private int _fillTiles;
    private bool _running;

    public MapPerfView(AssetCatalog catalog, BitmapCache cache)
    {
        _cache = cache;
        _tiles = new MapTileRenderer(catalog, cache, "scenes/farm_world_map_nobuildings");
        _density = (float)DeviceDisplay.MainDisplayInfo.Density;
        Drawable = this;
    }

    /// <summary>Starts the run. "half" halves the bitmap resolution at zoom steps 1–2 (the two smallest), the §3.13 fallback.</summary>
    public void Run(bool half)
    {
        _tiles.HalfResolutionSteps.Clear();
        if (half)
        {
            _tiles.HalfResolutionSteps.Add(0);
            _tiles.HalfResolutionSteps.Add(1);
        }
        _tiles.ReleaseAll();
        _step = 0;
        _frame = -1;
        _running = true;
        UiProbe.Note($"mapperf start half={half} view={Width:0}x{Height:0}dp density={_density.ToString(CultureInfo.InvariantCulture)}");
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Color.FromArgb("#A5BF7A");
        canvas.FillRectangle(dirtyRect);
        if (_step < 0) return;

        int step = Math.Min(_step, ScaleBuckets.ZoomSteps.Length - 1);
        float zoom = ScaleBuckets.ZoomSteps[step];
        var map = _tiles.MapRect;

        // The visible part of the map, panned a few units per frame so every frame really redraws.
        float viewW = dirtyRect.Width / zoom, viewH = dirtyRect.Height / zoom;
        float slackX = Math.Max(0, map.Width - viewW), slackY = Math.Max(0, map.Height - viewH);
        float t = Math.Max(0, _frame) / (float)FramesPerStep;
        var view = new RectF(map.X + slackX * t, map.Y + slackY * t, viewW, viewH);

        _clock.Restart();
        _tiles.Draw(canvas, view, zoom, step, _density);
        double ms = _clock.Elapsed.TotalMilliseconds;

        if (!_running) return;

        if (_frame < 0)
        {
            // The first frame of a step fills the cache for the tiles in view.
            _fillMs = ms;
            _fillTiles = _tiles.LastRendered;
        }
        else
        {
            _times[_frame] = ms;
        }

        _frame++;
        if (_frame >= FramesPerStep)
        {
            Report(step, zoom);
            _step++;
            _frame = -1;
            if (_step >= ScaleBuckets.ZoomSteps.Length)
            {
                _running = false;
                _step = ScaleBuckets.ZoomSteps.Length - 1;
                UiProbe.Note($"mapperf done cacheBytes={_cache.Bytes} cached={_cache.Count} evictions={_cache.Evictions}");
                return;
            }
        }
        Dispatcher.Dispatch(Invalidate);
    }

    private void Report(int step, float zoom)
    {
        var sorted = (double[])_times.Clone();
        Array.Sort(sorted);
        double avg = sorted.Average(), p95 = sorted[(int)(sorted.Length * 0.95)], max = sorted[^1];
        UiProbe.Note(string.Create(CultureInfo.InvariantCulture,
            $"mapperf step={step + 1} zoom={zoom} fillMs={_fillMs:0.0} fillTiles={_fillTiles} drawAvgMs={avg:0.00} drawP95Ms={p95:0.00} drawMaxMs={max:0.00} tilesDrawn={_tiles.LastDrawn} cacheMB={_cache.Bytes / 1048576.0:0.0}"));
    }
}
