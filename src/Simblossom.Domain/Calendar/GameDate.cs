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
/// A day in the game's calendar (Appendix B2): four seasons a year, every season starting on a Sunday. A season is 28 days unless
/// the player has changed it (B30), always whole weeks.
/// The simulation never reads a real clock; the date only moves when the player sleeps.
/// </summary>
public readonly record struct GameDate
{
    public const int StandardDaysPerSeason = 28, MinDaysPerSeason = 14, MaxDaysPerSeason = 56;
    public const int SeasonsPerYear = 4;

    /// <summary>How long a season is now. Set once when the content (and the player's tuning) is loaded.</summary>
    public static int DaysPerSeason { get; private set; } = StandardDaysPerSeason;

    public static int DaysPerYear => DaysPerSeason * SeasonsPerYear;

    /// <summary>Whole weeks, two to eight of them; anything else is rounded and kept inside.</summary>
    public static void SetSeasonLength(int days) =>
        DaysPerSeason = Math.Clamp((days + 3) / 7 * 7, MinDaysPerSeason, MaxDaysPerSeason);

    public static readonly GameDate Start = new(1, Season.Spring, 1);

    public GameDate(int year, Season season, int day)
        : this(year, season, day, DaysPerSeason)
    {
    }

    /// <summary>
    /// A date from a save written while seasons were longer than they are now (B30): the day may be past today's end, but never past
    /// <paramref name="longest"/>, the length the save records.
    /// </summary>
    public static GameDate Saved(int year, Season season, int day, int longest) =>
        new(year, season, day, Math.Clamp(longest, DaysPerSeason, MaxDaysPerSeason));

    private GameDate(int year, Season season, int day, int longest)
    {
        if (year < 1) throw new ArgumentOutOfRangeException(nameof(year), "Years start at 1.");
        if (day < 1 || day > longest) throw new ArgumentOutOfRangeException(nameof(day), $"A season has days 1 to {longest}.");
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
    /// <remarks>A day past the end (the season was shortened under it) counts as the last day, so the next one follows it.</remarks>
    public int DayIndex => (Year - 1) * DaysPerYear + (int)Season * DaysPerSeason + (Math.Min(Day, DaysPerSeason) - 1);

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

    public GameDate AddDays(int days) => days == 0 ? this : FromDayIndex(DayIndex + days);

    /// <summary>"Thursday, Spring 12, Year 1".</summary>
    public string ToLongText() => $"{Weekday}, {Season} {Day}, Year {Year}";

    /// <summary>"Spring 12".</summary>
    public string ToShortText() => $"{Season} {Day}";

    public override string ToString() => ToLongText();
}
