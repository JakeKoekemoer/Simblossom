using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace Simblossom.App;

/// <summary>
/// The one activity. It starts on the title screen, which follows how the phone is held; the app then asks for landscape the moment
/// a farm opens and for free rotation again when it closes (<c>DeviceOrientation</c>). The fixed <c>Name</c> lets adb start it:
/// <c>am start -n com.koekemoer.simblossom/.MainActivity</c>.
/// </summary>
[Activity(
    Name = "com.koekemoer.simblossom.MainActivity",
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ScreenOrientation = ScreenOrientation.FullSensor,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density |
                           ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Diagnostics.Crumb("MainActivity.OnCreate: before base");
        base.OnCreate(savedInstanceState);

        // Keep the screen awake while playing.
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        HideSystemBars();
        Diagnostics.Crumb("MainActivity.OnCreate: done");
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) HideSystemBars();
    }

    /// <summary>
    /// The game is full screen: the status and navigation bars are hidden and come back with a swipe from the
    /// edge. The window also draws into the display cutout; every screen keeps its controls 26 dp from the edges.
    /// </summary>
    private void HideSystemBars()
    {
        if (Window is null) return;
        try
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.P && Window.Attributes is { } attributes)
            {
                attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
                Window.Attributes = attributes;
            }
            var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(Window, Window.DecorView);
            controller.SystemBarsBehavior = AndroidX.Core.View.WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
            controller.Hide(AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars());
        }
        catch (Exception e)
        {
            Diagnostics.Error("MainActivity.HideSystemBars", e);
        }
    }
}
