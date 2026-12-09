namespace Simblossom.App.World;

/// <summary>
/// What drives the farm's frames while anything moves (P30.13). On Android it is the display's own frame callback, so a frame is
/// calculated just before the screen refreshes; elsewhere a 16 ms timer. It runs only between <see cref="Start"/> and <see cref="Stop"/>.
/// </summary>
public interface IFrameClock
{
    bool IsRunning { get; }
    void Start();
    void Stop();
    event Action? Tick;
}

/// <summary>The fallback: a dispatcher timer at about 60 frames a second.</summary>
public sealed class TimerFrameClock : IFrameClock
{
    private readonly IDispatcherTimer _timer;

    public TimerFrameClock(IDispatcher dispatcher)
    {
        _timer = dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.Tick += (_, _) => Tick?.Invoke();
    }

    public bool IsRunning => _timer.IsRunning;
    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();
    public event Action? Tick;
}

public static class FrameClocks
{
    public static IFrameClock Create(IDispatcher dispatcher)
    {
#if ANDROID
        try { return new ChoreographerFrameClock(); }
        catch { /* no looper on this thread: use the timer */ }
#endif
        return new TimerFrameClock(dispatcher);
    }
}
