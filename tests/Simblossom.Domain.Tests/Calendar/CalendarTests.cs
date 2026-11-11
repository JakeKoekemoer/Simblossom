using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Calendar;

public class GameDateTests
{
    [Fact]
    public void TheGameStarts_Year1SpringDay1_OnASunday()
    {
        Assert.Equal(new GameDate(1, Season.Spring, 1), GameDate.Start);
        Assert.Equal(Weekday.Sunday, GameDate.Start.Weekday);
    }

    [Theory]
    [InlineData(1, Weekday.Sunday)]
    [InlineData(2, Weekday.Monday)]
    [InlineData(7, Weekday.Saturday)]
    [InlineData(8, Weekday.Sunday)]
    [InlineData(12, Weekday.Thursday)] // the design's calendar shows Day 12 as a Thursday
    [InlineData(15, Weekday.Sunday)]
    [InlineData(22, Weekday.Sunday)]
    [InlineData(28, Weekday.Saturday)]
    public void Weekday_FollowsTheDayOfTheSeason(int day, Weekday expected)
    {
        Assert.Equal(expected, new GameDate(1, Season.Spring, day).Weekday);
        Assert.Equal(expected, new GameDate(3, Season.Winter, day).Weekday); // every season starts on a Sunday
    }

    [Fact]
    public void Next_MovesThroughTheSeasonsAndYears()
    {
        Assert.Equal(new GameDate(1, Season.Spring, 2), GameDate.Start.Next());
        Assert.Equal(new GameDate(1, Season.Summer, 1), new GameDate(1, Season.Spring, 28).Next());
        Assert.Equal(new GameDate(1, Season.Autumn, 1), new GameDate(1, Season.Summer, 28).Next());
        Assert.Equal(new GameDate(1, Season.Winter, 1), new GameDate(1, Season.Autumn, 28).Next());
        Assert.Equal(new GameDate(2, Season.Spring, 1), new GameDate(1, Season.Winter, 28).Next());
    }

    [Fact]
    public void AddDays_AndDayIndex_AgreeWithNext()
    {
        var date = GameDate.Start;
        for (int i = 0; i < 300; i++)
        {
            Assert.Equal(i, date.DayIndex);
            Assert.Equal(date, GameDate.Start.AddDays(i));
            Assert.Equal(date, GameDate.FromDayIndex(i));
            date = date.Next();
        }
    }

    [Fact]
    public void AYearIs112Days()
    {
        Assert.Equal(new GameDate(2, Season.Spring, 1), GameDate.Start.AddDays(112));
    }

    [Theory]
    [InlineData(1, false)] // Sunday
    [InlineData(2, true)]
    [InlineData(6, true)]  // Friday
    [InlineData(7, false)] // Saturday
    public void TheStoreBuysProduce_MondayToFriday(int day, bool expected)
    {
        Assert.Equal(expected, new GameDate(1, Season.Spring, day).IsStoreBuyingDay);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(7, true)]
    [InlineData(12, false)]
    public void TheMarketOpens_SaturdayAndSunday(int day, bool expected)
    {
        Assert.Equal(expected, new GameDate(1, Season.Spring, day).IsMarketDay);
    }

    [Fact]
    public void FirstDayOfSeason_IsDayOne()
    {
        Assert.True(new GameDate(1, Season.Summer, 1).IsFirstDayOfSeason);
        Assert.False(new GameDate(1, Season.Summer, 2).IsFirstDayOfSeason);
    }

    [Fact]
    public void InvalidDays_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(1, Season.Spring, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(1, Season.Spring, 29));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(0, Season.Spring, 1));
    }

    [Fact]
    public void Text_IsWords()
    {
        Assert.Equal("Thursday, Spring 12, Year 1", new GameDate(1, Season.Spring, 12).ToLongText());
        Assert.Equal("Spring 12", new GameDate(1, Season.Spring, 12).ToShortText());
    }
}

public class WeatherTests
{
    private static readonly WeatherTable Table = TestWeather.Table;

    [Fact]
    public void SpringDayOne_IsAlwaysSunny()
    {
        for (ulong seed = 0; seed < 50; seed++)
        {
            var weather = WeatherService.Roll(GameDate.Start, Table, Pcg32.Seeded(seed, 1));
            Assert.Equal(new DayWeather(WeatherKind.Sunny, false), weather);
        }
    }

    [Fact]
    public void TheFirstRain_CannotComeBeforeDayThree()
    {
        for (ulong seed = 0; seed < 300; seed++)
        {
            var rng = Pcg32.Seeded(seed, 1);
            Assert.NotEqual(WeatherKind.Rain, WeatherService.Roll(new GameDate(1, Season.Spring, 2), Table, rng).Kind);
        }
    }

    [Fact]
    public void RainOnDayTwo_IsAllowed_InLaterYears()
    {
        bool rained = false;
        for (ulong seed = 0; seed < 300 && !rained; seed++)
            rained = WeatherService.Roll(new GameDate(2, Season.Spring, 2), Table, Pcg32.Seeded(seed, 1)).Kind == WeatherKind.Rain;

        Assert.True(rained);
    }

