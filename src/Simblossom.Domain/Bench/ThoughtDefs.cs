using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Bench;

/// <summary>
/// One line the farmer thinks on a bench (content/story/bench-thoughts.json, SB-27). <see cref="Set"/> is "farm" or "village".
/// A line is a candidate when the current chapter is at least <see cref="Chapter"/> (and at most <see cref="UntilChapter"/>), the season
/// and weather match, and every condition in <see cref="When"/> holds. Conditions are "name", "!name", "name&gt;N", "name&gt;=N", "name&lt;N", "name=N".
/// </summary>
public sealed record ThoughtDef(
    string Id,
    string Text,
    string Set = "farm",
    Season? Season = null,
    int? Chapter = null,
    int? UntilChapter = null,
    WeatherKind? Weather = null,
    IReadOnlyList<string>? When = null);

public sealed record ThoughtsFile(IReadOnlyList<ThoughtDef>? Thoughts);

/// <summary>What the thought chooser knows: where the game is and a few named facts (see <see cref="ThoughtFacts"/>).</summary>
public sealed record ThoughtContext(int Chapter, Season Season, WeatherKind Weather, IReadOnlyDictionary<string, int> Facts, string Set = "farm");

/// <summary>The facts a thought may ask about. A condition naming anything else is a content error.</summary>
public static class ThoughtFacts
{
    public const string HasHen = "hasHen", HasRod = "hasRod", CafeOpen = "cafeOpen", LegendaryCaught = "legendaryCaught",
        PondFished = "pondFished", ClutterRemaining = "clutterRemaining", CharmLabel = "charmLabel", FinaleReached = "finaleReached";

    public static readonly IReadOnlyList<string> Known = [HasHen, HasRod, CafeOpen, LegendaryCaught, PondFished, ClutterRemaining, CharmLabel, FinaleReached];
}

/// <summary>Evaluates the small condition language of <see cref="ThoughtDef.When"/>.</summary>
public static class ThoughtCondition
{
    private static readonly string[] Operators = [">=", "<=", ">", "<", "="];

    /// <summary>Splits "clutterRemaining&gt;0" into its parts; a bare "name" means "is not zero", "!name" means "is zero". Null when malformed.</summary>
    public static (string Name, string Op, int Value)? Parse(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return null;
        if (text[0] == '!') return text.Length > 1 && IsName(text[1..]) ? (text[1..], "=", 0) : null;
        foreach (string op in Operators)
        {
            int at = text.IndexOf(op, StringComparison.Ordinal);
            if (at <= 0) continue;
            return IsName(text[..at]) && int.TryParse(text[(at + op.Length)..], out int v) ? (text[..at], op, v) : null;
        }
        return IsName(text) ? (text, ">", 0) : null;
    }

    private static bool IsName(string s) => s.Length > 0 && s.All(char.IsLetterOrDigit);

    public static bool Holds(string text, IReadOnlyDictionary<string, int> facts)
    {
        if (Parse(text) is not { } c) return false;
        int actual = facts.GetValueOrDefault(c.Name);
        return c.Op switch
        {
            ">=" => actual >= c.Value,
            "<=" => actual <= c.Value,
            ">" => actual > c.Value,
            "<" => actual < c.Value,
            _ => actual == c.Value,
        };
    }
}

/// <summary>SB-27: picks the thought for a sit. Pure: the same lines, context, recent ids and random stream always give the same line.</summary>
public static class ThoughtSelector
{
    public static bool Matches(ThoughtDef t, ThoughtContext c) =>
        t.Set == c.Set
        && (t.Season is null || t.Season == c.Season)
        && (t.Weather is null || t.Weather == c.Weather)
        && (t.Chapter is null || c.Chapter >= t.Chapter)
        && (t.UntilChapter is null || c.Chapter <= t.UntilChapter)
        && (t.When is null || t.When.All(w => ThoughtCondition.Holds(w, c.Facts)));

    /// <summary>
    /// A line that matches and was not among the <paramref name="recent"/> ones, chosen with the stream. With none, the plain lines of
    /// the season (no chapter, weather or condition) that were not recent; with none of those, any plain line of the season.
    /// </summary>
    public static ThoughtDef? Pick(IReadOnlyList<ThoughtDef> all, ThoughtContext context, IReadOnlyCollection<string> recent, Pcg32 rng)
    {
        var fresh = all.Where(t => Matches(t, context) && !recent.Contains(t.Id)).ToList();
        if (fresh.Count > 0) return fresh[rng.NextInt(fresh.Count)];

        var plain = all.Where(t => IsPlain(t, context)).ToList();
        var plainFresh = plain.Where(t => !recent.Contains(t.Id)).ToList();
        var pool = plainFresh.Count > 0 ? plainFresh : plain;
        return pool.Count == 0 ? null : pool[rng.NextInt(pool.Count)];
    }

    /// <summary>A line with no chapter, weather or condition, for this set (and season, for the farm).</summary>
    public static bool IsPlain(ThoughtDef t, ThoughtContext c) =>
        t.Set == c.Set && (t.Season is null || t.Season == c.Season) && t.Chapter is null && t.UntilChapter is null && t.Weather is null && (t.When is null || t.When.Count == 0);
}
