using Microsoft.Maui.Graphics.Platform;
using Simblossom.App.Debugging;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Screens.Gallery;

/// <summary>
/// Debug-only asset gallery (SPEC §5 step 2.6): every asset key drawn through our renderer, with its key below.
/// Drag to scroll. One asset can also be shown large to compare it with the design exports.
/// </summary>
public sealed class AssetGalleryView : GraphicsView, IDrawable
{
    private const float CellWidth = 112, CellHeight = 124, ArtBox = 92, Top = 34;
    private const int RendersPerFrame = 8;

    private static readonly Color Parchment = Color.FromArgb("#F7EEDB");
    private static readonly Color Page = Color.FromArgb("#FBF5E8");
    private static readonly Color Border = Color.FromRgba(90, 67, 52, 115);
    private static readonly Color TextColor = Color.FromArgb("#4A372B");

    private readonly AssetCatalog _catalog;
    private readonly BitmapCache _cache;
    private readonly List<AssetEntry> _entries;
    private readonly Dictionary<string, Microsoft.Maui.Graphics.IImage?> _rasters = new();
    private readonly float _density;

    private float _scrollY, _panStartScroll;
    private string? _single;

    public AssetGalleryView(AssetCatalog catalog, BitmapCache cache)
    {
        _catalog = catalog;
        _cache = cache;
        _entries = catalog.Entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToList();
        _density = (float)DeviceDisplay.MainDisplayInfo.Density;
        Drawable = this;
        BackgroundColor = Parchment;

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPan;
        GestureRecognizers.Add(pan);
    }

    public int Count => _entries.Count;

    private int Columns => Math.Max(1, (int)(Width / CellWidth));

    private int Rows => (int)Math.Ceiling(_entries.Count / (double)Columns);

    private float MaxScroll => Math.Max(0, Top + Rows * CellHeight + 12 - (float)Height);

    /// <summary>Scrolls so that the given row is at the top.</summary>
    public void ShowRow(int row)
    {
        _single = null;
        _scrollY = Math.Clamp(row * CellHeight, 0, MaxScroll);
        Invalidate();
    }

    /// <summary>Shows one asset as large as fits, or returns to the grid when the key is null.</summary>
    public void ShowSingle(string? key)
    {
        _single = key;
        Invalidate();
    }

    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (_single is not null) return;
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _panStartScroll = _scrollY;
                break;
            case GestureStatus.Running:
                _scrollY = Math.Clamp(_panStartScroll - (float)e.TotalY, 0, MaxScroll);
                Invalidate();
                break;
        }
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Parchment;
        canvas.FillRectangle(dirtyRect);
        canvas.Font = Microsoft.Maui.Graphics.Font.Default;
        canvas.FontColor = TextColor;

        if (_single is not null)
        {
            DrawSingle(canvas, dirtyRect, _single);
            return;
        }

        canvas.FontSize = 13;
        canvas.DrawString($"Asset gallery — {_entries.Count} assets, {_catalog.FailedKeys.Count} fallbacks (drag to scroll)",
            12, 6, dirtyRect.Width - 24, 22, HorizontalAlignment.Left, VerticalAlignment.Center);

        int columns = Columns;
        float left = (dirtyRect.Width - columns * CellWidth) / 2f;
        int firstRow = Math.Max(0, (int)((_scrollY - Top) / CellHeight));
        int lastRow = Math.Min(Rows - 1, (int)((_scrollY + dirtyRect.Height - Top) / CellHeight));
        int budget = RendersPerFrame;
        bool unfinished = false;

        canvas.FontSize = 7.5f;
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                int index = row * columns + col;
                if (index >= _entries.Count) break;
                var entry = _entries[index];
                float x = left + col * CellWidth, y = Top + row * CellHeight - _scrollY;

                canvas.FillColor = Page;
                canvas.FillRoundedRectangle(x + 4, y + 2, CellWidth - 8, CellHeight - 6, 8);
                canvas.StrokeColor = Border;
                canvas.StrokeSize = 1;
                canvas.DrawRoundedRectangle(x + 4, y + 2, CellWidth - 8, CellHeight - 6, 8);

                var art = new RectF(x + (CellWidth - ArtBox) / 2, y + 6, ArtBox, ArtBox);
                if (!DrawAsset(canvas, entry, art, ref budget)) unfinished = true;

                canvas.DrawString(entry.Key, x + 5, y + ArtBox + 6, CellWidth - 10, CellHeight - ArtBox - 12,
                    HorizontalAlignment.Center, VerticalAlignment.Top);
            }
        }

        // Fill the rest of the visible cells over the next frames instead of freezing on one long frame.
        if (unfinished) Dispatcher.Dispatch(Invalidate);
    }

    private void DrawSingle(ICanvas canvas, RectF bounds, string key)
    {
        var entry = _catalog.Find(key);
        canvas.FontSize = 13;
        canvas.DrawString(entry is null ? $"{key} (not in the manifest: fallback art)" : key,
            12, 6, bounds.Width - 24, 22, HorizontalAlignment.Left, VerticalAlignment.Center);

        int budget = 1;
        var area = new RectF(12, 32, bounds.Width - 24, bounds.Height - 44);
        DrawAsset(canvas, entry ?? new AssetEntry(key, "", AssetKind.Svg), area, ref budget);
    }

    /// <summary>Draws one asset fitted into a box. Returns false when it was skipped because this frame's render budget is spent.</summary>
    private bool DrawAsset(ICanvas canvas, AssetEntry entry, RectF box, ref int budget)
    {
        if (entry.Kind == AssetKind.Raster)
        {
            if (!_rasters.TryGetValue(entry.Key, out var raster))
            {
                if (budget <= 0) return false;
                budget--;
                using var stream = _catalog.OpenRaster(entry.Key);
                raster = stream is null ? null : PlatformImage.FromStream(stream);
                _rasters[entry.Key] = raster;
            }
            if (raster is not null) canvas.DrawImage(raster, box.X, box.Y, box.Width, box.Height);
            return true;
        }

        // The cache key carries the box size, so the grid thumbnail and the large view are separate bitmaps.
        int sizeBucket = (int)box.Width * 10000 + (int)box.Height;
        var cacheKey = new BitmapKey("gallery:" + entry.Key, sizeBucket);
        var image = _cache.TryGet(cacheKey);
        RectF target;
        if (image is null)
        {
            if (budget <= 0) return false;
            budget--;
            var list = _catalog.GetDrawList(entry.Key);
            var vb = list.ViewBox;
            float fit = Math.Min(box.Width / vb.Width, box.Height / vb.Height);
            float pixelScale = fit * _density;
            image = _cache.GetOrRender(cacheKey, list, new RectF(vb.X, vb.Y, vb.Width, vb.Height),
                (int)MathF.Ceiling(vb.Width * pixelScale), (int)MathF.Ceiling(vb.Height * pixelScale));
        }

        float w = image.Width / _density, h = image.Height / _density;
        target = new RectF(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
        canvas.DrawImage(image, target.X, target.Y, target.Width, target.Height);
        return true;
    }

    /// <summary>Writes a few facts to logcat for the emulator check.</summary>
    public void Report() =>
        UiProbe.Note($"gallery assets={_entries.Count} fallbacks={_catalog.FailedKeys.Count} columns={Columns} rows={Rows} cacheBytes={_cache.Bytes} cached={_cache.Count}");
}
