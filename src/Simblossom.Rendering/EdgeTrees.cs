using Microsoft.Maui.Graphics;
using Simblossom.Contracts;

namespace Simblossom.Rendering;

/// <summary>One tree or bush past the farm's edge. <see cref="InFront"/> ones are drawn over the farm (the bottom edge).</summary>
public readonly record struct EdgeTree(string Asset, float X, float Y, float Scale, bool InFront);

/// <summary>
/// Where the trees round the farm stand, so the view never ends in a straight cut: a row on the edge itself and a
/// scatter beyond it. Positions come from a hash of each place, never from a random stream, so they never move.
/// Drawing only: the walk grid keeps its own strip.
/// </summary>
public static class EdgeTrees
{
    public const string Bush = "props/hedge_bush";
    private const string Oak = "props/oak", Pine = "props/pine";

    /// <summary>How far a full-size tree reaches up from its foot.</summary>
    private const float TreeHeight = 155;

    /// <summary>How far apart the bushes over the top edge stand: close enough to overlap.</summary>
    private const float HedgeStep = 30;

    /// <summary>The trees whose feet are inside <paramref name="view"/>, back to front.</summary>
    public static List<EdgeTree> Around(float width, float height, EdgeLayout edge, RectF view)
    {
        var trees = new List<EdgeTree>();
        if (edge.Spacing <= 0) return trees;

        // The row on the edge: close together, to hide where the ground art stops.
        float step = edge.Spacing * 0.7f;
        for (int i = 0; i * step <= width; i++)
        {
            Add(trees, width, height, edge, view, i * step + Jitter(i, 0, 1) * 14, Jitter(i, 0, 2) * 8, i, 0);
            Add(trees, width, height, edge, view, i * step + Jitter(i, 1, 1) * 14, height + 8 + Jitter(i, 1, 2) * 5, i, 1);
        }
        for (int j = 1; j * step < height; j++)
        {
            Add(trees, width, height, edge, view, Jitter(j, 2, 1) * 8, j * step + Jitter(j, 2, 2) * 12, j, 2);
            Add(trees, width, height, edge, view, width + Jitter(j, 3, 1) * 8, j * step + Jitter(j, 3, 2) * 12, j, 3);
        }

        // Undergrowth along the top: the map art's own trees are cut flat there, and trunks are too narrow to hide it.
        // Each bush is nudged and sized differently, so it reads as scrub and not as a clipped hedge.
        for (int i = 0; i * HedgeStep <= width + HedgeStep; i++)
        {
            float x = i * HedgeStep + Jitter(i, 4, 1) * 5, y = 10 + Jitter(i, 4, 2) * 9;
            if (view.Contains(x, y)) trees.Add(new EdgeTree(Bush, x, y, 0.85f + Jitter(i, 4, 5) * 0.25f, false));
        }

        // The scatter beyond it, only over the part of the grid the view can see.
        float rowStep = edge.Spacing * 0.8f;
        int firstRow = (int)MathF.Floor((MathF.Max(view.Top, -edge.Depth) - rowStep) / rowStep);
        int lastRow = (int)MathF.Ceiling((MathF.Min(view.Bottom, height + edge.SouthReach) + rowStep) / rowStep);
        int firstColumn = (int)MathF.Floor((MathF.Max(view.Left, -edge.Depth) - edge.Spacing * 2) / edge.Spacing);
        int lastColumn = (int)MathF.Ceiling((MathF.Min(view.Right, width + edge.Depth) + edge.Spacing * 2) / edge.Spacing);
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                float x = column * edge.Spacing + (row & 1) * edge.Spacing / 2 + Jitter(column, row, 3) * edge.Spacing * 0.28f;
                float y = row * rowStep + Jitter(column, row, 4) * rowStep * 0.28f;
                float outward = MathF.Max(MathF.Max(-x, x - width), MathF.Max(-y, y - height));
                // The south reaches further than the other three sides.
                if (outward < rowStep / 2 || MathF.Max(MathF.Max(-x, x - width), -y) > edge.Depth || y - height > edge.SouthReach) continue;
                Add(trees, width, height, edge, view, x, y, column, row);
            }
        }

        trees.Sort(static (a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        return trees;
    }

    private static void Add(List<EdgeTree> trees, float width, float height, EdgeLayout edge, RectF view, float x, float y, int a, int b)
    {
        if (!view.Contains(x, y)) return;
        float scale = 0.9f + (Jitter(a, b, 5) + 1) * 0.1f;
        bool inFront = y > height - edge.SouthStop;
        string asset = (Hash(a, b, 6) % 5) switch { 0 or 1 => Oak, 2 or 3 => Pine, _ => Bush };
        // In front of the farm, a tall tree must stand so far down that its top stays below where the farmer stops.
        if (inFront && y - TreeHeight * scale < height - edge.SouthStop) asset = Bush;
        trees.Add(new EdgeTree(asset, x, y, scale, inFront));
    }

    /// <summary>A steady value in [-1, 1] for a place.</summary>
    private static float Jitter(int a, int b, int salt) => (Hash(a, b, salt) % 2001) / 1000f - 1f;

    private static uint Hash(int a, int b, int salt)
    {
        uint h = unchecked((uint)(a * 374761393) ^ (uint)(b * 668265263) ^ (uint)(salt * 1442695041));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return h ^ (h >> 16);
    }
}
