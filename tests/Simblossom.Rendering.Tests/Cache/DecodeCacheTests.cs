using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Cache;

/// <summary>P30.24: a painting (a raster scene) is decoded once, at screen size, and every screen that shows it shares that copy.</summary>
public class DecodeCacheTests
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
        public int Decodes;
        public (int W, int H) LastMax;
        public IImage Render(DrawList list, RectF source, int w, int h) => new Picture(w, h);
        public IImage Render(GroundScene scene, RectF source, int w, int h) => new Picture(w, h);
        public IImage Decode(Stream stream, int maxWidth, int maxHeight)
        {
            Decodes++;
            LastMax = (maxWidth, maxHeight);
            return new Picture(maxWidth, maxHeight);
        }
    }

    [Fact]
    public void TheSecondAsk_IsServedFromTheCache()
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, 1L << 30);
        int opened = 0;
        Stream? Open() { opened++; return new MemoryStream([1]); }

        var a = cache.GetDecoded("scenes/golden_hour", Open, 1280, 576);
        var b = cache.GetDecoded("scenes/golden_hour", Open, 1280, 576);
        Assert.Same(a, b);
        Assert.Equal(1, factory.Decodes);
        Assert.Equal(1, opened);
        Assert.Equal(1280L * 576 * 4, cache.Bytes);
    }

    [Fact]
    public void ADifferentSize_IsAnotherEntry()
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, 1L << 30);
        Stream? Open() => new MemoryStream([1]);
        cache.GetDecoded("p", Open, 800, 400);
        cache.GetDecoded("p", Open, 1600, 800);
        Assert.Equal(2, factory.Decodes);
    }

    [Fact]
    public void AMissingRaster_ReturnsNull_AndIsNotCached()
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, 1L << 30);
        Assert.Null(cache.GetDecoded("nope", () => null, 100, 100));
        Assert.Equal(0, cache.Count);
        Assert.Equal(0, factory.Decodes);
    }

    [Fact]
    public void ADecodedPainting_CountsAgainstTheBudget_AndCanBeTrimmed()
    {
        var factory = new Factory();
        var cache = new BitmapCache(factory, 1L << 30);
        var image = (Picture)cache.GetDecoded("p", () => new MemoryStream([1]), 100, 100)!;
        cache.TrimTo(0);
        Assert.True(image.Disposed);
        Assert.Equal(0, cache.Count);
    }
}
