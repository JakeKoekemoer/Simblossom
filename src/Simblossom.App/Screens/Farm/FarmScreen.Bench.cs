using Simblossom.App.Controls;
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
    private readonly List<View> _benchHidden = [];

    /// <summary>What stays on screen while the farmer sits.</summary>
    private static readonly HashSet<string> BenchKeeps = ["farm.hud.stamina", "farm.bench.bar", "farm.bench.getup", "farm.toast", "farm.bench.thought"];

    private void BuildBenchHud()
    {
        _restLabel = Ui.Text("Resting", 11.5, Fonts.NunitoBold);
        _restBarHost = new Grid { VerticalOptions = LayoutOptions.Center };
        var row = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center, Children = { _restLabel, _restBarHost } };
        _rest = Ui.Pill("farm.bench.bar", row, height: 26);
        _rest.IsVisible = false;
        Place(_rest, 578, 90, 144);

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
        double y = (screen.Y - Height / 2) / _hud.Scale + DesignHeight / 2 - 40;
        x = Math.Clamp(x, 10, DesignWidth - 330);
        y = Math.Clamp(y, 100, DesignHeight - 120);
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
