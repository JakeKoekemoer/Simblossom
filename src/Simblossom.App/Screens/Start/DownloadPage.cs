using Simblossom.App.Controls;
using Simblossom.App.Debugging;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Start;

/// <summary>
/// Shown only when the game is opened before Google Play has delivered the art and music. It draws what
/// <see cref="DownloadPresenter"/> says, with the logo and fonts that always ship inside the app, and raises
/// <see cref="Ready"/> once the files are on the phone.
/// </summary>
public sealed class DownloadPage : ContentPage
{
    private readonly PlayAssetPacks _packs;
    private readonly Func<bool> _tryUse;
    private readonly Label _title, _message, _progressText;
    private readonly ProgressBar _bar;
    private readonly UiButton _button;
    private DownloadButton _does = DownloadButton.None;
    private PackState _shown = PackState.Unknown;
    private bool _asked;
    private bool _done;

    public DownloadPage(PlayAssetPacks packs, Func<bool> tryUse)
    {
        _packs = packs;
        _tryUse = tryUse;
        BackgroundColor = Palette.Parchment;

        _title = Ui.Heading("", 22);
        _message = Ui.Text("", 14);
        _progressText = Ui.Text("", 13, Fonts.NunitoBold, Palette.MutedText);
        foreach (var label in new[] { _title, _message, _progressText }) label.HorizontalTextAlignment = TextAlignment.Center;
        _bar = new ProgressBar { ProgressColor = Palette.SageDeep, HeightRequest = 12 };
        _button = Ui.Button("download.button", "", OnTap, ButtonKind.Main);
        _button.HorizontalOptions = LayoutOptions.Center;
        _button.IsVisible = false;

        Content = new VerticalStackLayout
        {
            Spacing = 14,
            Padding = new Thickness(32),
            MaximumWidthRequest = 420,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Fill,
            Children =
            {
                new Image { Source = "brand_logo.png", Aspect = Aspect.AspectFit, HeightRequest = 72 },
                _title,
                _message,
                _bar,
                _progressText,
                _button,
            },
        };

        Show(PackState.Unknown, 0, 0, canFetch: false);
        Loaded += (_, _) =>
        {
            _packs.Changed += OnChanged;
            _packs.Watch();
            Refresh();
        };
    }

    /// <summary>The files are here: the game can start. Raised once.</summary>
    public event Action? Ready;

    /// <summary>Looks again, e.g. when the app comes back from the background.</summary>
    public void Refresh()
    {
        if (_done) return;
        if (_tryUse()) Finish();
        else _ = _packs.Check();
    }

    private void OnChanged(PackState state, long downloaded, long total) =>
        MainThread.BeginInvokeOnMainThread(() => Show(state, downloaded, total, canFetch: true));

    private void Show(PackState state, long downloaded, long total, bool canFetch)
    {
        if (_done || DownloadPresenter.IsStale(_shown, state)) return;
        _shown = state;
        var view = DownloadPresenter.Present(state, downloaded, total);
        UiProbe.Note($"download state={state} progress={view.Progress:0.00}");

        if (view.Ready && _tryUse()) { Finish(); return; }

        _title.Text = view.Title;
        _message.Text = view.Message;
        _progressText.Text = view.ProgressText;
        _bar.Progress = view.Progress;
        _does = view.Button;
        _button.IsVisible = view.ButtonText is not null;
        _button.Text = view.ButtonText ?? "";

        if (view.ShouldFetch && canFetch && !_asked)
        {
            _asked = true; // once by itself; after that only the player asks again
            _ = _packs.Fetch();
        }
    }

    private void OnTap()
    {
        if (_does == DownloadButton.TryAgain) _ = _packs.Fetch();
        else if (_does == DownloadButton.AskPlay) _packs.AskPlay();
    }

    private void Finish()
    {
        _done = true;
        _packs.Changed -= OnChanged;
        _packs.StopWatching();
        Ready?.Invoke();
    }
}
