using System.Diagnostics;
using Simblossom.Contracts;

namespace Simblossom.App.Debugging;

/// <summary>
/// Debug builds time the parts of the game as it is played and write a report to read afterwards
/// (scripts/perf/Get-PerfReport.ps1 fetches it). Every call is removed from Release builds.
/// <code>
/// long started = Perf.Start();
/// ... the work ...
/// Perf.Add("save", started);
/// </code>
/// </summary>
public static class Perf
{
    /// <summary>A moment to time from.</summary>
    public static long Start() => Stopwatch.GetTimestamp();

    /// <summary>The work since <paramref name="started"/> belongs to <paramref name="area"/>.</summary>
    [Conditional("SB_HOOKS")]
    public static void Add(string area, long started)
    {
#if SB_HOOKS
        Log.Record(area, Stopwatch.GetElapsedTime(started).TotalMilliseconds, Elapsed, _where);
#endif
    }

    /// <summary>As <see cref="Add"/>, then starts timing the next stretch.</summary>
    [Conditional("SB_HOOKS")]
    public static void Lap(string area, ref long started)
    {
        Add(area, started);
        started = Stopwatch.GetTimestamp();
    }

    /// <summary>Which screen is showing, so slow moments can say where they happened.</summary>
    [Conditional("SB_HOOKS")]
    public static void Where(string screen)
    {
#if SB_HOOKS
        _where = screen;
#endif
    }

    /// <summary>Starts watching for late frames and sampling memory. Call once, on the UI thread.</summary>
    [Conditional("SB_HOOKS")]
    public static void Watch()
    {
#if SB_HOOKS
        if (_watching is not null) return;
        _watching = new FrameWatch();
        Android.Views.Choreographer.Instance!.PostFrameCallback(_watching);
        _memory = new Timer(_ => SampleMemory(), null, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(10));
        Log.Record("startup: process start to first screen",
            Android.OS.SystemClock.ElapsedRealtime() - Android.OS.Process.StartElapsedRealtime, Elapsed, _where);
#endif
    }

    /// <summary>The game went to the background or came back: the gap is not a stall.</summary>
    [Conditional("SB_HOOKS")]
    public static void Away()
    {
#if SB_HOOKS
        _watching?.Forget();
#endif
    }

    /// <summary>Writes the report and says where it is.</summary>
    [Conditional("SB_HOOKS")]
    public static void Write()
    {
#if SB_HOOKS
        try
        {
            string folder = Path.Combine(FileSystem.AppDataDirectory, "perf");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "report.html");
            File.WriteAllText(path, Log.ToHtml(Device(), Notes(), Elapsed));

            // The same numbers as JSON, in the app's external files folder: adb can pull it from a Profile build without run-as
            // (/sdcard/Android/data/<package>/files/perf/report.json). scripts/e2e reads it.
            string? external = Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath;
            if (external is not null)
            {
                string jsonFolder = Path.Combine(external, "perf");
                Directory.CreateDirectory(jsonFolder);
                File.WriteAllText(Path.Combine(jsonFolder, "report.json"), Log.ToJson(Device(), Notes(), Elapsed));
            }
            UiProbe.Note($"perfreport written areas={Log.Areas().Count} path={path}");
        }
        catch (Exception e)
        {
            Diagnostics.Error("Writing the performance report", e);
        }
#endif
    }

#if SB_HOOKS
    private static readonly long Began = Stopwatch.GetTimestamp();
    private static readonly PerfLog Log = NewLog();
    private static volatile string _where = "starting";
    private static FrameWatch? _watching;
    private static Timer? _memory;
    private static int _underruns;

    private static double Elapsed => Stopwatch.GetElapsedTime(Began).TotalSeconds;

    /// <summary>How often the speaker has run dry since it was started.</summary>
    public static void Underruns(int count) => _underruns = count;

    private static PerfLog NewLog()
    {
        var log = new PerfLog();
        log.Budget("farm: draw a frame", 16.6);
        log.Budget("farm: update before a frame", 8);
        log.Budget("audio: one block of sound", 11.6);
        return log;
    }

    private static string Device() =>
        $"{Android.OS.Build.Manufacturer} {Android.OS.Build.Model}, Android {Android.OS.Build.VERSION.Release}" +
        (Android.OS.Build.Hardware is "ranchu" or "goldfish" ? " (emulator: not a phone's speed)" : "");

    private static List<string> Notes() =>
    [
#if !DEBUG
        "Profile build: Release speed (compiled ahead of time) with the test hooks switched on.",
#elif NO_INTERPRETER
        "Debug build without the interpreter: closer to a release build, still not one.",
#else
        "Debug build WITH the interpreter: everything is several times slower than in a release build. Use a Profile build for timings.",
#endif
#if DEBUG
        "Start-up, and anything done for the first time, is much slower here than in a release build, which is compiled ahead of time.",
#endif
        $"The speaker ran dry {_underruns} time(s).",
        "\"ui: late frame\" counts any frame more than 33 ms late, whatever held up the screen's thread.",
    ];

    private static void SampleMemory()
    {
        try
        {
            Log.Sample(Elapsed, _where, Android.OS.Debug.Pss / 1024.0, GC.GetTotalMemory(false) / 1048576.0, GC.CollectionCount(0));
        }
        catch (Exception e)
        {
            Diagnostics.Error("Sampling memory", e);
        }
    }

    private sealed class FrameWatch : Java.Lang.Object, Android.Views.Choreographer.IFrameCallback
    {
        private long _last;

        public void Forget() => _last = 0;

        public void DoFrame(long frameTimeNanos)
        {
            if (_last != 0)
            {
                double gap = (frameTimeNanos - _last) / 1_000_000.0;
                if (gap > 33) Log.Record("ui: late frame", gap, Elapsed, _where);
            }
            _last = frameTimeNanos;
            Android.Views.Choreographer.Instance!.PostFrameCallback(this);
        }
    }
#endif
}
