namespace Simblossom.Contracts;

/// <summary>One row of the Charm sheet: a named line and its signed value.</summary>
public sealed record CharmSheetRow(string Name, string Value);

/// <summary>
/// SB-21: the words on the HUD charm pill and the Charm sheet. Plain code with no screen in it, so the rows can be tested to equal the
/// breakdown exactly. Words first: the label is always spelled out, a percent never stands alone.
/// </summary>
public static class CharmPresenter
{
    /// <summary>"+4", "−4" (a real minus sign) or "0".</summary>
    public static string Signed(int value) => value > 0 ? $"+{value}" : value < 0 ? $"−{-value}" : "0";

    /// <summary>"Untidy −9%", "Lovely +6%", or just "Plain" when prices do not move.</summary>
    public static string PillText(CharmSnapshot charm) => charm.Percent == 0 ? charm.Label : $"{charm.Label} {Signed(charm.Percent)}%";

    public static string Heading(CharmSnapshot charm) => $"Your farm looks {charm.Label}";

    /// <summary>"prices −19%", or "prices unchanged" when they do not move.</summary>
    public static string PricesText(CharmSnapshot charm) => charm.Percent == 0 ? "prices unchanged" : $"prices {Signed(charm.Percent)}%";

    /// <summary>The sheet's breakdown, in the order the engine gives it.</summary>
    public static IReadOnlyList<CharmSheetRow> Rows(CharmSnapshot charm) => charm.Lines.Select(l => new CharmSheetRow(l.Name, Signed(l.Value))).ToList();

    /// <summary>"12 more to Tidy", or a kind word at the top.</summary>
    public static string NextLine(CharmSnapshot charm) =>
        charm.ToNext is { } points && charm.NextLabel is { } next ? $"{points} more to {next}" : "Your farm could not look better.";
}
