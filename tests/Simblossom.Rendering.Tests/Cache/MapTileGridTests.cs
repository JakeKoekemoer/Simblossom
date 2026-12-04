using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Cache;

namespace Simblossom.Rendering.Tests.Cache;

public class MapTileGridTests
{
    // The farm map: 1480 × 700 world units with its origin at (-760, -200) in the SVG.
    private static MapTileGrid Farm(float pixelScale) => new(new RectF(-760, -200, 1480, 700), pixelScale);

    [Fact]
    public void GridSize_CoversTheWholeMap()
    {
        var grid = Farm(1f);

        // 1480 px wide = 2.89 tiles, 700 px tall = 1.37 tiles.
        Assert.Equal(3, grid.Columns);
        Assert.Equal(2, grid.Rows);
        Assert.Equal(6, grid.Count);
    }

    [Fact]
    public void GridSize_AtTopZoomOnAPhone()
    {
        // 1.25 zoom × 2.625 density = 3.28125 px per unit → 4857 × 2297 px.
        var grid = Farm(1.25f * 2.625f);

        Assert.Equal(10, grid.Columns);
        Assert.Equal(5, grid.Rows);
    }

    [Fact]
    public void TileSourceRect_IsInMapCoordinates()
    {
        var grid = Farm(2f); // one tile = 256 world units

        Assert.Equal(new RectF(-760, -200, 256, 256), grid.SourceRect(0, 0));
        Assert.Equal(new RectF(-760 + 256, -200 + 256, 256, 256), grid.SourceRect(1, 1));
    }

    [Fact]
    public void EdgeTiles_AreClippedToTheMap()
    {
        var grid = Farm(1f);

        var right = grid.SourceRect(2, 0);
        var bottom = grid.SourceRect(0, 1);
        Assert.Equal(1480 - 2 * 512, right.Width, 3);
        Assert.Equal(700 - 512, bottom.Height, 3);
        Assert.Equal((1480 - 2 * 512, 512), grid.PixelSize(2, 0));
        Assert.Equal((512, 700 - 512), grid.PixelSize(0, 1));
    }

    [Fact]
    public void EdgeTilePixels_RoundUp()
    {
        var grid = Farm(1.3125f);

        // 1480 × 1.3125 = 1942.5 px → the last column is 1942.5 - 3×512 = 406.5 → 407 px.
        Assert.Equal(4, grid.Columns);
        Assert.Equal(407, grid.PixelSize(3, 0).Width);
    }

    [Fact]
    public void Index_IsRowMajor_AndUnique()
    {
        var grid = Farm(1f);

        Assert.Equal(0, grid.Index(0, 0));
        Assert.Equal(2, grid.Index(2, 0));
        Assert.Equal(3, grid.Index(0, 1));
        Assert.Equal(5, grid.Index(2, 1));
    }

    [Fact]
    public void VisibleRange_OnlyCoversTilesTheViewTouches()
    {
        var grid = Farm(1f);

        // A view inside the first tile.
        var range = grid.VisibleRange(new RectF(-700, -150, 200, 100));
        Assert.Equal((0, 0, 0, 0), (range.FirstColumn, range.FirstRow, range.LastColumn, range.LastRow));

        // A view straddling the first two columns and both rows.
        range = grid.VisibleRange(new RectF(-760 + 400, -200 + 400, 300, 200));
        Assert.Equal((0, 0, 1, 1), (range.FirstColumn, range.FirstRow, range.LastColumn, range.LastRow));
    }

    [Fact]
    public void VisibleRange_IsClampedToTheGrid_WhenTheViewOverscrolls()
    {
        var grid = Farm(1f);

        var range = grid.VisibleRange(new RectF(-5000, -5000, 10000, 10000));

        Assert.Equal((0, 0, 2, 1), (range.FirstColumn, range.FirstRow, range.LastColumn, range.LastRow));
        Assert.Equal(6, range.Count);
    }

    [Fact]
    public void VisibleRange_OutsideTheMap_IsEmpty()
    {
        var grid = Farm(1f);

        var range = grid.VisibleRange(new RectF(2000, 2000, 100, 100));

        Assert.True(range.IsEmpty);
        Assert.Equal(0, range.Count);
    }

    [Fact]
    public void TileEdges_MeetExactly_NoGapsOrOverlaps()
    {
        var grid = Farm(3.28125f);

        for (int c = 0; c < grid.Columns - 1; c++)
            Assert.Equal(grid.SourceRect(c, 0).Right, grid.SourceRect(c + 1, 0).Left, 2); // floats: 0.01 unit is 0.03 px
        Assert.Equal(-760 + 1480, grid.SourceRect(grid.Columns - 1, 0).Right, 2);
        Assert.Equal(-200 + 700, grid.SourceRect(0, grid.Rows - 1).Bottom, 2);
    }
}
