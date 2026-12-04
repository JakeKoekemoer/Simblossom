using Simblossom.App.Controls;
using Simblossom.App.World;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>SB-25: the sitting view. The HUD fades out but for the stamina pill, a slim rest bar and Get up; the canvas moves the camera.</summary>
public sealed partial class FarmScreen
{
    private UiButton _benchGetUp = null!;
    private bool _benchHudOn;
    private Border _thoughtCard = null!;
    private Label _thoughtLabel = null!;
    private string? _thoughtShown;
    private float _lastTapX;

    /// <summary>How near (in world units) a tap must be to a chime to play it.</summary>
    private const float ChimeReach = 15f;

    /// <summary>Where the three tubes of a Wind chime hang, relative to the decor spot (world units).</summary>
    private static readonly (float X, float Y)[] TubeOffsets = [(10f, -30f), (16f, -22f), (22f, -26f)];

    /// <summary>The chime under a world point (0 to 4 flowers at the cottage bench, 5 to 7 tubes of a placed Wind chime), or null.</summary>
    private int? ChimeAt(global::System.Numerics.Vector2 world)
    {
        if (_session is null) return null;
        // The nearest one wins where neighbours' areas overlap (the flowers and the tubes stand close together).
        int? best = null;
        float bestDistance = float.MaxValue;
        if (_session.Bench is { BenchId: "cottage", HasChimes: true } && _game.Layout.BenchPlace is { } place)
        {
            for (int i = 0; i < place.Flowers.Count; i++)
            {
                float dx = Math.Abs(place.Flowers[i].X - world.X), dy = Math.Abs(place.Flowers[i].Y - 12 - world.Y);
                if (dx <= ChimeReach && dy <= ChimeReach + 6 && dx < bestDistance) (best, bestDistance) = (i, dx);
            }
        }
        if (_session.Bench is not null && _session.WindChimeSpot is { } spot)
        {
            for (int t = 0; t < TubeOffsets.Length; t++)
            {
                float dx = Math.Abs(spot.X + TubeOffsets[t].X - world.X), dy = Math.Abs(spot.Y + TubeOffsets[t].Y - world.Y);
                if (dx <= 8f && dy <= 14f && dx < bestDistance) (best, bestDistance) = (5 + t, dx);
            }
        }
        return best;
    }

    /// <summary>Is the small visitor under this world point? Its place is the one the drawing uses.</summary>
    private bool VisitorAt(global::System.Numerics.Vector2 world)
    {
        if (_session?.Bench is not { VisitorId: { } id } view || _game.Layout.BenchPlace is not { } place) return false;
        var pose = VisitorMotion.Pose(id, place, _game.Layout.Bench, new Pt(view.AnchorX, view.AnchorY), view.VisitorAge, view.VisitorReacting, _effects.Reduced);
        return Math.Abs(pose.X - world.X) <= 30f && world.Y <= pose.Y + 14f && world.Y >= pose.Y - 44f;
    }

    private float _leaveAge = -1;
    private string? _lastVisitor;
    private (float X, float Y, bool Left)? _lastVisitorSpot;

    /// <summary>Every frame while sitting: remembers where the visitor is so that, when it leaves, it can be drawn flying or fading off.</summary>
    private void TrackVisitor(float dt)
    {
        var scene = Canvas.Scene;
        if (_session?.Bench is { VisitorId: { } id } view && _game.Layout.BenchPlace is { } place)
        {
            var pose = VisitorMotion.Pose(id, place, _game.Layout.Bench, new Pt(view.AnchorX, view.AnchorY), view.VisitorAge, view.VisitorReacting, _effects.Reduced);
            _lastVisitor = id;
            _lastVisitorSpot = (pose.X, pose.Y, pose.FacingLeft);
            scene.LeavingVisitor = null;
            _leaveAge = -1;
            return;
        }
        if (_lastVisitor is { } gone && _lastVisitorSpot is { } spot)
        {
            _lastVisitor = null;
            _leaveAge = 0;
            scene.LeavingVisitor = (gone, spot.X, spot.Y, spot.Left, 0f);
        }
        else if (_leaveAge >= 0 && scene.LeavingVisitor is { } leaving)
        {
            _leaveAge += dt;
            scene.LeavingVisitor = _leaveAge >= FarmDrawable.LeaveSeconds ? null : (leaving.Id, leaving.X, leaving.Y, leaving.FacingLeft, _leaveAge);
            if (_leaveAge >= FarmDrawable.LeaveSeconds) _leaveAge = -1;
        }
    }

    /// <summary>True while a visitor is there or still leaving, so the frame timer keeps running.</summary>
    private bool VisitorBusy => _session?.Bench?.VisitorId is not null || Canvas.Scene.LeavingVisitor is not null;

