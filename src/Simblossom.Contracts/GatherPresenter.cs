namespace Simblossom.Contracts;

/// <summary>The words of the gather panel (P30.33). The stock is shown as pips and also said in words.</summary>
public static class GatherPresenter
{
    public static string LeftWords(int left, int perDay) =>
        left <= 0 ? "Nothing left today. It fills up again by morning." : $"{left} of {perDay} left today";

    public static string CostWords(int cost) => cost <= 0 ? "Costs no stamina" : $"Costs {cost} stamina";

    /// <summary>A line for the map tag's screen-reader description.</summary>
    public static string TagDescription(GatherRow row) =>
        row.Open ? $"{row.Name}: {row.ItemName}, {LeftWords(row.Left, row.PerDay)}" : $"{row.Name}: {row.Closed}";

    /// <summary>The pips: how many are lit (left) out of how many there are (per day, capped so they fit).</summary>
    public static (int Lit, int Total) Pips(int left, int perDay)
    {
        int total = Math.Clamp(perDay, 1, 12);
        if (perDay <= total) return (Math.Clamp(left, 0, total), total);
        return (Math.Clamp((int)Math.Ceiling(left * (double)total / perDay), left > 0 ? 1 : 0, total), total);
    }
}
