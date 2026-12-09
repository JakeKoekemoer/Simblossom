using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace Simblossom.App;

/// <summary>
/// The one activity. It starts on the title screen, which follows how the phone is held; the app then asks for landscape the moment
/// a farm opens and for free rotation again when it closes (<c>DeviceOrientation</c>). The fixed <c>Name</c> lets adb start it:
/// <c>am start -n com.devcrafthouse.simblossom/.MainActivity</c>.
/// </summary>
[Activity(
    Name = "com.devcrafthouse.simblossom.MainActivity",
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
        Diagnostics.RecordPreviousExits(this); // how did the last run end? (Android 11 and later)
    }

    /// <summary>SB-35: Android asks apps to give memory back before it closes them. The bitmap cache is the big one and refills on demand.</summary>
    public override void OnTrimMemory(Android.Content.TrimMemory level)
    {
        base.OnTrimMemory(level);
        try
        {
            var cache = Microsoft.Maui.IPlatformApplication.Current?.Services.GetService<Simblossom.Rendering.Cache.BitmapCache>();
            if (cache is null) return;
            // P30.4: each level has its own share (TrimPolicy): a quarter once hidden, half when low in front, nothing when critical or in the background.
            long keep = Simblossom.Rendering.Cache.TrimPolicy.KeepBytes((int)level, cache.BudgetBytes, cache.Bytes);
            if (keep < cache.Bytes)
            {
                Diagnostics.Crumb($"OnTrimMemory {level}: bitmap cache {cache.Bytes / (1024 * 1024)} MB -> {keep / (1024 * 1024)} MB");
                cache.TrimTo(keep);
                MemoryRelief.AfterRelease(cache);
            }
        }
        catch (Exception e)
        {
            Diagnostics.Error("MainActivity.OnTrimMemory", e);
        }
    }

    public override void OnLowMemory()
    {
        base.OnLowMemory();
        try
        {
            if (Microsoft.Maui.IPlatformApplication.Current?.Services.GetService<Simblossom.Rendering.Cache.BitmapCache>() is { } cache)
            {
                cache.TrimTo(Simblossom.Rendering.Cache.TrimPolicy.KeepOnLowMemory);
                MemoryRelief.AfterRelease(cache);
            }
            Diagnostics.Crumb("OnLowMemory: bitmap cache emptied");
        }
        catch (Exception e)
        {
            Diagnostics.Error("MainActivity.OnLowMemory", e);
        }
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
