namespace Simblossom.Contracts;

/// <summary>One number the player can change (Appendix B30): what it is called, where it sits and how far it may go.</summary>
public sealed record TunableNumber(
    string Key, string Group, string Name, double Standard, double Min, double Max, double Step,
    string? Dial = null, bool Inverse = false);

public sealed record TuningDial(string Id, string Name);

/// <summary>
/// What the player has changed: dials as a percentage of standard, and hand-edited values. It belongs to the phone, not to a farm.
/// </summary>
public sealed class TuningProfile
{
    public static readonly IReadOnlyList<int> DialSteps = [25, 50, 75, 100, 125, 150, 200, 300, 400];

    public Dictionary<string, int> Dials { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, double> Values { get; set; } = new(StringComparer.Ordinal);

    public bool IsStandard => Dials.Count == 0 && Values.Count == 0;

    public int Dial(string id) => Dials.GetValueOrDefault(id, 100);

    public TuningProfile Copy() => new()
    {
        Dials = new(Dials, StringComparer.Ordinal),
        Values = new(Values, StringComparer.Ordinal),
    };

    /// <summary>The number in play: the hand-edited value (or the standard one) times its dial, kept inside its limits.</summary>
    public double Resolve(TunableNumber n)
    {
        double value = Values.TryGetValue(n.Key, out double own) ? own : n.Standard;
        if (n.Dial is not null && Dial(n.Dial) is var percent && percent != 100)
            value = n.Inverse ? value * 100 / percent : value * percent / 100;
        bool whole = n.Standard == Math.Floor(n.Standard) && n.Step >= 1;
        value = Math.Round(value, whole ? 0 : 2, MidpointRounding.AwayFromZero);
        return Math.Clamp(value, n.Min, n.Max);
    }
}
