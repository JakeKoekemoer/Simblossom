namespace Simblossom.App;

public partial class SimblossomApp : Application
{
    public SimblossomApp()
    {
        Diagnostics.Crumb("App ctor: start");
        InitializeComponent();
        Diagnostics.Crumb("App ctor: resources loaded");
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Diagnostics.Crumb("App.CreateWindow");
        return new Window(new ContentPage { BackgroundColor = Color.FromArgb("#F7EEDB") });
    }
}
