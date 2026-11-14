using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Bench;

/// <summary>
/// SB-28: which visitors the player has met and in which season each was first seen. Kept as text in the save's notes
/// ("robin:Spring;cat:Winter") so nothing in the save format has to change; an older save simply has none.
/// </summary>
public static class VisitorAlmanac
{
    public const string Note = "almanac.visitors";

    public static IReadOnlyDictionary<string, Season> Read(IReadOnlyDictionary<string, string> notes)
    {
        var seen = new Dictionary<string, Season>(StringComparer.Ordinal);
        if (!notes.TryGetValue(Note, out string? text)) return seen;
        foreach (string part in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int at = part.IndexOf(':');
            if (at > 0 && Enum.TryParse(part[(at + 1)..], out Season season)) seen[part[..at]] = season;
        }
        return seen;
    }

    /// <summary>Records a visitor the first time. Returns true when it was new.</summary>
    public static bool Record(Dictionary<string, string> notes, string id, Season season)
    {
        if (Read(notes).ContainsKey(id)) return false;
        string add = $"{id}:{season}";
        notes[Note] = notes.TryGetValue(Note, out string? old) && old.Length > 0 ? old + ";" + add : add;
        return true;
    }
}
