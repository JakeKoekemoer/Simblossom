namespace Simblossom.Contracts;

/// <summary>A rectangle in screen units: left, top, width, height.</summary>
public readonly record struct TagRect(double X, double Y, double W, double H)
{
    public double Right => X + W;
    public double Bottom => Y + H;
    public bool Overlaps(TagRect o) => X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;
}

/// <summary>
/// P15.4: keeps the world tags (For sale, Build, field signs) from sitting on top of each other or under the HUD, so each one can be
/// tapped. Plain maths: tags are nudged straight down (or up, when that is nearer an obstacle's edge) until they are clear.
/// </summary>
public static class TagLayout
{
    public const double Gap = 3;

    /// <summary>
    /// Returns each tag's rectangle after nudging, in the order given. Tags are settled top to bottom (then left to right), so a
    /// tag higher up on the screen keeps its true place.
    /// </summary>
    public static IReadOnlyList<TagRect> Resolve(IReadOnlyList<TagRect> tags, IReadOnlyList<TagRect> obstacles, TagRect view)
    {
        var result = new TagRect[tags.Count];
        var placed = new List<TagRect>();
        foreach (int i in Enumerable.Range(0, tags.Count).OrderBy(i => tags[i].Y).ThenBy(i => tags[i].X))
        {
            var r = tags[i];
            for (int pass = 0; pass < 24; pass++)
            {
                var hit = obstacles.Cast<TagRect?>().FirstOrDefault(o => o!.Value.Overlaps(r));
                if (hit is { } o)
                {
                    double below = o.Bottom + Gap, above = o.Y - r.H - Gap;
                    // Go the nearer way, but not off the top of the view.
                    bool down = above < view.Y || Math.Abs(below - r.Y) <= Math.Abs(above - r.Y);
                    r = r with { Y = down ? below : above };
                    continue;
                }
                var other = placed.Cast<TagRect?>().FirstOrDefault(p => p!.Value.Overlaps(r));
                if (other is { } p)
                {
                    r = r with { Y = p.Bottom + Gap };
                    continue;
                }
                break;
            }
            // Keep it on screen.
            r = r with { X = Math.Clamp(r.X, view.X, Math.Max(view.X, view.Right - r.W)), Y = Math.Clamp(r.Y, view.Y, Math.Max(view.Y, view.Bottom - r.H)) };
            result[i] = r;
            placed.Add(r);
        }
        return result;
    }
}
