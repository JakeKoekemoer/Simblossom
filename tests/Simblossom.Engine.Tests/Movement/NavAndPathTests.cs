using System.Numerics;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine.Tests.Movement;

public class NavGridTests
{
    [Fact]
    public void TheFarmGrid_Is185By88Cells()
    {
        var grid = new NavGrid(1480, 700, 8);

        Assert.Equal((185, 88), (grid.Columns, grid.Rows));
    }

    [Fact]
    public void CellsAndCentres_RoundTrip()
    {
        var grid = new NavGrid(160, 80, 8);

        Assert.Equal((2, 1), grid.CellAt(17, 9));
        Assert.Equal(new Vector2(20, 12), grid.Centre(2, 1));
    }

    [Fact]
    public void OutsideTheGrid_IsBlocked()
    {
        var grid = new NavGrid(160, 80, 8);

        Assert.True(grid.IsBlocked(-1, 0));
        Assert.True(grid.IsBlocked(20, 0));
        Assert.False(grid.IsFreeAt(-5, 10));
    }

    [Fact]
    public void BlockRect_BlocksCellsWhoseCentresAreInside()
    {
        var grid = new NavGrid(160, 80, 8);

        grid.BlockRect(16, 16, 16, 8);

        Assert.True(grid.IsBlocked(2, 2));
        Assert.True(grid.IsBlocked(3, 2));
        Assert.False(grid.IsBlocked(4, 2));
        Assert.False(grid.IsBlocked(2, 3));
        Assert.Equal(2, grid.BlockedCount);
    }

    [Fact]
    public void BlockEllipse_BlocksARoundArea_AndASmallOneStillBlocksItsCell()
    {
        var grid = new NavGrid(160, 160, 8);

        grid.BlockEllipse(80, 80, 20, 20);
        Assert.True(grid.IsBlocked(10, 10));
        Assert.False(grid.IsBlocked(7, 7)); // the corner of the bounding box is outside the circle

        var tiny = new NavGrid(160, 160, 8);
        tiny.BlockEllipse(21, 21, 1, 1);
        Assert.Equal(1, tiny.BlockedCount);
        Assert.True(tiny.IsBlocked(2, 2));
    }

    [Fact]
    public void BlockSegment_MakesAWall_AndClearSegment_OpensAGate()
    {
        var grid = new NavGrid(160, 160, 8);
        grid.BlockSegment(new Vector2(0, 80), new Vector2(160, 80), 5);
        Assert.False(grid.HasLineOfSight(new Vector2(80, 20), new Vector2(80, 140)));

        grid.ClearSegment(new Vector2(68, 80), new Vector2(92, 80), 11);

        Assert.True(grid.HasLineOfSight(new Vector2(80, 20), new Vector2(80, 140)));
        Assert.False(grid.HasLineOfSight(new Vector2(20, 20), new Vector2(20, 140))); // the rest still stands
    }

    [Fact]
    public void NearestFree_ReturnsTheSameCellWhenFree_OtherwiseTheClosestFreeOne()
    {
        var grid = new NavGrid(160, 160, 8);
        grid.BlockRect(40, 40, 40, 40);

        Assert.Equal((1, 1), grid.NearestFree(12, 12));
        var near = grid.NearestFree(44, 60); // just inside the left edge of the block
        Assert.NotNull(near);
        Assert.True(grid.IsFree(near.Value.Col, near.Value.Row));
        Assert.Equal(4, near.Value.Col); // steps out to the left
    }
}

public class PathfinderTests
{
    [Fact]
    public void OnOpenGround_ThePathIsOneStraightLine()
    {
        var grid = new NavGrid(400, 400, 8);

        var path = Pathfinder.FindPath(grid, new Vector2(20, 20), new Vector2(300, 220));

        Assert.NotNull(path);
        Assert.Equal(2, path.Count);
        Assert.Equal(new Vector2(20, 20), path[0]);
        Assert.Equal(new Vector2(300, 220), path[^1]);
    }

