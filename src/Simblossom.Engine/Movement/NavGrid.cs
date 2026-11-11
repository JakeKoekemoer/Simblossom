using System.Numerics;

namespace Simblossom.Engine.Movement;

/// <summary>
/// The walk grid over the farm: square cells, each free or blocked (SPEC §3.5: 8 × 8 world units over 1480 × 700).
/// </summary>
public sealed class NavGrid
{
    private readonly bool[] _blocked;

    public NavGrid(float worldWidth, float worldHeight, int cellSize)
    {
        if (cellSize <= 0) throw new ArgumentOutOfRangeException(nameof(cellSize));
        CellSize = cellSize;
        Columns = (int)MathF.Ceiling(worldWidth / cellSize);
        Rows = (int)MathF.Ceiling(worldHeight / cellSize);
        _blocked = new bool[Columns * Rows];
    }

    public int CellSize { get; }

    public int Columns { get; }

    public int Rows { get; }

    public bool InBounds(int col, int row) => col >= 0 && row >= 0 && col < Columns && row < Rows;

    public bool IsBlocked(int col, int row) => !InBounds(col, row) || _blocked[row * Columns + col];

    public bool IsFree(int col, int row) => !IsBlocked(col, row);

    public void Set(int col, int row, bool blocked)
    {
        if (InBounds(col, row)) _blocked[row * Columns + col] = blocked;
    }

    public (int Col, int Row) CellAt(float x, float y) => ((int)MathF.Floor(x / CellSize), (int)MathF.Floor(y / CellSize));

    public Vector2 Centre(int col, int row) => new((col + 0.5f) * CellSize, (row + 0.5f) * CellSize);

    public bool IsFreeAt(float x, float y)
    {
        var (c, r) = CellAt(x, y);
        return IsFree(c, r);
    }

    public int BlockedCount => _blocked.Count(b => b);

    /// <summary>Blocks every cell whose centre is inside the ellipse.</summary>
    public void BlockEllipse(float cx, float cy, float rx, float ry)
    {
        if (rx <= 0 || ry <= 0) return;
        var (c0, r0) = CellAt(cx - rx, cy - ry);
        var (c1, r1) = CellAt(cx + rx, cy + ry);
        bool any = false;
        for (int r = r0; r <= r1; r++)
        {
            for (int c = c0; c <= c1; c++)
            {
                var p = Centre(c, r);
                float dx = (p.X - cx) / rx, dy = (p.Y - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                {
                    Set(c, r, true);
                    any = true;
                }
            }
        }
        // Something smaller than a cell still blocks the cell it stands in.
        if (!any)
        {
            var (c, r) = CellAt(cx, cy);
            Set(c, r, true);
        }
    }

    /// <summary>Blocks every cell whose centre is inside the rectangle.</summary>
    public void BlockRect(float x, float y, float w, float h)
    {
        var (c0, r0) = CellAt(x, y);
        var (c1, r1) = CellAt(x + w, y + h);
        for (int r = r0; r <= r1; r++)
        {
            for (int c = c0; c <= c1; c++)
            {
                var p = Centre(c, r);
                if (p.X >= x && p.X <= x + w && p.Y >= y && p.Y <= y + h) Set(c, r, true);
            }
        }
    }

    /// <summary>Blocks the cells a thick line passes through (fences).</summary>
    public void BlockSegment(Vector2 a, Vector2 b, float halfThickness) => MarkSegment(a, b, halfThickness, true);

    /// <summary>Frees the cells along a segment (a gate gap).</summary>
    public void ClearSegment(Vector2 a, Vector2 b, float halfThickness) => MarkSegment(a, b, halfThickness, false);

    private void MarkSegment(Vector2 a, Vector2 b, float halfThickness, bool blocked)
    {
        float minX = MathF.Min(a.X, b.X) - halfThickness, maxX = MathF.Max(a.X, b.X) + halfThickness;
        float minY = MathF.Min(a.Y, b.Y) - halfThickness, maxY = MathF.Max(a.Y, b.Y) + halfThickness;
        var (c0, r0) = CellAt(minX, minY);
        var (c1, r1) = CellAt(maxX, maxY);
        for (int r = r0; r <= r1; r++)
        {
            for (int c = c0; c <= c1; c++)
            {
                if (DistanceToSegment(Centre(c, r), a, b) <= halfThickness) Set(c, r, blocked);
            }
        }
    }

    public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float len2 = ab.LengthSquared();
        if (len2 < 1e-6f) return Vector2.Distance(p, a);
        float t = Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f);
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>The free cell closest to a world point (the point's own cell when it is free), or null when the grid is full.</summary>
    public (int Col, int Row)? NearestFree(float x, float y, int maxRings = 40)
    {
        var (c0, r0) = CellAt(x, y);
        c0 = Math.Clamp(c0, 0, Columns - 1);
        r0 = Math.Clamp(r0, 0, Rows - 1);
        if (IsFree(c0, r0)) return (c0, r0);

        var target = new Vector2(x, y);
        for (int ring = 1; ring <= maxRings; ring++)
        {
            (int, int)? best = null;
            float bestDistance = float.MaxValue;
            for (int r = r0 - ring; r <= r0 + ring; r++)
            {
                for (int c = c0 - ring; c <= c0 + ring; c++)
                {
                    if (Math.Max(Math.Abs(c - c0), Math.Abs(r - r0)) != ring || !IsFree(c, r)) continue;
                    float d = Vector2.DistanceSquared(Centre(c, r), target);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = (c, r);
                    }
                }
            }
            if (best is not null) return best;
        }
        return null;
    }

    /// <summary>True when a straight walk between two points crosses no blocked cell.</summary>
    public bool HasLineOfSight(Vector2 a, Vector2 b)
    {
        float distance = Vector2.Distance(a, b);
        int steps = Math.Max(1, (int)MathF.Ceiling(distance / (CellSize / 8f)));
        var (pc, pr) = CellAt(a.X, a.Y);
        if (IsBlocked(pc, pr)) return false;
        for (int i = 1; i <= steps; i++)
        {
            var p = Vector2.Lerp(a, b, i / (float)steps);
            var (c, r) = CellAt(p.X, p.Y);
            if (c == pc && r == pr) continue;
            if (IsBlocked(c, r)) return false;
            // Crossing a cell corner: a wall drawn as diagonal cells must not be slipped through.
            if (c != pc && r != pr && (IsBlocked(c, pr) || IsBlocked(pc, r))) return false;
            pc = c;
            pr = r;
        }
        return true;
    }
}
