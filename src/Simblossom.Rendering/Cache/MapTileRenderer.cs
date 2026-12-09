using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Cache;

/// <summary>
/// Draws a big map (the farm, the village) from 512 px tiles kept in the bitmap cache (SPEC §3.4).
/// Only the tiles in view are drawn; a missing tile is rendered once and then reused. It reads; it changes no game state.
/// </summary>
public sealed class MapTileRenderer
{
    private readonly BitmapCache _cache;
    private readonly DrawList? _map;
    private readonly GroundScene? _scene;
    private readonly string _key;
    private readonly RectF _mapRect;
    private readonly Dictionary<int, MapTileGrid> _grids = new();

    public MapTileRenderer(AssetCatalog catalog, BitmapCache cache, string mapKey)
    {
        _cache = cache;
        _key = mapKey;
        _map = catalog.GetDrawList(mapKey);
        var vb = _map.ViewBox;
        _mapRect = new RectF(vb.X, vb.Y, vb.Width, vb.Height);
    }

    /// <summary>Tiles of a whole scene, kept under <paramref name="key"/>. Its coordinates are the world's.</summary>
    public MapTileRenderer(BitmapCache cache, string key, GroundScene scene)
    {
        _cache = cache;
        _key = key;
        _scene = scene;
        _mapRect = scene.Area;
    }

    /// <summary>The map's rectangle in its own SVG coordinates.</summary>
    public RectF MapRect => _mapRect;

    /// <summary>Halve the bitmap resolution at these zoom steps (the §3.13 fallback). Empty by default.</summary>
    public HashSet<int> HalfResolutionSteps { get; } = [];

    /// <summary>Tiles rendered (not served from the cache) during the last <see cref="Draw"/>.</summary>
    public int LastRendered { get; private set; }

    public int LastDrawn { get; private set; }

    /// <summary>Tiles of the last finished zoom step drawn under missing ones during the last <see cref="Draw"/>.</summary>
    public int LastFallbackDrawn { get; private set; }

    /// <summary>The most new tiles one frame may render; the rest follow on later frames. 0 = no limit.</summary>
    public int RenderBudgetPerFrame { get; set; }

    /// <summary>Paints missing tiles off the UI thread (P30.21). Null: paint in the frame, within <see cref="RenderBudgetPerFrame"/>.</summary>
    public ITileScheduler? Scheduler { get; set; }

    /// <summary>Tiles being painted by the worker.</summary>
    public int Pending => _pending.Count;

    private readonly HashSet<BitmapKey> _pending = new();

    /// <summary>True when the last frame skipped tiles because of the budget: draw again to finish.</summary>
    public bool Unfinished { get; private set; }

    /// <summary>The bucket of the last frame that drew every tile in view: what stands in for missing tiles at a new zoom step.</summary>
    private int _lastFinishedBucket = -1;

    /// <summary>
    /// Draws the part of the map inside <paramref name="view"/> (map coordinates) with one map unit shown as
    /// <paramref name="zoom"/> canvas units. The view's top-left lands on the canvas origin.
    /// Tiles the budget leaves for later frames are covered by the last finished zoom step's tiles, scaled, if the cache still has them.
    /// Each tile is drawn the moment it is fetched: a later render in the same frame may evict (and dispose) it from a small cache.
    /// </summary>
    public void Draw(ICanvas canvas, RectF view, float zoom, int zoomStepIndex, float density)
    {
        bool half = HalfResolutionSteps.Contains(zoomStepIndex);
        float pixelScale = ScaleBuckets.PixelScale(zoomStepIndex, density, half);
        int bucket = ScaleBuckets.Bucket(pixelScale);
        var grid = Grid(bucket, pixelScale);

        LastRendered = 0;
        LastDrawn = 0;
        LastFallbackDrawn = 0;
        Unfinished = false;
        var range = grid.VisibleRange(view);
        if (range.IsEmpty) return;

        // Stand-ins go under the new tiles, so they are drawn first: count what is missing before anything is rendered.
        if (RenderBudgetPerFrame > 0 && _lastFinishedBucket >= 0 && _lastFinishedBucket != bucket
            && _grids.TryGetValue(_lastFinishedBucket, out var finished)
            && CountMissing(grid, bucket, range) > RenderBudgetPerFrame)
            DrawStandIns(canvas, finished, _lastFinishedBucket, view, zoom);

        for (int row = range.FirstRow; row <= range.LastRow; row++)
        {
            for (int col = range.FirstColumn; col <= range.LastColumn; col++)
            {
                var key = new BitmapKey(_key, bucket, grid.Index(col, row));
                var source = grid.SourceRect(col, row);
                var image = _cache.TryGet(key);
                if (image is null && Scheduler is { IsAsync: true } scheduler)
                {
                    Queue(scheduler, key, grid, col, row, source);
                    continue;
                }
                if (image is null)
                {
                    if (RenderBudgetPerFrame > 0 && LastRendered >= RenderBudgetPerFrame)
                    {
                        Unfinished = true;
                        continue;
                    }
                    var (pw, ph) = grid.PixelSize(col, row);
                    image = _scene is null ? _cache.GetOrRender(key, _map!, source, pw, ph) : _cache.GetOrRender(key, _scene, source, pw, ph);
                    LastRendered++;
                }
                DrawTile(canvas, image, source, view, zoom);
                LastDrawn++;
            }
        }

        if (_pending.Count > 0) Unfinished = true;
        if (!Unfinished) _lastFinishedBucket = bucket;
    }

