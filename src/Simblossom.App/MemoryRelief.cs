using Simblossom.Rendering.Cache;

namespace Simblossom.App;

/// <summary>
/// P30.5 (Finding 2b): disposing a bitmap lets go of .NET's handle on it, but Android frees the pixels only when its own collector next runs (40 MB
/// sat there after the cache was emptied). After the picture cache has released a good deal in bulk, this asks for that collection once, on a
/// worker thread so a frame never waits for it.
/// </summary>
internal static class MemoryRelief
{
    private static int _running;

    private static int _releasedAtLastSweep;
    private static long _lastSweepMs = long.MinValue / 2;
    private static int _sweeping;

    /// <summary>
    /// Dec 2026 heap snapshots: views of dropped screens and redrawn lists wait in the finalizer queue, tied to their Java peers, and
    /// keep everything they reference alive until both collectors and the finalizers have run (90 MB of heap became 44 MB after
    /// <c>memory clean</c>). Call when the player is back on the farm with nothing on top; it does that work on a worker thread, only
    /// when screens or panels were dropped since the last time, and at most every 30 seconds.
    /// </summary>
    public static void AfterScreensReleased(int releasedSoFar)
    {
        long now = Environment.TickCount64;
        if (releasedSoFar == _releasedAtLastSweep || now - _lastSweepMs < 30_000) return;
        if (Interlocked.Exchange(ref _sweeping, 1) == 1) return;
        _releasedAtLastSweep = releasedSoFar;
        _lastSweepMs = now;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Java.Lang.JavaSystem.Gc();
                GC.Collect();
            }
            catch (Exception e)
            {
                Diagnostics.Error("MemoryRelief.AfterScreensReleased", e);
            }
            finally
            {
                Volatile.Write(ref _sweeping, 0);
            }
        });
    }

    /// <summary>Call after a bulk removal from <paramref name="cache"/>; cheap when there is nothing worth collecting.</summary>
    public static void AfterRelease(BitmapCache cache)
    {
        long released = cache.ReleasedSinceCollect;
        if (!cache.TakeCollectAdvice()) return;
        if (Interlocked.Exchange(ref _running, 1) == 1) return; // one at a time
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                Java.Lang.JavaSystem.Gc();
                Diagnostics.Crumb($"MemoryRelief: asked Android to collect after {released / (1024 * 1024)} MB was released");
            }
            catch (Exception e)
            {
                Diagnostics.Error("MemoryRelief.AfterRelease", e);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        });
    }
}
