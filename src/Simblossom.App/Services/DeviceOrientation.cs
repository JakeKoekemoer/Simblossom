namespace Simblossom.App.Services;

/// <summary>
/// Asks the phone to follow how it is held (title, New farm, How to play) or to stay landscape (the game). The rule itself is
/// <c>Simblossom.Rendering.OrientationPolicy</c>; this only passes it to Android.
/// </summary>
public static class DeviceOrientation
{
    public static void Allow(bool portrait)
    {
#if ANDROID
        try
        {
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            if (activity is null) return;
            var wanted = portrait ? Android.Content.PM.ScreenOrientation.FullSensor : Android.Content.PM.ScreenOrientation.SensorLandscape;
            if (activity.RequestedOrientation != wanted) activity.RequestedOrientation = wanted;
        }
        catch (Exception e)
        {
            Simblossom.App.Diagnostics.Error("DeviceOrientation.Allow", e);
        }
#endif
    }
}
