namespace Simblossom.Contracts;

/// <summary>One named line of the charm breakdown (Clutter, Overgrown plots, Buildings, Fences, Decorations, Flowers, Special).</summary>
public sealed record CharmLineSnapshot(string Name, int Value);

/// <summary>The farm's charm as the screens need it: score, label in words, the price change in whole percent and the breakdown.</summary>
public sealed record CharmSnapshot(
    int Score,
    string Label,
    int LabelIndex,
    int Percent,
    IReadOnlyList<CharmLineSnapshot> Lines,
    int? ToNext,
    string? NextLabel)
{
    public static readonly CharmSnapshot None = new(0, "Plain", 2, 0, [], null, null);

    // Two snapshots of the same farm are equal even though each builds its own list of lines.
    public bool Equals(CharmSnapshot? other) =>
        other is not null && Score == other.Score && Label == other.Label && LabelIndex == other.LabelIndex && Percent == other.Percent
        && ToNext == other.ToNext && NextLabel == other.NextLabel && Lines.SequenceEqual(other.Lines);

    public override int GetHashCode() => HashCode.Combine(Score, Label, Percent, ToNext, Lines.Count);
}

/// <summary>The charm label changed ("Neglected" to "Untidy"). <see cref="Improved"/> is false when the farm got worse.</summary>
public sealed record CharmChanged(string OldLabel, string NewLabel, bool Improved) : IGameEvent;
