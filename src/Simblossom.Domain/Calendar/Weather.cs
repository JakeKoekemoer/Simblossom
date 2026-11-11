using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Calendar;

public enum WeatherKind
{
    Sunny,
    Cloudy,
    Rain,
}

/// <summary>One day's weather. Hot days only happen when it is sunny.</summary>
public readonly record struct DayWeather(WeatherKind Kind, bool Hot)
{
    public string ToWords() => Kind switch
    {
        WeatherKind.Sunny => Hot ? "Hot and sunny" : "Sunny",
        WeatherKind.Cloudy => "Cloudy",
        _ => "Rain",
    };
}

/// <summary>Chances in percent for one season; HotShare is the share of sunny days that are hot.</summary>
public sealed record SeasonWeather(int Sunny, int Cloudy, int Rain, int HotShare);

/// <summary>The weather table of Appendix B4 (content/weather.json).</summary>
public sealed record WeatherTable(IReadOnlyDictionary<Season, SeasonWeather> Seasons, int FirstRainNotBeforeDay);

public static class WeatherService
{
    /// <summary>Draws the weather for a date from the "weather" stream.</summary>
    public static DayWeather Roll(GameDate date, WeatherTable table, Pcg32 rng)
    {
        // Forced: the very first day is sunny.
        if (date == GameDate.Start) return new DayWeather(WeatherKind.Sunny, false);

        var chances = table.Seasons[date.Season];
        int roll = rng.NextInt(100);
        WeatherKind kind =
            roll < chances.Sunny ? WeatherKind.Sunny :
            roll < chances.Sunny + chances.Cloudy ? WeatherKind.Cloudy :
            WeatherKind.Rain;

        // Forced: the first rain of the game cannot come before the given day of the first spring.
        if (kind == WeatherKind.Rain && date.Year == 1 && date.Season == Season.Spring && date.Day < table.FirstRainNotBeforeDay)
            kind = WeatherKind.Cloudy;

        bool hot = kind == WeatherKind.Sunny && chances.HotShare > 0 && rng.Chance(chances.HotShare);
        return new DayWeather(kind, hot);
    }
}

/// <summary>Today's weather and the next seven days, always known (the Calendar screen shows them).</summary>
public sealed class Forecast
{
    /// <summary>Today plus seven days ahead.</summary>
    public const int Length = 8;

    private readonly List<DayWeather> _days;

    private Forecast(GameDate firstDate, List<DayWeather> days)
    {
        FirstDate = firstDate;
        _days = days;
    }

    /// <summary>The date of the first entry (today).</summary>
    public GameDate FirstDate { get; private set; }

    public IReadOnlyList<DayWeather> Days => _days;

    public DayWeather Today => _days[0];

    public static Forecast Create(GameDate today, WeatherTable table, Pcg32 rng)
    {
        var days = new List<DayWeather>(Length);
        for (int i = 0; i < Length; i++) days.Add(WeatherService.Roll(today.AddDays(i), table, rng));
        return new Forecast(today, days);
    }

    public static Forecast Restore(GameDate firstDate, IEnumerable<DayWeather> days) => new(firstDate, days.ToList());

    /// <summary>The weather for a date, or null when it is outside the forecast.</summary>
    public DayWeather? For(GameDate date)
    {
        int offset = date.DayIndex - FirstDate.DayIndex;
        return offset >= 0 && offset < _days.Count ? _days[offset] : null;
    }

    /// <summary>A new day begins: today's entry is dropped and one more day is drawn at the far end.</summary>
    public void Advance(WeatherTable table, Pcg32 rng)
    {
        _days.RemoveAt(0);
        FirstDate = FirstDate.Next();
        while (_days.Count < Length) _days.Add(WeatherService.Roll(FirstDate.AddDays(_days.Count), table, rng));
    }
}
