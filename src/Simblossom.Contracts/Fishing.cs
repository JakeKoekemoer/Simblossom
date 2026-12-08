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

// SB-11: fish as items. An index is a position in the snapshot's fish list.

/// <summary>Keeps the fish just landed in the satchel (refused with the reason, and the fish swims off, when the satchel is full).</summary>
public sealed record KeepCatch : ICommand;

/// <summary>Lets the fish just landed go.</summary>
public sealed record ReleaseCatch : ICommand;

/// <summary>The game is being left: a fish still waiting on the Catch card is kept. Does nothing else.</summary>
public sealed record SettleCatch : ICommand;

/// <summary>Sells one fish from the satchel at the store counter (weekdays).</summary>
public sealed record SellFish(int Index) : ICommand;

/// <summary>Satchel to shed, or shed to satchel.</summary>
public sealed record MoveFish(int Index) : ICommand;

/// <summary>Puts a fish on the market stall (one space) and takes it off again.</summary>
public sealed record StallPutFish(int Index) : ICommand;
public sealed record StallTakeFish(int Index) : ICommand;

public enum FishWhere
{
    Satchel,
    Storage,
    Stall,
}

/// <summary>A fish the player owns, for slots, the store counter and the stall: species, length, colour (HSL), pattern, and what it fetches.</summary>
public sealed record FishRow(
    int Index, string SpeciesId, string Name, int LengthCm, int Hue, int Saturation, int Lightness, int PatternSeed, FishWhere Where,
    int StorePrice, int MarketPrice, string Words, bool FixedColours, string Shape, string ArtKey = "");

public sealed record FishKept(string SpeciesId, int LengthCm) : IGameEvent;
public sealed record FishReleased(string SpeciesId, bool SatchelWasFull) : IGameEvent;

// SB-13: the Catch card and the Pond almanac.

public enum FishTierName
{
    Common,
    Uncommon,
    Rare,
    VeryRare,
    Legendary,
}

/// <summary>What the Catch card shows for the fish just landed: it is tinted at 2x, named, measured in words and priced in words.</summary>
public sealed record CatchCardSnapshot(FishRow Fish, FishTierName Tier, string TierWords, string LengthWords, string PriceWords, bool NewRecord, string? SpecialLine);

/// <summary>One of the fourteen slots of the Pond almanac.</summary>
/// <param name="Caught">Kept at least once: the best catch is shown tinted. Otherwise a "?" with the hint.</param>
/// <param name="Resting">The Legendary only: this season's is already taken ("seen, not biting").</param>
public sealed record AlmanacSlot(
    string SpeciesId, string Name, FishTierName Tier, bool Seen, bool Caught, int TimesCaught, int BestLengthCm,
    int Hue, int Saturation, int Lightness, int PatternSeed, bool FixedColours, string Shape, string ArtKey, string Note, string Hint, bool Resting);

public sealed record AlmanacSnapshot(IReadOnlyList<AlmanacSlot> Slots, int CaughtCount, int Total, string Summary);
