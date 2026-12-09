namespace Simblossom.Rendering.Cache;

/// <summary>
/// How much of the picture cache to keep when Android asks the app to give memory back (SB-35, P30.4). The levels are Android's own
/// <c>TrimMemory</c> numbers. They mix two scales: 5, 10 and 15 mean "in front, and the phone is short of memory", while 20 and up mean
/// "out of sight". Each is its own case; a ">= level" test can never tell them apart (20 is above 10), which is how a hidden app lost its
/// whole cache instead of keeping a quarter of it.
/// </summary>
public static class TrimPolicy
{
    public const int RunningModerate = 5, RunningLow = 10, RunningCritical = 15, UiHidden = 20, Background = 40, Moderate = 60, Complete = 80;

    /// <summary>The system said it is short of memory at once (<c>OnLowMemory</c>): keep nothing.</summary>
    public const long KeepOnLowMemory = 0;

    /// <summary>The bytes of cache to keep at <paramref name="level"/>: never more than <paramref name="heldBytes"/>.</summary>
    public static long KeepBytes(int level, long budgetBytes, long heldBytes)
    {
        long keep = level switch
        {
            >= Background => 0,                 // the app may be closed soon
            >= UiHidden => budgetBytes / 4,     // went to the background: the farm is quick to come back to, so a quarter stays
            >= RunningCritical => 0,            // in front, and the phone is about to run out
            >= RunningLow => budgetBytes / 2,   // in front, and running low
            _ => heldBytes,                     // moderate or unknown: nothing to give back
        };
        return Math.Clamp(keep, 0, Math.Max(0, heldBytes));
    }
}
