namespace Simblossom.Rendering.Cache;

/// <summary>
/// Where missing map tiles are painted (P30.21). <see cref="Run"/> does the painting off the UI thread; <see cref="Post"/> brings the result
/// back to it. Tests supply one that runs by hand. With none set, tiles are painted inside the frame, as before.
/// </summary>
public interface ITileScheduler
{
    /// <summary>False for a scheduler that runs everything at once on the calling thread.</summary>
    bool IsAsync { get; }

    /// <summary>Runs <paramref name="work"/> on a worker thread.</summary>
    void Run(Action work);

    /// <summary>Runs <paramref name="onUi"/> on the UI thread, soon.</summary>
    void Post(Action onUi);
}
