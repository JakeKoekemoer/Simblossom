using Android.App;
using Android.Runtime;

namespace Simblossom.App;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
        Diagnostics.Install();
        Diagnostics.Crumb("MainApplication ctor");
        AndroidImageBlitter.Install();
    }

    protected override MauiApp CreateMauiApp()
    {
        Diagnostics.Crumb("CreateMauiApp: start");
        try
        {
            var app = MauiProgram.CreateMauiApp();
            Diagnostics.Crumb("CreateMauiApp: built");
            return app;
        }
        catch (Exception e)
        {
            Diagnostics.Report("CreateMauiApp", e); // a start-up failure leaves a report too
            throw;
        }
    }
}
