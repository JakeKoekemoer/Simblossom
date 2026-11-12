using Microsoft.Extensions.Logging;
using Simblossom.App.Shell;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<SimblossomApp>()
            .ConfigureFonts(fonts =>
            {
                foreach (var (file, alias) in Fonts.All) fonts.AddFont(file, alias);
            });

        // The game is full screen and every screen keeps its own margins (D1), so no layout should add
        // safe-area padding of its own: on .NET 10 each nested layout near a cutout would otherwise shift.
        Microsoft.Maui.Handlers.LayoutHandler.Mapper.AppendToMapping("SimblossomNoSafeArea", (_, view) =>
        {
            if (view is Layout layout) layout.SafeAreaEdges = SafeAreaEdges.None;
        });
        Microsoft.Maui.Handlers.BorderHandler.Mapper.AppendToMapping("SimblossomNoSafeArea", (_, view) =>
        {
            if (view is Border border) border.SafeAreaEdges = SafeAreaEdges.None;
        });
        Microsoft.Maui.Handlers.ScrollViewHandler.Mapper.AppendToMapping("SimblossomNoSafeArea", (_, view) =>
        {
            if (view is ScrollView scroll) scroll.SafeAreaEdges = SafeAreaEdges.None;
        });

        // Local-only services. No network, analytics or ad SDKs anywhere.
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Logging.AddProvider(new LogcatLoggerProvider());
#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Art: the catalog reads the package, the cache keeps bitmaps of whatever has been drawn.
        builder.Services.AddSingleton<PackageAssetSource>();
        builder.Services.AddSingleton<IAssetSource>(sp => sp.GetRequiredService<PackageAssetSource>());
        builder.Services.AddSingleton<Services.GameServices>();
        builder.Services.AddSingleton<Services.AppSettings>();
        builder.Services.AddSingleton(sp => new Simblossom.Audio.GameAudio(new AndroidAudioOutput(), sp.GetRequiredService<Services.AppSettings>()));
        builder.Services.AddSingleton(sp =>
        {
            var catalog = AssetCatalog.Load(sp.GetRequiredService<IAssetSource>());
            catalog.AssetFailed += (key, reason) => Diagnostics.Warn($"Asset '{key}' failed to load ({reason}); drawing fallback art.");
            return catalog;
        });
        builder.Services.AddSingleton<IBitmapFactory, AndroidBitmapFactory>();
        // 64 MB: one zoom level of map tiles plus the sprites. (The first budget, 96 MB, put total memory over 300 MB at the closest zoom.)
        builder.Services.AddSingleton(sp => new BitmapCache(sp.GetRequiredService<IBitmapFactory>(), 64L * 1024 * 1024));

        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
