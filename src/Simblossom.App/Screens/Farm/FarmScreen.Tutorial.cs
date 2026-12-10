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
    /// Flies the camera to "building:&lt;id&gt;", "field:home" or "world:&lt;target&gt;" (a target a focus can name: "world:decor-empty", "world:pond").
    /// The place ends up on the side of the screen the message card (at <paramref name="position"/>) does not cover:
    /// the right for a card on the left, the left for a card on the right, the middle for a centred one.
    /// </summary>
    public void FlyTo(string camera, string position = "top")
    {
        if (_session is null) return;
        Vector2? point = camera.StartsWith("building:", StringComparison.Ordinal)
            ? TargetCentre(camera)
            : camera == "field:home" ? FieldCentre()
            : camera.StartsWith("world:", StringComparison.Ordinal) ? WorldCentre(camera[6..]) : null;
        if (point is not { } p) return;
        float shift = position switch { "top" or "bottom" => -0.22f, "right" or "bottomright" => 0.22f, _ => 0f };
        p.X += shift * Canvas.Camera.ViewWidth / Canvas.Camera.Zoom;
        Canvas.GlideTo(p);
    }

    /// <summary>The "Drag to look around" hint is no use while the walkthrough says it better.</summary>
    public void HideHint() => _hint.IsVisible = false;

    private bool ActionIsForTheStepsPlot()
    {
        string? chosen = Canvas.Scene.SelectedPlotId;
        if (chosen is null) return _atHand is not null; // the pond has no plot to choose
        foreach (string focus in _session?.TutorialStep?.Foci ?? [])
        {
            if (!focus.StartsWith("world:plot-", StringComparison.Ordinal)) continue;
            return WorldTargetFor(focus[6..]) is not { } plot || plot.Id.ToString() == $"plot:{chosen}";
        }
        return true;
    }

    private Rect? HudRect(string id)
    {
        bool plotTask = id == "farm.action"; // the step names the green button itself (the plot's task), not a card task that lives on it
        // 31.7: a card button is now a task of the round button: the big one when it is the current task, else its small icon.
        if (_cardActions.Any(c => c.Id == id))
        {
            var now = ActionButtonPresenter.Arrange(Choices(CurrentAction()), ChosenOrLesson(Choices(CurrentAction())));
            id = now?.Current.Id == id ? "farm.action" : "farm.action.alt." + id;
        }
        // The green button is for the chosen plot. When the step names a plot (the ripe one), it points at that plot first and at the button only once that plot is chosen: one highlight at a time.
        // A lesson that points at the tools brings them out, even away from a plot.
        if (id.StartsWith("farm.dock", StringComparison.Ordinal) && !_dock.IsVisible) UpdateActionHud();
        if (plotTask && !ActionIsForTheStepsPlot()) return null;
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

    /// <summary>
    /// A walkthrough target: the weedy or ripe plot nearest the middle of the field ("plot-overgrown", "plot-ripe"), the empty decor spot
    /// nearest the farmer ("decor-empty"), or any target by id ("bench", "pond", "building:cottage").
    /// </summary>
    private WorldTarget? WorldTargetFor(string key)
    {
        if (key == "plot-overgrown") key = NearestPlot(PlotStatus.Overgrown) is { } weedy ? $"plot:{weedy}" : key;
        else if (key == "plot-ripe") key = NearestPlot(PlotStatus.Ready) is { } ripe ? $"plot:{ripe}" : key;
        else if (key == "decor-empty") return NearestEmptyDecorSpot();
        return _session!.Targets.FirstOrDefault(t => t.Id.ToString() == key);
    }

    /// <summary>The ground decor spot with nothing on it that is nearest the farmer (so it is close, and the camera has little to travel).</summary>
    private WorldTarget? NearestEmptyDecorSpot()
    {
        var farmer = new Vector2(_session!.Farmer.X, _session.Farmer.Y);
        return _session.Targets
            // Not a wall spot: the lesson hands over a bird bath, which only stands on the ground.
            .Where(t => t.Id.Kind == TargetId.Decor && t.Label == "Decor spot" && _game.Layout.DecorSpots.Any(d => d.Id == t.Id.Key && !d.Wall))
            .OrderBy(t => Vector2.DistanceSquared(new Vector2(t.Bounds.X + t.Bounds.W / 2, t.Bounds.Y + t.Bounds.H / 2), farmer))
            .FirstOrDefault();
    }

    private Vector2? WorldCentre(string key) => WorldTargetFor(key) is { } t ? new Vector2(t.Bounds.X + t.Bounds.W / 2, t.Bounds.Y + t.Bounds.H / 2) : null;

    private Rect? WorldRect(string key)
    {
        var target = WorldTargetFor(key);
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
