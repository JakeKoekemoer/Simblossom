namespace Simblossom.Contracts;

/// <summary>
/// SB-20: the words that tell the player why produce sells for more or less. Shown under the Sell lists and, when charm is positive,
/// on the market day results. Words first; a percent is never the only cue.
/// </summary>
public static class CharmPricing
{
    private const int PlainIndex = 2;

    /// <summary>"Prices −9% · your farm looks Untidy. Tidy up to earn more." or "Prices +6% · your farm looks Lovely."; null when the farm is Plain.</summary>
    public static string? Hint(CharmSnapshot charm)
    {
        if (charm.LabelIndex == PlainIndex) return null;
        string percent = charm.Percent < 0 ? $"−{-charm.Percent}%" : $"+{charm.Percent}%";
        return charm.LabelIndex < PlainIndex
            ? $"Prices {percent} · your farm looks {charm.Label}. Tidy up to earn more."
            : $"Prices {percent} · your farm looks {charm.Label}.";
    }

    /// <summary>One line for the market results when the farm's charm is above zero; empty otherwise.</summary>
    public static string MarketFeedback(CharmSnapshot charm) => charm.Score > 0 ? "Shoppers liked the look of your farm." : "";
}
