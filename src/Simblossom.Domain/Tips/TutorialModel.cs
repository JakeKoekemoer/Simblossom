using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Tips;

/// <summary>
/// One step of the guided walkthrough (content/tutorial.json). The step shows a message and waits for the player to do one
/// thing: a signal such as "pan", "zoom.in" or "planted", or the Next button ("next").
/// </summary>
/// <param name="Focus">
/// What to point at: "hud:&lt;control id&gt;" or "world:&lt;target id&gt;" (a world target, "world:plot-overgrown" for the first weedy plot).
/// A step that sends the player to several things names them in order, separated by commas ("world:plot-ripe,hud:farm.action"): at most three. Only one is lit at a time, the last of them that is on screen, so the highlight moves on as the player goes (the ripe plot, then the green button).
/// </param>
/// <param name="Camera">Where the camera flies to when the step starts: "building:&lt;id&gt;", "field:home" or "world:&lt;target&gt;" (the same targets a focus can name).</param>
/// <param name="Position">Where the message sits: "centre" (the big message in the middle), "top" or "bottom" (on the left), or "right" or "bottomright" (so a screen whose controls are on the left stays clear).</param>
/// <param name="Button">The words on the Next button of an information step ("Next ›" when empty).</param>
/// <param name="Screen">The screen or panel the message belongs to ("farm", "plotdetails", "map", "counter"…), or several, separated by commas. The message shows only on those; on any other screen it waits.</param>
/// <param name="Grants">What the player is given when the step is entered: coins, item, seeds, tool (the rod) or stamina (the bar is set to Amount).</param>
/// <param name="Speaker">Who says the message (OWN G29 to G33): "grandpa" (the default), "child" or "narration" (see <see cref="TutorialSpeakers"/>).</param>
/// <param name="Reply">The child's short answer, shown under Grandpa's message (at most 90 characters); only on a step Grandpa speaks.</param>
/// <param name="LightAll">P20: light every thing the step points at, not just the last one that is on screen (exactly two foci). Only the fishing step uses it: the bar with the green zone and the Hold button are used together.</param>
/// <param name="Minimise">The card starts minimised when the step begins (on the first step of a shop or village screen, so the message never sits over the controls); the player can open it, and it opens by itself again back on the farm.</param>
public sealed record TutorialStepDef(string Id, string Title, string Text, string Wait, string? Focus = null, string? Camera = null, string Position = "top", string? Button = null,
    string Screen = "farm", IReadOnlyList<EffectDef>? Grants = null, bool Minimise = false, string Speaker = TutorialSpeakers.Grandpa, string? Reply = null, bool LightAll = false)
{
    /// <summary>Everything the step points at, in the order named (the first is the main one).</summary>
    public IReadOnlyList<string> Foci => string.IsNullOrWhiteSpace(Focus) ? [] : Focus.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Every screen the message shows on.</summary>
    public IReadOnlyList<string> Screens => Screen.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>Who can speak a walkthrough step: Grandpa (the default), the child (the player as a child), or the narration of the story.</summary>
public static class TutorialSpeakers
{
    public const string Grandpa = "grandpa";
    public const string Child = "child";
    public const string Narration = "narration";

    public static readonly IReadOnlyList<string> All = [Grandpa, Child, Narration];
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

    /// <summary>Prefix of the flags that remember what the player has already done: <c>tutorial.seen.&lt;signal&gt;</c> holds the number of the step they were on.</summary>
    public const string SeenPrefix = "tutorial.seen.";

    /// <summary>
    /// What looking around, zooming and coming back to the farm report. They never get the player ahead of a lesson (a pinch must not skip the zoom lessons,
    /// and walking home early must not skip the shop); they only count when a step is waiting for them (looking around and zooming are also remembered, so a lesson
    /// already done is passed when it comes).
    /// </summary>
    public static readonly IReadOnlyList<string> NeverJump = ["pan", "zoom.in", "zoom.out", "screen.farm"];

    /// <summary>Everything a step may wait for. "next" is the Next button; the rest come from the screen or from the game's own events.</summary>
    public static readonly IReadOnlyList<string> Signals =
    [
        Next, "pan", "zoom.in", "zoom.out", "arrived.building.cottage", "card.closed", "arrived.plot", "plot.cleared",
        "tool.hoe", "tool.seeds", "tool.can", "tool.basket", "planted", "watered", "harvested", "panel.satchel", "panel.endofday", "slept",
        "panel.plotdetails", "arrived.decor", "decor.placed", "sat", "rested", "stood", "panel.map", "panel.store", "panel.counter", "sold", "bought",
        "screen.farm", "panel.kitchen", "cooked", "panel.upgrades", "upgrade.booked", "arrived.pond", "cast", "caught", "fish.kept", "panel.marketstall", "stall.fish", "market.opened",
        "counter.tab.buy", "counter.added", "upgrades.picked.bench", "bite", "panel.marketresults",
    ];

    /// <summary>The screens and panels a step may belong to (the ids the screen host uses).</summary>
    public static readonly IReadOnlyList<string> Screens =
    [
        "farm", "plotdetails", "satchel", "endofday", "morning", "map", "store", "counter", "upgrades", "kitchen", "marketstall", "marketscene", "marketresults",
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
        foreach (string key in flags.Keys.Where(k => k.StartsWith(SeenPrefix, StringComparison.Ordinal)).ToList()) flags.Remove(key);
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
    /// the walkthrough skips to just after that step (looking around and zooming never do that). A step that waits for Next is never skipped over.
    /// What was done is remembered, so a step whose lesson the player has already done (every weed cleared, every plot watered) is passed
    /// when the walkthrough gets to it, rather than waiting for something that can no longer happen.
    /// </summary>
    public static bool Signal(IReadOnlyList<TutorialStepDef> steps, IDictionary<string, int> flags, string signal)
    {
        flags.TryGetValue(StepFlag, out int n);
        if (n < 1 || n > steps.Count) return false;
        int index = n - 1;

        if (IsRemembered(signal)) flags[SeenPrefix + signal] = n;

        int hit = -1;
        if (steps[index].Wait == signal) hit = index;
        else if (signal != Next && !NeverJump.Contains(signal))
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
        if (hit >= 0) MoveTo(steps, flags, hit + 2);
        return PassWhatIsDone(steps, flags) || hit >= 0;
    }

    /// <summary>The Skip step button: moves on one step (ending the walkthrough on the last), then passes whatever was already done.</summary>
    public static bool SkipStep(IReadOnlyList<TutorialStepDef> steps, IDictionary<string, int> flags)
    {
        flags.TryGetValue(StepFlag, out int n);
        if (n < 1 || n > steps.Count) return false;
        MoveTo(steps, flags, n + 1);
        PassWhatIsDone(steps, flags);
        return true;
    }

    /// <summary>Panels, screens and Next can always be done again, so they are never remembered; everything else is.</summary>
    private static bool IsRemembered(string signal) =>
        signal != Next && Signals.Contains(signal) && !signal.StartsWith("panel.", StringComparison.Ordinal) && !signal.StartsWith("screen.", StringComparison.Ordinal);

    private static void MoveTo(IReadOnlyList<TutorialStepDef> steps, IDictionary<string, int> flags, int number)
    {
        if (number > steps.Count)
        {
            flags.Remove(StepFlag);
            flags[DoneFlag] = 1;
        }
        else
        {
            flags[StepFlag] = number;
        }
    }

    /// <summary>
    /// Passes every step, one after another, whose lesson was already done: its signal was seen after the last earlier step that waits
    /// for the same thing (so sleeping at the first Sleep step does not pass the second one).
    /// </summary>
    private static bool PassWhatIsDone(IReadOnlyList<TutorialStepDef> steps, IDictionary<string, int> flags)
    {
        bool moved = false;
        while (true)
        {
            flags.TryGetValue(StepFlag, out int n);
            if (n < 1 || n > steps.Count) return moved;
            string wait = steps[n - 1].Wait;
            if (!IsRemembered(wait)) return moved;

            int lastEarlier = 0;
            for (int k = 0; k < n - 1; k++)
                if (steps[k].Wait == wait) lastEarlier = k + 1;
            flags.TryGetValue(SeenPrefix + wait, out int seen);
            if (seen <= lastEarlier) return moved;

            MoveTo(steps, flags, n + 1);
            moved = true;
        }
    }
}

/// <summary>
/// What the walkthrough gives the player (pure rules). A step's grants arrive as the step is entered, once: getting ahead gives the
/// grants of every step passed too. The practice farm is never saved, so nothing given here reaches the real farm.
/// </summary>
public static class TutorialGrants
{
    /// <summary>The kinds of grant a step may carry.</summary>
    public static readonly IReadOnlyList<string> Types = ["coins", "item", "seeds", "tool", "stamina"];

    public static string GrantedFlag(string stepId) => $"tutorial.granted.{stepId}";

    /// <summary>
    /// Gives the grants of the steps numbered above <paramref name="fromStep"/> up to and including <paramref name="toStep"/> (1-based).
    /// Returns words for a toast ("+6 timber · +20 coins"), or null when nothing was given.
    /// </summary>
    public static string? Apply(GameState state, GameContent content, IReadOnlyList<TutorialStepDef> steps, int fromStep, int toStep)
    {
        var notes = new List<string>();
        for (int n = Math.Max(1, fromStep + 1); n <= toStep && n <= steps.Count; n++)
        {
            var step = steps[n - 1];
            if (step.Grants is not { Count: > 0 } grants) continue;
            if (state.Flags.GetValueOrDefault(GrantedFlag(step.Id)) != 0) continue;
            state.Flags[GrantedFlag(step.Id)] = 1;

            var story = new List<EffectDef>();
            foreach (var grant in grants)
            {
                if (grant.Type == "stamina") state.Player.Stamina.Current = Math.Clamp(grant.Amount, 0, state.Player.Stamina.Max);
                else story.Add(grant);
            }
            if (StoryService.Apply(state, content, story) is { } note) notes.Add(note);
        }
        return notes.Count == 0 ? null : string.Join(" · ", notes);
    }
}

/// <summary>Checks the walkthrough file. Each problem is one readable line naming the step.</summary>
public static class TutorialValidator
{
    public const int MaxTextLength = 280;

    /// <summary>The child's reply under Grandpa's message is short; the message and the reply together stay within <see cref="MaxTextLength"/>.</summary>
    public const int MaxReplyLength = 90;

    private static readonly string[] Positions = ["centre", "top", "bottom", "right", "bottomright"];

    public static IReadOnlyList<string> Validate(TutorialDef def, IReadOnlyList<TipDef> tips, GameContent? content = null)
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
            if (!TutorialSpeakers.All.Contains(step.Speaker)) problems.Add($"{name} has speaker '{step.Speaker}'; use grandpa, child or narration.");
            if (step.Reply is { } reply)
            {
                if (string.IsNullOrWhiteSpace(reply)) problems.Add($"{name} has an empty reply.");
                else
                {
                    if (step.Speaker != TutorialSpeakers.Grandpa) problems.Add($"{name} has a reply, but only a step Grandpa speaks can have one.");
                    if (reply.Length > MaxReplyLength) problems.Add($"{name} has a reply that is too long ({reply.Length} characters; at most {MaxReplyLength}).");
                    if ((step.Text ?? "").Length + reply.Length > MaxTextLength) problems.Add($"{name} is too long together with its reply ({(step.Text ?? "").Length + reply.Length} characters; at most {MaxTextLength}).");
                }
            }
            if (!TutorialService.Signals.Contains(step.Wait)) problems.Add($"{name} waits for '{step.Wait}', which is not something the game reports.");
            if (!Positions.Contains(step.Position)) problems.Add($"{name} has position '{step.Position}'; use centre, top, bottom, right or bottomright.");
            foreach (string focus in step.Foci)
                if (!(focus.StartsWith("hud:", StringComparison.Ordinal) || focus.StartsWith("world:", StringComparison.Ordinal)))
                    problems.Add($"{name} has focus '{focus}'; it must start with hud: or world:.");
            if (step.Foci.Count > 3) problems.Add($"{name} points at {step.Foci.Count} things; at most three.");
            if (step.LightAll && step.Foci.Count != 2) problems.Add($"{name} has lightAll, which needs exactly two things to point at (it has {step.Foci.Count}).");
            if (step.Camera is { } camera && !(camera.StartsWith("building:", StringComparison.Ordinal) || camera.StartsWith("field:", StringComparison.Ordinal) || camera.StartsWith("world:", StringComparison.Ordinal)))
                problems.Add($"{name} has camera '{camera}'; it must start with building:, field: or world:.");
            if (step.Screens.Count == 0) problems.Add($"{name} belongs to no screen.");
            foreach (string screen in step.Screens)
                if (!TutorialService.Screens.Contains(screen)) problems.Add($"{name} belongs to screen '{screen}', which the walkthrough does not know.");
            foreach (var grant in step.Grants ?? [])
            {
                if (!TutorialGrants.Types.Contains(grant.Type)) problems.Add($"{name} grants '{grant.Type}'; use coins, item, seeds, tool or stamina.");
                else if (grant.Type is "coins" or "item" or "seeds" && grant.Amount < 1) problems.Add($"{name} grants {grant.Type} with an amount of {grant.Amount}; the amount must be at least 1.");
                if (content is null) continue;
                if (grant.Type == "item" && !content.Items.ContainsKey(grant.Item ?? "")) problems.Add($"{name} grants item '{grant.Item}', which does not exist.");
                if (grant.Type == "seeds" && !content.Crops.ContainsKey(grant.Item ?? "")) problems.Add($"{name} grants seeds of '{grant.Item}', which is not a crop.");
            }
            foreach (string word in TipValidator.TimedWords)
                if ((step.Text ?? "").Contains(word, StringComparison.OrdinalIgnoreCase) || (step.Title ?? "").Contains(word, StringComparison.OrdinalIgnoreCase) || (step.Reply ?? "").Contains(word, StringComparison.OrdinalIgnoreCase))
                    problems.Add($"{name} uses timed language ('{word}'); the game has no clocks or countdowns.");
        }

        var tipIds = tips.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (string tip in def.CompletesTips)
            if (!tipIds.Contains(tip)) problems.Add($"tutorial.json: completesTips names '{tip}', which is not a tip in tips.json.");
        return problems;
    }
}
