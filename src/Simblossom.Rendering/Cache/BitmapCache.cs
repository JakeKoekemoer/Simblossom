using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Cache;

/// <summary>Turns a draw list into a bitmap. The Android implementation lives in the App; tests use a fake.</summary>
public interface IBitmapFactory
{
    /// <summary>Renders the <paramref name="source"/> region of the list (document coordinates) stretched over the pixel size.</summary>
    IImage Render(DrawList list, RectF source, int pixelWidth, int pixelHeight);

    /// <summary>The same for a scene: the <paramref name="source"/> region of the world, with every layer that reaches into it.</summary>
    IImage Render(GroundScene scene, RectF source, int pixelWidth, int pixelHeight);

    /// <summary>Decodes a picture file (the WebP paintings), no larger than the given size, keeping its proportions.</summary>
    IImage Decode(Stream stream, int maxWidth, int maxHeight);
}

/// <summary>Cache key: the asset, the scale bucket (pixel scale in thousandths) and, for map tiles, the tile index.</summary>
public readonly record struct BitmapKey(string AssetKey, int ScaleBucket, int Tile = -1, int TintBucket = -1, int Pattern = -1);

/// <summary>The five zoom steps of the farm view and how they turn into cache buckets (SPEC §3.4).</summary>
public static class ScaleBuckets
{
    public static readonly float[] ZoomSteps = [0.5f, 0.65f, 0.8f, 1f, 1.25f];

    public static int NearestStepIndex(float zoom)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < ZoomSteps.Length; i++)
        {
            float d = MathF.Abs(ZoomSteps[i] - zoom);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Pixels per world unit for a zoom step on a screen of the given density.</summary>
    public static float PixelScale(int zoomStepIndex, float density, bool halfResolution = false)
    {
        float scale = ZoomSteps[Math.Clamp(zoomStepIndex, 0, ZoomSteps.Length - 1)] * density;
        return halfResolution ? scale / 2f : scale;
    }

    public static int Bucket(int zoomStepIndex, float density, bool halfResolution = false) =>
        Bucket(PixelScale(zoomStepIndex, density, halfResolution));

    public static int Bucket(float pixelScale) => (int)MathF.Round(pixelScale * 1000f, MidpointRounding.AwayFromZero);
}

/// <summary>
/// Bitmaps of static art, least-recently-used first out once the byte budget is passed (SPEC §3.4: 96 MB).
/// Vector drawing happens only here, when an entry is missing. Not thread-safe: use it from the UI thread.
/// </summary>
public sealed class BitmapCache(IBitmapFactory factory, long budgetBytes = BitmapCache.DefaultBudgetBytes)
{
    public const long DefaultBudgetBytes = 96L * 1024 * 1024;

    private sealed record Entry(BitmapKey Key, IImage Image, long Bytes);

    private readonly Dictionary<BitmapKey, LinkedListNode<Entry>> _map = new();
    private readonly LinkedList<Entry> _order = new(); // most recent first

    public long BudgetBytes { get; set; } = budgetBytes;

    public long Bytes { get; private set; }

    public int Count => _map.Count;

    public int Hits { get; private set; }

    public int Misses { get; private set; }

    public int Evictions { get; private set; }

    /// <summary>Pictures released in bulk (a trim, a change of zoom, a clear) are worth a collection once this many bytes are waiting.</summary>
    public const long CollectThresholdBytes = 8L * 1024 * 1024;

    /// <summary>
    /// Bytes released by <see cref="TrimTo"/>, <see cref="RemoveWhere"/> and <see cref="Clear"/> since a collection was last advised. Everyday eviction
    /// while scrolling is left out: that would ask for a collection every few seconds.
    /// </summary>
    public long ReleasedSinceCollect { get; private set; }

    /// <summary>
    /// True once, when at least <see cref="CollectThresholdBytes"/> has been released in bulk since it was last true. A disposed picture lets go of
    /// .NET's handle only: Android frees the pixels at its own next collection (FINDINGS 2b), which the app can ask for at a quiet moment.
    /// </summary>
    public bool TakeCollectAdvice()
    {
        if (ReleasedSinceCollect < CollectThresholdBytes) return false;
        ReleasedSinceCollect = 0;
        return true;
    }

    public bool Contains(BitmapKey key) => _map.ContainsKey(key);

    /// <summary>The cached image, or null. Counts as a use.</summary>
    public IImage? TryGet(BitmapKey key)
    {
        if (!_map.TryGetValue(key, out var node)) return null;
        Touch(node);
        Hits++;
        return node.Value.Image;
    }

    /// <summary>
    /// A picture file decoded once at no more than the given size and kept in the cache under <paramref name="assetKey"/>, so every screen that shows
    /// it shares one copy (P30.24). Null when <paramref name="open"/> has no stream.
    /// </summary>
    public IImage? GetDecoded(string assetKey, Func<Stream?> open, int maxWidth, int maxHeight)
    {
        var key = new BitmapKey("raster:" + assetKey, maxWidth, maxHeight);
        if (TryGet(key) is { } cached) return cached;
        using var stream = open();
        if (stream is null) return null;
        var image = factory.Decode(stream, maxWidth, maxHeight);
        return Add(key, image, (int)image.Width, (int)image.Height);
    }

    /// <summary>Paints a tile without touching the cache, so it can run on a worker thread. Add it with <see cref="Put"/> on the UI thread.</summary>
    public IImage Paint(GroundScene scene, RectF source, int pixelWidth, int pixelHeight) =>
        factory.Render(scene, source, Math.Max(1, pixelWidth), Math.Max(1, pixelHeight));

