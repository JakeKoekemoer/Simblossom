namespace Simblossom.Rendering;

/// <summary>
/// When the phone may turn upright. The game is drawn for landscape and always is; but the screens you meet before a farm is open
/// (the title, New farm with its typing, How to play, the title's settings and delete prompt) follow however the phone is held, so a
/// name can be typed on an upright phone. It is a rule and a pair of numbers: the app applies it, and it never touches the game.
/// </summary>
public static class OrientationPolicy
{
    /// <summary>The design's size in landscape; portrait is the same surface turned on its side.</summary>
    public const float DesignLong = 915f, DesignShort = 412f;

    private static readonly HashSet<string> FreeScreens = new(StringComparer.Ordinal) { "title", "newfarm", "guide" };

    private static readonly HashSet<string> FreePanels = new(StringComparer.Ordinal) { "quicksettings", "deletefarm" };

    /// <summary>
    /// True when the phone may be held upright on this screen: no farm is open, the screen is one of the front-end ones, and any panel
    /// over it is too. Anything else (the farm and every part of the game, a screen nobody has heard of) is landscape.
    /// </summary>
    public static bool AllowsPortrait(string screenId, IEnumerable<string> panelIds, bool farmOpen)
    {
        if (farmOpen) return false;
        if (!FreeScreens.Contains(screenId)) return false;
        return panelIds.All(FreePanels.Contains);
    }

    /// <summary>Taller than wide. A square counts as landscape.</summary>
    public static bool IsPortrait(float width, float height) => width > 0 && height > width;

    /// <summary>The design surface a screen is laid out on: 915 by 412, or 412 by 915 when upright.</summary>
    public static (float Width, float Height) DesignSize(bool portrait) => portrait ? (DesignShort, DesignLong) : (DesignLong, DesignShort);
}
