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
        builder.Services.AddSingleton(sp =>
        {
            var catalog = AssetCatalog.Load(sp.GetRequiredService<IAssetSource>());
            catalog.AssetFailed += (key, reason) => Diagnostics.Warn($"Asset '{key}' failed to load ({reason}); drawing fallback art.");
            return catalog;
        });
        builder.Services.AddSingleton<IBitmapFactory, AndroidBitmapFactory>();
        builder.Services.AddSingleton(sp => new BitmapCache(sp.GetRequiredService<IBitmapFactory>()));

        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