    public IImage Paint(DrawList list, RectF source, int pixelWidth, int pixelHeight) =>
        factory.Render(list, source, Math.Max(1, pixelWidth), Math.Max(1, pixelHeight));

    /// <summary>Adds a painted image. False, and the image is disposed, when the key is already cached (a duplicate that arrived late).</summary>
    public bool Put(BitmapKey key, IImage image, int pixelWidth, int pixelHeight)
    {
        if (_map.ContainsKey(key)) { image.Dispose(); return false; }
        Add(key, image, Math.Max(1, pixelWidth), Math.Max(1, pixelHeight));
        return true;
    }

    public IImage GetOrRender(BitmapKey key, DrawList list, RectF source, int pixelWidth, int pixelHeight)
    {
        if (TryGet(key) is { } cached) return cached;
        pixelWidth = Math.Max(1, pixelWidth);
        pixelHeight = Math.Max(1, pixelHeight);
        return Add(key, factory.Render(list, source, pixelWidth, pixelHeight), pixelWidth, pixelHeight);
    }

    /// <summary>A tile of a scene.</summary>
    public IImage GetOrRender(BitmapKey key, GroundScene scene, RectF source, int pixelWidth, int pixelHeight)
    {
        if (TryGet(key) is { } cached) return cached;
        pixelWidth = Math.Max(1, pixelWidth);
        pixelHeight = Math.Max(1, pixelHeight);
        return Add(key, factory.Render(scene, source, pixelWidth, pixelHeight), pixelWidth, pixelHeight);
    }

    private IImage Add(BitmapKey key, IImage image, int pixelWidth, int pixelHeight)
    {
        Misses++;
        var entry = new Entry(key, image, (long)pixelWidth * pixelHeight * 4);
        _map[key] = _order.AddFirst(entry);
        Bytes += entry.Bytes;
        Trim();
        return image;
    }

    /// <summary>A whole sprite: its viewBox rendered at <paramref name="pixelScale"/> pixels per unit (sizes rounded up).</summary>
    public IImage GetSprite(string assetKey, DrawList list, float pixelScale)
    {
        var vb = list.ViewBox;
        return GetOrRender(new BitmapKey(assetKey, ScaleBuckets.Bucket(pixelScale)), list,
            new RectF(vb.X, vb.Y, vb.Width, vb.Height),
            (int)MathF.Ceiling(vb.Width * pixelScale), (int)MathF.Ceiling(vb.Height * pixelScale));
    }

    /// <summary>
    /// A tintable asset (SB-12): the key carries the colour bucket and the pattern, so a fish of any colour costs at most 384 x 3 bitmaps
    /// at one scale and the least recently used go first within the budget. The list is only compiled on a miss.
    /// </summary>
    public IImage GetTinted(string assetKey, SvgViewBox viewBox, Func<DrawList> compile, int tintBucket, int pattern, float pixelScale)
    {
        var key = new BitmapKey(assetKey, ScaleBuckets.Bucket(pixelScale), -1, tintBucket, pattern);
        if (_map.TryGetValue(key, out var node))
        {
            Touch(node);
            Hits++;
            return node.Value.Image;
        }
        return GetOrRender(key, compile(), new RectF(viewBox.X, viewBox.Y, viewBox.Width, viewBox.Height),
            (int)MathF.Ceiling(viewBox.Width * pixelScale), (int)MathF.Ceiling(viewBox.Height * pixelScale));
    }

    public int RemoveWhere(Func<BitmapKey, bool> match)
    {
        int removed = 0;
        var node = _order.First;
        while (node is not null)
        {
            var next = node.Next;
            if (match(node.Value.Key))
            {
                ReleaseInBulk(node);
                removed++;
            }
            node = next;
        }
        return removed;
    }

    /// <summary>SB-35: gives memory back (Android's trim callbacks): drops the least recently used bitmaps until at most <paramref name="bytes"/> remain. They are drawn again when next needed.</summary>
    public void TrimTo(long bytes)
    {
        while (Bytes > Math.Max(0, bytes) && _order.Count > 0)
        {
            ReleaseInBulk(_order.Last!);
            Evictions++;
        }
    }

    public void Clear()
    {
        ReleasedSinceCollect += Bytes;
        foreach (var entry in _order) entry.Image.Dispose();
        _order.Clear();
        _map.Clear();
        Bytes = 0;
    }

    private void Touch(LinkedListNode<Entry> node)
    {
        if (node == _order.First) return;
        _order.Remove(node);
        _order.AddFirst(node);
    }

    /// <summary>Drops the oldest entries until the budget is met; the newest entry always stays.</summary>
    private void Trim()
    {
        while (Bytes > BudgetBytes && _order.Count > 1)
        {
            Remove(_order.Last!);
            Evictions++;
        }
    }

    /// <summary>A removal that is not everyday eviction: counted towards <see cref="TakeCollectAdvice"/>.</summary>
    private void ReleaseInBulk(LinkedListNode<Entry> node)
    {
        ReleasedSinceCollect += node.Value.Bytes;
        Remove(node);
    }

    private void Remove(LinkedListNode<Entry> node)
    {
        _order.Remove(node);
        _map.Remove(node.Value.Key);
        Bytes -= node.Value.Bytes;
        node.Value.Image.Dispose();
    }
}
