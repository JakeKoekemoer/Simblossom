using System.Diagnostics;
using System.Globalization;

namespace Simblossom.App.Debugging;

/// <summary>
/// Debug builds write what is on screen to logcat under the tag "SBUI" so scripts can find and tap controls
/// (SPEC §3.10). The calls are removed from Release builds.
/// </summary>
public static class UiProbe
{
    public const string Tag = "SBUI";

    /// <summary>The screen that is showing, with any open panels on top.</summary>
    [Conditional("DEBUG")]
    public static void Screen(string screenId, params string[] panels) =>
        Android.Util.Log.Info(Tag, panels.Length == 0 ? $"screen={screenId}" : $"screen={screenId} panels={string.Join(',', panels)}");

    /// <summary>One control or world target, in device pixels.</summary>
    [Conditional("DEBUG")]
    public static void Control(string id, double x, double y, double width, double height, bool enabled, string label)
    {
        string clean = label.Replace('"', '\'').Replace('\n', ' ');
        Android.Util.Log.Info(Tag, string.Create(CultureInfo.InvariantCulture,
            $"ctrl id={id} x={(int)Math.Round(x)} y={(int)Math.Round(y)} w={(int)Math.Round(width)} h={(int)Math.Round(height)} enabled={(enabled ? "true" : "false")} label=\"{clean}\""));
    }

    [Conditional("DEBUG")]
    public static void Toast(string text) => Android.Util.Log.Info(Tag, $"toast=\"{text.Replace('"', '\'')}\"");

    /// <summary>A free-form line for checks that are neither a screen nor a toast (timings, counts).</summary>
    [Conditional("DEBUG")]
    public static void Note(string text) => Android.Util.Log.Info(Tag, $"note {text}");
}
