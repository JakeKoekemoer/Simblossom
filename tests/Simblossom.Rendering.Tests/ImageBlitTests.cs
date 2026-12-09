using Microsoft.Maui.Graphics;
using Simblossom.Rendering;

namespace Simblossom.Rendering.Tests;

/// <summary>P30.12: a faster drawer may take a picture, but when it declines the normal call always draws it.</summary>
[Collection("ImageBlit")]
public class ImageBlitTests
{
    private sealed class Picture : IImage
    {
        public float Width => 1;
        public float Height => 1;
        public void Dispose() { }
        public IImage Downsize(float maxWidthOrHeight, bool disposeOriginal = false) => this;
        public IImage Downsize(float maxWidth, float maxHeight, bool disposeOriginal = false) => this;
        public IImage Resize(float width, float height, ResizeMode resizeMode = ResizeMode.Fit, bool disposeOriginal = false) => this;
        public void Draw(ICanvas canvas, RectF dirtyRect) { }
        public void Save(Stream stream, ImageFormat format = ImageFormat.Png, float quality = 1) { }
        public Task SaveAsync(Stream stream, ImageFormat format = ImageFormat.Png, float quality = 1) => Task.CompletedTask;
        public IImage ToPlatformImage() => this;
        public IImage ToImage(int width, int height, float scale = 1) => this;
    }

    [Fact]
    public void NoFastDrawer_UsesTheNormalCall()
    {
        ImageBlit.Fast = null;
        var canvas = new RecordingCanvas();
        ImageBlit.Draw(canvas, new Picture(), 1, 2, 3, 4);
        Assert.Single(canvas.Images);
    }

    [Fact]
    public void FastDrawerThatDeclines_FallsBackToTheNormalCall()
    {
        ImageBlit.Fast = (_, _, _, _, _, _) => false;
        try
        {
            var canvas = new RecordingCanvas();
            ImageBlit.Draw(canvas, new Picture(), 1, 2, 3, 4);
            Assert.Single(canvas.Images);
        }
        finally { ImageBlit.Fast = null; }
    }

    [Fact]
    public void FastDrawerThatDraws_StopsTheNormalCall()
    {
        int fast = 0;
        ImageBlit.Fast = (_, _, _, _, _, _) => { fast++; return true; };
        try
        {
            var canvas = new RecordingCanvas();
            ImageBlit.Draw(canvas, new Picture(), 1, 2, 3, 4);
            Assert.Equal(1, fast);
            Assert.Empty(canvas.Images);
        }
        finally { ImageBlit.Fast = null; }
    }
}
