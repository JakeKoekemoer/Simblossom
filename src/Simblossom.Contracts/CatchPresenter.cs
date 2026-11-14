namespace Simblossom.Contracts;

/// <summary>SB-13: the words of the Catch card and the almanac. Plain functions of numbers, so they can be tested without a screen.</summary>
public static class CatchPresenter
{
    /// <summary>"31 cm — a good size", "4 cm — a tiddler", or "62 cm — the biggest yet!" when it beats the record.</summary>
    public static string LengthWords(int lengthCm, int minCm, int maxCm, bool newRecord, int tiddlerBelowPercent, int goodSizeFromPercent)
    {
        if (newRecord) return $"{lengthCm} cm — the biggest yet!";
        int range = Math.Max(1, maxCm - minCm);
        int percent = Math.Clamp((lengthCm - minCm) * 100 / range, 0, 100);
        string size = percent < tiddlerBelowPercent ? "a tiddler" : percent >= goodSizeFromPercent ? "a good size" : "a fair size";
        return $"{lengthCm} cm — {size}";
    }

    /// <summary>"About 19 coins at the store".</summary>
    public static string PriceWords(int storePrice) => $"About {storePrice} {(storePrice == 1 ? "coin" : "coins")} at the store";

    public static string TierWords(FishTierName tier) => tier switch
    {
        FishTierName.VeryRare => "Very rare",
        _ => tier.ToString(),
    };

    /// <summary>"Autumn and Winter", "Spring, Summer and Autumn", or "Any season" for all four.</summary>
    public static string SeasonWords(IReadOnlyList<string> seasons) => seasons.Count switch
    {
        0 => "",
        4 => "Any season",
        1 => seasons[0],
        _ => string.Join(", ", seasons.Take(seasons.Count - 1)) + " and " + seasons[^1],
    };

    /// <summary>The almanac's hint for a fish not caught yet: when it bites and what weather it likes.</summary>
    public static string Hint(IReadOnlyList<string> seasons, string? weather)
    {
        string when = SeasonWords(seasons);
        string likes = weather switch
        {
            "Rain" => "Likes rain",
            "Sunny" => "Likes sunshine",
            "Cloudy" => "Likes grey skies",
            _ => "",
        };
        return likes.Length == 0 ? when : $"{when} · {likes}";
    }
}
