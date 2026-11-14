namespace Simblossom.Contracts;

/// <summary>One visitor in the Journal's Visitors page. Until it is met only the outline shows: no name, no text.</summary>
public sealed record VisitorSlot(string Id, string Name, bool Met, string FirstSeen, string Text, string ArtKey, string Hint);

public sealed record VisitorAlmanacSnapshot(IReadOnlyList<VisitorSlot> Slots, int MetCount, int Total, string Summary);
