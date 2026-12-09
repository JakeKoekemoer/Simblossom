using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Records;

namespace Simblossom.Engine.Tests;

/// <summary>P30.27: the report behind the End of day and Morning "View" buttons: sources, crops and statuses, not one total.</summary>
public class DayReportTests
{
    [Fact]
    public void Today_ShowsTheLedgerSoFar_WithSources()
    {
        var farm = new Farm();
        farm.State.Wallet.Earn(60, CoinFlow.Store);
        farm.State.Wallet.Earn(20, CoinFlow.Orders);
        farm.State.Wallet.Spend(30, CoinFlow.Seeds);

        var report = farm.Session.BuildDayReport(DayReportKind.Today);

        Assert.Equal(80, report.Earned);
        Assert.Equal(30, report.Spent);
        Assert.Equal([("Store", 60), ("Orders", 20)], report.EarnedBy.Select(l => (l.Label, l.Amount)).ToArray());
        Assert.Equal([("Seeds", 30)], report.SpentBy.Select(l => (l.Label, l.Amount)).ToArray());
        Assert.True(report.HasRecord);
    }

    [Fact]
    public void Morning_ShowsYesterdaysRecord_NotToday()
    {
        var farm = new Farm();
        farm.State.Date = farm.State.Date.Next();   // Monday
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 2);
        farm.Do(new SellStack("lettuce", QualityLevel.Standard));
        farm.Do(new Sleep());
        farm.State.Wallet.Earn(5, CoinFlow.Orders);   // today, after waking: must not appear

        var report = farm.Session.BuildDayReport(DayReportKind.Morning);

        Assert.True(report.Earned > 0);
        Assert.DoesNotContain(report.EarnedBy, l => l.Label == "Orders");
        Assert.Contains(report.Crops, c => c.CropId == "lettuce" && c.Sold == 2);
        Assert.Contains("Lettuce", report.Crops.First(c => c.CropId == "lettuce").Name);
    }

    [Fact]
    public void Growing_ListsEveryCropWithItsPlot()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.PlantWatered("A2", "turnip");
        farm.Do(new ClearPlot("A3"));   // cleared, not planted: empty soil

        var report = farm.Session.BuildDayReport(DayReportKind.Today);

        Assert.Equal(["A1", "A2"], report.Growing.Select(p => p.Id).Order().ToArray());
        Assert.True(report.Empty > 0);
    }

    [Fact]
    public void Morning_OnTheFirstDay_HasNoRecordYet_ButStillShowsTheCrops()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        var report = farm.Session.BuildDayReport(DayReportKind.Morning);
        Assert.False(report.HasRecord);
        Assert.Single(report.Growing);
    }

    [Fact]
    public void ZeroLines_AreLeftOut()
    {
        var farm = new Farm();
        farm.State.Wallet.Earn(0, CoinFlow.Store);
        Assert.Empty(farm.Session.BuildDayReport(DayReportKind.Today).EarnedBy);
    }
}

public class RecordPointsTests
{
    [Fact]
    public void ThePointsFollowTheJournal_OldestFirst_WithSeasonAndTotals()
    {
        var farm = new Farm();
        farm.Do(new Sleep());
        farm.Do(new Sleep());
        var points = farm.Session.BuildRecordPoints();
        Assert.Equal(2, points.Count);
        Assert.True(points[0].DayIndex < points[1].DayIndex);
        Assert.Equal("Spring", points[0].Season);
        Assert.Equal(1, points[0].DayOfSeason);
        Assert.Equal(farm.State.Wallet.Coins, points[1].Coins);
    }
}
