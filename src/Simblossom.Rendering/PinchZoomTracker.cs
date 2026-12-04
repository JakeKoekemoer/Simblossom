namespace Simblossom.Rendering;

/// <summary>
/// Remembers which zoom step a pinch started on, so the walkthrough hears one thing when it ends: in, out, or nothing (a pinch that went in
/// and came back out). Reporting every step along the way would let one gesture pass both the zoom-in and the zoom-out lessons.
/// </summary>
public sealed class PinchZoomTracker
{
    private int _start;
    private bool _active;

    public void Begin(int zoomIndex)
    {
        _start = zoomIndex;
        _active = true;
    }

    /// <summary>Ends the pinch. Returns 1 when it ended zoomed further in than it began, -1 when further out, and 0 when it ended where it began (or there was no pinch).</summary>
    public int End(int zoomIndex)
    {
        if (!_active) return 0;
        _active = false;
        return Math.Sign(zoomIndex - _start);
    }
}
