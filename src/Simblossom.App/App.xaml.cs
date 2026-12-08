using Microsoft.Extensions.DependencyInjection;
using Simblossom.App.Screens.Start;
using Simblossom.App.Services;
using Simblossom.App.Shell;

namespace Simblossom.App;

public partial class SimblossomApp : Application
{
    private readonly IServiceProvider _services;

    // Pages are not constructor parameters: the container would build them before this constructor
    // runs, i.e. before App.xaml's colours exist, and every resource lookup would fail.
    public SimblossomApp(IServiceProvider services)
    {
        Diagnostics.Crumb("App ctor: start");
        _services = services;
        InitializeComponent();
        Diagnostics.Crumb("App ctor: resources loaded");

        // The parchment look is light throughout; keep the system bars' icons dark.
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Diagnostics.Crumb("App.CreateWindow");
        var window = new Window();
        ShowFirstPage(window);

        // Autosave whenever the app leaves the foreground (SPEC §3.8).
        var game = _services.GetRequiredService<GameServices>();
        window.Stopped += (_, _) => { game.SettleCatch(); game.Save("app stopped"); };
        window.Deactivated += (_, _) => game.Save("app deactivated");
        var audio = _services.GetRequiredService<Simblossom.Audio.GameAudio>();
        window.Stopped += (_, _) => audio.Pause();
        window.Resumed += (_, _) => audio.Resume();
        // Debug builds leave a performance report behind (scripts/perf/Get-PerfReport.ps1).
        window.Stopped += (_, _) => { Debugging.Perf.Away(); Debugging.Perf.Write(); };
        window.Resumed += (_, _) => Debugging.Perf.Away();
        return window;
    }

    /// <summary>
    /// The game, or first the download screen: a Play bundle's art may still be on its way (SPEC 3.9, delivery).
    /// MainPage reads the art as it is built, so it is only asked for once the files are there.
    /// </summary>
    private void ShowFirstPage(Window window)
    {
        var source = _services.GetRequiredService<PackageAssetSource>();
        var packs = new PlayAssetPacks();
        if (packs.TryUse(source))
        {
            window.Page = _services.GetRequiredService<MainPage>();
            return;
        }

        Diagnostics.Crumb("The asset pack is not here yet: download screen");
        var download = new DownloadPage(packs, () => packs.TryUse(source));
        window.Resumed += (_, _) => download.Refresh();
        download.Ready += () => window.Page = _services.GetRequiredService<MainPage>();
        window.Page = download;
    }
}
