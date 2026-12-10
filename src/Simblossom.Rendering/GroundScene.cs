using System.Numerics;
using Microsoft.Maui.Graphics;
using Simblossom.Contracts;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering;

/// <summary>A drawing placed in the world: its point p lands at (X, Y) + p × Scale. Only what its viewBox holds is painted.</summary>
public readonly record struct SceneLayer(DrawList List, float X, float Y, float Scale)
{
    /// <summary>The part of the world it covers.</summary>
    public RectF Area
    {
        get
        {
            var vb = List.ViewBox;
            return new RectF(X + vb.X * Scale, Y + vb.Y * Scale, vb.Width * Scale, vb.Height * Scale);
        }
    }

    /// <summary>From the drawing's own coordinates to the pixels of a bitmap that shows <paramref name="source"/>.</summary>
    public Matrix3x2 Onto(RectF source, int pixelWidth, int pixelHeight) =>
        Matrix3x2.CreateScale(Scale) * Matrix3x2.CreateTranslation(X - source.X, Y - source.Y) *
        Matrix3x2.CreateScale(pixelWidth / source.Width, pixelHeight / source.Height);

    /// <summary>A rectangle of the world in the drawing's own coordinates, for leaving out the shapes that miss it.</summary>
    public RectF Local(RectF world) => new((world.X - X) / Scale, (world.Y - Y) / Scale, world.Width / Scale, world.Height / Scale);
}

/// <summary>
/// Everything under the farm that never changes: the meadow, the map pictures and the trees round the edge, in world
/// units. It is turned into tiles once, so a frame does not draw the trees one by one.
/// </summary>
public sealed class GroundScene
{
    private GroundScene(Color background, IReadOnlyList<SceneLayer> layers, RectF area)
    {
        Background = background;
        Layers = layers;
        Area = area;
    }

    public Color Background { get; }

    /// <summary>In painting order.</summary>
    public IReadOnlyList<SceneLayer> Layers { get; }

    /// <summary>The farm and everything round it that has something to show.</summary>
    public RectF Area { get; }

    public static GroundScene Farm(float width, float height, EdgeLayout? edge, DrawList map, DrawList? east, Func<string, DrawList> art, Color meadow)
    {
        // Both map pictures use the same coordinates: the world's (0, 0) is the main map's top left corner.
        float x = -map.ViewBox.X, y = -map.ViewBox.Y;
        var layers = new List<SceneLayer> { new(map, x, y, 1) };
        if (east is not null) layers.Add(new SceneLayer(east, x, y, 1));

        if (edge is not null)
        {
            const float Reach = 1000; // further out than any tree stands
            foreach (var tree in EdgeTrees.Around(width, height, edge, new RectF(-Reach, -Reach, width + 2 * Reach, height + 2 * Reach)))
                layers.Add(new SceneLayer(art(tree.Asset), tree.X, tree.Y, tree.Scale));
        }

        var area = new RectF(0, 0, width, height);
        foreach (var layer in layers) area = area.Union(layer.Area);
        return new GroundScene(meadow, layers, area);
    }

    /// <summary>
    /// 32.5: a play space: the ground drawing, what lies over it (a backdrop picture, or the code-drawn cliff) and the trees round the edge. The ground is drawn in code (<see cref="SpaceArt"/>).
    /// </summary>
    public static GroundScene Space(float width, float height, EdgeLayout? edge, DrawList ground, DrawList? over, Func<string, DrawList> art, Color background)
    {
        var layers = new List<SceneLayer> { new(ground, 0, 0, 1) };
        if (over is not null) layers.Add(new SceneLayer(over, 0, 0, 1));
        if (edge is not null)
        {
            const float Reach = 1000;
            foreach (var tree in EdgeTrees.Around(width, height, edge, new RectF(-Reach, -Reach, width + 2 * Reach, height + 2 * Reach)))
                layers.Add(new SceneLayer(art(tree.Asset), tree.X, tree.Y, tree.Scale));
        }
        var area = new RectF(0, 0, width, height);
        foreach (var layer in layers) area = area.Union(layer.Area);
        return new GroundScene(background, layers, area);
    }

    /// <summary>Paints the part of a scene inside <paramref name="source"/> onto a bitmap of the given size.</summary>
    public static void Paint(ICanvas canvas, IReadOnlyList<SceneLayer> layers, Color background, RectF source, int pixelWidth, int pixelHeight)
    {
        canvas.FillColor = background;
        canvas.FillRectangle(0, 0, pixelWidth, pixelHeight);

        float sx = pixelWidth / source.Width, sy = pixelHeight / source.Height;
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            var area = layer.Area;
            if (!area.IntersectsWith(source)) continue;
            canvas.SaveState();
            canvas.ClipRectangle((area.X - source.X) * sx, (area.Y - source.Y) * sy, area.Width * sx, area.Height * sy);
            SvgPainter.Draw(canvas, layer.List, layer.Onto(source, pixelWidth, pixelHeight), layer.Local(source));
            canvas.RestoreState();
        }
    }
}
