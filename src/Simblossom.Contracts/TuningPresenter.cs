using System.Globalization;
using System.Text;

namespace Simblossom.Contracts;

/// <summary>The words of the Tuning tab and "Every number" (Appendix B30). "Changed" is always said, never only coloured.</summary>
public static class TuningPresenter
{
    public static string Format(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    public static string Detail(TunableNumber number, double value, bool edited, int dialPercent, string? dialName)
    {
        string state = edited || value != number.Standard ? $"changed, standard is {Format(number.Standard)}" : "standard";
        string text = $"{Format(number.Min)} to {Format(number.Max)} · {state}";
        return number.Dial is not null && dialPercent != 100 && dialName is not null ? $"{text} · {dialName} dial {dialPercent}%" : text;
    }

    public static string DialText(int percent) => percent == 100 ? "100% · standard" : $"{percent}% · changed";

    /// <summary>A group's rows; with something typed in the search box, the matching rows of every group.</summary>
    public static IReadOnlyList<TunableNumber> Filter(IReadOnlyList<TunableNumber> numbers, string group, string? search)
    {
        string wanted = search?.Trim() ?? "";
        return numbers.Where(n => wanted.Length == 0 ? n.Group == group : n.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public static string GroupLabel(string group, int changed) => changed == 0 ? group : $"{group} · {changed} changed";

    /// <summary>An automation id from a number's key: letters, digits and single underscores.</summary>
    public static string RowId(string key)
    {
        var id = new StringBuilder();
        foreach (char c in key.Replace(".json:", "_", StringComparison.Ordinal))
        {
            if (char.IsAsciiLetterOrDigit(c)) id.Append(c);
            else if (id.Length > 0 && id[^1] != '_') id.Append('_');
        }
        return id.ToString().TrimEnd('_');
    }
}
