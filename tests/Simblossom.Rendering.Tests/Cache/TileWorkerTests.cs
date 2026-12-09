using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Cache;

/// <summary>P30.21: missing tiles are painted by a worker and added on the UI thread; the stand-ins cover the wait.</summary>
public class TileWorkerTests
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
        public List<Picture> Made { get; } = [];
        public IImage Render(DrawList list, RectF source, int w, int h) => Make(w, h);
        public IImage Render(GroundScene scene, RectF source, int w, int h) => Make(w, h);
        public IImage Decode(Stream stream, int maxWidth, int maxHeight) => Make(maxWidth, maxHeight);
        private Picture Make(int w, int h) { var p = new Picture(w, h); Made.Add(p); return p; }
    }

    /// <summary>Holds work until the test runs it; "UI" posts are held too.</summary>
    private sealed class Manual : ITileScheduler
    {
        public Queue<Action> Work { get; } = new();
        public Queue<Action> Ui { get; } = new();
        public bool IsAsync => true;
        public void Run(Action work) => Work.Enqueue(work);
        public void Post(Action onUi) => Ui.Enqueue(onUi);
        public void RunAll() { while (Work.Count > 0) Work.Dequeue()(); while (Ui.Count > 0) Ui.Dequeue()(); }
    }

    private static readonly DrawList Map = DrawListCompiler.Compile(
        SvgParser.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 2048 1024\"><rect width=\"2048\" height=\"1024\" fill=\"#7a9\"/></svg>"));
    private static readonly RectF View = new(0, 0, 1024, 512);
    private const int Step100 = 3;

    private static (MapTileRenderer Tiles, Factory Factory, Manual Sched, BitmapCache Cache) Make(long budget = 1L << 30)
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, budget);
        var sched = new Manual();
        var scene = GroundScene.Farm(2048, 1024, null, Map, null, _ => Map, Colors.Green);
        return (new MapTileRenderer(cache, "farm.ground", scene) { Scheduler = sched }, factory, sched, cache);
    }

    private static RecordingCanvas Frame(MapTileRenderer tiles)
    {
        var canvas = new RecordingCanvas();
        tiles.Draw(canvas, View, ScaleBuckets.ZoomSteps[Step100], Step100, 1f);
        return canvas;
    }

    [Fact]
    public void AMissingTile_IsQueued_NotPaintedInTheFrame()
    {
        var (tiles, factory, sched, _) = Make();
        Frame(tiles);
        Assert.Empty(factory.Made);               // nothing painted on the calling thread
        Assert.Equal(2, sched.Work.Count);        // two tiles in view, one job each
        Assert.True(tiles.Unfinished);            // draw again to pick them up
        Assert.Equal(0, tiles.LastDrawn);
    }

    [Fact]
    public void TheSameTile_IsNotQueuedTwice()
    {
        var (tiles, _, sched, _) = Make();
        Frame(tiles);
        Frame(tiles);
        Frame(tiles);
        Assert.Equal(2, sched.Work.Count);
    }

    [Fact]
    public void WhenTheWorkerIsDone_TheNextFrameDrawsTheTiles()
    {
        var (tiles, factory, sched, cache) = Make();
        Frame(tiles);
        sched.RunAll();
        Assert.Equal(2, factory.Made.Count);
        Assert.Equal(2, cache.Count);
        Frame(tiles);
        Assert.Equal(2, tiles.LastDrawn);
        Assert.False(tiles.Unfinished);
    }

    [Fact]
    public void WhileWorkIsPending_TheFrameStaysUnfinished_EvenWithNothingMoreToQueue()
    {
        var (tiles, _, sched, _) = Make();
        Frame(tiles);
        Frame(tiles);
        Assert.True(tiles.Unfinished);
        sched.RunAll();
        Frame(tiles);
        Assert.False(tiles.Unfinished);
    }

    [Fact]
    public void ATileForAnOldZoomStep_ThatArrivesLate_IsStillKeptOrDropped_WithoutLeaking()
    {
        var (tiles, factory, sched, cache) = Make();
        Frame(tiles);
        cache.Clear();                             // the app trimmed memory while the worker was busy
        sched.RunAll();
        Assert.Equal(2, cache.Count);              // arrives and is cached (it will be dropped by the normal LRU)
        cache.Clear();
        Assert.All(factory.Made, p => Assert.True(p.Disposed));
    }

    [Fact]
    public void ADuplicateArrival_IsDisposed()
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, 1L << 30);
        var key = new BitmapKey("k", 1000, 0);
        var first = new Picture(10, 10);
        var second = new Picture(10, 10);
        Assert.True(cache.Put(key, first, 10, 10));
        Assert.False(cache.Put(key, second, 10, 10));
        Assert.True(second.Disposed);
        Assert.False(first.Disposed);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void WithoutAScheduler_TilesAreStillPaintedInTheFrame()
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, 1L << 30);
        var scene = GroundScene.Farm(2048, 1024, null, Map, null, _ => Map, Colors.Green);
        var tiles = new MapTileRenderer(cache, "farm.ground", scene);
        Frame(tiles);
        Assert.Equal(2, factory.Made.Count);
        Assert.Equal(2, tiles.LastDrawn);
    }
}
