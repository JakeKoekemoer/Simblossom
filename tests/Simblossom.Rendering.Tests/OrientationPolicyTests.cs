namespace Simblossom.Rendering.Tests;

/// <summary>
/// Phone rotation (13 Nov, owner: "only the actual game should be landscape, but the menu, new game etc can be both landscape or
/// portrait; typing when the phone is landscape is very difficult"). The rule: while no farm is open, the title screen and the places
/// reached from it follow the phone; the moment a farm is open (including the practice farm) everything is landscape.
/// </summary>
public class OrientationPolicyTests
{
    [Theory]
    [InlineData("title")]
    [InlineData("newfarm")]
    [InlineData("guide")]
    public void TheFrontEndScreens_FollowThePhone_WhileNoFarmIsOpen(string screen)
    {
        Assert.True(OrientationPolicy.AllowsPortrait(screen, [], farmOpen: false));
    }

    [Theory]
    [InlineData("quicksettings")]
    [InlineData("deletefarm")]
    public void TheTitlesPanels_FollowThePhone_Too(string panel)
    {
        Assert.True(OrientationPolicy.AllowsPortrait("title", [panel], farmOpen: false));
        Assert.True(OrientationPolicy.AllowsPortrait("title", ["quicksettings", "deletefarm"], farmOpen: false));
    }

    [Theory]
    [InlineData("title")]
    [InlineData("newfarm")]
    [InlineData("guide")]
    public void WithAFarmOpen_EverythingIsLandscape_EvenTheGuideOpenedFromTheMenu(string screen)
    {
        Assert.False(OrientationPolicy.AllowsPortrait(screen, [], farmOpen: true));
    }

    [Theory]
    [InlineData("farm")]
    [InlineData("map")]
    [InlineData("store")]
    [InlineData("settings")]
    [InlineData("journal")]
    [InlineData("wardrobe")]
    [InlineData("intro")]
    [InlineData("credits")]
    [InlineData("marketscene")]
    [InlineData("endofday")]
    public void TheGameItself_IsAlwaysLandscape(string screen)
    {
        Assert.False(OrientationPolicy.AllowsPortrait(screen, [], farmOpen: false));
        Assert.False(OrientationPolicy.AllowsPortrait(screen, [], farmOpen: true));
    }

    [Fact]
    public void AnyPanelThatIsPartOfTheGame_PutsTheScreenBackInLandscape()
    {
        // A tip card, the satchel, a story scene over the title would never happen, but the rule must not depend on that.
        Assert.False(OrientationPolicy.AllowsPortrait("title", ["satchel"], farmOpen: false));
        Assert.False(OrientationPolicy.AllowsPortrait("title", ["quicksettings", "scene"], farmOpen: false));
        Assert.False(OrientationPolicy.AllowsPortrait("title", ["tip"], farmOpen: false));
    }

    [Fact]
    public void ASceenNobodyHasHeardOf_IsLandscape_TheSafeDefault()
    {
        Assert.False(OrientationPolicy.AllowsPortrait("something-new", [], farmOpen: false));
        Assert.False(OrientationPolicy.AllowsPortrait("", [], farmOpen: false));
    }

    [Theory]
    [InlineData(412, 915, true)]
    [InlineData(915, 412, false)]
    [InlineData(360, 780, true)]
    [InlineData(500, 500, false)]   // square: not portrait (the landscape layout fits a square better than a tall one)
    [InlineData(0, 0, false)]
    public void PortraitIsWhenTheScreenIsTallerThanItIsWide(float width, float height, bool portrait)
    {
        Assert.Equal(portrait, OrientationPolicy.IsPortrait(width, height));
    }

    [Fact]
    public void TheDesignSurface_IsTheSameSizeTurnedOnItsSide()
    {
        var landscape = OrientationPolicy.DesignSize(portrait: false);
        var portrait = OrientationPolicy.DesignSize(portrait: true);

        Assert.Equal((915f, 412f), landscape);
        Assert.Equal((412f, 915f), portrait);
    }

    [Theory]
    [InlineData(412, 915, 1.0)]       // a Pixel 7 held upright: one design unit per dp
    [InlineData(360, 780, 0.852)]     // a narrower, shorter phone: the height (780 / 915) is the tighter fit
    [InlineData(915, 412, 1.0)]
    public void TheSurfaceScale_FitsTheWholeDesignInTheScreen(float width, float height, double scale)
    {
        var (w, h) = OrientationPolicy.DesignSize(OrientationPolicy.IsPortrait(width, height));

        Assert.Equal(scale, Math.Min(width / w, height / h), 2);
    }
}
