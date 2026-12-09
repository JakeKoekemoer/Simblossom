using Microsoft.Maui.Graphics;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Cache;

public class BitmapCacheTests
{
    private sealed class FakeImage(int w, int h) : IImage
    {
        public bool Disposed { get; private set; }
        public float Width => w;
        public float Height => h;
        public void Dispose() => Disposed = true;
        public IImage Downsize(float maxWidthOrHeight, bool disposeOriginal = false) => this;
        public IImage Downsize(float maxWidth, float maxHeight, bool disposeOriginal = false) => this;
        public IImage Resize(float width, float height, ResizeMode resizeMode = ResizeMode.Fit, bool disposeOriginal = false) => this;
        public void Save(Stream stream, ImageFormat format = ImageFormat.Png, float quality = 1) { }
        public Task SaveAsync(Stream stream, ImageFormat format = ImageFormat.Png, float quality = 1) => Task.CompletedTask;
        public void Draw(ICanvas canvas, RectF dirtyRect) { }
        public IImage ToPlatformImage() => this;
    }

    private sealed class FakeFactory : IBitmapFactory
    {
        public List<(RectF Source, int W, int H)> Renders { get; } = [];
        public List<FakeImage> Images { get; } = [];

        public IImage Render(GroundScene scene, RectF source, int pixelWidth, int pixelHeight) => Render((DrawList)null!, source, pixelWidth, pixelHeight);
        public IImage Decode(Stream stream, int maxWidth, int maxHeight) => Render((DrawList)null!, default, maxWidth, maxHeight);

        public IImage Render(DrawList list, RectF source, int pixelWidth, int pixelHeight)
        {
            Renders.Add((source, pixelWidth, pixelHeight));
            var image = new FakeImage(pixelWidth, pixelHeight);
            Images.Add(image);
            return image;
        }
    }

