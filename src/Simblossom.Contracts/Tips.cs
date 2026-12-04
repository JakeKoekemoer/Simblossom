namespace Simblossom.Contracts;

/// <summary>A tutorial card was read (or dismissed). It will not be offered again on this farm.</summary>
public sealed record SeeTip(string Id) : ICommand;

/// <summary>The tutorial card to show now.</summary>
public sealed record TipInfo(string Id, string Group, string Title, string Text);

/// <summary>One topic of the How to play guide; <see cref="Seen"/> is true once its card has been read on this farm.</summary>
public sealed record GuideTopic(string Id, string Group, string Title, string Text, bool Seen);
