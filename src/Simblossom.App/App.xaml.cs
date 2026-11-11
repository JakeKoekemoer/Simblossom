using Microsoft.Extensions.DependencyInjection;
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
        return new Window(_services.GetRequiredService<MainPage>());
    }
}