    /// <summary>Debug builds: tells the UI scripts where the bell-flowers, the chime tubes and the visitor are (device pixels), while sitting.</summary>
    private void ReportBenchProbe(double density)
    {
        if (_session?.Bench is not { } view) return;
        void At(string id, float x, float y, float halfW, float halfH, string label)
        {
            var a = Canvas.Camera.WorldToScreen(new global::System.Numerics.Vector2(x - halfW, y - halfH));
            var b = Canvas.Camera.WorldToScreen(new global::System.Numerics.Vector2(x + halfW, y + halfH));
            Simblossom.App.Debugging.UiProbe.Control(id, a.X * density, a.Y * density, (b.X - a.X) * density, (b.Y - a.Y) * density, true, label);
        }
        if (view is { BenchId: "cottage", HasChimes: true } && _game.Layout.BenchPlace is { } place)
            for (int i = 0; i < place.Flowers.Count; i++) At($"farm.bench.flower.{i}", place.Flowers[i].X, place.Flowers[i].Y - 12, ChimeReach, ChimeReach + 6, "Bell-flower");
        if (_session.WindChimeSpot is { } spot)
            for (int t = 0; t < TubeOffsets.Length; t++) At($"farm.bench.chime.{t}", spot.X + TubeOffsets[t].X, spot.Y + TubeOffsets[t].Y, 8, 14, "Chime tube");
        if (view.VisitorId is { } id && _game.Layout.BenchPlace is { } visitPlace)
        {
            var pose = VisitorMotion.Pose(id, visitPlace, _game.Layout.Bench, new Pt(view.AnchorX, view.AnchorY), view.VisitorAge, view.VisitorReacting, _effects.Reduced);
            At("farm.bench.visitor", pose.X, pose.Y - 15, 30, 29, id);
        }
    }

