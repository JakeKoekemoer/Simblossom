using Simblossom.Contracts;
using Simblossom.Rendering;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.World;

/// <summary>
/// Draws art by asset key from cached bitmaps. Vectors are only drawn the first time a key is needed at a zoom
/// step; after that every frame is plain image blits (SPEC §3.4).
/// </summary>
public sealed class SpriteStore(AssetCatalog catalog, BitmapCache cache, float density)
{
    private readonly Dictionary<string, string> _buildingKeys = new(StringComparer.Ordinal);

    public AssetCatalog Catalog => catalog;

    public BitmapCache Cache => cache;

    public float Density => density;

    /// <summary>New bitmaps rendered since the counter was last reset (to spread cache fills over frames).</summary>
    public int RendersThisFrame { get; set; }

    /// <summary>
    /// Draws a sprite whose SVG origin is its ground anchor: the anchor lands on <paramref name="worldX"/>,
    /// <paramref name="worldY"/>, and one sprite unit is <paramref name="scale"/> world units.
    /// </summary>
    public void DrawSprite(ICanvas canvas, Camera camera, string key, float worldX, float worldY, float scale, bool mirror = false, float alpha = 1f)
    {
        var list = catalog.GetDrawList(key);
        var vb = list.ViewBox;
        float pixelScale = scale * camera.Zoom * density;
        var image = Get(key, list, pixelScale);

        var anchor = camera.WorldToScreen(new System.Numerics.Vector2(worldX, worldY));
        float s = scale * camera.Zoom;
        float w = vb.Width * s, h = vb.Height * s;

        if (alpha < 1f) canvas.Alpha = alpha;
        if (mirror)
        {
            // Flip around the anchor's x: the art's left edge becomes its right.
            canvas.SaveState();
            canvas.Translate(anchor.X, 0);
            canvas.Scale(-1, 1);
            canvas.DrawImage(image, vb.X * s, anchor.Y + vb.Y * s, w, h);   // scaled and see-through draws keep the normal call: their state lives in the canvas
            canvas.RestoreState();
        }
        else
        {
            if (alpha < 1f) canvas.DrawImage(image, anchor.X + vb.X * s, anchor.Y + vb.Y * s, w, h);
            else ImageBlit.Draw(canvas, image, anchor.X + vb.X * s, anchor.Y + vb.Y * s, w, h);
        }
        if (alpha < 1f) canvas.Alpha = 1f;
    }

    /// <summary>Draws a picture stretched over a world rectangle (fence halves, farmland, lot overlays).</summary>
    public void DrawArt(ICanvas canvas, Camera camera, PlacedArt art, float alpha = 1f)
    {
        var list = catalog.GetDrawList(art.Asset);
        var vb = list.ViewBox;
        float scale = art.Rect.W / vb.Width;
        var image = Get(art.Asset, list, scale * camera.Zoom * density);
        var topLeft = camera.WorldToScreen(new System.Numerics.Vector2(art.Rect.X, art.Rect.Y));
        if (alpha < 1f) canvas.Alpha = alpha;
        if (alpha < 1f) canvas.DrawImage(image, topLeft.X, topLeft.Y, art.Rect.W * camera.Zoom, art.Rect.H * camera.Zoom);
        else ImageBlit.Draw(canvas, image, topLeft.X, topLeft.Y, art.Rect.W * camera.Zoom, art.Rect.H * camera.Zoom);
        if (alpha < 1f) canvas.Alpha = 1f;
    }

    /// <summary>
    /// Draws just one part of a world-sized overlay (the footbridge), so only that part is turned into a bitmap.
    /// <paramref name="originX"/> and <paramref name="originY"/> are where the world's (0, 0) sits in the art.
    /// </summary>
    public void DrawRegion(ICanvas canvas, Camera camera, string key, Box world, float originX, float originY)
    {
        float pixelScale = camera.Zoom * density;
        var cacheKey = new BitmapKey(key, ScaleBuckets.Bucket(pixelScale));
        var image = cache.TryGet(cacheKey);
        if (image is null)
        {
            RendersThisFrame++;
            image = cache.GetOrRender(cacheKey, catalog.GetDrawList(key), new RectF(originX + world.X, originY + world.Y, world.W, world.H),
                (int)MathF.Ceiling(world.W * pixelScale), (int)MathF.Ceiling(world.H * pixelScale));
        }
        var topLeft = camera.WorldToScreen(new System.Numerics.Vector2(world.X, world.Y));
        ImageBlit.Draw(canvas, image, topLeft.X, topLeft.Y, world.W * camera.Zoom, world.H * camera.Zoom);
    }

    /// <summary>Draws an icon or picture fitted into a screen rectangle (HUD drawing on a canvas).</summary>
    public void DrawFitted(ICanvas canvas, string key, RectF box)
    {
        var list = catalog.GetDrawList(key);
        var vb = list.ViewBox;
        float fit = Math.Min(box.Width / vb.Width, box.Height / vb.Height);
        var image = Get(key, list, fit * density);
        float w = vb.Width * fit, h = vb.Height * fit;
        ImageBlit.Draw(canvas, image, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }

    private Microsoft.Maui.Graphics.IImage Get(string key, Rendering.Svg.DrawList list, float pixelScale)
    {
        var cacheKey = new BitmapKey(key, ScaleBuckets.Bucket(pixelScale));
        var image = cache.TryGet(cacheKey);
        if (image is not null) return image;
        RendersThisFrame++;
        return cache.GetSprite(key, list, pixelScale);
    }

    /// <summary>The atlas key of a building at a level, e.g. ("cottage", 2) → "buildings/cottage_lv2_mended_shack".</summary>
    public string BuildingKey(string building, int level)
    {
        string id = $"{building}:{level}";
        if (_buildingKeys.TryGetValue(id, out var key)) return key;

        string prefix = $"buildings/{building}_lv{level}_";
        key = catalog.Entries.FirstOrDefault(e => e.Key.StartsWith(prefix, StringComparison.Ordinal))?.Key ?? prefix + "missing";
        _buildingKeys[id] = key;
        return key;
    }
}
