using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Records;

namespace Simblossom.Engine.Tests;

/// <summary>P30.26: every night writes one record of the day that ended.</summary>
public class DayRecorderTests
{
    [Fact]
    public void SleepingWritesTheDay_WithCoinsAndPlots()
    {
        var farm = new Farm();
        int day = farm.State.Date.DayIndex;
        farm.PlantWatered("A1", "lettuce");

        farm.Do(new Sleep());

        var record = farm.State.Records.Find(day);
        Assert.NotNull(record);
        Assert.Equal(farm.State.Wallet.Coins, record!.CoinsAtEnd);
        Assert.Equal(1, record.Growing + record.Ready);
        Assert.True(record.Empty >= 0);
    }

    [Fact]
    public void ASaleAndAHarvest_AreInThatDaysRecord_ByCropAndSource()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 1000;
        farm.State.Date = farm.State.Date.Next();   // Monday: the store buys (the farm starts on a Sunday)
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 3);
        int day = farm.State.Date.DayIndex;
        farm.Do(new SellStack("lettuce", QualityLevel.Standard));

        farm.Do(new Sleep());

        var record = farm.State.Records.Find(day)!;
        Assert.Equal(3, record.Sold["lettuce"]);
        Assert.True(record.EarnedBySource[CoinFlow.Store] > 0);
        Assert.Equal(record.Earned, record.EarnedBySource.Values.Sum());
    }

    [Fact]
    public void TheLedger_StartsEmptyEachMorning()
    {
        var farm = new Farm();
        farm.State.Wallet.Earn(50, CoinFlow.Orders);
        farm.Do(new Sleep());
        Assert.Equal(0, farm.State.Wallet.Ledger.TotalEarned);
        Assert.Empty(farm.State.Wallet.Ledger.HarvestedCrops);
    }

    [Fact]
    public void TwoNights_TwoRecords_InOrder()
    {
        var farm = new Farm();
        int first = farm.State.Date.DayIndex;
        farm.Do(new Sleep());
        farm.Do(new Sleep());
        Assert.Equal([first, first + 1], farm.State.Records.Days.Select(d => d.DayIndex).ToArray());
    }
}
