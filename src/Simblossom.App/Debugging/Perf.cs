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
    [Conditional("DEBUG")]
    public static void Add(string area, long started)
    {
#if DEBUG
        Log.Record(area, Stopwatch.GetElapsedTime(started).TotalMilliseconds, Elapsed, _where);
#endif
    }

    /// <summary>As <see cref="Add"/>, then starts timing the next stretch.</summary>
    [Conditional("DEBUG")]
    public static void Lap(string area, ref long started)
    {
        Add(area, started);
        started = Stopwatch.GetTimestamp();
    }

    /// <summary>Which screen is showing, so slow moments can say where they happened.</summary>
    [Conditional("DEBUG")]
    public static void Where(string screen)
    {
#if DEBUG
        _where = screen;
#endif
    }

    /// <summary>Starts watching for late frames and sampling memory. Call once, on the UI thread.</summary>
    [Conditional("DEBUG")]
    public static void Watch()
    {
#if DEBUG
        if (_watching is not null) return;
        _watching = new FrameWatch();
        Android.Views.Choreographer.Instance!.PostFrameCallback(_watching);
        _memory = new Timer(_ => SampleMemory(), null, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(10));
        Log.Record("startup: process start to first screen",
            Android.OS.SystemClock.ElapsedRealtime() - Android.OS.Process.StartElapsedRealtime, Elapsed, _where);
#endif
    }

    /// <summary>The game went to the background or came back: the gap is not a stall.</summary>
    [Conditional("DEBUG")]
    public static void Away()
    {
#if DEBUG
        _watching?.Forget();
#endif
    }

    /// <summary>Writes the report and says where it is.</summary>
    [Conditional("DEBUG")]
    public static void Write()
    {
#if DEBUG
        try
        {
            string folder = Path.Combine(FileSystem.AppDataDirectory, "perf");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "report.html");
            File.WriteAllText(path, Log.ToHtml(Device(), Notes(), Elapsed));
            UiProbe.Note($"perfreport written areas={Log.Areas().Count} path={path}");
        }
        catch (Exception e)
        {
            Diagnostics.Error("Writing the performance report", e);
        }
#endif
    }

#if DEBUG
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
#if NO_INTERPRETER
        "Debug build without the interpreter: closer to a release build, still not one.",
#else
        "Debug build WITH the interpreter: everything is several times slower than in a release build. Use scripts/perf/Start-Profiling.ps1.",
#endif
        "Start-up, and anything done for the first time, is much slower here than in a release build, which is compiled ahead of time.",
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
