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
