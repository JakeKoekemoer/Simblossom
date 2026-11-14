namespace Simblossom.Contracts;

// Pond fishing (SB-9 to SB-15).

/// <summary>Cast a line at the pond: walks to the fishing spot first. Refused with "You need a rod" before the rod is found.</summary>
public sealed record CastLine : ICommand;
