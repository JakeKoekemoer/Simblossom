using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>P30.28: the numbers behind the Records tab: a coins line, harvest bars, nice scales, season marks, and the words that say what the chart shows.</summary>
public class RecordsPresenterTests
{
    private static DayPoint Day(int index, int coins, int harvested = 0, string season = "Spring", int dayOfSeason = 1) =>
        new(index, season, dayOfSeason, coins, 0, 0, harvested, 0);

    [Theory]
    [InlineData(0, 10)]
    [InlineData(7, 10)]
    [InlineData(10, 10)]
    [InlineData(11, 20)]
    [InlineData(130, 200)]
    [InlineData(480, 500)]
    [InlineData(501, 1000)]
    [InlineData(2100, 2500)]
    public void NiceMax_RoundsUpToATidyScale(int value, int expected) => Assert.Equal(expected, RecordsPresenter.NiceMax(value));

    [Fact]
    public void TheLine_RunsFromTheFirstDayToTheLast_AtTheRightHeights()
    {
        var points = new[] { Day(0, 100), Day(1, 300), Day(2, 200) };
        var view = RecordsPresenter.Build(points, RecordsWindow.All);

        Assert.Equal(3, view.Coins.Points.Count);
        Assert.Equal(0f, view.Coins.Points[0].X);
        Assert.Equal(1f, view.Coins.Points[^1].X);
        Assert.Equal(300 / (float)view.Coins.YMax, view.Coins.Points[1].Y, 3);
        Assert.Equal(view.Coins.YMax, RecordsPresenter.NiceMax(300));
    }

    [Fact]
    public void YTicks_AreLabelled_ZeroToTheTop()
    {
        var view = RecordsPresenter.Build([Day(0, 80), Day(1, 480)], RecordsWindow.All);
        Assert.Equal(["0", "250", "500"], view.Coins.YTicks);
    }

    [Fact]
    public void TheWindow_KeepsTheLastDays()
    {
        var points = Enumerable.Range(0, 40).Select(i => Day(i, i * 10)).ToArray();
        var view = RecordsPresenter.Build(points, RecordsWindow.Last14);
        Assert.Equal(14, view.Coins.Points.Count);
        Assert.Equal(26, view.FirstDay);
        Assert.Equal(39, view.LastDay);
    }

    [Fact]
    public void TheSeasonWindow_StartsAtTheFirstDayOfTheLatestSeason()
    {
        var points = new[]
        {
            Day(26, 5, season: "Spring", dayOfSeason: 27), Day(27, 5, season: "Spring", dayOfSeason: 28),
            Day(28, 5, season: "Summer", dayOfSeason: 1), Day(29, 5, season: "Summer", dayOfSeason: 2),
        };
        var view = RecordsPresenter.Build(points, RecordsWindow.Season);
        Assert.Equal(2, view.Coins.Points.Count);
        Assert.Equal(28, view.FirstDay);
    }

    [Fact]
    public void HarvestBars_AreFractionsOfTheTopOfTheScale_AndCarryTheirNumbers()
    {
        var view = RecordsPresenter.Build([Day(0, 0, 4), Day(1, 0, 0), Day(2, 0, 9)], RecordsWindow.All);
        Assert.Equal(3, view.Harvest.Bars.Count);
        Assert.Equal(10, view.Harvest.YMax);
        Assert.Equal(0.4f, view.Harvest.Bars[0].Height, 3);
        Assert.Equal(0f, view.Harvest.Bars[1].Height);
        Assert.Equal(9, view.Harvest.Bars[2].Value);
    }

    [Fact]
    public void SeasonMarks_SitWhereASeasonBegins_WithItsName()
    {
        var points = new[]
        {
            Day(27, 1, season: "Spring", dayOfSeason: 28), Day(28, 1, season: "Summer", dayOfSeason: 1), Day(29, 1, season: "Summer", dayOfSeason: 2),
        };
        var view = RecordsPresenter.Build(points, RecordsWindow.All);
        var mark = Assert.Single(view.SeasonMarks);
        Assert.Equal("Summer", mark.Label);
        Assert.Equal(0.5f, mark.X, 3);
    }

    [Fact]
    public void TheWords_SayWhatTheChartsShow()
    {
        var view = RecordsPresenter.Build([Day(0, 100, 2), Day(1, 350, 3)], RecordsWindow.All);
        Assert.Contains("100", view.Coins.Description);
        Assert.Contains("350", view.Coins.Description);
        Assert.Contains("5", view.Harvest.Description);   // 2 + 3 picked over the window
    }

    [Fact]
    public void NoDays_GiveEmptyCharts_AndAMessage()
    {
        var view = RecordsPresenter.Build([], RecordsWindow.All);
        Assert.True(view.IsEmpty);
        Assert.Empty(view.Coins.Points);
        Assert.Contains("sleep", view.EmptyMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OneDay_IsStillADrawableLine()
    {
        var view = RecordsPresenter.Build([Day(5, 120)], RecordsWindow.All);
        Assert.Single(view.Coins.Points);
        Assert.Equal(0.5f, view.Coins.Points[0].X);
    }
}

public class RecordsLabelsTests
{
    [Fact]
    public void TheEnds_AreNamedByDate()
    {
        var view = RecordsPresenter.Build(
        [
            new DayPoint(3, "Spring", 4, 10, 0, 0, 0, 0), new DayPoint(4, "Spring", 5, 10, 0, 0, 0, 0), new DayPoint(5, "Spring", 6, 10, 0, 0, 0, 0),
        ], RecordsWindow.All);
        Assert.Equal("Spring 4", view.StartLabel);
        Assert.Equal("Spring 6", view.EndLabel);
    }
}
