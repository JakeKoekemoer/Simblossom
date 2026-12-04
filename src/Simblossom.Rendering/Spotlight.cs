using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering;

/// <summary>
/// The shape of the walkthrough's spotlight: a veil over the whole screen with clear, rounded openings round the one or two things the
/// player is asked to use, and a soft edge so it reads as a glow rather than a cut. The veil is drawn as a few layers, each covering
/// everything outside its own openings; the openings get bigger layer by layer, so the grey thickens smoothly away from the targets.
/// Openings that would overlap are joined into one, so the veil never shows through the overlap.
/// It is geometry only: the app draws it, and it never touches the game.
/// </summary>
public static class Spotlight
{
    /// <summary>One clear, rounded opening in a layer of the veil.</summary>
    public readonly record struct Opening(RectF Rect, float Radius);

    /// <summary>One layer of the veil: everything outside every <see cref="Openings"/> is covered with <see cref="Alpha"/> of grey.</summary>
    public readonly record struct Layer(IReadOnlyList<Opening> Openings, float Alpha)
    {
        /// <summary>The first (main) opening's rectangle.</summary>
        public RectF Hole => Openings[0].Rect;

        /// <summary>The first (main) opening's corner radius.</summary>
        public float Radius => Openings[0].Radius;
    }

    /// <summary>The layers for one target; see the list overload.</summary>
    public static IReadOnlyList<Layer> Layers(RectF target, float viewWidth, float viewHeight, float pad = 8f, float feather = 26f, int steps = 7, float alpha = 0.55f) =>
        Layers([target], viewWidth, viewHeight, pad, feather, steps, alpha);

    /// <summary>
    /// The layers for targets on a screen of <paramref name="viewWidth"/> by <paramref name="viewHeight"/> dp. A target that is not there
    /// (too small to be real, or entirely off screen) is left out; with none left there are no layers.
    /// </summary>
    /// <param name="targets">Where the things are on screen, in dp.</param>
    /// <param name="pad">The clear margin round each target.</param>
    /// <param name="feather">How far the soft edge reaches beyond the margin.</param>
    /// <param name="steps">How many layers make the soft edge.</param>
    /// <param name="alpha">How grey the veil is, far from the targets (0 clear, 1 solid).</param>
    public static IReadOnlyList<Layer> Layers(IReadOnlyList<RectF> targets, float viewWidth, float viewHeight, float pad = 8f, float feather = 26f, int steps = 7, float alpha = 0.55f)
    {
        var real = targets.Where(t => t.Width >= 2 && t.Height >= 2 && t.Right >= 0 && t.Bottom >= 0 && t.Left <= viewWidth && t.Top <= viewHeight).ToList();
        if (real.Count == 0) return [];
        steps = Math.Max(1, steps);
        alpha = Math.Clamp(alpha, 0f, 0.95f);

        // Stacked like paint, `steps` layers of this alpha add up to the asked-for one.
        float each = 1f - MathF.Pow(1f - alpha, 1f / steps);

        var layers = new List<Layer>(steps);
        for (int i = 0; i < steps; i++)
        {
            // The first layer has the biggest openings (the veil only starts to show far from the targets); the last has the smallest.
            float grow = pad + feather * (steps - 1 - i) / Math.Max(1, steps - 1);
            var rects = real.Select(t => new RectF(t.Left - grow, t.Top - grow, t.Width + 2 * grow, t.Height + 2 * grow)).ToList();
            layers.Add(new Layer(Merge(rects).Select(r => new Opening(r, CornerRadius(r, grow))).ToList(), each));
        }
        return layers;
    }

    /// <summary>Joins rectangles that overlap or touch into their bounding rectangle, until none do.</summary>
    private static List<RectF> Merge(List<RectF> rects)
    {
        bool merged;
        do
        {
            merged = false;
            for (int a = 0; a < rects.Count && !merged; a++)
            {
                for (int b = a + 1; b < rects.Count && !merged; b++)
                {
                    if (rects[a].Left > rects[b].Right || rects[b].Left > rects[a].Right || rects[a].Top > rects[b].Bottom || rects[b].Top > rects[a].Bottom) continue;
                    float left = Math.Min(rects[a].Left, rects[b].Left), top = Math.Min(rects[a].Top, rects[b].Top);
                    float right = Math.Max(rects[a].Right, rects[b].Right), bottom = Math.Max(rects[a].Bottom, rects[b].Bottom);
                    rects[a] = new RectF(left, top, right - left, bottom - top);
                    rects.RemoveAt(b);
                    merged = true;
                }
            }
        } while (merged);
        return rects;
    }

    /// <summary>
    /// The corner radius for an opening or ring of this size: a small thing (a button, a pill, the tool dock) is outlined as a circle or a
    /// pill, matching its own shape; a big thing (a building, a field) as a rounded rectangle that grows a little with the soft edge.
    /// </summary>
    public static float CornerRadius(RectF rect, float grow = 0f)
    {
        float half = Math.Min(rect.Width, rect.Height) / 2f;
        return half <= SmallThing / 2f + grow ? half : Math.Min(14f + grow * 0.6f, half);
    }

    /// <summary>Things up to this size (dp, along their short side, before any margin) are outlined as circles and pills.</summary>
    private const float SmallThing = 130f;
}
