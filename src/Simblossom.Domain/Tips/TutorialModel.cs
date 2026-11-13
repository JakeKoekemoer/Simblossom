namespace Simblossom.Domain.Tips;

/// <summary>
/// One step of the guided walkthrough (content/tutorial.json). The step shows a message and waits for the player to do one
/// thing: a signal such as "pan", "zoom.in" or "planted", or the Next button ("next").
/// </summary>
/// <param name="Focus">
/// What to point at: "hud:&lt;control id&gt;" or "world:&lt;target id&gt;" (a world target, "world:plot-overgrown" for the first weedy plot).
/// A step that sends the player to two things names both, separated by a comma ("world:plot-ripe,hud:farm.action"): at most two.
/// </param>
/// <param name="Camera">Where the camera flies to when the step starts: "building:&lt;id&gt;" or "field:home".</param>
/// <param name="Position">Where the message sits: "centre" (the big message in the middle), "top" or "bottom".</param>
/// <param name="Button">The words on the Next button of an information step ("Next ›" when empty).</param>
public sealed record TutorialStepDef(string Id, string Title, string Text, string Wait, string? Focus = null, string? Camera = null, string Position = "top", string? Button = null)
{
    /// <summary>Everything the step points at, in the order named (the first is the main one).</summary>
    public IReadOnlyList<string> Foci => string.IsNullOrWhiteSpace(Focus) ? [] : Focus.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>The walkthrough, and the tip cards it has already taught (they are marked read when it ends).</summary>
public sealed record TutorialDef(IReadOnlyList<TutorialStepDef> Steps, IReadOnlyList<string> CompletesTips);

/// <summary>
/// The step machine of the guided walkthrough (pure rules). Where the player is lives in two flags of the farm's save, so
/// closing the app in the middle carries on from the same step.
/// </summary>
public static class TutorialService
{
    /// <summary>The 1-based number of the step the player is on. Absent or 0 means the walkthrough is not running.</summary>
    public const string StepFlag = "tutorial.step";

    public const string DoneFlag = "tutorial.done";

    /// <summary>Set on a real farm that has not had its practice yet. Starting the farm runs the practice farm first; finishing or skipping it clears this and sets the done flag.</summary>
    public const string PendingFlag = "tutorial.pending";

    public const string Next = "next";

    /// <summary>Everything a step may wait for. "next" is the Next button; the rest come from the screen or from the game's own events.</summary>
    public static readonly IReadOnlyList<string> Signals =
    [
        Next, "pan", "zoom.in", "zoom.out", "arrived.building.cottage", "card.closed", "arrived.plot", "plot.cleared",
        "tool.hoe", "tool.seeds", "tool.can", "tool.basket", "planted", "watered", "harvested", "panel.satchel", "panel.endofday", "slept",
    ];

    public static int Number(IReadOnlyDictionary<string, int> flags) => flags.GetValueOrDefault(StepFlag);

    public static bool IsDone(IReadOnlyDictionary<string, int> flags) => flags.GetValueOrDefault(DoneFlag) != 0;

    public static TutorialStepDef? Current(IReadOnlyList<TutorialStepDef> steps, IReadOnlyDictionary<string, int> flags)
    {
        int n = Number(flags);
        return n >= 1 && n <= steps.Count ? steps[n - 1] : null;
    }

    /// <summary>Starts (or restarts) the walkthrough at its first step.</summary>
    public static void Start(IDictionary<string, int> flags)
    {
        flags.Remove(DoneFlag);
        flags[StepFlag] = 1;
    }

    /// <summary>Ends it at once. It will not start again by itself.</summary>
    public static void Skip(IDictionary<string, int> flags)
    {
        flags.Remove(StepFlag);
        flags[DoneFlag] = 1;
    }

    /// <summary>
    /// The player did something. When the current step waits for it, the walkthrough moves on and this returns true. When a
    /// later step waits for it and every step in between only waits for a signal too, the player has simply got ahead:
    /// the walkthrough skips to just after that step. A step that waits for Next is never skipped over.
    /// </summary>
    public static bool Signal(IReadOnlyList<TutorialStepDef> steps, IDictionary<string, int> flags, string signal)
    {
        flags.TryGetValue(StepFlag, out int n);
        if (n < 1 || n > steps.Count) return false;
        int index = n - 1;

        int hit = -1;
        if (steps[index].Wait == signal) hit = index;
        else if (signal != Next)
        {
            for (int k = index + 1; k < steps.Count; k++)
            {
                if (steps[k - 1].Wait == Next) break;
                if (steps[k].Wait == signal)
                {
                    hit = k;
                    break;
                }
            }
        }
        if (hit < 0) return false;

        if (hit + 2 > steps.Count)
        {
            flags.Remove(StepFlag);
            flags[DoneFlag] = 1;
        }
        else
        {
            flags[StepFlag] = hit + 2;
        }
        return true;
    }
}

/// <summary>Checks the walkthrough file. Each problem is one readable line naming the step.</summary>
public static class TutorialValidator
{
    public const int MaxTextLength = 280;

    private static readonly string[] Positions = ["centre", "top", "bottom"];

    public static IReadOnlyList<string> Validate(TutorialDef def, IReadOnlyList<TipDef> tips)
    {
        var problems = new List<string>();
        if (def.Steps.Count == 0) problems.Add("tutorial.json: there are no steps.");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var step in def.Steps)
        {
            string name = $"tutorial.json: step '{step.Id}'";
            if (string.IsNullOrWhiteSpace(step.Id)) problems.Add("tutorial.json: a step has no id.");
            else if (!seen.Add(step.Id)) problems.Add($"{name} is used twice.");
            if (string.IsNullOrWhiteSpace(step.Title)) problems.Add($"{name} has no title.");
            if (string.IsNullOrWhiteSpace(step.Text)) problems.Add($"{name} has no text.");
            if (step.Text is { Length: > MaxTextLength }) problems.Add($"{name} is too long ({step.Text.Length} characters; at most {MaxTextLength}).");
            if (!TutorialService.Signals.Contains(step.Wait)) problems.Add($"{name} waits for '{step.Wait}', which is not something the game reports.");
            if (!Positions.Contains(step.Position)) problems.Add($"{name} has position '{step.Position}'; use centre, top or bottom.");
            foreach (string focus in step.Foci)
                if (!(focus.StartsWith("hud:", StringComparison.Ordinal) || focus.StartsWith("world:", StringComparison.Ordinal)))
                    problems.Add($"{name} has focus '{focus}'; it must start with hud: or world:.");
            if (step.Foci.Count > 2) problems.Add($"{name} points at {step.Foci.Count} things; at most two.");
            if (step.Camera is { } camera && !(camera.StartsWith("building:", StringComparison.Ordinal) || camera.StartsWith("field:", StringComparison.Ordinal)))
                problems.Add($"{name} has camera '{camera}'; it must start with building: or field:.");
            foreach (string word in TipValidator.TimedWords)
                if ((step.Text ?? "").Contains(word, StringComparison.OrdinalIgnoreCase) || (step.Title ?? "").Contains(word, StringComparison.OrdinalIgnoreCase))
                    problems.Add($"{name} uses timed language ('{word}'); the game has no clocks or countdowns.");
        }

        var tipIds = tips.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (string tip in def.CompletesTips)
            if (!tipIds.Contains(tip)) problems.Add($"tutorial.json: completesTips names '{tip}', which is not a tip in tips.json.");
        return problems;
    }
}