    private void Queue(ITileScheduler scheduler, BitmapKey key, MapTileGrid grid, int col, int row, RectF source)
    {
        if (!_pending.Add(key)) return;
        var (pw, ph) = grid.PixelSize(col, row);
        var scene = _scene;
        var list = _map;
        scheduler.Run(() =>
        {
            IImage? image = null;
            try { image = scene is null ? _cache.Paint(list!, source, pw, ph) : _cache.Paint(scene, source, pw, ph); }
            catch (Exception) { /* the tile stays missing; it is asked for again on the next frame */ }
            scheduler.Post(() =>
            {
                _pending.Remove(key);
                if (image is not null) _cache.Put(key, image, pw, ph);
            });
        });
    }

    private int CountMissing(MapTileGrid grid, int bucket, TileRange range)
    {
        int missing = 0;
        for (int row = range.FirstRow; row <= range.LastRow; row++)
            for (int col = range.FirstColumn; col <= range.LastColumn; col++)
                if (!_cache.Contains(new BitmapKey(_key, bucket, grid.Index(col, row)))) missing++;
        return missing;
    }

    /// <summary>The finished step's tiles that are still cached, under the whole view. Never renders: a tile it lacks shows the meadow.</summary>
    private void DrawStandIns(ICanvas canvas, MapTileGrid grid, int bucket, RectF view, float zoom)
    {
        var range = grid.VisibleRange(view);
        if (range.IsEmpty) return;
        for (int row = range.FirstRow; row <= range.LastRow; row++)
        {
            for (int col = range.FirstColumn; col <= range.LastColumn; col++)
            {
                if (_cache.TryGet(new BitmapKey(_key, bucket, grid.Index(col, row))) is not { } image) continue;
                DrawTile(canvas, image, grid.SourceRect(col, row), view, zoom);
                LastFallbackDrawn++;
            }
        }
    }

    // A hair of overlap hides the seams that rounding would otherwise leave between tiles.
    private static void DrawTile(ICanvas canvas, IImage image, RectF source, RectF view, float zoom) =>
        ImageBlit.Draw(canvas, image, (source.X - view.X) * zoom, (source.Y - view.Y) * zoom, source.Width * zoom + 0.5f, source.Height * zoom + 0.5f);

    private MapTileGrid Grid(int bucket, float pixelScale)
    {
        if (!_grids.TryGetValue(bucket, out var grid))
        {
            grid = new MapTileGrid(_mapRect, pixelScale);
            _grids[bucket] = grid;
        }
        return grid;
    }

    /// <summary>Drops this map's tiles for every scale except the given bucket (call after the zoom settles).</summary>
    public int ReleaseOtherScales(int keepBucket) =>
        _cache.RemoveWhere(k => k.AssetKey == _key && k.Tile >= 0 && k.ScaleBucket != keepBucket);

    public int ReleaseAll() => _cache.RemoveWhere(k => k.AssetKey == _key && k.Tile >= 0);
}
