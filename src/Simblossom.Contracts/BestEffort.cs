namespace Simblossom.Contracts;

/// <summary>
/// Runs an extra that the game can do without (a buzz, a sound, saving a preference) so that a failure in it never ends the game.
/// Any exception is swallowed and handed to <c>onError</c> (a log, never a crash). After <c>giveUpAfter</c> failures in a row the
/// extra is switched off for the rest of the run, so a device that cannot do it is not asked again on every tap.
/// Out-of-memory is not recoverable and is let through.
/// </summary>
public sealed class BestEffort
{
    private readonly Action<Exception>? _onError;
    private readonly int _giveUpAfter;

    public BestEffort(Action<Exception>? onError = null, int giveUpAfter = 3)
    {
        _onError = onError;
        _giveUpAfter = Math.Max(1, giveUpAfter);
    }

    /// <summary>Failures in a row since the last run that worked.</summary>
    public int Failures { get; private set; }

    /// <summary>True once it has failed too often in a row: <see cref="Run(Action)"/> then does nothing.</summary>
    public bool GivenUp => Failures >= _giveUpAfter;

    /// <summary>True when the action ran without throwing.</summary>
    public bool Run(Action action)
    {
        if (GivenUp) return false;
        try
        {
            action();
            Failures = 0;
            return true;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            Failures++;
            Report(e);
            return false;
        }
    }

    /// <summary>The value, or <paramref name="fallback"/> when it threw (or the extra has been given up).</summary>
    public T Run<T>(Func<T> function, T fallback)
    {
        T result = fallback;
        Run(() => result = function());
        return result;
    }

    /// <summary>Calls every handler of an event on its own, so one handler that throws does not stop the others or the caller.</summary>
    public void Raise(Action? handlers)
    {
        if (handlers is null) return;
        foreach (var handler in handlers.GetInvocationList())
        {
            var one = (Action)handler;
            try { one(); }
            catch (Exception e) when (e is not OutOfMemoryException) { Report(e); }
        }
    }

    private void Report(Exception e)
    {
        try { _onError?.Invoke(e); }
        catch (Exception) { /* the report itself failed: nothing more can be done, and nothing may escape */ }
    }
}
