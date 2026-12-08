using Simblossom.Audio.Music;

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
    public static MusicScore For(MusicProfile tuned, MusicSeason season) => Tuned(Written(tuned.Place, season), tuned);

    private static MusicScore Written(MusicPlace place, MusicSeason season) => place switch
    {
        MusicPlace.Village => VillageWaltz.Write(),
        MusicPlace.Market => MarketJig.Write(),
        MusicPlace.Evening => EveningLullaby.Write(),
        MusicPlace.IntroCity => CityCommute.Write(),
        MusicPlace.Finale => Finale.Write(),
        _ => season switch
        {
            MusicSeason.Summer => FarmSummer.Write(),
            MusicSeason.Autumn => FarmAutumn.Write(),
            MusicSeason.Winter => FarmWinter.Write(),
            _ => FarmSpring.Write(),
        },
    };

    /// <summary>
    /// The player's changes (B30) to a written piece: how much faster or higher than the place's standard, and how much echo.
    /// </summary>
    private static MusicScore Tuned(MusicScore written, MusicProfile tuned)
    {
        var standard = MusicProfiles.For(tuned.Place);
        float speed = tuned.TempoBpm / (float)standard.TempoBpm;
        int semitones = tuned.RootMidi - standard.RootMidi;
        float echo = standard.ReverbWet > 0f ? tuned.ReverbWet / standard.ReverbWet : 1f;
        if (speed == 1f && semitones == 0 && echo == 1f) return written;

        return new MusicScore
        {
            Id = written.Id,
            Title = written.Title,
            Place = written.Place,
            TempoBpm = (int)MathF.Round(written.TempoBpm * speed),
            BeatsPerBar = written.BeatsPerBar,
            Bars = written.Bars,
            PhraseBars = written.PhraseBars,
            Events = written.Events.Select(e => written.Channels[e.Patch].Channel == 9
                ? e
                : e with { Midi = (byte)Math.Clamp(e.Midi + semitones, 0, 127) }).ToArray(),
            Patches = written.Patches,
            Channels = written.Channels.Select(c => c with { Reverb = (byte)Math.Clamp((int)MathF.Round(c.Reverb * echo), 0, 127) }).ToArray(),
            Controls = written.Controls,
            RootMidi = written.RootMidi + semitones,
            Scale = written.Scale,
            ReverbRoom = written.ReverbRoom,
            ReverbWet = written.ReverbWet * echo,
        };
    }
}
