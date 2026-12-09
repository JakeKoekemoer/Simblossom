using Android.Views;
using Simblossom.App.World;

namespace Simblossom.App.World;

/// <summary>
/// P30.13: frames on Android's own beat. <see cref="Choreographer"/> calls back once per display refresh on the UI thread, so a frame
/// is never started between refreshes (a 16 ms timer drifts against a 60 or 90 Hz screen and shows as stutter). It only asks for the
/// next callback while running, so an idle farm costs nothing.
/// </summary>
internal sealed class ChoreographerFrameClock : Java.Lang.Object, Choreographer.IFrameCallback, IFrameClock
{
    private readonly Choreographer _choreographer = Choreographer.Instance ?? throw new InvalidOperationException("No Choreographer on this thread.");
    private bool _running;

    public bool IsRunning => _running;

    public event Action? Tick;

    public void Start()
    {
        if (_running) return;
        _running = true;
        _choreographer.PostFrameCallback(this);
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        _choreographer.RemoveFrameCallback(this);
    }

    public void DoFrame(long frameTimeNanos)
    {
        if (!_running) return;
        Tick?.Invoke();
        if (_running) _choreographer.PostFrameCallback(this);
    }
}
