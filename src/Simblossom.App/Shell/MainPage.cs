using Microsoft.Extensions.Logging;
using Simblossom.App.Debugging;
using Simblossom.App.Screens.Gallery;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Shell;

/// <summary>
/// The single page of the app. For now it shows the parchment background with the logo;
/// the ScreenHost replaces this content in Phase 6.
/// </summary>
public sealed class MainPage : ContentPage
{
    private readonly AssetCatalog _catalog;
    private readonly BitmapCache _cache;
    private readonly View _boot;
    private AssetGalleryView? _gallery;
    private MapPerfView? _mapPerf;

    public MainPage(ILogger<MainPage> log, AssetCatalog catalog, BitmapCache cache)
    {
        _catalog = catalog;
        _cache = cache;
        BackgroundColor = (Color)Application.Current!.Resources["Parchment"];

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

    /// <summary>Debug set-up commands this page understands: screen boot|gallery, gallery &lt;row&gt;, asset &lt;key&gt;.</summary>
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
        }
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
