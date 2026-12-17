using System.Globalization;
using System.Numerics;
using Simblossom.App.Controls;
using Simblossom.App.Debugging;
using Simblossom.App.Shell;
using Simblossom.App.World;
using Simblossom.Contracts;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Farm;

/// <summary>
/// 32.5: a place to walk besides the farm: the forest, the old quarry, the iron mine. The farm's own view (<see cref="FarmCanvasView"/>) on the space's
/// ground, with a small HUD: Leave, the place's name and what is left today, coins, stamina, the satchel, zoom, and the round action button
/// (Chop or Mine beside a node, Leave anywhere else). Tapping a tree, rock or vein walks there and takes one; open ground walks there. Every rule is
/// the engine's (<see cref="GameSession"/>): this screen turns taps into commands and shows what came back.
/// </summary>
public sealed class SpaceScreen : GameScreen
{
    /// <summary>How close to the standing place of a node counts as being at it, for the action button (the engine's arrival is 6; a little more here so it does not flicker).</summary>
    private const float NearReach = 14f;

    private readonly FarmEffects _effects = new();
    private readonly Label _title, _stock, _coins, _staminaLabel, _actionLabel;
    private readonly Grid _staminaBar;
    private readonly AssetIcon _actionIcon;
    private readonly Border _actionButton;
    private FarmCanvasView? _canvas;
    private string? _canvasSpace;
    private GameSession? _session;
    private SpaceHudPresenter.Action _action = SpaceHudPresenter.Leave;

    public SpaceScreen(ScreenHost host) : base("space", host, isPanel: false)
    {
        // The canvas fills the screen under the HUD, which lets touches through to it.
        Surface.InputTransparent = true;
        Surface.CascadeInputTransparent = false;

        Place(Ui.RoundButton("space.leave", null, Leave, size: 44, glyph: "‹"), 16, 12);
        _title = Ui.Text("", 15, Fonts.FrauncesBold);
        Place(Ui.Pill("space.name", _title), 70, 16);
        _stock = Ui.Text("", 12, Fonts.NunitoBold, Palette.Page);
        _stock.LineBreakMode = LineBreakMode.TailTruncation;
        _stock.MaximumWidthRequest = 340;
        Place(Ui.Pill("space.stock", _stock, dark: true, height: 30), 70, 60);

        _coins = Ui.Text("", 14, Fonts.FrauncesBold, Palette.Page);
        Place(Ui.Pill("space.coins", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), dark: true), 610, 16, 112);
        _staminaLabel = Ui.Text("", 11, Fonts.NunitoBold, Palette.Page);
        _staminaBar = new Grid { VerticalOptions = LayoutOptions.Center };
        Place(Ui.Pill("space.stamina", Row(6, _staminaLabel, _staminaBar), dark: true, height: 28), 578, 58);
        Place(Ui.RoundButton("space.satchel", "ui/icons/satchel", () => Host.Go("satchel")), 787, 12);

        Place(Ui.RoundButton("space.zoomin", null, () => { _canvas?.ZoomIn(); Host.Report(); }, size: 40, glyph: "+"), 841, 152);
        Place(Ui.RoundButton("space.zoomout", null, () => { _canvas?.ZoomOut(); Host.Report(); }, size: 40, glyph: "−"), 841, 198);

