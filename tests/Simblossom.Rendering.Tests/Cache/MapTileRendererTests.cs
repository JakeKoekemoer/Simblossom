using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Cache;

/// <summary>
/// Zoom stutter (docs/performance/FINDINGS.md §6): a new zoom step starts with none of its tiles. Until they are rendered, the
/// last zoom step that was fully drawn is shown in their place, scaled, and the new tiles never cost more than the budget per frame.
/// </summary>
public class MapTileRendererTests
{
    private sealed class Picture(int w, int h) : IImage
    {
        public float Width => w;
        public float Height => h;
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
        public IImage Downsize(float maxWidthOrHeight, bool disposeOriginal = false) => this;
        public IImage Downsize(float maxWidth, float maxHeight, bool disposeOriginal = false) => this;
        public IImage Resize(float width, float height, ResizeMode resizeMode = ResizeMode.Fit, bool disposeOriginal = false) => this;
        public void Save(Stream stream, ImageFormat format = ImageFormat.Png, float quality = 1) { }
        public Task SaveAsync(Stream stream, ImageFormat format = ImageFormat.Png, float quality = 1) => Task.CompletedTask;
        public void Draw(ICanvas canvas, RectF dirtyRect) { }
        public IImage ToPlatformImage() => this;
    }

    private sealed class Factory : IBitmapFactory
    {
        public List<IImage> Made { get; } = [];

        public IImage Render(DrawList list, RectF source, int pixelWidth, int pixelHeight) => Make(pixelWidth, pixelHeight);

        public IImage Render(GroundScene scene, RectF source, int pixelWidth, int pixelHeight) => Make(pixelWidth, pixelHeight);
        public IImage Decode(Stream stream, int maxWidth, int maxHeight) => Make(maxWidth, maxHeight);

        private Picture Make(int w, int h)
        {
            var image = new Picture(w, h);
            Made.Add(image);
            return image;
        }
    }

    private static readonly DrawList Map = DrawListCompiler.Compile(
        SvgParser.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 2048 1024\"><rect width=\"2048\" height=\"1024\" fill=\"#7a9\"/></svg>"));

    // At zoom step 4 (1.0) and density 1 a tile is 512 units: this view shows 2 tiles. At step 5 (1.25) it shows 3 x 2, at step 3 (0.8) 2 x 1.
    private static readonly RectF View = new(0, 0, 1024, 512);
    private const int Step100 = 3, Step125 = 4, Step80 = 2;

    private static (MapTileRenderer Tiles, Factory Factory) Make(long budget = 1L << 30)
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, budget);
        var scene = GroundScene.Farm(2048, 1024, null, Map, null, _ => Map, Colors.Green);
        return (new MapTileRenderer(cache, "farm.ground", scene), factory);
    }

    private static RecordingCanvas Frame(MapTileRenderer tiles, int step)
    {
        var canvas = new RecordingCanvas();
        tiles.Draw(canvas, View, ScaleBuckets.ZoomSteps[step], step, 1f);
        return canvas;
    }

    private static void Finish(MapTileRenderer tiles, int step)
    {
        for (int i = 0; i < 20; i++)
        {
            Frame(tiles, step);
            if (!tiles.Unfinished) return;
        }
        Assert.Fail("the zoom step never finished");
    }

    [Fact]
    public void NewZoomStep_ShowsTheLastFinishedStepUnderneath_UntilItsOwnTilesAreReady()
    {
        var (tiles, factory) = Make();
        Finish(tiles, Step100);
        var old = factory.Made.ToList();
        Assert.Equal(2, old.Count);

        tiles.RenderBudgetPerFrame = 1;
        var canvas = Frame(tiles, Step125);

        Assert.True(tiles.Unfinished);
        Assert.Equal(2, tiles.LastFallbackDrawn);
        Assert.Equal(1, tiles.LastRendered);
        // The old step first, so the new tile is painted over it.
        Assert.Equal([old[0], old[1], factory.Made[^1]], canvas.Images);
    }

    [Fact]
    public void Fallback_NeverRendersTiles_OnlyTheBudgetDoes()
    {
        var (tiles, factory) = Make();
        Finish(tiles, Step100);
        tiles.RenderBudgetPerFrame = 1;

        for (int frame = 1; frame <= 3; frame++)
        {
            Frame(tiles, Step125);
            Assert.Equal(2 + frame, factory.Made.Count);
        }
    }

    [Fact]
    public void FinishedZoomStep_DrawsOnlyItsOwnTiles()
    {
        var (tiles, _) = Make();
        Finish(tiles, Step100);
        tiles.RenderBudgetPerFrame = 1;
        Finish(tiles, Step125);

        var canvas = Frame(tiles, Step125);

        Assert.Equal(0, tiles.LastFallbackDrawn);
        Assert.Equal(6, canvas.Images.Count);
    }

    [Fact]
    public void FirstFrameEver_HasNothingToFallBackOn()
    {
        var (tiles, _) = Make();
        tiles.RenderBudgetPerFrame = 1;

        var canvas = Frame(tiles, Step125);

        Assert.Equal(0, tiles.LastFallbackDrawn);
        Assert.Single(canvas.Images);
    }

    [Fact]
    public void PinchingThroughSteps_FallsBackOnTheLastFinishedStep_NotOneLeftHalfDrawn()
    {
        var (tiles, factory) = Make();
        Finish(tiles, Step100);
        var finished = factory.Made.ToList();
        tiles.RenderBudgetPerFrame = 1;
        Frame(tiles, Step125); // left unfinished: one of six tiles

        var canvas = Frame(tiles, Step80);

        Assert.Equal(2, tiles.LastFallbackDrawn);
        Assert.Equal(finished, canvas.Images.Take(2));
    }

    [Fact]
    public void ATileIsNeverDrawnAfterItHasBeenDisposed_EvenWhenALowBudgetEvictsItMidFrame()
    {
        // Two 512 x 512 tiles are 2 MB; the budget holds one and a half. Rendering the second evicts (and disposes) the first.
        var (tiles, _) = Make(budget: 1_500_000);
        var canvas = new RecordingCanvas();
        var drawnDisposed = new List<IImage>();
        canvas.OnDrawImage = image => { if (((Picture)image).Disposed) drawnDisposed.Add(image); };

        tiles.Draw(canvas, View, ScaleBuckets.ZoomSteps[Step100], Step100, 1f);

        Assert.Empty(drawnDisposed);
        Assert.Equal(2, canvas.Images.Count);
    }

    [Fact]
    public void StandIns_AreDrawnBeforeAnyNewTile_AndNeverAfterOneIsDisposed()
    {
        var (tiles, factory) = Make();
        Finish(tiles, Step100);
        tiles.RenderBudgetPerFrame = 1;
        var canvas = new RecordingCanvas();
        var drawnDisposed = new List<IImage>();
        canvas.OnDrawImage = image => { if (((Picture)image).Disposed) drawnDisposed.Add(image); };

        tiles.Draw(canvas, View, ScaleBuckets.ZoomSteps[Step125], Step125, 1f);

        Assert.Empty(drawnDisposed);
        Assert.Equal(2, tiles.LastFallbackDrawn);
        Assert.Equal(factory.Made[^1], canvas.Images[^1]); // the new tile goes over the stand-ins
    }
}
