using Android.App;
using Android.OS;
using Simblossom.Infrastructure.Crash;

namespace Simblossom.App;

/// <summary>
/// Start-up breadcrumbs and crash reports (SB-35). Everything stays on the phone: breadcrumbs go to logcat (tag "Simblossom") and to a
/// small in-memory ring, and a crash writes one text file in <c>files/crash</c> that the player can read, share or delete from the
/// Menu's Crash reports screen. Nothing is sent anywhere.
/// View with:  adb logcat -s Simblossom
/// </summary>
public static class Diagnostics
{
    public const string Tag = "Simblossom";

    private static readonly Breadcrumbs Ring = new(40);
    private static CrashReportStore? _store;
    private static int _reporting;

    /// <summary>Where the reports live. Also used by the Crash reports screen.</summary>
    public static CrashReportStore Store => _store ??= new CrashReportStore(Path.Combine(Android.App.Application.Context.FilesDir?.AbsolutePath ?? Path.GetTempPath(), "crash"));

    public static void Crumb(string message)
    {
        Ring.Add($"{DateTime.Now:HH:mm:ss.fff} {message}");
        Android.Util.Log.Info(Tag, message);
    }

    public static void Warn(string message)
    {
        Ring.Add($"{DateTime.Now:HH:mm:ss.fff} WARN {message}");
        Android.Util.Log.Warn(Tag, message);
    }

    public static void Error(string where, Exception? ex) =>
        Android.Util.Log.Error(Tag, $"{where}: {ex}");

    /// <summary>
    /// Hooks every way a managed or Java exception can end the app, so each leaves a report. The hooks never throw and never stop the
    /// crash from happening: the report is written first and the original handler still runs.
    /// </summary>
    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Error("AppDomain.UnhandledException", e.ExceptionObject as Exception);
            Report("AppDomain.UnhandledException", e.ExceptionObject as Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Error("TaskScheduler.UnobservedTaskException", e.Exception);
            Report("TaskScheduler.UnobservedTaskException", e.Exception);
        };

        Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
        {
            Error("AndroidEnvironment.UnhandledExceptionRaiser", e.Exception);
            Report("AndroidEnvironment.UnhandledExceptionRaiser", e.Exception);
        };

