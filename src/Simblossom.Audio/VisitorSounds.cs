namespace Simblossom.Audio;

/// <summary>What each small visitor sounds like and when (SB-30). The butterfly is silent.</summary>
public static class VisitorSounds
{
    public enum Moment { Arrived, Reacted, Left }

    /// <summary>The cue for a visitor at a moment, or null for none.</summary>
    public static Sound? For(string visitorId, Moment moment) => (visitorId, moment) switch
    {
        ("robin", _) => Sound.RobinChirp,
        ("cat", Moment.Reacted) => Sound.CatPurr,
        ("hedgehog", Moment.Arrived or Moment.Reacted) => Sound.HedgehogRustle,
        _ => null,
    };
}
