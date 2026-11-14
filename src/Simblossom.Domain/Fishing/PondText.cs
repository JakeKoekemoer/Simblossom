using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Fishing;

/// <summary>How the pond looks today, in the words of its card (SB-9).</summary>
public enum PondMood
{
    Still,
    Rain,
    Stirring,
}

public static class PondText
{
    /// <summary>"Stirring" when a rare-or-better fish has its weather today, otherwise rain or still.</summary>
    public static PondMood Mood(bool rareStirring, WeatherKind weather) =>
        rareStirring ? PondMood.Stirring : weather == WeatherKind.Rain ? PondMood.Rain : PondMood.Still;

    public static string Words(PondMood mood) => mood switch
    {
        PondMood.Stirring => "Something is moving under the surface",
        PondMood.Rain => "Rain patters on the pond",
        _ => "Still water",
    };
}
