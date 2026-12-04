using System.Numerics;
using Simblossom.Rendering;

namespace Simblossom.Rendering.Tests;

/// <summary>The walkthrough flies the camera to a place (the cottage, the first field): smooth, always arrives, never leaves the farm.</summary>
public class CameraGlideTests
{
    private static Camera Farm()
    {
        var camera = new Camera(1480, 700, [0.5f, 0.65f, 0.8f, 1f, 1.25f]);
        camera.SetView(915, 412);
        return camera;
    }

    [Fact]
    public void GlidingTowardAPoint_MovesPartWayEachFrame_AndArrivesWithinTwoSeconds()
    {
        var camera = Farm();
        var target = new Vector2(520, 300); // inside what a 915-wide view at zoom 1 can centre on
        var start = camera.Centre;

        Assert.True(camera.GlideToward(target, 1f / 60));
        var afterOne = camera.Centre;
        Assert.True(Vector2.Distance(afterOne, target) < Vector2.Distance(start, target));
        Assert.True(Vector2.Distance(afterOne, target) > 1f); // part of the way, not a jump

        int frames = 0;
        while (camera.GlideToward(target, 1f / 60) && frames < 600) frames++;

        Assert.True(frames < 120, $"took {frames} frames");
        Assert.True(Vector2.Distance(camera.Centre, target) < 1f);
    }

    [Fact]
    public void WhenItHasArrived_ItSaysSo_AndStaysPut()
    {
        var camera = Farm();
        camera.JumpTo(new Vector2(400, 300));
        var here = camera.Centre;

        Assert.False(camera.GlideToward(here, 1f / 60));
        Assert.Equal(here, camera.Centre);
    }

    [Fact]
    public void ThePointIsKeptInsideTheFarm_EvenWhenAskedForOutsideIt()
    {
        var camera = Farm();

        int frames = 0;
        while (camera.GlideToward(new Vector2(-5000, -5000), 1f / 60) && frames++ < 600) { }

        var visible = camera.VisibleWorld;
        Assert.True(visible.Left >= -camera.Overscroll - 1);
        Assert.True(visible.Top >= -camera.Overscroll - 1);
    }

    [Fact]
    public void ASlowFrame_DoesNotOvershoot()
    {
        var camera = Farm();
        var target = new Vector2(900, 500);
        var before = Vector2.Distance(camera.Centre, target);

        camera.GlideToward(target, 5f); // a long hitch counts as at most a tenth of a second

        Assert.True(Vector2.Distance(camera.Centre, target) < before);
        Assert.True(camera.Centre.X <= 900 + 0.01f && camera.Centre.Y <= 500 + 0.01f);
    }
}
