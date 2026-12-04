namespace Simblossom.App.Debugging;

/// <summary>
/// Set-up commands for emulator checks (SPEC §3.10). Debug builds receive them through the DebugReceiver
/// broadcast; in Release nothing ever publishes here, so subscribers simply never hear anything.
/// </summary>
public static class DebugCommandBus
{
    /// <summary>Raised on the main thread with the command split into words, e.g. ["coins", "500"].</summary>
    public static event Action<string[]>? Command;

    public static void Publish(string commandLine)
    {
        var words = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0) return;
        Diagnostics.Crumb($"DEBUG command: {string.Join(' ', words)}");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                Command?.Invoke(words);
            }
            catch (Exception e)
            {
                Diagnostics.Error($"DEBUG command '{commandLine}'", e);
            }
        });
    }
}
