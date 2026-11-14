namespace Simblossom.Contracts;

// Pond fishing (SB-9 to SB-15).

/// <summary>Cast a line at the pond: walks to the fishing spot first. Refused with "You need a rod" before the rod is found.</summary>
public sealed record CastLine : ICommand;

/// <summary>The bite: tap in time (Bite phase only).</summary>
public sealed record TapBite : ICommand;

/// <summary>The green button while reeling: held raises the catch zone, released lets it fall.</summary>
public sealed record HoldReel(bool Held) : ICommand;

/// <summary>Reels in quietly (Android back, or a tap on the world) while waiting for a bite. Ignored once a fish is on.</summary>
public sealed record StopFishing : ICommand;

public enum FishingPhase
{
    Idle,
    Casting,
    Waiting,
    Bite,
    Reeling,
}

/// <summary>
/// What the farm screen draws while fishing, read every frame. Bar positions run 0 (bottom) to 1 (top); progress 0 to 1.
/// The reel is presentation only: nothing here changes which fish was caught.
/// </summary>
/// <param name="CastProgress">0 to 1 through the cast.</param>
/// <param name="BiteRemainingMs">How long the bite window has left (Bite phase), else 0.</param>
/// <param name="Holding">Is the button held.</param>
/// <param name="Relaxed">Relaxed never fails: the screen may say so.</param>
public sealed record FishingSnapshot(
    FishingPhase Phase, float CastProgress, int BiteRemainingMs, float MarkerY, float ZoneY, float ZoneHeight, float Progress, bool Holding, bool Relaxed)
{
    public static readonly FishingSnapshot Idle = new(FishingPhase.Idle, 0, 0, 0.5f, 0, 0, 0, false, false);
}

public sealed record CastStarted : IGameEvent;
public sealed record BiteStarted : IGameEvent;
public sealed record ReelStarted : IGameEvent;

/// <summary>A fish is landed. The colour is HSL (hue degrees, saturation and lightness percent).</summary>
public sealed record FishCaught(string SpeciesId, int LengthCm, int Hue, int Saturation, int Lightness, int PatternSeed) : IGameEvent;

/// <summary>Classic only: the fish got away while reeling.</summary>
public sealed record FishSlipped : IGameEvent;

/// <summary>The bite window passed without a tap.</summary>
public sealed record BiteMissed : IGameEvent;

/// <summary>The line was reeled in quietly before a bite.</summary>
public sealed record FishingStopped : IGameEvent;
