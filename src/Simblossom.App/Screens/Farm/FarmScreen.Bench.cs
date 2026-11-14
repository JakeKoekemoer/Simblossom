using Simblossom.App.Controls;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>SB-25: the sitting view. The HUD fades out but for the stamina pill, a slim rest bar and Get up; the canvas moves the camera.</summary>
public sealed partial class FarmScreen
{
    private UiButton _benchGetUp = null!;
    private bool _benchHudOn;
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