        _actionIcon = new AssetIcon("ui/icons/map", 30) { HorizontalOptions = LayoutOptions.Center };
        _actionLabel = Ui.Text("Leave", 12.5, Fonts.NunitoExtraBold, Palette.Page);
        _actionLabel.HorizontalTextAlignment = TextAlignment.Center;
        _actionButton = new Border
        {
            AutomationId = "space.action",
            WidthRequest = 80,
            HeightRequest = 80,
            BackgroundColor = Palette.SageDeep,
            Stroke = new SolidColorBrush(Palette.DarkInk),
            StrokeThickness = 2,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
            Shadow = Ui.SoftShadow(),
            Content = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { _actionIcon, _actionLabel } },
        };
        _actionButton.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(UseAction) });
        Place(_actionButton, 806, 316);
    }

    public override void OnShown(string? argument)
    {
        _session = Game.Session;
        if (_session is null) return;
        var space = _session.CurrentSpace;
        if (space is null || (argument is { Length: > 0 } && argument != space.Id))
        {
            // Not in a space (the farmer left, or the game changed): nothing to show here.
            Host.Back();
            return;
        }

        Attach(space);
        _session.EventRaised -= OnGameEvent;
        _session.EventRaised += OnGameEvent;
        _canvas!.Suspended = false;
        _canvas.Attach(_session);
        _title.Text = space.Name;
        Refresh();
        _canvas.Wake();
    }

    private void Attach(PlaySpace space)
    {
        if (_canvas is not null && _canvasSpace == space.Id) return;
        Detach();
        var catalog = Ui.Catalog!;
        var cache = Ui.Cache!;
        _canvas = new FarmCanvasView(catalog, cache, space.Layout, space) { AutomationId = "space.canvas" };
        _canvas.Camera.SetZoomIndex(space.StartZoom);
        _canvas.Scene.Effects = _effects;
        _effects.Off = DebugSwitches.NoAnimations;
        _canvas.Scene.ShowCropBars = false;
        _canvas.WorldTapped += OnWorldTapped;
        _canvas.AnimateEffects = dt =>
        {
            bool busy = _effects.Advance(dt);
            RefreshAction();
            return busy;
        };
        _canvasSpace = space.Id;
        Children.Insert(1, _canvas);   // above the parchment, below the HUD
    }

    /// <summary>The screen is replaced (or the space left): the canvas stops, lets go of its ground tiles and goes, so a space costs memory only while the farmer is in it.</summary>
    private void Detach()
    {
        if (_canvas is null) return;
        _canvas.Suspended = true;
        _canvas.WorldTapped -= OnWorldTapped;
        _canvas.ReleaseGround();
        Children.Remove(_canvas);
        MemoryRelief.AfterRelease(Ui.Cache!);
        _canvas = null;
        _canvasSpace = null;
    }

    public override void OnHidden()
    {
        if (_session is not null) _session.EventRaised -= OnGameEvent;
        if (_session?.CurrentSpace is null || _session.CurrentSpace.Id != _canvasSpace) Detach();
        else if (_canvas is not null) _canvas.Suspended = true;
    }

    public override void OnRevealed()
    {
        // A panel on top (the satchel) closed: what is in the satchel and the stock may have changed.
        Refresh();
        _canvas?.Wake();
    }

    public override void OnReturned() => OnShown(null);

    private bool _leaving;

    public override bool OnBack()
    {
        // Leave goes back through the host, which asks this screen first: while it does, let the host do the going.
        if (_leaving) return false;
        Leave();
        return true;
    }

    private void Leave()
    {
        if (_session is null || _leaving) return;
        _leaving = true;
        try
        {
            _session.Execute(new LeaveSpace());
            // Back to the map we came from; a game loaded inside a place has no map behind it, so open one.
            if (Host.CameFrom("map")) Host.Back();
            else Host.GoFresh("map");
        }
        finally { _leaving = false; }
    }

    private void OnWorldTapped(Vector2 world, WorldTarget? target)
    {
        if (_session is null || _canvas is null) return;
        var tapped = _canvas.Camera.WorldToScreen(world);
        if (TapGuard.IsGuarded(tapped.X, tapped.Y, Width, Height, leftHanded: false))
        {
            UiProbe.Note("space tap guarded");
            return;
        }
        var result = target is { Id.Kind: TargetId.Resource } node
            ? _session.Execute(new GatherNode(node.Id.Key))
            : _session.Execute(new WalkToPoint(world.X, world.Y));
        if (!result.Ok) Host.Toast(result.Reason ?? "That didn't work.");
        RefreshAction();
        _canvas.Wake();
    }

    private void UseAction()
    {
        if (_session is null) return;
        if (_action.IsLeave)
        {
            Leave();
            return;
        }
        var result = _session.Execute(new GatherNode(_action.NodeId!));
        if (!result.Ok) Host.Toast(result.Reason ?? "That didn't work.");
        Refresh();
        _canvas?.Wake();
    }

    private void OnGameEvent(IGameEvent e)
    {
        switch (e)
        {
            case Footstep:
                _canvas?.Wake();
                return;
            case Arrived when DebugSwitches.InstantMove && _session is { } moved:
                _canvas?.JumpTo(new Vector2(moved.Farmer.X, moved.Farmer.Y)); // the camera never saw a walk to follow
                break;
            case NodeGathered gathered:
                if (_session?.CurrentSpace?.Node(gathered.NodeId) is { } node) _effects.Add(EffectKind.DirtPuff, node.X, node.Y - 10);
                if (gathered.Note.Length > 0) Host.Toast(gathered.Note);
                break;
            case ToastEvent toast:
                Host.Toast(toast.Text);
                break;
            case ErrorEvent error:
                Host.Toast(error.Text);
                break;
        }
        Refresh();
        _canvas?.Wake();
    }

    private void Refresh()
    {
        if (_session is null) return;
        var hud = _session.Snapshot.Hud;
        _coins.Text = hud.Coins.ToString("N0", CultureInfo.InvariantCulture);
        _staminaLabel.Text = StaminaPresenter.Words(hud.Stamina, hud.StaminaMax, hud.RestedCharges);
        Ui.UpdateBar(_staminaBar, hud.StaminaMax == 0 ? 0 : hud.Stamina / (double)hud.StaminaMax, Palette.Sage, 36, 7);

        if (_session.CurrentSpace is { } space && _session.GatherPlaces().FirstOrDefault(p => p.Id == space.Id) is { } place)
            _stock.Text = SpaceHudPresenter.StockText(place.ItemName, place.Left, place.PerDay);
        RefreshAction(force: true);
        Host.Report();
    }

    /// <summary>The button follows where the farmer stands. Cheap enough for every frame: a handful of nodes.</summary>
    private void RefreshAction(bool force = false)
    {
        if (_session?.CurrentSpace is not { } space) return;
        var f = _session.Farmer;
        var next = SpaceHudPresenter.For(f.Walking ? null : SpaceHudPresenter.Nearest(space.Resources, f.X, f.Y, NearReach));
        if (!force && next == _action) return;
        _action = next;
        _actionLabel.Text = next.Label;
        _actionIcon.Key = next.Icon;
        if (!force) Host.Report();
    }
}
