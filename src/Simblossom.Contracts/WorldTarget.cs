namespace Simblossom.Contracts;

public enum TargetShape
{
    /// <summary>A diamond around a centre (plots).</summary>
    Diamond,
    /// <summary>An upright rectangle (buildings, sign tags, props).</summary>
    Box,
    /// <summary>A closed outline (lots).</summary>
    Polygon,
}

/// <summary>
/// Something on the farm that can be tapped, in world units. The Engine lists them in draw order with every
/// snapshot (SPEC §3.5); the last one in the list that contains the tap wins.
/// </summary>
public sealed record WorldTarget(
    TargetId Id,
    TargetShape Shape,
    Box Bounds,
    IReadOnlyList<Pt>? Outline,
    string Label)
{
    public static WorldTarget Diamond(TargetId id, float cx, float cy, float halfWidth, float halfHeight, string label) =>
        new(id, TargetShape.Diamond, new Box(cx - halfWidth, cy - halfHeight, halfWidth * 2, halfHeight * 2), null, label);

    public static WorldTarget Rect(TargetId id, Box box, string label) => new(id, TargetShape.Box, box, null, label);

    public static WorldTarget Polygon(TargetId id, IReadOnlyList<Pt> outline, string label)
    {
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var p in outline)
        {
            minX = MathF.Min(minX, p.X); minY = MathF.Min(minY, p.Y);
            maxX = MathF.Max(maxX, p.X); maxY = MathF.Max(maxY, p.Y);
        }
        return new WorldTarget(id, TargetShape.Polygon, new Box(minX, minY, maxX - minX, maxY - minY), outline, label);
    }
}