    [Fact]
    public void AWall_IsWalkedAround()
    {
        var grid = new NavGrid(400, 400, 8);
        grid.BlockRect(196, 0, 8, 300); // a wall from the top, open at the bottom

        var path = Pathfinder.FindPath(grid, new Vector2(100, 100), new Vector2(300, 100));

        Assert.NotNull(path);
        Assert.True(path.Count >= 3);
        Assert.Contains(path, p => p.Y > 300); // goes round the bottom end
        for (int i = 1; i < path.Count; i++) Assert.True(grid.HasLineOfSight(path[i - 1], path[i]));
        Assert.Equal(new Vector2(300, 100), path[^1]);
    }

    [Fact]
    public void AClosedRoom_HasNoWayIn()
    {
        var grid = new NavGrid(400, 400, 8);
        grid.BlockRect(100, 100, 100, 8);
        grid.BlockRect(100, 192, 100, 8);
        grid.BlockRect(100, 100, 8, 100);
        grid.BlockRect(192, 100, 8, 100);

        Assert.Null(Pathfinder.FindPath(grid, new Vector2(20, 20), new Vector2(150, 150)));
    }

    [Fact]
    public void AGate_LetsThePathThrough()
    {
        var grid = new NavGrid(400, 400, 8);
        grid.BlockRect(100, 100, 100, 8);
        grid.BlockRect(100, 192, 100, 8);
        grid.BlockRect(100, 100, 8, 100);
        grid.BlockRect(192, 100, 8, 100);
        grid.ClearSegment(new Vector2(140, 196), new Vector2(164, 196), 6);

        var path = Pathfinder.FindPath(grid, new Vector2(20, 20), new Vector2(150, 150));

        Assert.NotNull(path);
        Assert.Contains(path, p => p.Y is > 185 and < 215 && p.X is > 132 and < 172); // through the gap
    }

    [Fact]
    public void ABlockedGoal_EndsOnTheNearestFreeCell()
    {
        var grid = new NavGrid(400, 400, 8);
        grid.BlockRect(200, 200, 40, 40);

        var path = Pathfinder.FindPath(grid, new Vector2(20, 20), new Vector2(220, 220));

        Assert.NotNull(path);
        Assert.True(grid.IsFreeAt(path[^1].X, path[^1].Y));
        Assert.True(Vector2.Distance(path[^1], new Vector2(220, 220)) < 40);
    }

    [Fact]
    public void Diagonals_DoNotSqueezeBetweenTwoBlockedCorners()
    {
        var grid = new NavGrid(80, 80, 8);
        grid.Set(4, 5, true);
        grid.Set(5, 4, true);

        var cells = Pathfinder.FindCells(grid, (4, 4), (5, 5));

        Assert.NotNull(cells);
        Assert.True(cells.Count > 2); // not the direct diagonal step
    }

    [Fact]
    public void OctileHeuristic_IsExactOnAnEmptyGrid()
    {
        var grid = new NavGrid(400, 400, 8);

        var cells = Pathfinder.FindCells(grid, (2, 2), (12, 6));

        // 4 diagonal steps + 6 straight ones.
        Assert.NotNull(cells);
        Assert.Equal(11, cells.Count);
        Assert.Equal(4 * 1.41421356f + 6, Pathfinder.Heuristic(2, 2, 12, 6), 4);
    }

    [Fact]
    public void StartEqualsGoal_GivesAPathThatStaysPut()
    {
        var grid = new NavGrid(400, 400, 8);

        var path = Pathfinder.FindPath(grid, new Vector2(50, 50), new Vector2(50, 50));

        Assert.NotNull(path);
        Assert.Equal(0f, Pathfinder.Length(path), 3);
    }

    [Fact]
    public void TheSmoothedPath_IsNeverLongerThanTheCellPath()
    {
        var grid = new NavGrid(400, 400, 8);
        grid.BlockRect(100, 60, 8, 240);
        grid.BlockRect(250, 100, 8, 300);
        var from = new Vector2(20, 200);
        var to = new Vector2(380, 200);

        var cells = Pathfinder.FindCells(grid, grid.CellAt(from.X, from.Y), grid.CellAt(to.X, to.Y))!;
        var raw = cells.Select(c => grid.Centre(c.Col, c.Row)).ToList();
        var smooth = Pathfinder.FindPath(grid, from, to)!;

        Assert.True(Pathfinder.Length(smooth) <= Pathfinder.Length(raw) + 12);
        Assert.True(smooth.Count < raw.Count);
    }
}