    private static readonly DrawList List = DrawListCompiler.Compile(
        SvgParser.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"-48 -130 96 156\"><circle r=\"3\" fill=\"#000\"/></svg>"));

    private static readonly RectF Box = new(0, 0, 10, 10);

    [Fact]
    public void SecondRequest_ForTheSameKey_IsServedFromTheCache()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, 1_000_000);
        var key = new BitmapKey("crops/lettuce_s3", 1000);

        var a = cache.GetOrRender(key, List, Box, 100, 100);
        var b = cache.GetOrRender(key, List, Box, 100, 100);

        Assert.Same(a, b);
        Assert.Single(factory.Renders);
        Assert.Equal((1, 1), (cache.Hits, cache.Misses));
    }

    [Fact]
    public void DifferentScaleBuckets_AndTiles_AreDifferentEntries()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, 1_000_000);

        cache.GetOrRender(new BitmapKey("map", 1000), List, Box, 10, 10);
        cache.GetOrRender(new BitmapKey("map", 1250), List, Box, 10, 10);
        cache.GetOrRender(new BitmapKey("map", 1000, 3), List, Box, 10, 10);

        Assert.Equal(3, factory.Renders.Count);
        Assert.Equal(3, cache.Count);
    }

    [Fact]
    public void Bytes_AreFourPerPixel()
    {
        var cache = new BitmapCache(new FakeFactory(), 1_000_000);

        cache.GetOrRender(new BitmapKey("a", 1), List, Box, 100, 50);

        Assert.Equal(100 * 50 * 4, cache.Bytes);
    }

    [Fact]
    public void OverBudget_EvictsTheLeastRecentlyUsed_AndDisposesIt()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, budgetBytes: 100 * 100 * 4 * 2); // room for two

        cache.GetOrRender(new BitmapKey("a", 1), List, Box, 100, 100);
        cache.GetOrRender(new BitmapKey("b", 1), List, Box, 100, 100);
        cache.GetOrRender(new BitmapKey("a", 1), List, Box, 100, 100); // "a" is now the most recent
        cache.GetOrRender(new BitmapKey("c", 1), List, Box, 100, 100); // pushes out "b"

        Assert.True(cache.Contains(new BitmapKey("a", 1)));
        Assert.False(cache.Contains(new BitmapKey("b", 1)));
        Assert.True(cache.Contains(new BitmapKey("c", 1)));
        Assert.True(factory.Images[1].Disposed);
        Assert.False(factory.Images[0].Disposed);
        Assert.Equal(1, cache.Evictions);
        Assert.True(cache.Bytes <= cache.BudgetBytes);
    }

    [Fact]
    public void AnImageLargerThanTheWholeBudget_IsStillReturned_AndKeptAlone()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, budgetBytes: 1000);
        cache.GetOrRender(new BitmapKey("small", 1), List, Box, 10, 10);

        var big = cache.GetOrRender(new BitmapKey("big", 1), List, Box, 100, 100);

        Assert.NotNull(big);
        Assert.False(((FakeImage)big).Disposed);
        Assert.True(cache.Contains(new BitmapKey("big", 1)));
        Assert.False(cache.Contains(new BitmapKey("small", 1)));
    }

    [Fact]
    public void Clear_DisposesEverything()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, 1_000_000);
        cache.GetOrRender(new BitmapKey("a", 1), List, Box, 10, 10);
        cache.GetOrRender(new BitmapKey("b", 1), List, Box, 10, 10);

        cache.Clear();

        Assert.Equal(0, cache.Count);
        Assert.Equal(0, cache.Bytes);
        Assert.All(factory.Images, i => Assert.True(i.Disposed));
    }

    [Fact]
    public void RemoveWhere_DropsMatchingEntriesOnly()
    {
        var cache = new BitmapCache(new FakeFactory(), 1_000_000);
        cache.GetOrRender(new BitmapKey("map", 500, 0), List, Box, 10, 10);
        cache.GetOrRender(new BitmapKey("map", 1000, 0), List, Box, 10, 10);
        cache.GetOrRender(new BitmapKey("crop", 500), List, Box, 10, 10);

        int removed = cache.RemoveWhere(k => k.AssetKey == "map" && k.ScaleBucket != 1000);

        Assert.Equal(1, removed);
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void GetSprite_RendersTheViewBox_AtTheBucketScale_RoundedUp()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, 1_000_000);

        cache.GetSprite("crops/lettuce_s3", List, pixelScale: 2.625f);

        var render = Assert.Single(factory.Renders);
        Assert.Equal(new RectF(-48, -130, 96, 156), render.Source);
        Assert.Equal((int)MathF.Ceiling(96 * 2.625f), render.W);
        Assert.Equal((int)MathF.Ceiling(156 * 2.625f), render.H);
    }

    [Theory]
    [InlineData(0.5f, 0)]
    [InlineData(0.57f, 0)]
    [InlineData(0.58f, 1)]
    [InlineData(0.65f, 1)]
    [InlineData(0.8f, 2)]
    [InlineData(0.95f, 3)]
    [InlineData(1f, 3)]
    [InlineData(1.25f, 4)]
    [InlineData(3f, 4)]
    [InlineData(0.1f, 0)]
    public void ZoomSteps_SnapToTheNearestOfTheFive(float zoom, int expectedIndex)
    {
        Assert.Equal(expectedIndex, ScaleBuckets.NearestStepIndex(zoom));
    }

    [Fact]
    public void ScaleBucket_IsZoomStepTimesDensity_InThousandths()
    {
        Assert.Equal(2625, ScaleBuckets.Bucket(zoomStepIndex: 3, density: 2.625f));
        Assert.Equal(1313, ScaleBuckets.Bucket(zoomStepIndex: 0, density: 2.625f)); // 0.5 × 2.625 = 1.3125
        Assert.Equal(2.625f, ScaleBuckets.PixelScale(3, 2.625f), 4);
    }

    [Fact]
    public void ScaleBucket_HalfResolution_HalvesThePixelScale()
    {
        Assert.Equal(1.3125f, ScaleBuckets.PixelScale(3, 2.625f, halfResolution: true), 4);
    }

    // ---- SB-12: tinted sprites ----

    [Fact]
    public void TintedSprites_AreKeyedByColourBucketAndPattern_AndCompiledOnlyOnAMiss()
    {
        var factory = new FakeFactory();
        var cache = new BitmapCache(factory, 10_000_000);
        var vb = new SvgViewBox(0, 0, 96, 64);
        int compiles = 0;
        DrawList Compile() { compiles++; return List; }

        var a = cache.GetTinted("fish/body_round", vb, Compile, tintBucket: 5, pattern: 1, pixelScale: 1f);
        var again = cache.GetTinted("fish/body_round", vb, Compile, 5, 1, 1f);
        var otherColour = cache.GetTinted("fish/body_round", vb, Compile, 6, 1, 1f);
        var otherPattern = cache.GetTinted("fish/body_round", vb, Compile, 5, 2, 1f);

        Assert.Same(a, again);
        Assert.NotSame(a, otherColour);
        Assert.NotSame(a, otherPattern);
        Assert.Equal(3, compiles);
        Assert.Equal(3, factory.Renders.Count);
        Assert.Equal((96, 64), (factory.Renders[0].W, factory.Renders[0].H));
    }

    [Fact]
    public void ManyTintedFish_StayWithinTheBudget_LeastRecentlyUsedGoFirst()
    {
        var factory = new FakeFactory();
        long oneBitmap = 96L * 64 * 4;
        var cache = new BitmapCache(factory, oneBitmap * 10);
        var vb = new SvgViewBox(0, 0, 96, 64);

        for (int bucket = 0; bucket < TintMath.BucketCount; bucket++) cache.GetTinted("fish/body_slim", vb, () => List, bucket, 0, 1f);

        Assert.True(cache.Bytes <= oneBitmap * 10);
        Assert.Equal(10, cache.Count);
        Assert.Contains(new BitmapKey("fish/body_slim", ScaleBuckets.Bucket(1f), -1, TintMath.BucketCount - 1, 0), new[] { new BitmapKey("fish/body_slim", ScaleBuckets.Bucket(1f), -1, TintMath.BucketCount - 1, 0) });
        Assert.True(cache.Contains(new BitmapKey("fish/body_slim", ScaleBuckets.Bucket(1f), -1, TintMath.BucketCount - 1, 0)));
        Assert.False(cache.Contains(new BitmapKey("fish/body_slim", ScaleBuckets.Bucket(1f), -1, 0, 0)));
    }

    [Fact]
    public void TheDefaultBudget_IsStill96Megabytes() => Assert.Equal(96L * 1024 * 1024, BitmapCache.DefaultBudgetBytes);
}

