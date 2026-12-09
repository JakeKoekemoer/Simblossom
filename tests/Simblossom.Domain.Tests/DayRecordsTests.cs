using Simblossom.Domain.Economy;
using Simblossom.Domain.Records;

namespace Simblossom.Domain.Tests;

/// <summary>P30.26: money in and out by source, and crops harvested and sold, kept day by day.</summary>
public class DayRecordsTests
{
    [Fact]
    public void EarnAndSpend_MoveCoins_AndAreWrittenInTheLedger()
    {
        var wallet = new Wallet(100);
        wallet.Earn(40, CoinFlow.Store);
        wallet.Spend(25, CoinFlow.Seeds);
        Assert.Equal(115, wallet.Coins);
        Assert.Equal(40, wallet.Ledger.Earned(CoinFlow.Store));
        Assert.Equal(25, wallet.Ledger.Spent(CoinFlow.Seeds));
        Assert.Equal(40, wallet.Ledger.TotalEarned);
        Assert.Equal(25, wallet.Ledger.TotalSpent);
    }

    [Fact]
    public void ADirectChange_IsStillCounted_AsOther()
    {
        var wallet = new Wallet(100);
        wallet.Coins += 10;
        wallet.Coins -= 4;
        Assert.Equal(10, wallet.Ledger.Earned(CoinFlow.Other));
        Assert.Equal(4, wallet.Ledger.Spent(CoinFlow.Other));
    }

    [Fact]
    public void ANewWallet_StartsWithAnEmptyLedger() => Assert.Equal(0, new Wallet(500).Ledger.TotalEarned);

    [Fact]
    public void SoldAndHarvested_AddUpPerCrop()
    {
        var ledger = new DayLedger();
        ledger.Harvested("lettuce", 2);
        ledger.Harvested("lettuce", 3);
        ledger.Sold("lettuce", 4);
        Assert.Equal(5, ledger.HarvestedCrops["lettuce"]);
        Assert.Equal(4, ledger.SoldCrops["lettuce"]);
    }

    [Fact]
    public void Clear_EmptiesEverything()
    {
        var ledger = new DayLedger();
        ledger.Earn(CoinFlow.Store, 5);
        ledger.Harvested("a", 1);
        ledger.Clear();
        Assert.Equal(0, ledger.TotalEarned);
        Assert.Empty(ledger.HarvestedCrops);
    }

    [Fact]
    public void ZeroOrNegativeAmounts_AreIgnored()
    {
        var ledger = new DayLedger();
        ledger.Earn(CoinFlow.Store, 0);
        ledger.Spend(CoinFlow.Store, -3);
        ledger.Harvested("a", 0);
        Assert.Equal(0, ledger.TotalEarned);
        Assert.Equal(0, ledger.TotalSpent);
        Assert.Empty(ledger.HarvestedCrops);
    }

    [Fact]
    public void TheJournal_KeepsTheLatestDays_AndDropsTheOldest()
    {
        var journal = new RecordsJournal();
        for (int d = 0; d < RecordsJournal.MaxDays + 5; d++)
            journal.Add(new DayRecord { DayIndex = d, CoinsAtEnd = d });
        Assert.Equal(RecordsJournal.MaxDays, journal.Days.Count);
        Assert.Equal(5, journal.Days[0].DayIndex);
        Assert.Equal(RecordsJournal.MaxDays + 4, journal.Days[^1].DayIndex);
    }

    [Fact]
    public void ARecordedDay_ReplacesAnEarlierOneWithTheSameIndex()
    {
        var journal = new RecordsJournal();
        journal.Add(new DayRecord { DayIndex = 3, CoinsAtEnd = 1 });
        journal.Add(new DayRecord { DayIndex = 3, CoinsAtEnd = 9 });
        Assert.Single(journal.Days);
        Assert.Equal(9, journal.Days[0].CoinsAtEnd);
        Assert.Equal(9, journal.Find(3)!.CoinsAtEnd);
        Assert.Null(journal.Find(4));
    }
}
