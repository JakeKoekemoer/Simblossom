namespace Simblossom.Contracts;

/// <summary>A HUD control's rectangle in the design's units, and how far past it a tap on the farm is still treated as meant for the control.</summary>
public readonly record struct GuardZone(string Name, TagRect Rect, double Margin)
{
    public TagRect Inflated => new(Rect.X - Margin, Rect.Y - Margin, Rect.W + 2 * Margin, Rect.H + 2 * Margin);
}

/// <summary>
/// P30.2 (owner play-test): "Too often the button is mis-tapped and the character moves." A tap that lands on the farm close to a HUD control
/// starts no walk. The action button at the bottom right gets the widest zone, because it is the one pressed most and is the one the thumb misses.
/// Plain maths in the HUD's own units (915 x 412, scaled to fit the screen and centred), so it can be tested without a screen.
/// </summary>
public static class TapGuard
{
    public const double DesignWidth = 915, DesignHeight = 412;

    /// <summary>Design units of safe zone round the action button.</summary>
    public const double ActionMargin = 28;

    /// <summary>Design units round every other control.</summary>
    public const double ControlMargin = 12;

    /// <summary>The guarded controls, the action button first. The bottom controls swap sides with the Left-handed setting.</summary>
    public static IReadOnlyList<GuardZone> Zones(bool leftHanded) =>
    [
        new("action", new TagRect(leftHanded ? 29 : 806, 316, 80, 80), ActionMargin),
        new("moon", new TagRect(leftHanded ? 119 : 752, 350, 44, 44), ControlMargin),
        new("dock", new TagRect(leftHanded ? 665 : 26, 340, 220, 60), ControlMargin),
        new("seeds", new TagRect(leftHanded ? 700 : 30, 298, 150, 34), ControlMargin),
        new("date", new TagRect(28, 16, 330, 76), ControlMargin),
        new("charm", new TagRect(420, 54, 110, 36), ControlMargin),
        new("coins", new TagRect(578, 16, 144, 72), ControlMargin),
        new("menu", new TagRect(735, 12, 148, 44), ControlMargin),
        new("build", new TagRect(841, 58, 40, 40), ControlMargin),
        new("crops", new TagRect(789, 60, 40, 40), ControlMargin),
        new("zoom", new TagRect(841, 104, 40, 196), ControlMargin),
    ];

    /// <summary>
    /// True when a tap at (<paramref name="x"/>, <paramref name="y"/>), in screen pixels on a screen of the given size, is close enough to a control
    /// to be a miss of it. The HUD is scaled uniformly to fit and centred, so the zones follow the controls on any screen shape, and reach into the
    /// bars beside it.
    /// </summary>
    public static bool IsGuarded(double x, double y, double screenWidth, double screenHeight, bool leftHanded, int satellites = 0)
    {
        if (screenWidth <= 0 || screenHeight <= 0) return false;
        double scale = Math.Min(screenWidth / DesignWidth, screenHeight / DesignHeight);
        double dx = (x - (screenWidth - DesignWidth * scale) / 2) / scale;
        double dy = (y - (screenHeight - DesignHeight * scale) / 2) / scale;
        foreach (var zone in Zones(leftHanded))
        {
            var r = zone.Inflated;
            if (dx >= r.X && dx <= r.Right && dy >= r.Y && dy <= r.Bottom) return true;
        }
        // 31.7: the small icons round the action button answer taps in a 48-unit square, so the farm beside them starts no walk either.
        double grow = (ActionButtonPresenter.SatelliteTap - ActionButtonPresenter.SatelliteSize) / 2 + ControlMargin;
        foreach (var s in ActionButtonPresenter.SatelliteRects(satellites, leftHanded))
            if (dx >= s.X - grow && dx <= s.Right + grow && dy >= s.Y - grow && dy <= s.Bottom + grow) return true;
        return false;
    }
}
