using System.Numerics;

namespace Simblossom.Engine.Movement;

/// <summary>A* over the walk grid with octile distance, then string-pulling so the farmer walks straight lines (SPEC §3.5).</summary>
public static class Pathfinder
{
    private const float Straight = 1f, Diagonal = 1.41421356f;

    /// <summary>
    /// The way from one world point to another, as waypoints ending exactly on the goal's free cell.
    /// Returns null when there is no way. A start or goal inside a blocker is moved to the nearest free cell.
    /// </summary>
    public static List<Vector2>? FindPath(NavGrid grid, Vector2 from, Vector2 to)
    {
        var start = grid.NearestFree(from.X, from.Y);
        var goal = grid.NearestFree(to.X, to.Y);
        if (start is null || goal is null) return null;

        var cells = FindCells(grid, start.Value, goal.Value);
        if (cells is null) return null;

        var points = new List<Vector2>(cells.Count + 1) { grid.IsFreeAt(from.X, from.Y) ? from : grid.Centre(start.Value.Col, start.Value.Row) };
        for (int i = 1; i < cells.Count; i++) points.Add(grid.Centre(cells[i].Col, cells[i].Row));

        // Finish on the exact point when it is walkable, otherwise on the goal cell's centre.
        if (grid.IsFreeAt(to.X, to.Y) && grid.CellAt(to.X, to.Y) == goal.Value) points[^1] = to;
        if (points.Count == 1) points.Add(points[0]);

        return Smooth(grid, points);
    }

    /// <summary>The cells of the shortest path, start and goal included, or null.</summary>
    public static List<(int Col, int Row)>? FindCells(NavGrid grid, (int Col, int Row) start, (int Col, int Row) goal)
    {
        if (grid.IsBlocked(start.Col, start.Row) || grid.IsBlocked(goal.Col, goal.Row)) return null;

        int count = grid.Columns * grid.Rows;
        var cost = new float[count];
        var parent = new int[count];
        var closed = new bool[count];
        Array.Fill(cost, float.MaxValue);
        Array.Fill(parent, -1);

        int Index(int c, int r) => r * grid.Columns + c;
        int startIndex = Index(start.Col, start.Row), goalIndex = Index(goal.Col, goal.Row);

        var open = new PriorityQueue<int, float>();
        cost[startIndex] = 0;
        open.Enqueue(startIndex, Heuristic(start.Col, start.Row, goal.Col, goal.Row));

        while (open.TryDequeue(out int current, out _))
        {
            if (current == goalIndex) break;
            if (closed[current]) continue;
            closed[current] = true;

            int cc = current % grid.Columns, cr = current / grid.Columns;
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dc == 0 && dr == 0) continue;
                    int nc = cc + dc, nr = cr + dr;
                    if (grid.IsBlocked(nc, nr)) continue;
                    // No squeezing diagonally between two blocked cells.
                    if (dc != 0 && dr != 0 && (grid.IsBlocked(cc + dc, cr) || grid.IsBlocked(cc, cr + dr))) continue;

                    int next = Index(nc, nr);
                    if (closed[next]) continue;
                    float g = cost[current] + (dc != 0 && dr != 0 ? Diagonal : Straight);
                    if (g >= cost[next]) continue;
                    cost[next] = g;
                    parent[next] = current;
                    open.Enqueue(next, g + Heuristic(nc, nr, goal.Col, goal.Row));
                }
            }
        }

        if (startIndex != goalIndex && parent[goalIndex] < 0) return null;

        var path = new List<(int, int)>();
        for (int i = goalIndex; i >= 0; i = parent[i])
        {
            path.Add((i % grid.Columns, i / grid.Columns));
            if (i == startIndex) break;
        }
        path.Reverse();
        return path;
    }

    /// <summary>Octile distance: the exact cost on an empty grid with diagonal moves.</summary>
    public static float Heuristic(int c0, int r0, int c1, int r1)
    {
        int dx = Math.Abs(c1 - c0), dy = Math.Abs(r1 - r0);
        return Straight * Math.Max(dx, dy) + (Diagonal - Straight) * Math.Min(dx, dy);
    }

    /// <summary>String-pulling: drop every waypoint that the previous kept one can see past.</summary>
    public static List<Vector2> Smooth(NavGrid grid, List<Vector2> points)
    {
        if (points.Count <= 2) return points;

        var result = new List<Vector2> { points[0] };
        int anchor = 0;
        while (anchor < points.Count - 1)
        {
            int furthest = anchor + 1;
            for (int i = points.Count - 1; i > anchor + 1; i--)
            {
                if (grid.HasLineOfSight(points[anchor], points[i]))
                {
                    furthest = i;
                    break;
                }
            }
            result.Add(points[furthest]);
            anchor = furthest;
        }
        return result;
    }

    public static float Length(IReadOnlyList<Vector2> path)
    {
        float total = 0;
        for (int i = 1; i < path.Count; i++) total += Vector2.Distance(path[i - 1], path[i]);
        return total;
    }
}
