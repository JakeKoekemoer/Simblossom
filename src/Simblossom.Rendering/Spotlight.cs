using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering;

/// <summary>
/// The shape of the walkthrough's spotlight: a veil over the whole screen with a clear, rounded hole round the one thing the player is
/// asked to use, and a soft edge so it reads as a glow rather than a cut. The veil is drawn as a few layers, each covering everything
/// outside its own hole; the holes get bigger layer by layer, so the grey thickens smoothly away from the target.
/// It is geometry only: the app draws it, and it never touches the game.
/// </summary>
public static class Spotlight
{
    /// <summary>One layer of the veil: everything outside <see cref="Hole"/> is covered with <see cref="Alpha"/> of grey.</summary>
    public readonly record struct Layer(RectF Hole, float Radius, float Alpha);

    /// <summary>
    /// The layers for a target on a screen of <paramref name="viewWidth"/> by <paramref name="viewHeight"/> dp, or none when the target
    /// is not there (too small to be real, or entirely off screen).
    /// </summary>
    /// <param name="target">Where the thing is on screen, in dp.</param>
    /// <param name="pad">The clear margin round the target.</param>
    /// <param name="feather">How far the soft edge reaches beyond the margin.</param>
    /// <param name="steps">How many layers make the soft edge.</param>
    /// <param name="alpha">How grey the veil is, far from the target (0 clear, 1 solid).</param>
    public static IReadOnlyList<Layer> Layers(RectF target, float viewWidth, float viewHeight, float pad = 8f, float feather = 26f, int steps = 7, float alpha = 0.55f)
    {
        if (target.Width < 2 || target.Height < 2 || target.Right < 0 || target.Bottom < 0 || target.Left > viewWidth || target.Top > viewHeight) return [];
        steps = Math.Max(1, steps);
        alpha = Math.Clamp(alpha, 0f, 0.95f);

        // Stacked like paint, `steps` layers of this alpha add up to the asked-for one.
        float each = 1f - MathF.Pow(1f - alpha, 1f / steps);

        var layers = new List<Layer>(steps);
        for (int i = 0; i < steps; i++)
        {
            // The first layer has the biggest hole (the veil only starts to show far from the target); the last has the smallest.
            float grow = pad + feather * (steps - 1 - i) / Math.Max(1, steps - 1);
            var hole = new RectF(target.Left - grow, target.Top - grow, target.Width + 2 * grow, target.Height + 2 * grow);
            layers.Add(new Layer(hole, CornerRadius(hole, grow), each));
        }
        return layers;
    }

    /// <summary>
    /// The corner radius for a hole or ring of this size: a small thing (a button, a pill, the tool dock) is outlined as a circle or a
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
