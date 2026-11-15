namespace Simblossom.Contracts;

/// <summary>
/// SB-33: the words and state of the fishing tap button. The button is shown for the whole session so the player knows where it will be,
/// and greyed out (with its label changed to "Wait", so colour is not the only cue) until a fish bites or is on the line.
/// </summary>
public static class FishingHud
{
    public static bool ButtonShown(FishingPhase phase) => phase != FishingPhase.Idle;

    public static bool ButtonEnabled(FishingPhase phase) => phase is FishingPhase.Bite or FishingPhase.Reeling;

    public static string ButtonLabel(FishingPhase phase) => phase switch
    {
        FishingPhase.Bite => "Tap!",
        FishingPhase.Reeling => "Hold",
        _ => "Wait",
    };

    public static string Hint(FishingPhase phase) => phase switch
    {
        FishingPhase.Casting => "Casting the line",
        FishingPhase.Waiting => "Waiting for a bite · the button at the bottom right lights up when one bites",
        FishingPhase.Bite => "A bite! Tap the button",
        _ => "Hold the button to lift the green zone",
    };

    /// <summary>For the screen reader and the UI probe: the button's state in words.</summary>
    public static string ButtonDescription(FishingPhase phase) => phase switch
    {
        FishingPhase.Casting => "Tap button, waiting",
        FishingPhase.Waiting => "Tap button, waiting for a bite",
        FishingPhase.Bite => "Tap button, tap now",
        _ => "Tap button, hold to reel in",
    };
}
