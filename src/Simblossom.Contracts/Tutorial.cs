namespace Simblossom.Contracts;

/// <summary>The player pressed Next on an information step of the walkthrough.</summary>
public sealed record TutorialNext : ICommand;

/// <summary>The player skipped the walkthrough. It will not start again by itself.</summary>
public sealed record TutorialSkip : ICommand;

/// <summary>The player pressed Skip step: move on one step (the last one ends the walkthrough). What the step entered gives is still given.</summary>
public sealed record TutorialSkipStep : ICommand;

/// <summary>Start the walkthrough again from its first step (How to play, "Replay the walkthrough").</summary>
public sealed record TutorialStart : ICommand;

/// <summary>The screen reports something the walkthrough may be waiting for ("pan", "zoom.in", "panel.endofday"…).</summary>
public sealed record TutorialSignal(string Kind) : ICommand;

/// <summary>
/// The walkthrough step to show now. <see cref="Wait"/> is what it waits for ("next" for an information step with a Next
/// button), <see cref="Focus"/> what to point at, <see cref="Camera"/> where the camera flies to, <see cref="Position"/> where the
/// message sits (centre, top or bottom), and <see cref="Screen"/> the screen or panel it belongs to (the message gives way to a
/// small pill on any other). <see cref="Speaker"/> is who says it ("grandpa", "child" or "narration"), <see cref="Reply"/> the child's
/// answer under Grandpa's message (or null), <see cref="ChildName"/> the player's name, for the child's portrait label, and <see cref="LightAll"/> that
/// every thing the step points at is lit at once (the fishing step), not only the last one that is on screen.
/// </summary>
public sealed record TutorialStepInfo(int Number, int Total, string Id, string Title, string Text, string Wait, string? Focus, string? Camera, string Position, string? Button = null, string Screen = "farm", bool Minimise = false, string Speaker = "grandpa", string? Reply = null, string ChildName = "", bool LightAll = false)
{
    public bool IsInfo => Wait == "next";

    /// <summary>The step is over when the farmer gets somewhere ("tap the cottage": arrived.building.cottage).</summary>
    public bool WaitsForArrival => Wait.StartsWith("arrived.", StringComparison.Ordinal);

    /// <summary>
    /// SB-3: once the player has tapped and the farmer is on the way, "Tap it" is no longer the message and there is nothing else to say
    /// until they arrive. The message then shrinks to three dots, and the next step's message replaces them when it is ready.
    /// </summary>
    public bool PromptMinimised(bool farmerWalking) => WaitsForArrival && farmerWalking;

    /// <summary>
    /// Where the pill that stays on every screen takes the player when they have left the step behind: the first screen the step names, except the
    /// places that cannot be walked to on their own (the plot card, the satchel, the end of the day, the morning, the market run and its results), which lead back to the farm.
    /// </summary>
    public string ReturnTarget => Screens.Count == 0 || Screens[0] is "plotdetails" or "satchel" or "endofday" or "morning" or "marketscene" or "marketresults" ? "farm" : Screens[0];

    /// <summary>Every screen or panel the message shows on.</summary>
    public IReadOnlyList<string> Screens => Screen.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Does the message show where the player is? <paramref name="here"/> is the panel on top, or the screen when there is none;
    /// <paramref name="farmClear"/> is true when the farm is showing with no panel over it (the end-of-day panel does not count: it is where Sleep is explained).
    /// </summary>
    public bool ShowsOn(string here, bool farmClear) => Screens.Any(s => s == "farm" ? farmClear : s == here);

    /// <summary>Everything the step points at, in order (the first is the main one); one or two, or none.</summary>
    public IReadOnlyList<string> Foci => string.IsNullOrWhiteSpace(Focus) ? [] : Focus.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>The walkthrough moved to another step, or ended (<see cref="Step"/> is null).</summary>
public sealed record TutorialChanged(TutorialStepInfo? Step) : IGameEvent;
