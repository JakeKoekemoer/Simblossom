namespace Simblossom.Audio;

/// <summary>The time of year as the music knows it (Audio does not see the game's calendar).</summary>
public enum MusicSeason
{
    Spring = 0,
    Summer = 1,
    Autumn = 2,
    Winter = 3,
}

/// <summary>Which piece belongs to a place and season.</summary>
internal static class Soundtrack
{
    /// <summary>The piece for a place, with the player's tuning already in <paramref name="tuned"/>.</summary>
    public static MusicScore For(MusicProfile tuned, MusicSeason season) => Composer.Compose(tuned);
}
