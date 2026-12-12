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
    [Conditional("SB_HOOKS")]
    public static void Screen(string screenId, params string[] panels) =>
        Android.Util.Log.Info(Tag, panels.Length == 0 ? $"screen={screenId}" : $"screen={screenId} panels={string.Join(',', panels)}");

    /// <summary>One control or world target, in device pixels.</summary>
    [Conditional("SB_HOOKS")]
    public static void Control(string id, double x, double y, double width, double height, bool enabled, string label)
    {
        string clean = label.Replace('"', '\'').Replace('\n', ' ');
        Android.Util.Log.Info(Tag, string.Create(CultureInfo.InvariantCulture,
            $"ctrl id={id} x={(int)Math.Round(x)} y={(int)Math.Round(y)} w={(int)Math.Round(width)} h={(int)Math.Round(height)} enabled={(enabled ? "true" : "false")} label=\"{clean}\""));
    }

    [Conditional("SB_HOOKS")]
    public static void Toast(string text) => Android.Util.Log.Info(Tag, $"toast=\"{text.Replace('"', '\'')}\"");

    /// <summary>A free-form line for checks that are neither a screen nor a toast (timings, counts).</summary>
    [Conditional("SB_HOOKS")]
    public static void Note(string text) => Android.Util.Log.Info(Tag, $"note {text}");

    /// <summary>
    /// Reports every visible control under <paramref name="root"/> that has an AutomationId, with its real
    /// on-screen rectangle (read from the Android view, so scaling and translation are already included).
    /// </summary>
    [Conditional("SB_HOOKS")]
    public static void Controls(Element root)
    {
        var location = new int[2];
        Walk(root, location);
    }

    private static void Walk(Element element, int[] location)
    {
        if (element is VisualElement visual)
        {
            if (!visual.IsVisible) return;
            if (!string.IsNullOrEmpty(visual.AutomationId) && visual.Handler?.PlatformView is Android.Views.View native && native.IsShown)
            {
                native.GetLocationOnScreen(location);
                // A scaled parent scales what is drawn, not the view's own width: measure through the visible rect.
                var rect = new Android.Graphics.Rect();
                native.GetGlobalVisibleRect(rect);
                double w = rect.Width() > 0 ? rect.Width() : native.Width, h = rect.Height() > 0 ? rect.Height() : native.Height;
                Control(visual.AutomationId, location[0], location[1], w, h, visual.IsEnabled, LabelOf(visual));
            }
        }

        if (element is IVisualTreeElement tree)
        {
            foreach (var child in tree.GetVisualChildren())
                if (child is Element e) Walk(e, location);
        }
    }

    private static string LabelOf(Element element)
    {
        if (element is Label label)
            return label.FormattedText is { } formatted ? string.Concat(formatted.Spans.Select(s => s.Text)) : label.Text ?? "";
        if (element is IVisualTreeElement tree)
        {
            foreach (var child in tree.GetVisualChildren())
            {
                if (child is Element e)
                {
                    string text = LabelOf(e);
                    if (text.Length > 0) return text;
                }
            }
        }
        return "";
    }
}
