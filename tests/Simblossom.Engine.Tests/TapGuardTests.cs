using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>
/// P30.2 (owner play-test): the action button at the bottom right was often mis-tapped, and the farmer walked off. A tap that lands on the
/// farm just beside a HUD control starts no walk.
/// </summary>
public class TapGuardTests
{
    // A phone held sideways: 2400 x 1080 px. The HUD is 915 x 412 design units, scaled to fit and centred.
    private const double W = 2400, H = 1080;

    private static (double X, double Y) Screen(double designX, double designY, double w = W, double h = H)
    {
        double scale = Math.Min(w / TapGuard.DesignWidth, h / TapGuard.DesignHeight);
        return (w / 2 - TapGuard.DesignWidth * scale / 2 + designX * scale, h / 2 - TapGuard.DesignHeight * scale / 2 + designY * scale);
    }

    private static bool Guarded(double designX, double designY, bool leftHanded = false, double w = W, double h = H)
    {
        var (x, y) = Screen(designX, designY, w, h);
        return TapGuard.IsGuarded(x, y, w, h, leftHanded);
    }

    [Fact]
    public void ActionButton_HasAWideSafeZone_RightHanded()
    {
        // The button is 80 units across at (806, 316); the zone reaches 28 units past it on every side.
        Assert.True(Guarded(846, 356));  // on it
        Assert.True(Guarded(790, 356));  // 16 units to its left
        Assert.True(Guarded(846, 300));  // 16 units above it
        Assert.True(Guarded(780, 356));  // 26 units to its left
        Assert.False(Guarded(770, 330)); // 36 units to its left, clear of the moon too
    }

    [Fact]
    public void OtherControls_HaveANarrowerZone()
    {
        // The Map button is 44 units across at (735, 12): 12 units of margin.
        Assert.True(Guarded(745, 62));   // 6 units below it
        Assert.False(Guarded(745, 90));  // 34 units below it, above the zoom column
    }

    [Fact]
    public void OpenFarm_IsNotGuarded()
    {
        Assert.False(Guarded(457, 206));
        Assert.False(Guarded(300, 200));
        Assert.False(Guarded(600, 250));
    }

    [Fact]
    public void LeftHanded_MirrorsTheBottomControls()
    {
        // Left-handed: the action button is at (29, 316) and the tool dock moves to the right.
        Assert.True(Guarded(69, 356, leftHanded: true));    // the action button, now at the left
        Assert.True(Guarded(700, 360, leftHanded: true));   // the tool dock, now at the right
        Assert.False(Guarded(905, 380, leftHanded: true));  // past the dock, where the action button's zone used to reach
        Assert.True(Guarded(905, 380, leftHanded: false));
    }

    [Fact]
    public void RightHanded_ToolDockAtTheBottomLeft_IsGuarded()
    {
        Assert.True(Guarded(100, 365));
        Assert.False(Guarded(300, 365));
    }

    [Fact]
    public void WiderScreen_FollowsTheButton_AndGuardsTheLetterbox()
    {
        // 2800 x 1080: the HUD is centred with bars at the sides, so the button moves in from the screen's edge.
        Assert.True(Guarded(846, 356, w: 2800));
        var (x, y) = Screen(846, 356, 2800);
        Assert.True(TapGuard.IsGuarded(x + 150, y, 2800, H, false)); // beside the button, in the bar past the HUD
        Assert.False(TapGuard.IsGuarded(x - 400, y - 200, 2800, H, false));
    }

    [Fact]
    public void ZeroSizedScreen_GuardsNothing()
    {
        Assert.False(TapGuard.IsGuarded(10, 10, 0, 0, false));
    }

    [Fact]
    public void TheBuildButton_IsGuarded()
    {
        Assert.Contains(TapGuard.Zones(false), z => z.Name == "build");
        // 915 x 412 design units shown 1:1: just left of the button at (841, 58) is inside its margin.
        Assert.True(TapGuard.IsGuarded(836, 78, 915, 412, false));
    }

    [Fact]
    public void Zones_NameTheActionButtonFirst_WithTheBiggestMargin()
    {
        var zones = TapGuard.Zones(false);
        Assert.Equal("action", zones[0].Name);
        Assert.Equal(TapGuard.ActionMargin, zones[0].Margin);
        Assert.All(zones.Skip(1), z => Assert.True(z.Margin <= TapGuard.ControlMargin));
    }
}
