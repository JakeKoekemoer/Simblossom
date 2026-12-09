using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Cache;

/// <summary>
/// P30.5 (Finding 2b): disposing a picture only lets go of .NET's handle; the pixels stay until Android's own collector runs (40 MB seen). After a
/// large removal the cache says a collection is worth asking for, once. Everyday eviction while scrolling never asks.
/// </summary>
public class CollectAdviceTests
{
    private sealed class Picture : IImage
    {
        public float Width => 1;
        public float Height => 1;
        public void Dispose() { }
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
        public IImage Render(DrawList list, RectF source, int pixelWidth, int pixelHeight) => new Picture();
        public IImage Render(GroundScene scene, RectF source, int pixelWidth, int pixelHeight) => new Picture();
        public IImage Decode(Stream stream, int maxWidth, int maxHeight) => new Picture();
    }

    private static readonly DrawList List = DrawListCompiler.Compile(
        SvgParser.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><circle r=\"3\" fill=\"#000\"/></svg>"));

    private static readonly RectF Box = new(0, 0, 10, 10);

    private const int FourMb = 1024; // a 1024 x 1024 picture at 4 bytes a pixel

    private static BitmapCache Filled(int pictures, long budget = 1L << 30)
    {
        var cache = new BitmapCache(new Factory(), budget);
        for (int i = 0; i < pictures; i++) cache.GetOrRender(new BitmapKey("tile", 1000, i), List, Box, FourMb, FourMb);
        return cache;
    }

    [Fact]
    public void NothingReleased_NoAdvice() => Assert.False(Filled(3).TakeCollectAdvice());

    [Fact]
    public void ReleasingEightMegabytesInOneGo_AdvisesOnce()
    {
        var cache = Filled(4);
        cache.TrimTo(8L * 1024 * 1024); // drops two 4 MB pictures

        Assert.True(cache.TakeCollectAdvice());
        Assert.False(cache.TakeCollectAdvice()); // asked for once
    }

    [Fact]
    public void SmallRemovals_AddUpUntilTheyAreWorthACollection()
    {
        var cache = Filled(4);
        cache.TrimTo(12L * 1024 * 1024); // 4 MB released
        Assert.False(cache.TakeCollectAdvice());
        cache.TrimTo(8L * 1024 * 1024);  // 4 MB more
        Assert.True(cache.TakeCollectAdvice());
    }

    [Fact]
    public void RemoveWhere_Counts()
    {
        var cache = Filled(3);
        cache.RemoveWhere(k => k.Tile < 2);
        Assert.True(cache.TakeCollectAdvice());
    }

    [Fact]
    public void Clear_Counts()
    {
        var cache = Filled(2);
        cache.Clear();
        Assert.True(cache.TakeCollectAdvice());
    }

    [Fact]
    public void EverydayEvictionWhileScrolling_NeverAdvises()
    {
        // A budget of one picture: every new picture evicts the last one, many times over.
        var cache = Filled(10, budget: 5L * 1024 * 1024);

        Assert.True(cache.Evictions >= 8);
        Assert.False(cache.TakeCollectAdvice());
    }

    [Fact]
    public void ReleasedBytes_AreReportedForTheLog()
    {
        var cache = Filled(4);
        cache.TrimTo(0);
        Assert.Equal(16L * 1024 * 1024, cache.ReleasedSinceCollect);
        cache.TakeCollectAdvice();
        Assert.Equal(0L, cache.ReleasedSinceCollect);
    }
}