/// <summary>SB-35: when Android asks apps to give memory back, the cache drops its least recently used bitmaps.</summary>
public class BitmapCacheTrimTests
{
    private sealed class Image(int w, int h) : IImage
    {
        public float Width => w;
        public float Height => h;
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
        public IImage Render(DrawList list, RectF source, int pixelWidth, int pixelHeight) => new Image(pixelWidth, pixelHeight);
        public IImage Decode(Stream stream, int maxWidth, int maxHeight) => new Image(maxWidth, maxHeight);
        public IImage Render(GroundScene scene, RectF source, int pixelWidth, int pixelHeight) => new Image(pixelWidth, pixelHeight);
    }

    private static readonly DrawList List = DrawListCompiler.Compile(
        SvgParser.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><circle r=\"3\" fill=\"#000\"/></svg>"));

    [Fact]
    public void TrimTo_DropsTheLeastRecentlyUsedFirst_UntilItFits()
    {
        var cache = new BitmapCache(new Factory(), 1_000_000);
        for (int i = 0; i < 5; i++) cache.GetOrRender(new BitmapKey("a" + i, 1000), List, new RectF(0, 0, 10, 10), 100, 100); // 40 000 bytes each
        cache.TryGet(new BitmapKey("a0", 1000)); // a0 is now the most recently used

        cache.TrimTo(90_000);

        Assert.Equal(2, cache.Count);
        Assert.True(cache.Contains(new BitmapKey("a0", 1000)));
        Assert.True(cache.Contains(new BitmapKey("a4", 1000)));
        Assert.True(cache.Bytes <= 90_000);
    }

    [Fact]
    public void TrimTo_Zero_EmptiesTheCache_AndItRefillsOnDemand()
    {
        var cache = new BitmapCache(new Factory(), 1_000_000);
        cache.GetOrRender(new BitmapKey("a", 1000), List, new RectF(0, 0, 10, 10), 10, 10);
        cache.TrimTo(0);
        Assert.Equal((0, 0L), (cache.Count, cache.Bytes));
        cache.GetOrRender(new BitmapKey("a", 1000), List, new RectF(0, 0, 10, 10), 10, 10);
        Assert.Equal(1, cache.Count);
    }
}
