namespace Simblossom.Contracts;

/// <summary>Where a visitor is drawn right now: the ground point, which way it faces, how solid it is and which of its two frames.</summary>
public readonly record struct VisitorPose(float X, float Y, bool FacingLeft, float Alpha, int Frame);

/// <summary>
/// SB-28: the small paths of the visitors, as pure functions of the seconds since they came (so the App only draws and the shapes can be
/// tested). The layout gives the cottage bench's places; every other bench uses the same offsets from its own seat. With Reduced effects
/// a visitor only fades in at its resting place.
/// </summary>
public static class VisitorMotion
{
    private const float ButterflySpeed = 38f, HedgehogSpeed = 14f, CatWalkSeconds = 3f, CatComesFrom = 90f, RobinDropSeconds = 0.6f, RobinDrop = 50f, FadeSeconds = 0.4f;

    public static VisitorPose Pose(string id, BenchLayout layout, Pt cottageBench, Pt bench, float age, bool reacting, bool reduced)
    {
        float dx = bench.X - cottageBench.X, dy = bench.Y - cottageBench.Y;
        Pt At(Pt p) => new(p.X + dx, p.Y + dy);
        float fade = Math.Clamp(age / FadeSeconds, 0f, 1f);

        switch (id)
        {
            case "robin":
            {
                var perch = At(layout.Robin);
                if (reduced) return new VisitorPose(perch.X, perch.Y, layout.FacingLeft, fade, reacting ? 1 : 0);
                float drop = age < RobinDropSeconds ? (1f - age / RobinDropSeconds) * RobinDrop : 0f;
                // It hops now and then: a short bob once a second and a half.
                float phase = (age - RobinDropSeconds) % 1.5f;
                float hop = age > RobinDropSeconds && phase < 0.3f ? MathF.Sin(phase / 0.3f * MathF.PI) * 4f : 0f;
                return new VisitorPose(perch.X, perch.Y - drop - hop, layout.FacingLeft, 1f, reacting || hop > 0 ? 1 : 0);
            }
            case "butterfly":
            {
                var path = layout.Butterfly.Select(At).ToList();
                if (reduced || path.Count < 2) return new VisitorPose(path[path.Count / 2].X, path[path.Count / 2].Y - 26, false, fade, 0);
                var (x, y, left) = AlongPingPong(path, age * ButterflySpeed);
                float flutter = MathF.Sin(age * 7f) * 6f;
                return new VisitorPose(x, y - 26 + flutter, left, 1f, (int)(age * 8f) % 2);
            }
            case "hedgehog":
            {
                var a = At(layout.HedgehogFrom);
                var b = At(layout.HedgehogTo);
                if (reduced) return new VisitorPose((a.X + b.X) / 2, (a.Y + b.Y) / 2, false, fade, 0);
                var (x, y, left) = AlongPingPong([a, b], reacting ? 0 : age * HedgehogSpeed);
                return new VisitorPose(x, y, left, 1f, reacting ? 1 : (int)(age * 3f) % 2);
            }
            default: // the cat
            {
                var seat = At(layout.Cat);
                if (reduced) return new VisitorPose(seat.X, seat.Y, true, fade, reacting ? 1 : 0);
                float walk = Math.Clamp(age / CatWalkSeconds, 0f, 1f);
                float x = seat.X + (1f - walk) * CatComesFrom;
                // Walking: it bobs a little; once it is sitting it swishes its tail, and purrs (the second frame) when tapped.
                float bob = walk < 1f ? MathF.Abs(MathF.Sin(age * 9f)) * 2f : 0f;
                int frame = walk < 1f ? (int)(age * 5f) % 2 : reacting ? 1 : (int)(age * 1.5f) % 2;
                return new VisitorPose(x, seat.Y - bob, true, 1f, frame);
            }
        }
    }

    /// <summary>A point a distance along a polyline that is walked there and back again forever, and whether it is heading left.</summary>
    public static (float X, float Y, bool Left) AlongPingPong(IReadOnlyList<Pt> path, float distance)
    {
        float total = 0;
        for (int i = 1; i < path.Count; i++) total += Dist(path[i - 1], path[i]);
        if (total <= 0.001f) return (path[0].X, path[0].Y, false);

        float d = distance % (2 * total);
        bool back = d > total;
        if (back) d = 2 * total - d;
        for (int i = 1; i < path.Count; i++)
        {
            float seg = Dist(path[i - 1], path[i]);
            if (d <= seg || i == path.Count - 1)
            {
                float t = seg <= 0 ? 0 : Math.Min(1f, d / seg);
                float x = path[i - 1].X + (path[i].X - path[i - 1].X) * t, y = path[i - 1].Y + (path[i].Y - path[i - 1].Y) * t;
                float heading = path[i].X - path[i - 1].X;
                return (x, y, back ? heading > 0 : heading < 0);
            }
            d -= seg;
        }
        return (path[^1].X, path[^1].Y, false);
    }

    private static float Dist(Pt a, Pt b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
}
