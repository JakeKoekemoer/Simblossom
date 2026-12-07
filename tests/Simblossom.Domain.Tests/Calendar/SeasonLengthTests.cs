using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Tests.Calendar;

/// <summary>The season length is a number the player may change (B30), so these tests change it and must run on their own.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SeasonLengthCollection
{
    public const string Name = "season length";
}

[Collection(SeasonLengthCollection.Name)]
public class SeasonLengthTests : IDisposable
{
    public void Dispose() => GameDate.SetSeasonLength(GameDate.StandardDaysPerSeason);

    [Theory]
    [InlineData(14, 14)]
    [InlineData(20, 21)]
    [InlineData(1, 14)]
    [InlineData(90, 56)]
    public void ASeason_IsWholeWeeks_FromTwoToEight(int asked, int got)
    {
        GameDate.SetSeasonLength(asked);

        Assert.Equal(got, GameDate.DaysPerSeason);
        Assert.Equal(got * 4, GameDate.DaysPerYear);
    }

    [Fact]
    public void TheSeasonTurns_AfterItsLastDay()
    {
        GameDate.SetSeasonLength(14);

        Assert.Equal(new GameDate(1, Season.Summer, 1), new GameDate(1, Season.Spring, 14).Next());
        Assert.Equal(new GameDate(2, Season.Spring, 1), new GameDate(1, Season.Winter, 14).Next());
        Assert.Equal(Weekday.Sunday, new GameDate(1, Season.Spring, 14).Next().Weekday);
    }

    [Fact]
    public void ADayPastTheNewLength_GoesToTheNextSeason_AtTheNextSleep()
    {
        var late = new GameDate(1, Season.Spring, 20);
        GameDate.SetSeasonLength(14);

        Assert.Equal(new GameDate(1, Season.Summer, 1), late.Next());
        Assert.Equal(new GameDate(1, Season.Summer, 3), late.AddDays(3));
        Assert.Equal(1, late.Next().DayIndex - late.DayIndex);
    }

    [Fact]
    public void ASavedDate_MayBePastTodaysEnd_ButNotPastTheLengthItWasSavedWith()
    {
        Assert.Equal(40, GameDate.Saved(1, Season.Spring, 40, longest: 42).Day);
        Assert.Throws<ArgumentOutOfRangeException>(() => GameDate.Saved(1, Season.Spring, 40, longest: 28));
    }

    [Fact]
    public void ABirthdayPastTheEnd_FallsOnTheLastDay()
    {
        var resident = TestContent.Real.Residents.Values.First(r => r.BirthdayDay > 14);
        GameDate.SetSeasonLength(14);

        Assert.True(FriendshipService.IsBirthday(resident, new GameDate(1, resident.BirthdaySeason, 14)));
    }
}
