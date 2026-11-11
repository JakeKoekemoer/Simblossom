namespace Simblossom.Domain.Calendar;

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

public enum Weekday
{
    Sunday,
    Monday,
    Tuesday,
    Wednesday,
    Thursday,
    Friday,
    Saturday,
}

/// <summary>
/// A day in the game's calendar (Appendix B2): four 28-day seasons a year, every season starting on a Sunday.
/// The simulation never reads a real clock; the date only moves when the player sleeps.
/// </summary>
public readonly record struct GameDate
{
    public const int DaysPerSeason = 28;
    public const int SeasonsPerYear = 4;
    public const int DaysPerYear = DaysPerSeason * SeasonsPerYear;

    public static readonly GameDate Start = new(1, Season.Spring, 1);

    public GameDate(int year, Season season, int day)
    {
        if (year < 1) throw new ArgumentOutOfRangeException(nameof(year), "Years start at 1.");
        if (day < 1 || day > DaysPerSeason) throw new ArgumentOutOfRangeException(nameof(day), $"A season has days 1 to {DaysPerSeason}.");
        if (!Enum.IsDefined(season)) throw new ArgumentOutOfRangeException(nameof(season));
        Year = year;
        Season = season;
        Day = day;
    }

    public int Year { get; }

    public Season Season { get; }

    public int Day { get; }

    public Weekday Weekday => (Weekday)((Day - 1) % 7);

    /// <summary>Days since the start of the game (the first day is 0).</summary>
    public int DayIndex => (Year - 1) * DaysPerYear + (int)Season * DaysPerSeason + (Day - 1);

    /// <summary>The store buys produce Monday to Friday.</summary>
    public bool IsStoreBuyingDay => Weekday is not (Weekday.Saturday or Weekday.Sunday);

    /// <summary>The market opens on Saturday and Sunday.</summary>
    public bool IsMarketDay => Weekday is Weekday.Saturday or Weekday.Sunday;

    public bool IsFirstDayOfSeason => Day == 1;

    public static GameDate FromDayIndex(int index)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        int year = index / DaysPerYear + 1;
        int inYear = index % DaysPerYear;
        return new GameDate(year, (Season)(inYear / DaysPerSeason), inYear % DaysPerSeason + 1);
    }

    public GameDate Next() => AddDays(1);

    public GameDate AddDays(int days) => FromDayIndex(DayIndex + days);

    /// <summary>"Thursday, Spring 12, Year 1".</summary>
    public string ToLongText() => $"{Weekday}, {Season} {Day}, Year {Year}";

    /// <summary>"Spring 12".</summary>
    public string ToShortText() => $"{Season} {Day}";

    public override string ToString() => ToLongText();
}
