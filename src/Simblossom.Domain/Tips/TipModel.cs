namespace Simblossom.Domain.Tips;

/// <summary>
/// One tutorial card, from content/tips.json. It shows once, the first time its <see cref="Place"/> (a screen or panel id)
/// opens, and stays readable in the How to play guide. <see cref="After"/> lists tips that must have been read first, so a
/// place with several tips shows them one visit at a time.
/// </summary>
public sealed record TipDef(string Id, string Group, string Place, string Title, string Text, IReadOnlyList<string>? After = null, string? When = null);

/// <summary>Which tip comes next (pure rules; what was read is kept as flags in the farm's save).</summary>
public static class TipService
{
    /// <summary>The sections of the How to play guide, in order.</summary>
    public static readonly IReadOnlyList<string> Groups = ["Getting started", "On the farm", "Around the village", "Neighbours and story"];

    /// <summary>The "when" words a tip may use: a tip about something not there yet waits for it.</summary>
    public static readonly IReadOnlyList<string> Conditions = ["footbridge", "sprinkler"];

    /// <summary>Whether what the tip talks about is there to be seen.</summary>
    public static bool Ready(State.GameState state, TipDef tip) => tip.When switch
    {
        "footbridge" => state.Flags.GetValueOrDefault(Story.StoryService.ChapterFlag) >= 2 && state.Level(State.Buildings.Footbridge) < 2,
        "sprinkler" => Farming.SprinklerService.Spare(state, Farming.SprinklerService.Basic) > 0
                       || Farming.SprinklerService.Spare(state, Farming.SprinklerService.Fine) > 0,
        _ => true,
    };

    public static string FlagFor(string tipId) => "tip." + tipId;

    public static bool IsSeen(IReadOnlyDictionary<string, int> flags, string tipId) => flags.GetValueOrDefault(FlagFor(tipId)) != 0;

    /// <summary>The first tip for this place that has not been read and whose "after" tips have all been read, or null.</summary>
    public static TipDef? Next(IReadOnlyList<TipDef> tips, IReadOnlyDictionary<string, int> flags, string place)
    {
        foreach (var tip in tips)
        {
            if (tip.Place != place || IsSeen(flags, tip.Id)) continue;
            if (tip.After is { } after && after.Any(id => !IsSeen(flags, id))) continue;
            return tip;
        }
        return null;
    }
}

/// <summary>Checks a tips file. Each problem is one readable line naming the tip.</summary>
public static class TipValidator
{
    public const int MaxTextLength = 300;

    internal static readonly string[] TimedWords =["hurry", "countdown", "timer", "o'clock", "a.m.", "p.m."];

    public static IReadOnlyList<string> Validate(IReadOnlyList<TipDef> tips)
    {
        var problems = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tip in tips)
        {
            if (string.IsNullOrWhiteSpace(tip.Id)) problems.Add("tips.json: a tip has no id.");
            else if (!seen.Add(tip.Id)) problems.Add($"tips.json: tip '{tip.Id}' is used twice.");
        }

        var ids = tips.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var tip in tips)
        {
            string name = $"tips.json: tip '{tip.Id}'";
            if (string.IsNullOrWhiteSpace(tip.Title)) problems.Add($"{name} has no title.");
            if (string.IsNullOrWhiteSpace(tip.Text)) problems.Add($"{name} has no text.");
            if (string.IsNullOrWhiteSpace(tip.Place)) problems.Add($"{name} has no place (the screen it belongs to).");
            if (tip.When is not null && !TipService.Conditions.Contains(tip.When)) problems.Add($"{name} waits for '{tip.When}', which is not something the game knows.");
            if (string.IsNullOrWhiteSpace(tip.Group)) problems.Add($"{name} has no group.");
            else if (!TipService.Groups.Contains(tip.Group)) problems.Add($"{name} is in an unknown group '{tip.Group}'.");
            if (tip.Text is { Length: > MaxTextLength }) problems.Add($"{name} is too long ({tip.Text.Length} characters; at most {MaxTextLength}).");
            foreach (string word in TimedWords)
                if ((tip.Text ?? "").Contains(word, StringComparison.OrdinalIgnoreCase) || (tip.Title ?? "").Contains(word, StringComparison.OrdinalIgnoreCase))
                    problems.Add($"{name} uses timed language ('{word}'); the game has no clocks or countdowns.");
            foreach (string after in tip.After ?? [])
            {
                if (after == tip.Id) problems.Add($"{name} comes after itself.");
                else if (!ids.Contains(after)) problems.Add($"{name} comes after '{after}', which does not exist.");
            }
        }

        // A circle of "after" tips would mean none of them could ever show.
        var byId = tips.Where(t => !string.IsNullOrWhiteSpace(t.Id)).GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        foreach (var tip in tips)
        {
            if (tip.After is null || tip.After.Contains(tip.Id)) continue;
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>(tip.After);
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                if (id == tip.Id)
                {
                    problems.Add($"tips.json: tip '{tip.Id}' is part of a circle of 'after' tips.");
                    break;
                }
                if (visited.Add(id) && byId.TryGetValue(id, out var next) && next.After is { } more)
                    foreach (string m in more) queue.Enqueue(m);
            }
        }
        return problems;
    }
}
