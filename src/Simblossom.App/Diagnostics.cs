namespace Simblossom.App;

/// <summary>
/// Start-up breadcrumbs and last-chance exception logging. Everything goes to logcat under the tag
/// "Simblossom" and nowhere else; nothing leaves the device.
/// View with:  adb logcat -s Simblossom
/// </summary>
public static class Diagnostics
{
    public const string Tag = "Simblossom";

    public static void Crumb(string message) => Android.Util.Log.Info(Tag, message);

    public static void Warn(string message) => Android.Util.Log.Warn(Tag, message);

    public static void Error(string where, Exception? ex) =>
        Android.Util.Log.Error(Tag, $"{where}: {ex}");

    /// <summary>Hooks the managed exception events so a crash names its real exception in logcat.</summary>
    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Error("AppDomain.UnhandledException", e.ExceptionObject as Exception);

        TaskScheduler.UnobservedTaskException += (_, e) =>
            Error("TaskScheduler.UnobservedTaskException", e.Exception);

        Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
            Error("AndroidEnvironment.UnhandledExceptionRaiser", e.Exception);
    }
}
