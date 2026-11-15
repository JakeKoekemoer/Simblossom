using Simblossom.Domain.Content;

namespace Simblossom.Domain.Bench;

/// <summary>Checks content/bench.json (and, as the bench tasks arrive, bench-thoughts.json).</summary>
public static class BenchValidator
{
    public static IReadOnlyList<string> Validate(GameContent content)
    {
        var errors = new List<string>();
        const string file = "bench.json";
        var b = content.Bench;
        if (b.Camera.Zoom <= 0 || b.Camera.Zoom > 3) errors.Add($"{file}: camera.zoom must be above 0 and at most 3.");
        if (b.Camera.EaseSeconds < 0 || b.Camera.EaseSeconds > 5) errors.Add($"{file}: camera.easeSeconds must be 0 to 5.");
        if (b.HudFadeSeconds < 0 || b.HudFadeSeconds > 5) errors.Add($"{file}: hudFadeSeconds must be 0 to 5.");
        if (b.RestedAfterSeconds <= 0 || b.RestedCharges < 1 || string.IsNullOrWhiteSpace(b.RestedText)) errors.Add($"{file}: the rested numbers (restedAfterSeconds, restedCharges, restedText) are not sensible.");
        if (b.Levels.Count != 3) errors.Add($"{file}: levels needs exactly three entries (the bench has three levels).");
        else
        {
            if (b.Levels.Any(l => l.RestPerSecond <= 0)) errors.Add($"{file}: every level's restPerSecond must be above 0.");
            for (int i = 1; i < b.Levels.Count; i++)
                if (b.Levels[i].RestPerSecond <= b.Levels[i - 1].RestPerSecond) errors.Add($"{file}: each level must rest faster than the one before.");
            if (!b.Levels[^1].Chimes || !b.Levels[^1].Visitors || !b.Levels[^1].Rested) errors.Add($"{file}: the top level must have every feature (it is the bench players have today).");
        }
        var c = b.Chimes;
        if (c.Flowers != 5 || c.Tubes != 3) errors.Add($"{file}: chimes needs five flowers and three tubes.");
        if (c.EchoDelaySeconds <= 0 || c.EchoMinNotes < 1 || c.EchoBuffer < c.EchoMinNotes) errors.Add($"{file}: chimes echo numbers are not sensible.");
        if (c.EchoVolume is <= 0 or > 1 || c.DuckGain is <= 0 or > 1 || c.DuckSeconds < 0 || c.BendSeconds < 0 || c.EchoStepMs <= 0) errors.Add($"{file}: chimes volume, duck, bend and step numbers are not sensible.");
        var v = b.Visitors;
        if (v.DelaySeconds <= 0 || v.ChancePercent is < 0 or > 100 || v.ReactSeconds < 0) errors.Add($"{file}: visitors delay, chance and react numbers are not sensible.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var k in v.Kinds)
        {
            if (!ids.Add(k.Id)) errors.Add($"{file}: visitor '{k.Id}' is listed twice.");
            if (k.Seasons.Count == 0) errors.Add($"{file}: visitor '{k.Id}' comes in no season.");
            if (k.MinFarmhouse < 1) errors.Add($"{file}: visitor '{k.Id}' minFarmhouse must be at least 1.");
            if (k.Benches.Count == 0 || k.Benches.Any(x => x is not ("cottage" or "garden" or "village"))) errors.Add($"{file}: visitor '{k.Id}' benches must be cottage, garden or village.");
            if (string.IsNullOrWhiteSpace(k.Name) || string.IsNullOrWhiteSpace(k.Text)) errors.Add($"{file}: visitor '{k.Id}' needs a name and a text.");
        }
        foreach (string required in VisitorIds) if (!ids.Contains(required)) errors.Add($"{file}: visitor '{required}' is missing.");
        ValidateThoughts(content, errors);
        return errors;
    }

    /// <summary>Per-bucket minimums from SB-27: 10 plain lines a season, 3 a chapter (0 to 5) and 3 for the finale, 12 for the village square.</summary>
    /// <summary>The four visitors the game draws.</summary>
    public static readonly string[] VisitorIds = ["robin", "butterfly", "hedgehog", "cat"];

    public const int PerSeason = 10, PerChapter = 3, ForFinale = 3, ForVillage = 12, LastChapter = 5;

    private static readonly string[] ClockWords = ["o'clock", "minute", "hour", "countdown", "deadline", "stopwatch"];

    private static void ValidateThoughts(GameContent content, List<string> errors)
    {
        const string file = "story/bench-thoughts.json";
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in content.Thoughts)
        {
            if (string.IsNullOrWhiteSpace(t.Id) || !seen.Add(t.Id)) errors.Add($"{file}: thought id '{t.Id}' is empty or used twice.");
            if (string.IsNullOrWhiteSpace(t.Text)) errors.Add($"{file}: thought '{t.Id}' has no text.");
            if (t.Set is not ("farm" or "village")) errors.Add($"{file}: thought '{t.Id}' set must be farm or village.");
            if (ClockWords.FirstOrDefault(w => t.Text.Contains(w, StringComparison.OrdinalIgnoreCase)) is { } word)
                errors.Add($"{file}: thought '{t.Id}' mentions '{word}' (no clocks, countdowns or deadlines).");
            foreach (string w in t.When ?? [])
            {
                if (ThoughtCondition.Parse(w) is not { } c) errors.Add($"{file}: thought '{t.Id}' has the condition '{w}', which cannot be read.");
                else if (!ThoughtFacts.Known.Contains(c.Name)) errors.Add($"{file}: thought '{t.Id}' asks about '{c.Name}', which is not a known fact.");
            }
        }

        foreach (var season in Enum.GetValues<Calendar.Season>())
        {
            int n = content.Thoughts.Count(t => t.Set == "farm" && t.Season == season && t.Chapter is null && t.Weather is null && (t.When is null || t.When.Count == 0));
            if (n < PerSeason) errors.Add($"{file}: {season} has {n} plain lines; it needs at least {PerSeason}.");
        }
        for (int chapter = 0; chapter <= LastChapter; chapter++)
        {
            int n = content.Thoughts.Count(t => t.Set == "farm" && t.Chapter == chapter);
            if (n < PerChapter) errors.Add($"{file}: chapter {chapter} has {n} lines; it needs at least {PerChapter}.");
        }
        int finale = content.Thoughts.Count(t => t.Set == "farm" && t.When is not null && t.When.Contains(ThoughtFacts.FinaleReached));
        if (finale < ForFinale) errors.Add($"{file}: the finale has {finale} lines; it needs at least {ForFinale}.");
        int village = content.Thoughts.Count(t => t.Set == "village");
        if (village < ForVillage) errors.Add($"{file}: the village square has {village} lines; it needs at least {ForVillage}.");
    }
}
