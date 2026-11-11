using Microsoft.Extensions.Logging;
using Simblossom.App.Shell;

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

        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
