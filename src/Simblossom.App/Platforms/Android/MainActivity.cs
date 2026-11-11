using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace Simblossom.App;

/// <summary>
/// The one activity. Landscape only. The fixed <c>Name</c> lets adb start it:
/// <c>am start -n com.koekemoer.simblossom/.MainActivity</c>.
/// </summary>
[Activity(
    Name = "com.koekemoer.simblossom.MainActivity",
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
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
        Diagnostics.Crumb("MainActivity.OnCreate: done");
    }
}
