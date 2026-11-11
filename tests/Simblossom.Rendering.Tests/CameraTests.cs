using System.Numerics;
using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Tests;

public class CameraTests
{
    private static readonly float[] Steps = [0.5f, 0.65f, 0.8f, 1f, 1.25f];

    private static Camera Farm(float viewW = 915, float viewH = 412)
    {
        var camera = new Camera(1480, 700, Steps);
        camera.SetView(viewW, viewH);
        return camera;
    }

    [Fact]
    public void StartsAtZoomOne_OnTheMiddleOfTheFarm()
    {
        var camera = Farm();

        Assert.Equal(3, camera.ZoomIndex);
        Assert.Equal(1f, camera.Zoom);
        Assert.Equal(new Vector2(740, 350), camera.Centre);
    }

    [Fact]
    public void ThereAreFiveZoomSteps_AndTheEndsStop()
    {
        var camera = Farm();

        Assert.Equal(5, camera.ZoomStepCount);
        Assert.True(camera.ZoomIn());
        Assert.False(camera.ZoomIn());
        Assert.Equal(1.25f, camera.Zoom);
        Assert.False(camera.CanZoomIn);
        for (int i = 0; i < 4; i++) Assert.True(camera.ZoomOut());
        Assert.False(camera.ZoomOut());
        Assert.Equal(0.5f, camera.Zoom);
        Assert.False(camera.CanZoomOut);
    }

    [Fact]
    public void FullyZoomedOut_ShowsTheWholeFarmOnOneScreen()
    {
        var camera = Farm();
        camera.SetZoomIndex(0);

        var visible = camera.VisibleWorld;

        Assert.True(visible.Left <= 0 && visible.Right >= 1480);
        Assert.True(visible.Top <= 0 && visible.Bottom >= 700);
        Assert.Equal(new Vector2(740, 350), camera.Centre); // wider than the farm: centred
    }

    [Fact]
    public void WorldAndScreen_RoundTrip()
    {
        var camera = Farm();
        camera.SetZoomIndex(4);
        camera.JumpTo(new Vector2(600, 400));

        var screen = camera.WorldToScreen(new Vector2(650, 380));

        Assert.Equal(new Vector2(915 / 2f + 50 * 1.25f, 206 - 20 * 1.25f), screen);
        Assert.Equal(new Vector2(650, 380), camera.ScreenToWorld(screen));
    }

    [Fact]
    public void Dragging_MovesTheWorldWithTheFinger()
    {
        var camera = Farm();
        var before = camera.WorldToScreen(new Vector2(700, 300));

        camera.PanByScreen(40, -25);

        Assert.Equal(before + new Vector2(40, -25), camera.WorldToScreen(new Vector2(700, 300)));
    }

    [Fact]
    public void Dragging_StopsEightyUnitsPastEveryEdge()
    {
        var camera = Farm();

        camera.PanByScreen(100_000, 100_000); // drag the world far right and down: see past the left and top edges
        Assert.Equal(-80f, camera.VisibleWorld.Left, 2);
        Assert.Equal(-80f, camera.VisibleWorld.Top, 2);

        camera.PanByScreen(-100_000, -100_000);
        Assert.Equal(1480 + 80f, camera.VisibleWorld.Right, 2);
        Assert.Equal(700 + 80f, camera.VisibleWorld.Bottom, 2);
    }

    [Fact]
    public void Zooming_KeepsThePointUnderTheFinger()
    {
        var camera = Farm();
        camera.SetZoomIndex(2);
        var anchor = new Vector2(300, 150);
        var world = camera.ScreenToWorld(anchor);

        camera.ZoomIn(anchor);

        var after = camera.WorldToScreen(world);
        Assert.Equal(anchor.X, after.X, 2);
        Assert.Equal(anchor.Y, after.Y, 2);
    }

    [Fact]
    public void Zooming_WithNoAnchor_KeepsTheMiddle()
    {
        var camera = Farm();
        camera.JumpTo(new Vector2(700, 300));

        camera.ZoomIn();

        Assert.Equal(new Vector2(700, 300), camera.Centre);
    }

    [Theory]
    [InlineData(0.3f, 0)]
    [InlineData(0.57f, 0)]
    [InlineData(0.6f, 1)]
    [InlineData(0.9f, 2)]
    [InlineData(0.91f, 3)]
    [InlineData(1.2f, 4)]
    [InlineData(5f, 4)]
    public void APinch_SnapsToTheNearestStep(float zoom, int step)
    {
        Assert.Equal(step, Farm().NearestStep(zoom));
    }

    [Fact]
    public void Follow_DoesNothing_WhileTheFarmerIsInTheMiddleSixtyPercent()
    {
        var camera = Farm();
        camera.JumpTo(new Vector2(700, 350));

        bool moved = camera.Follow(new Vector2(700 + 915 * 0.29f, 350 - 412 * 0.29f), 0.016f);

        Assert.False(moved);
        Assert.Equal(new Vector2(700, 350), camera.Centre);
    }

    [Fact]
    public void Follow_EasesTowardsAFarmerWhoLeavesTheMiddle_UntilTheyAreBackInside()
    {
        var camera = Farm();
        camera.JumpTo(new Vector2(700, 350));
        var farmer = new Vector2(1150, 350);

        float first = 0;
        for (int i = 0; i < 120; i++)
        {
            camera.Follow(farmer, 1 / 60f);
            if (i == 0) first = camera.Centre.X - 700;
        }

        Assert.InRange(first, 1f, 60f);                       // a step, not a jump
        Assert.True(farmer.X <= camera.Centre.X + 915 * 0.3f + 1);
        Assert.Equal(350, camera.Centre.Y, 1);
    }

    [Fact]
    public void Follow_NeverLeavesTheWorldLimits()
    {
        var camera = Farm();

        for (int i = 0; i < 300; i++) camera.Follow(new Vector2(1470, 690), 1 / 60f);

        Assert.True(camera.VisibleWorld.Right <= 1480 + 80 + 0.01f);
        Assert.True(camera.VisibleWorld.Bottom <= 700 + 80 + 0.01f);
    }

    [Fact]
    public void ChangingTheViewSize_KeepsTheViewInsideTheLimits()
    {
        var camera = Farm();
        camera.PanByScreen(-100_000, 0);

        camera.SetView(1200, 540);

        Assert.True(camera.VisibleWorld.Right <= 1480 + 80 + 0.01f);
        Assert.Equal(1200, camera.ViewWidth);
    }

    [Fact]
    public void VisibleWorld_IsTheViewDividedByTheZoom()
    {
        var camera = Farm();
        camera.SetZoomIndex(4);

        Assert.Equal(new SizeF(915 / 1.25f, 412 / 1.25f), camera.VisibleWorld.Size);
    }
}