    /// <summary>A chime was struck: the flower leans toward the tap for a moment and a note floats up. Reduced effects: neither. SFX off still bends it.</summary>
    private void OnBenchEvent(IGameEvent e)
    {
        // The UI scripts read these lines (Debug builds).
        if (e is ChimeTapped heard) Simblossom.App.Debugging.UiProbe.Note($"chime {heard.Index}");
        else if (e is ChimeEcho echoed) Simblossom.App.Debugging.UiProbe.Note($"chime-echo {string.Join(',', echoed.Notes)}");
        else if (e is VisitorArrived arrived) Simblossom.App.Debugging.UiProbe.Note($"visitor {arrived.Id} arrived");
        else if (e is VisitorReacted reacted) Simblossom.App.Debugging.UiProbe.Note($"visitor {reacted.Id} reacted first={reacted.First}");
        else if (e is VisitorLeft left) Simblossom.App.Debugging.UiProbe.Note($"visitor {left.Id} left");
        else if (e is RestedGranted rested) Simblossom.App.Debugging.UiProbe.Note($"rested {rested.Charges}");
        if (e is not ChimeTapped tapped || _session is null || _effects.Reduced) return;
        float x, y;
        if (tapped.Index < 5 && _game.Layout.BenchPlace is { } place && tapped.Index < place.Flowers.Count)
        {
            x = place.Flowers[tapped.Index].X;
            y = place.Flowers[tapped.Index].Y;
            Canvas.Scene.FlowerBend[tapped.Index] = _lastTapX < x ? -1 : 1;
            int index = tapped.Index;
            Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(_game.Content.Bench.Chimes.BendSeconds), () =>
            {
                Canvas.Scene.FlowerBend[index] = 0;
                Canvas.Wake();
            });
        }
        else if (_session.WindChimeSpot is { } spot && tapped.Index - 5 is >= 0 and < 3)
        {
            x = spot.X + TubeOffsets[tapped.Index - 5].X;
            y = spot.Y + TubeOffsets[tapped.Index - 5].Y + 10;
        }
        else return;
        _effects.Add(EffectKind.Note, x, y);
    }
    private readonly List<View> _benchHidden = [];

    /// <summary>What stays on screen while the farmer sits.</summary>
    private static readonly HashSet<string> BenchKeeps = ["farm.hud.stamina", "farm.bench.bar", "farm.bench.getup", "farm.toast", "farm.bench.thought", "farm.bench.hint"];

    private void BuildBenchHud()
    {
        _restLabel = Ui.Text("Resting", 11.5, Fonts.NunitoBold);
        _restBarHost = new Grid { VerticalOptions = LayoutOptions.Center };
        var row = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center, Children = { _restLabel, _restBarHost } };
        _rest = Ui.Pill("farm.bench.bar", row, height: 26);
        _rest.IsVisible = false;
        Place(_rest, 578, 90, 144);
        _benchHint = Ui.Text("", 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _benchHint.AutomationId = "farm.bench.hint";
        _benchHint.HorizontalTextAlignment = TextAlignment.Center;
        _benchHint.BackgroundColor = Palette.Page;
        _benchHint.Padding = new Thickness(6, 3);
        _benchHint.IsVisible = false;
        Place(_benchHint, 568, 122, 164);

        _benchGetUp = Ui.Button("farm.bench.getup", "Get up", () => Do(new StandUp()), ButtonKind.Option);
        _benchGetUp.IsVisible = false;
        Place(_benchGetUp, 392, 352, 132);

        // SB-27: the farmer's thought, an italic card above the farmer (DES farmer-thought style, Fraunces Italic 500).
        _thoughtLabel = Ui.Text("", 14, Fonts.FrauncesItalic);
        _thoughtLabel.HorizontalTextAlignment = TextAlignment.Center;
        _thoughtCard = Ui.Panel("farm.bench.thought", _thoughtLabel, radius: 18, padding: new Thickness(14, 8));
        _thoughtCard.IsVisible = false;
        _thoughtCard.InputTransparent = true;
        Place(_thoughtCard, 300, 150, 320);
    }

    /// <summary>Every frame while sitting: shows the thought the engine has chosen, above the farmer, and hides it when its time is up.</summary>
    private void UpdateBenchThought()
    {
        string? text = _session?.Bench?.ThoughtText;
        if (text is null)
        {
            if (_thoughtCard.IsVisible) _thoughtCard.IsVisible = false;
            _thoughtShown = null;
            return;
        }
        if (text != _thoughtShown)
        {
            _thoughtShown = text;
            _thoughtLabel.Text = text;
            _thoughtCard.IsVisible = true;
            if (!_effects.Reduced)
            {
                _thoughtCard.Opacity = 0;
                _thoughtCard.Animate("thoughtfade", d => _thoughtCard.Opacity = d, 0, 1, 16, 300, Easing.Linear);
            }
            else _thoughtCard.Opacity = 1;
        }

        // Above the farmer: canvas dp to the HUD's design units.
        if (_hud.Scale <= 0 || Width <= 0) return;
        var screen = Canvas.Camera.WorldToScreen(new global::System.Numerics.Vector2(_session!.Farmer.X, _session.Farmer.Y - 90));
        double x = (screen.X - Width / 2) / _hud.Scale + DesignWidth / 2 - 160;
        double y = (screen.Y - Height / 2) / _hud.Scale + DesignHeight / 2 - 110;
        x = Math.Clamp(x, 10, DesignWidth - 330);
        y = Math.Clamp(y, 60, DesignHeight - 120);
        AbsoluteLayout.SetLayoutBounds(_thoughtCard, new Rect(x, y, 320, AbsoluteLayout.AutoSize));
    }

    /// <summary>Called from RefreshHud: fades the HUD out or back in when the farmer sits down or stands up.</summary>
    private void UpdateBenchHud(bool sitting, bool full, int stamina, int staminaMax)
    {
        if (sitting != _benchHudOn)
        {
            _benchHudOn = sitting;
            ApplyBenchFade(sitting);
        }
        _rest.IsVisible = sitting;
        _benchHint.Text = sitting && _session?.Bench is { BenchId: "cottage" }
            ? BenchPresenter.UpgradeHint(_session.State.Level(Simblossom.Domain.State.Buildings.Bench), _game.Content.Building(Simblossom.Domain.State.Buildings.Bench).MaxLevel)
            : "";
        _benchHint.IsVisible = _benchHint.Text.Length > 0;
        _benchGetUp.IsVisible = sitting;
        if (!sitting) return;
        _restLabel.Text = BenchPresenter.RestWords(full);
        _restBarHost.Children.Clear();
        _restBarHost.Children.Add(Ui.Bar(stamina / (double)staminaMax, Palette.Sage, 70, 8));
    }

    private void ApplyBenchFade(bool sitting)
    {
        uint ms = (uint)(_game.Content.Bench.HudFadeSeconds * 1000);
        bool instant = _effects.Reduced || ms == 0;
        if (sitting)
        {
            _benchHidden.Clear();
            foreach (var child in _hud.Children.OfType<View>())
            {
                if (!child.IsVisible || (child.AutomationId is { } id && BenchKeeps.Contains(id))) continue;
                _benchHidden.Add(child);
            }
            foreach (var view in _benchHidden)
            {
                if (instant) { view.IsVisible = false; continue; }
                var captured = view;
                captured.Animate("benchfade", d => captured.Opacity = d, 1, 0, 16, ms, Easing.Linear, (_, _) => { if (_benchHudOn) captured.IsVisible = false; });
            }
            _tags.IsVisible = false;
        }
        else
        {
            foreach (var view in _benchHidden)
            {
                view.AbortAnimation("benchfade");
                view.IsVisible = true;
                if (instant) { view.Opacity = 1; continue; }
                var captured = view;
                captured.Opacity = 0;
                captured.Animate("benchfade", d => captured.Opacity = d, 0, 1, 16, ms, Easing.Linear);
            }
            _benchHidden.Clear();
            _tags.IsVisible = true;
        }
    }
}
