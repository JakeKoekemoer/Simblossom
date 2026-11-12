using System.Numerics;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>What the guided walkthrough needs from the farm screen: where something is, and flying the camera to a place.</summary>
public sealed partial class FarmScreen
{
    /// <summary>
    /// Where a walkthrough focus is on screen, in dp, or null when it cannot be found or is hidden right now.
    /// "hud:&lt;control id&gt;" is a button or pill of the HUD; "world:&lt;target&gt;" is something on the farm
    /// ("world:building:cottage", or "world:plot-overgrown" for the weedy plot nearest the middle of the field).
    /// </summary>
    public Rect? FocusRect(string focus)
    {
        if (_session is null || Width <= 0 || Height <= 0) return null;
        if (focus.StartsWith("hud:", StringComparison.Ordinal)) return HudRect(focus[4..]);
        if (focus.StartsWith("world:", StringComparison.Ordinal)) return WorldRect(focus[6..]);
        return null;
    }

    /// <summary>
    /// Flies the camera to "building:&lt;id&gt;" or "field:home". With <paramref name="clearOfMessage"/> the place ends up on the
    /// right of the screen, where the message card (which sits on the left) does not cover it.
    /// </summary>
    public void FlyTo(string camera, bool clearOfMessage = true)
    {
        if (_session is null) return;
        Vector2? point = camera.StartsWith("building:", StringComparison.Ordinal)
            ? TargetCentre(camera)
            : camera == "field:home" ? FieldCentre() : null;
        if (point is not { } p) return;
        if (clearOfMessage) p.X -= 0.22f * Canvas.Camera.ViewWidth / Canvas.Camera.Zoom;
        Canvas.GlideTo(p);
    }

    /// <summary>The "Drag to look around" hint is no use while the walkthrough says it better.</summary>
    public void HideHint() => _hint.IsVisible = false;

    private Rect? HudRect(string id)
    {
        var view = FindById(_hud, id);
        if (view is null || view.Width <= 0 || view.Height <= 0) return null;

        // Add up the offsets from the view to the HUD layer, and make sure nothing on the way is hidden.
        double x = 0, y = 0;
        Element? e = view;
        while (e is VisualElement visual && !ReferenceEquals(visual, _hud))
        {
            if (!visual.IsVisible) return null;
            x += visual.X;
            y += visual.Y;
            e = visual.Parent;
        }
        if (!ReferenceEquals(e, _hud)) return null;

        // The HUD layer is scaled about its middle, which is the middle of this screen.
        double s = _hud.Scale;
        double originX = Width / 2 - DesignWidth * s / 2, originY = Height / 2 - DesignHeight * s / 2;
        return new Rect(originX + x * s, originY + y * s, view.Width * s, view.Height * s);
    }

    private Rect? WorldRect(string key)
    {
        if (key == "plot-overgrown") key = NearestPlot(PlotStatus.Overgrown) is { } weedy ? $"plot:{weedy}" : key;
        else if (key == "plot-ripe") key = NearestPlot(PlotStatus.Ready) is { } ripe ? $"plot:{ripe}" : key;
        var target = _session!.Targets.FirstOrDefault(t => t.Id.ToString() == key);
        if (target is null) return null;
        var a = Canvas.Camera.WorldToScreen(new Vector2(target.Bounds.X, target.Bounds.Y));
        var b = Canvas.Camera.WorldToScreen(new Vector2(target.Bounds.Right, target.Bounds.Bottom));
        return new Rect(a.X, a.Y, b.X - a.X, b.Y - a.Y);
    }

    private Vector2? TargetCentre(string key)
    {
        var target = _session!.Targets.FirstOrDefault(t => t.Id.ToString() == key);
        return target is null ? null : new Vector2(target.Bounds.X + target.Bounds.W / 2, target.Bounds.Y + target.Bounds.H / 2);
    }

    /// <summary>The middle of the plots (the home field to start with).</summary>
    private Vector2? FieldCentre()
    {
        var plots = _session!.Targets.Where(t => t.Id.Kind == TargetId.Plot).ToList();
        if (plots.Count == 0) return null;
        return new Vector2(plots.Average(t => t.Bounds.X + t.Bounds.W / 2), plots.Average(t => t.Bounds.Y + t.Bounds.H / 2));
    }

    /// <summary>The plot in this state (weedy, ripe…) nearest the middle of the field: on screen once the camera has flown there.</summary>
    private string? NearestPlot(PlotStatus status)
    {
        var middle = FieldCentre();
        if (middle is null) return null;
        return _session!.Targets
            .Where(t => t.Id.Kind == TargetId.Plot && _session.Snapshot.Plot(t.Id.Key)?.Status == status)
            .OrderBy(t => Vector2.DistanceSquared(new Vector2(t.Bounds.X + t.Bounds.W / 2, t.Bounds.Y + t.Bounds.H / 2), middle.Value))
            .Select(t => t.Id.Key)
            .FirstOrDefault();
    }

    private static VisualElement? FindById(Element root, string id)
    {
        if (root is VisualElement visual && visual.AutomationId == id) return visual;
        if (root is IVisualTreeElement tree)
        {
            foreach (var child in tree.GetVisualChildren())
                if (child is Element element && FindById(element, id) is { } found) return found;
        }
        return null;
    }
}
