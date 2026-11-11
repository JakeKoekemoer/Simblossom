using Microsoft.Extensions.Logging;
using Simblossom.App.Debugging;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Screens.Gallery;
using Simblossom.App.Services;
using Simblossom.Engine;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Shell;

/// <summary>
/// The single page of the app. For now it shows the logo, then the farm; the ScreenHost with the title screen
/// takes over in Phase 6.
/// </summary>
public sealed class MainPage : ContentPage
{
    private readonly AssetCatalog _catalog;
    private readonly BitmapCache _cache;
    private readonly GameServices _game;
    private readonly View _boot;
    private AssetGalleryView? _gallery;
    private MapPerfView? _mapPerf;
    private FarmScreen? _farm;

    public MainPage(ILogger<MainPage> log, AssetCatalog catalog, BitmapCache cache, GameServices game)
    {
        _catalog = catalog;
        _cache = cache;
        _game = game;
        BackgroundColor = (Color)Application.Current!.Resources["Parchment"];
        // Backgrounds bleed to the screen edges; each screen keeps its own controls inside the safe area (D1).
        SafeAreaEdges = SafeAreaEdges.None;

        _boot = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Spacing = 14,
            Children =
            {
                new Image
                {
                    Source = "brand_logo.png",
                    WidthRequest = 338,
                    HeightRequest = 80,
                    Aspect = Aspect.AspectFit,
                    AutomationId = "boot.logo",
                },
                new Label
                {
                    Text = "A little farm, a long road home.",
                    FontFamily = Fonts.FrauncesItalic,
                    FontSize = 16,
                    TextColor = (Color)Application.Current.Resources["MutedText"],
                    HorizontalTextAlignment = TextAlignment.Center,
                    AutomationId = "boot.tagline",
                },
            },
        };
        Content = _boot;

        Loaded += (_, _) =>
        {
            log.LogInformation("MainPage loaded (first frame); {Count} assets in the catalog", catalog.Entries.Count);
            UiProbe.Screen("boot");
        };

        DebugCommandBus.Command += OnDebugCommand;
    }

    /// <summary>Debug set-up commands: screen boot|gallery|farm, newfarm [seed], gallery &lt;row&gt;, asset &lt;key&gt;, mapperf; the rest go to the farm.</summary>
    private void OnDebugCommand(string[] words)
    {
        switch (words[0])
        {
            case "screen" when words.Length > 1 && words[1] == "gallery":
                ShowGallery();
                break;
            case "screen" when words.Length > 1 && words[1] == "boot":
                Content = _boot;
                UiProbe.Screen("boot");
                break;
            case "screen" when words.Length > 1 && words[1] == "farm":
                ShowFarm();
                break;
            case "newfarm":
                ulong seed = words.Length > 1 && ulong.TryParse(words[1], out ulong s) ? s : 2026;
                _game.StartNew(new NewGameOptions(seed), slot: 1);
                ShowFarm();
                break;
            case "gallery" when words.Length > 1 && int.TryParse(words[1], out int row):
                ShowGallery().ShowRow(row);
                break;
            case "mapperf":
                _mapPerf ??= new MapPerfView(_catalog, _cache);
                Content = _mapPerf;
                UiProbe.Screen("debug.mapperf");
                bool half = words.Length > 1 && words[1] == "half";
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () => _mapPerf.Run(half));
                break;
            case "asset":
                ShowGallery().ShowSingle(words.Length > 1 ? words[1] : null);
                break;
            default:
                _farm?.OnDebugCommand(words);
                break;
        }
    }

    private void ShowFarm()
    {
        if (_game.Session is null && !_game.Load(1)) _game.StartNew(new NewGameOptions(2026), slot: 1);
        _farm ??= new FarmScreen(_game, _catalog, _cache);
        Content = _farm;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(500), _farm.ReportProbe);
    }

    private AssetGalleryView ShowGallery()
    {
        _gallery ??= new AssetGalleryView(_catalog, _cache);
        if (Content != _gallery)
        {
            Content = _gallery;
            UiProbe.Screen("debug.gallery");
        }
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), _gallery.Report);
        return _gallery;
    }
}