        // Failures on the Java side (and managed ones that Android turns into Java ones) end here before the system's own handler.
        var previous = Java.Lang.Thread.DefaultUncaughtExceptionHandler;
        Java.Lang.Thread.DefaultUncaughtExceptionHandler = new JavaCrashHandler(previous);
    }

    /// <summary>Writes the crash report for an exception. Safe to call from any thread and while the app is dying.</summary>
    public static void Report(string source, Exception? ex)
    {
        if (ex is null || Interlocked.Increment(ref _reporting) > 3) return; // a failure inside a failure never loops
        try
        {
            if (Store.HasReportNear(DateTime.Now, TimeSpan.FromSeconds(3))) return; // the same crash seen by another hook
            string title = source.StartsWith("TaskScheduler", StringComparison.Ordinal) ? "Background task · " + ex.GetType().Name : CrashReportFormatter.Title(ex);
            string detail = $"{source}\n{CrashReportFormatter.CompactTrace(ex.ToString())}";
            Store.Write(DateTime.Now, title, CrashReportFormatter.Build(DateTime.Now, title, Device(), detail, Ring.Snapshot()).Substring(title.Length + 1));
        }
        catch (Exception)
        {
            // Nothing more can be done: the original crash must go on.
        }
        finally
        {
            Interlocked.Decrement(ref _reporting);
        }
    }

    /// <summary>The same for a Java throwable (its stack trace as text).</summary>
    internal static void ReportJava(Java.Lang.Throwable? throwable, string threadName)
    {
        if (throwable is null || Interlocked.Increment(ref _reporting) > 3) return;
        try
        {
            if (Store.HasReportNear(DateTime.Now, TimeSpan.FromSeconds(3))) return;
            string title = "Crash · " + (throwable.Class?.SimpleName ?? "Java exception");
            string detail = $"Java uncaught exception on thread {threadName}\n{CrashReportFormatter.CompactTrace(Android.Util.Log.GetStackTraceString(throwable) ?? "")}";
            Store.Write(DateTime.Now, title, CrashReportFormatter.Build(DateTime.Now, title, Device(threadName), detail, Ring.Snapshot()).Substring(title.Length + 1));
        }
        catch (Exception)
        {
        }
        finally
        {
            Interlocked.Decrement(ref _reporting);
        }
    }

    /// <summary>
    /// Android keeps a short record of how the last run ended (Android 11 and later). A stack overflow, an out-of-memory kill or a
    /// frozen screen leaves no managed exception, so this is where they are seen: on the next start, one report for each run that
    /// did not end normally.
    /// </summary>
    public static void RecordPreviousExits(Activity activity)
    {
        try
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(30)) return;
            if (activity.GetSystemService(Android.Content.Context.ActivityService) is not ActivityManager manager) return;
            long seen = Store.LastExitSeen;
            long newest = seen;
            var records = manager.GetHistoricalProcessExitReasons(activity.PackageName, 0, 8);
            if (records is null) return;
            // Oldest first so the files sort in the order things happened.
            foreach (var info in records.OrderBy(r => r.Timestamp))
            {
                if (info.Timestamp <= seen) continue;
                newest = Math.Max(newest, info.Timestamp);
                if (info.ProcessName != activity.PackageName) continue; // the game's own process only
                string? title = ExitReasons.Title((int)info.Reason);
                if (title is null) continue;
                var when = DateTimeOffset.FromUnixTimeMilliseconds(info.Timestamp).LocalDateTime;
                // A crash the game already wrote up itself needs no second report from the system.
                if ((int)info.Reason == 4 && Store.HasReportNear(when, TimeSpan.FromSeconds(30))) continue;

                var detail = new System.Text.StringBuilder();
                detail.Append("Android's record of how the last run ended\n");
                detail.Append("Reason: ").Append(info.Reason).Append('\n');
                detail.Append("Description: ").Append(info.Description ?? "(none)").Append('\n');
                detail.Append("Status: ").Append(info.Status).Append(", importance ").Append(info.Importance).Append('\n');
                detail.Append("Memory when it ended: PSS ").Append(info.Pss / 1024).Append(" MB, RSS ").Append(info.Rss / 1024).Append(" MB\n");
                if (ReadTrace(info) is { Length: > 0 } trace) detail.Append("\nTrace\n").Append(trace).Append('\n');
                else detail.Append("\n(Android gave no readable trace for this one.)\n");

                string text = CrashReportFormatter.Build(when, title, Device("(previous run)"), detail.ToString(), ["(breadcrumbs are lost when a run is killed; see Android's record above)"]);
                Store.Write(when, title, text.Substring(title.Length + 1));
            }
            if (newest > seen) Store.LastExitSeen = newest;
        }
        catch (Exception e)
        {
            Error("Diagnostics.RecordPreviousExits", e);
        }
    }

    /// <summary>The trace Android attached to an exit record, only when it is text (an ANR's thread dump; a native crash's is binary).</summary>
    private static string ReadTrace(ApplicationExitInfo info)
    {
        try
        {
            if ((int)info.Reason != 6 || info.TraceInputStream is not { } stream) return "";
            using var reader = new StreamReader(stream);
            var buffer = new char[12_000];
            int n = reader.Read(buffer, 0, buffer.Length);
            string text = new(buffer, 0, Math.Max(0, n));
            return text.Any(c => c == '\0') ? "" : text;
        }
        catch (Exception)
        {
            return "";
        }
    }

    private static DeviceFacts Device(string? thread = null)
    {
        string version = "unknown";
        try
        {
            var context = Android.App.Application.Context;
            var pkg = context.PackageManager?.GetPackageInfo(context.PackageName!, 0);
            version = $"{pkg?.VersionName} ({pkg?.LongVersionCode})";
        }
        catch (Exception)
        {
        }

        string memory = "unknown";
        try
        {
            var runtime = Java.Lang.Runtime.GetRuntime();
            var info = new Debug.MemoryInfo();
            Debug.GetMemoryInfo(info);
            memory = $"PSS {info?.TotalPss / 1024} MB, Java heap {(runtime!.TotalMemory() - runtime.FreeMemory()) / (1024 * 1024)} of {runtime.MaxMemory() / (1024 * 1024)} MB, managed {GC.GetTotalMemory(false) / (1024 * 1024)} MB";
        }
        catch (Exception)
        {
        }

        string threadName = thread ?? (Looper.MyLooper() == Looper.MainLooper ? "main (UI)" : System.Environment.CurrentManagedThreadId.ToString() + " (background)");
        return new DeviceFacts(version, $"Android {Build.VERSION.Release} (API {(int)Build.VERSION.SdkInt})", $"{Build.Manufacturer} {Build.Model}", memory, threadName);
    }

    private sealed class JavaCrashHandler(Java.Lang.Thread.IUncaughtExceptionHandler? previous) : Java.Lang.Object, Java.Lang.Thread.IUncaughtExceptionHandler
    {
        public void UncaughtException(Java.Lang.Thread? thread, Java.Lang.Throwable? ex)
        {
            ReportJava(ex, thread?.Name ?? "?");
            previous?.UncaughtException(thread, ex);
        }
    }
}
