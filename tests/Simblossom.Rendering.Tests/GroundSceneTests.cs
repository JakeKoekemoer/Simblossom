using System.Numerics;
using Microsoft.Maui.Graphics;
using Simblossom.Contracts;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests;

/// <summary>29.3: the maps and the trees round them are one picture, cut into tiles.</summary>
public class GroundSceneTests
{
    private static DrawList Picture(string viewBox) => DrawListCompiler.Compile(
        SvgParser.Parse($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{viewBox}\"><circle r=\"3\" fill=\"#000\"/></svg>"));

    private static readonly DrawList Map = Picture("-760 -200 1480 700"), East = Picture("700 -200 820 700"), Tree = Picture("-45 -124 90 178");
    private static readonly EdgeLayout Edge = new(24, 60, 220, 36, 340);

    private static GroundScene Farm(EdgeLayout? edge) => GroundScene.Farm(2280, 700, edge, Map, East, _ => Tree, Colors.Green);

    [Fact]
    public void TheMaps_LieWhereTheyAlwaysDid()
    {
        var scene = Farm(Edge);

        Assert.Equal(new RectF(0, 0, 1480, 700), scene.Layers[0].Area);
        Assert.Equal(new RectF(1460, 0, 820, 700), scene.Layers[1].Area);
    }

    [Fact]
    public void EveryBorderTree_ComesAfterTheMaps_BackToFront()
    {
        var trees = Farm(Edge).Layers.Skip(2).ToList();
        var expected = EdgeTrees.Around(2280, 700, Edge, new RectF(-1000, -1000, 4280, 2700));

        Assert.Equal(expected.Select(t => (t.X, t.Y, t.Scale)), trees.Select(t => (t.X, t.Y, t.Scale)));
        Assert.Equal(trees.Select(t => t.Y).Order(), trees.Select(t => t.Y));
    }

    [Fact]
    public void TheScene_CoversTheFarmAndEveryTree()
    {
        var scene = Farm(Edge);

        Assert.True(scene.Area.Contains(new RectF(0, 0, 2280, 700)));
        Assert.All(scene.Layers, layer => Assert.True(scene.Area.Contains(layer.Area), $"{layer.Area}"));
        Assert.True(scene.Area.Bottom > 1000, "the deep southern border is inside");
    }

    [Fact]
    public void WithoutAnEdge_ThereAreOnlyTheMaps() => Assert.Equal(2, Farm(null).Layers.Count);

    [Fact]
    public void APlacedDrawing_LandsOnTheRightPixels()
    {
        var layer = new SceneLayer(Tree, 100, 50, 2);

        // The drawing's (10, 20) is the world's (120, 90); a bitmap showing from (80, 40) at two pixels a unit.
        var pixel = Vector2.Transform(new Vector2(10, 20), layer.Onto(new RectF(80, 40, 256, 128), 512, 256));

        Assert.Equal(new Vector2(80, 100), pixel);
    }

    [Fact]
    public void ATile_PaintsOnlyWhatReachesIntoIt_OverTheMeadow()
    {
        var canvas = new RecordingCanvas();
        SceneLayer[] layers = [new(Tree, 100, 100, 1), new(Tree, 900, 100, 1), new(Tree, 130, 120, 1)];

        GroundScene.Paint(canvas, layers, Colors.Green, new RectF(0, 0, 256, 256), 256, 256);

        Assert.Equal(Colors.Green, canvas.Calls[0].Color);
        // Each tree is one circle at its own origin: the far one is left out, the others come in the order given.
        var circles = canvas.Calls.Skip(1).Where(c => c.Name.StartsWith("Fill")).Select(c => c.Transform.Translation).ToList();
        Assert.Equal([new Vector2(100, 100), new Vector2(130, 120)], circles);
        Assert.Equal(canvas.SaveCount, canvas.RestoreCount);
    }

    [Fact]
    public void AWorldRectangle_CanBePutInADrawingsOwnCoordinates() =>
        Assert.Equal(new RectF(-10, -5, 128, 64), new SceneLayer(Tree, 100, 50, 2).Local(new RectF(80, 40, 256, 128)));
}
