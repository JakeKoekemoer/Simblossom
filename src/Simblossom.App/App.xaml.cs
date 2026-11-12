using Microsoft.Extensions.DependencyInjection;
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
        var window = new Window(_services.GetRequiredService<MainPage>());

        // Autosave whenever the app leaves the foreground (SPEC §3.8).
        var game = _services.GetRequiredService<GameServices>();
        window.Stopped += (_, _) => game.Save("app stopped");
        window.Deactivated += (_, _) => game.Save("app deactivated");
        var audio = _services.GetRequiredService<Simblossom.Audio.GameAudio>();
        window.Stopped += (_, _) => audio.Pause();
        window.Resumed += (_, _) => audio.Resume();
        return window;
    }
}
