using System.Collections.Concurrent;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.World;

/// <summary>
/// P30.21: one background thread that paints map tiles one at a time, in the order they were asked for. Results go back to the UI thread.
/// One thread keeps the memory peak to a single tile's bitmap and leaves the other cores to the game.
/// </summary>
public sealed class TileWorker : ITileScheduler
{
    private readonly BlockingCollection<Action> _jobs = new();

    public TileWorker()
    {
        new Thread(Loop) { IsBackground = true, Name = "tile-painter", Priority = ThreadPriority.BelowNormal }.Start();
    }

    public bool IsAsync => true;

    public void Run(Action work) => _jobs.Add(work);

    public void Post(Action onUi) => Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(onUi);

    private void Loop()
    {
        foreach (var job in _jobs.GetConsumingEnumerable())
        {
            try { job(); } catch (Exception) { /* a failed tile is asked for again */ }
        }
    }
}