    [Theory]
    [InlineData(Season.Spring, 50, 25, 25)]
    [InlineData(Season.Summer, 60, 25, 15)]
    [InlineData(Season.Autumn, 40, 30, 30)]
    [InlineData(Season.Winter, 45, 35, 20)]
    public void Distribution_FollowsTheSeasonTable(Season season, int sunny, int cloudy, int rain)
    {
        var rng = Pcg32.Seeded(2026, 11);
        var counts = new Dictionary<WeatherKind, int> { [WeatherKind.Sunny] = 0, [WeatherKind.Cloudy] = 0, [WeatherKind.Rain] = 0 };
        const int n = 20_000;

        for (int i = 0; i < n; i++) counts[WeatherService.Roll(new GameDate(2, season, 10), Table, rng).Kind]++;

        Assert.InRange(counts[WeatherKind.Sunny] * 100.0 / n, sunny - 1.5, sunny + 1.5);
        Assert.InRange(counts[WeatherKind.Cloudy] * 100.0 / n, cloudy - 1.5, cloudy + 1.5);
        Assert.InRange(counts[WeatherKind.Rain] * 100.0 / n, rain - 1.5, rain + 1.5);
    }

    [Fact]
    public void HotDays_OnlyInSummer_AndOnlyWhenSunny_AboutAThirdOfSunnyDays()
    {
        var rng = Pcg32.Seeded(9, 9);
        int sunny = 0, hot = 0;
        for (int i = 0; i < 20_000; i++)
        {
            var w = WeatherService.Roll(new GameDate(2, Season.Summer, 10), Table, rng);
            if (w.Hot) Assert.Equal(WeatherKind.Sunny, w.Kind);
            if (w.Kind == WeatherKind.Sunny) sunny++;
            if (w.Hot) hot++;
        }
        Assert.InRange(hot * 100.0 / sunny, 33, 37);

        foreach (var season in new[] { Season.Spring, Season.Autumn, Season.Winter })
            for (int i = 0; i < 2000; i++)
                Assert.False(WeatherService.Roll(new GameDate(2, season, 10), Table, rng).Hot);
    }

    [Fact]
    public void Forecast_CoversTodayAndTheNextSevenDays()
    {
        var forecast = Forecast.Create(GameDate.Start, Table, Pcg32.Seeded(1, 1));

        Assert.Equal(8, forecast.Days.Count);
        Assert.Equal(GameDate.Start, forecast.FirstDate);
        Assert.Equal(WeatherKind.Sunny, forecast.Today.Kind);
        Assert.Equal(forecast.Days[3], forecast.For(GameDate.Start.AddDays(3)));
        Assert.Null(forecast.For(GameDate.Start.AddDays(8)));
    }

    [Fact]
    public void Forecast_Advance_DropsTodayAndAddsOneNewDay()
    {
        var rng = Pcg32.Seeded(4, 2);
        var forecast = Forecast.Create(GameDate.Start, Table, rng);
        var before = forecast.Days.ToArray();

        forecast.Advance(Table, rng);

        Assert.Equal(GameDate.Start.Next(), forecast.FirstDate);
        Assert.Equal(8, forecast.Days.Count);
        Assert.Equal(before.Skip(1), forecast.Days.Take(7)); // what was forecast is what arrives
    }

    [Fact]
    public void Forecast_IsDeterministic_ForTheSameSeed()
    {
        var a = Forecast.Create(GameDate.Start, Table, Pcg32.Seeded(77, 5));
        var b = Forecast.Create(GameDate.Start, Table, Pcg32.Seeded(77, 5));

        Assert.Equal(a.Days, b.Days);
    }

    [Fact]
    public void Forecast_CanBeRestoredFromASave()
    {
        var rng = Pcg32.Seeded(4, 2);
        var forecast = Forecast.Create(GameDate.Start, Table, rng);
        forecast.Advance(Table, rng);

        var restored = Forecast.Restore(forecast.FirstDate, forecast.Days);

        Assert.Equal(forecast.Days, restored.Days);
        Assert.Equal(forecast.FirstDate, restored.FirstDate);
    }

    [Fact]
    public void WeatherWords_AreNeverJustAColour()
    {
        Assert.Equal("Sunny", new DayWeather(WeatherKind.Sunny, false).ToWords());
        Assert.Equal("Hot and sunny", new DayWeather(WeatherKind.Sunny, true).ToWords());
        Assert.Equal("Cloudy", new DayWeather(WeatherKind.Cloudy, false).ToWords());
        Assert.Equal("Rain", new DayWeather(WeatherKind.Rain, false).ToWords());
    }
}

/// <summary>The weather table of Appendix B4, for tests that don't need the JSON files.</summary>
public static class TestWeather
{
    public static readonly WeatherTable Table = new(
        new Dictionary<Season, SeasonWeather>
        {
            [Season.Spring] = new(50, 25, 25, 0),
            [Season.Summer] = new(60, 25, 15, 35),
            [Season.Autumn] = new(40, 30, 30, 0),
            [Season.Winter] = new(45, 35, 20, 0),
        },
        FirstRainNotBeforeDay: 3);
}
