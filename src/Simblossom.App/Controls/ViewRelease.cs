namespace Simblossom.App.Controls;

/// <summary>
/// Emptying a layout with <c>Children.Clear()</c> takes the views off the screen but leaves their handlers connected, so each one
/// keeps its Android view and Java peer, and the .NET view stays alive until Android's own collector happens to free the Java side
/// (Dec 2026 heap snapshots: views thrown away on redraw were the biggest and fastest-growing part of the .NET heap).
/// <see cref="ClearAndRelease"/> also disconnects them. It does so just after the current event (a tap that redraws a list is
/// still running inside one of the views it removes), and skips any view that has been put back on screen by then.
/// </summary>
public static class ViewRelease
{
    /// <summary>How many views have been let go since the app started (the <c>heapstats</c> probe line).</summary>
    public static int Released { get; private set; }

    public static void ClearAndRelease(this Layout layout)
    {
        if (layout.Children.Count == 0) return;
        var gone = layout.Children.ToArray();
        layout.Children.Clear(); // the real clear (not this method again)
        layout.Dispatcher.Dispatch(() =>
        {
            foreach (var view in gone)
            {
                if (view is not Element element || element.Parent is not null) continue; // reused: it is on screen again
                try
                {
                    view.DisconnectHandlers();
                    Released++;
                }
                catch (Exception e)
                {
                    Diagnostics.Warn($"Releasing a {view.GetType().Name}: {e.Message}");
                }
            }
        });
    }
}
