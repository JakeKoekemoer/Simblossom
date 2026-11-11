using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Cache;

/// <summary>A block of tiles, inclusive at both ends. Empty when the view misses the map.</summary>
public readonly record struct TileRange(int FirstColumn, int FirstRow, int LastColumn, int LastRow)
{
    public static readonly TileRange Empty = new(0, 0, -1, -1);

    public bool IsEmpty => LastColumn < FirstColumn || LastRow < FirstRow;

    public int Count => IsEmpty ? 0 : (LastColumn - FirstColumn + 1) * (LastRow - FirstRow + 1);
}

/// <summary>
/// Splits a big picture (the farm map) into 512 × 512 pixel tiles for one pixel scale, so only the tiles in view
/// are ever rendered and kept (SPEC §3.4). All rectangles are in the picture's own coordinates.
/// </summary>
public sealed class MapTileGrid
{
    public const int DefaultTileSize = 512;

    public MapTileGrid(RectF map, float pixelScale, int tileSize = DefaultTileSize)
    {
        if (pixelScale <= 0) throw new ArgumentOutOfRangeException(nameof(pixelScale));
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));

        Map = map;
        PixelScale = pixelScale;
        TileSize = tileSize;
        TileUnits = tileSize / pixelScale;
        Columns = Math.Max(1, (int)MathF.Ceiling(map.Width * pixelScale / tileSize - 1e-4f));
        Rows = Math.Max(1, (int)MathF.Ceiling(map.Height * pixelScale / tileSize - 1e-4f));
    }

    public RectF Map { get; }

    /// <summary>Pixels per map unit.</summary>
    public float PixelScale { get; }

    public int TileSize { get; }

    /// <summary>The side of a full tile in map units.</summary>
    public float TileUnits { get; }

    public int Columns { get; }

    public int Rows { get; }

    public int Count => Columns * Rows;

    public int Index(int column, int row) => row * Columns + column;

    /// <summary>The part of the map a tile shows. Tiles on the right and bottom edges are cut off at the map's edge.</summary>
    public RectF SourceRect(int column, int row)
    {
        float x = Map.X + column * TileUnits;
        float y = Map.Y + row * TileUnits;
        float w = Math.Min(TileUnits, Map.Right - x);
        float h = Math.Min(TileUnits, Map.Bottom - y);
        return new RectF(x, y, w, h);
    }

    public (int Width, int Height) PixelSize(int column, int row)
    {
        var source = SourceRect(column, row);
        return (Math.Min(TileSize, (int)MathF.Ceiling(source.Width * PixelScale - 1e-3f)),
                Math.Min(TileSize, (int)MathF.Ceiling(source.Height * PixelScale - 1e-3f)));
    }

    /// <summary>The tiles a view rectangle (map coordinates) touches.</summary>
    public TileRange VisibleRange(RectF view)
    {
        if (view.Right <= Map.Left || view.Left >= Map.Right || view.Bottom <= Map.Top || view.Top >= Map.Bottom)
            return TileRange.Empty;

        int c0 = Math.Clamp((int)MathF.Floor((view.Left - Map.X) / TileUnits), 0, Columns - 1);
        int r0 = Math.Clamp((int)MathF.Floor((view.Top - Map.Y) / TileUnits), 0, Rows - 1);
        int c1 = Math.Clamp((int)MathF.Ceiling((view.Right - Map.X) / TileUnits) - 1, 0, Columns - 1);
        int r1 = Math.Clamp((int)MathF.Ceiling((view.Bottom - Map.Y) / TileUnits) - 1, 0, Rows - 1);
        return new TileRange(c0, r0, c1, r1);
    }
}
