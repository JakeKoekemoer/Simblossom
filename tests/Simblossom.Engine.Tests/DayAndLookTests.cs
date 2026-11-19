using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests;

public class EarningsTests
{
    [Fact]
    public void Selling_CountsTowardsTodaysEarnings_AndSleepingMovesThemToYesterday()
    {
        var farm = new Farm();
        farm.State.Date = new GameDate(1, Season.Spring, 2); // Monday
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 4);
        InventoryService.Add(farm.State.Inventory, "turnip", Quality.Standard, 2);

        farm.Do(new SellStack("lettuce", QualityLevel.Standard));
        farm.Do(new SellStack("turnip", QualityLevel.Standard));
        Assert.Equal(43 + 17, farm.Session.EarnedToday);

        farm.Do(new Sleep());

        Assert.Equal(0, farm.Session.EarnedToday);
        Assert.Equal(60, farm.Session.EarnedYesterday);
    }

    [Fact]
    public void ADayWithNoSales_EarnsNothing()
    {
        var farm = new Farm();

        farm.Do(new Sleep());

        Assert.Equal(0, farm.Session.EarnedYesterday);
    }
}

public class ChangeLookTests
{
    [Fact]
    public void ChangeLook_SetsTheLookAndThePronouns()
    {
        var farm = new Farm();

        var result = farm.Do(new ChangeLook(new LookChoice(3, "man", "curly", 2, "plaid", "denim", "wellies", "flat")));

        Assert.True(result.Ok);
        Assert.Equal(new FarmerLook(3, "man", "curly", 2, "plaid", "denim", "wellies", "flat"), farm.State.Player.Look);
        Assert.Equal("he", farm.State.Player.Pronouns);
    }

    [Theory]
    [InlineData("woman", "she")]
    [InlineData("man", "he")]
    [InlineData("nb", "they")]
    public void Pronouns_FollowTheFarmerChoice(string face, string pronouns)
    {
        var farm = new Farm();

        farm.Do(new ChangeLook(new LookChoice(1, face, "short", 0, "oat", "olive", "boots", null)));

        Assert.Equal(pronouns, farm.State.Player.Pronouns);
    }

    [Fact]
    public void ANewLook_HasTheOriginalColourOnEveryPiece()
    {
        var look = new FarmerLook();

        Assert.Equal((-1, -1, -1, -1, -1), (look.TopColor, look.LegsColor, look.ShoesColor, look.HatColor, look.ItemColor));
    }

    [Fact]
    public void ThePieceColours_AreSet_AndClampedToTheSwatches()
    {
        var farm = new Farm();

        Assert.True(farm.Do(new ChangeLook(new LookChoice(1, "woman", "short", 0, "oat", "olive", "boots", "flat", "can", TopColor: 3, LegsColor: 99, ShoesColor: -7, HatColor: 0, ItemColor: 5))).Ok);

        var look = farm.State.Player.Look;
        Assert.Equal((3, FarmerLook.ColourCount - 1, -1, 0, 5), (look.TopColor, look.LegsColor, look.ShoesColor, look.HatColor, look.ItemColor));
    }

    [Fact]
    public void OutOfRangeChoices_AreClamped_AndAnUnknownFarmerIsRefused()
    {
        var farm = new Farm();

        farm.Do(new ChangeLook(new LookChoice(9, "woman", "bun", -3, "sage", "skirt", "clogs", "knit")));
        Assert.Equal((4, 0), (farm.State.Player.Look.Skin, farm.State.Player.Look.HairColor));

        Assert.False(farm.Do(new ChangeLook(new LookChoice(1, "robot", "short", 0, "oat", "olive", "boots", null))).Ok);
    }
}

public class CalendarSnapshotTests
{
    private static CalendarSnapshot On(int day, Season season = Season.Spring)
    {
        var farm = new Farm();
        for (int i = 1; i < day; i++) farm.Do(new Sleep());
        if (season != Season.Spring) farm.State.Date = new GameDate(1, season, day);
        return farm.Session.BuildCalendar();
    }

    [Fact]
    public void TheWeek_RunsMondayToSunday_AndDayTwelveIsAThursdayInWeekTwo()
    {
        var calendar = On(12);

        Assert.Equal("Spring · week 2", calendar.Title);
        Assert.Equal(["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"], calendar.Days.Select(d => d.Weekday));
        Assert.Equal([9, 10, 11, 12, 13, 14, 15], calendar.Days.Select(d => d.Day));
        Assert.Equal(3, calendar.TodayIndex);
        Assert.True(calendar.Days[3].IsToday);
        Assert.Equal("Today", calendar.Days[3].Tag);
    }

    [Fact]
    public void PastDays_AreMarked_AndHaveNoAction()
    {
        var calendar = On(12);

        Assert.Equal([true, true, true, false, false, false, false], calendar.Days.Select(d => d.IsPast));
        Assert.All(calendar.Days.Take(3), d => Assert.Null(d.ActionLabel));
    }

    [Fact]
    public void DayActions_FollowTheWeekday()
    {
        var calendar = On(12);

        Assert.Equal(("Back to the farm", "farm"), (calendar.Days[3].ActionLabel, calendar.Days[3].ActionScreen));
        Assert.Equal("workshop", calendar.Days[4].ActionScreen);     // Friday
        Assert.Equal("marketstall", calendar.Days[5].ActionScreen);  // Saturday
        Assert.Equal("journal:neighbours", calendar.Days[6].ActionScreen); // Sunday
    }

    [Fact]
    public void Tags_ShowStoreMarketOrRain()
    {
        var calendar = On(12);

        foreach (var day in calendar.Days.Where(d => !d.IsToday))
        {
            if (day.WeatherWords == "Rain" && !day.IsPast) Assert.Equal("Rain", day.Tag);
            else if (day.Weekday is "Sat" or "Sun") Assert.Contains(day.Tag, new[] { "Market", "Rain" });
            else Assert.Contains(day.Tag, new[] { "Store", "Rain" });
        }
    }

    [Fact]
    public void TheForecast_CoversEveryDayFromTodayToSunday()
    {
        var calendar = On(9); // a Monday: the whole week lies ahead

        Assert.All(calendar.Days, d => Assert.NotNull(d.WeatherWords));
        Assert.All(calendar.Days, d => Assert.StartsWith("ui/icons/", d.WeatherIcon));
    }

    [Fact]
    public void TheFirstDay_ASunday_ClosesAWeekThatStartedBeforeTheFarm()
    {
        var calendar = On(1);

        Assert.Equal(6, calendar.TodayIndex);
        Assert.Equal(1, calendar.Days[6].Day);
        Assert.All(calendar.Days.Take(6), d => Assert.True(d.IsPast));
        Assert.Equal("Spring · week 1", calendar.Title);
    }

    [Fact]
    public void TodaysDetail_SaysWhatToDo_InWords()
    {
        var calendar = On(12);
        var today = calendar.Days[calendar.TodayIndex];

        Assert.StartsWith("Today · Thursday 12 · ", today.DetailTitle);
        Assert.Contains("The store buys produce on weekdays.", today.DetailText);
    }

    [Fact]
    public void TheSubtitle_SaysWhenTheNextSeasonStarts()
    {
        Assert.Equal("Day 12 of 28 · summer starts after Day 28", On(12).Subtitle);
    }
}
