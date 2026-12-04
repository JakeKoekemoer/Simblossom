namespace Simblossom.Domain.Naming;

/// <summary>
/// P20 (owner play-test): the farm name follows the player's name. New farm asks for the name first, and the farm name, and the Suggest button,
/// are built from it ("Rowan's Farm", "Rowan's Patch"…), then the design's fixed names. Pure and the same every time.
/// </summary>
public static class FarmNaming
{
    /// <summary>The farm name field takes at most this many characters.</summary>
    public const int MaxFarmNameLength = 22;

    /// <summary>The player's name when none has been typed (the design's starting farmer).</summary>
    public const string DefaultPlayerName = "Rowan";

    private static readonly string[] Templates = ["{0}'s Farm", "{0}'s Patch", "{0}'s Acre", "Little {0}"];

    private static readonly string[] FixedNames = ["Bramble End", "Willow Patch", "Foxglove Farm", "Little Ashby", "Hollyhock Farm"];

    /// <summary>What Suggest cycles through: the name-based farm names first, then the fixed ones. Every one fits the field.</summary>
    public static IReadOnlyList<string> Suggestions(string? playerName)
    {
        string name = string.IsNullOrWhiteSpace(playerName) ? DefaultPlayerName : playerName.Trim();
        var all = new List<string>(Templates.Length + FixedNames.Length);
        foreach (string template in Templates)
        {
            int room = MaxFarmNameLength - (template.Length - "{0}".Length);
            string fitted = name.Length <= room ? name : name[..Math.Max(1, room)].TrimEnd();
            all.Add(string.Format(template, fitted));
        }
        all.AddRange(FixedNames);
        return all;
    }

    /// <summary>The n-th suggestion, wrapping round (and from the end for a negative n).</summary>
    public static string Nth(string? playerName, int index)
    {
        var all = Suggestions(playerName);
        return all[((index % all.Count) + all.Count) % all.Count];
    }
}
