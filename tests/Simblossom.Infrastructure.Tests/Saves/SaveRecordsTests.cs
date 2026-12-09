using System.Text.Json.Nodes;
using Simblossom.Domain.Records;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>P30.26: the day records and today's ledger are saved with the farm; an older save without them still loads.</summary>
public class SaveRecordsTests
{
    [Fact]
    public void TheJournalAndTheLedger_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var state = session.State;
        state.Records.Add(new DayRecord
        {
            DayIndex = 4, CoinsAtEnd = 321, Earned = 80, Spent = 20,
            EarnedBySource = new() { [CoinFlow.Store] = 60, [CoinFlow.Orders] = 20 },
            SpentBySource = new() { [CoinFlow.Seeds] = 20 },
            Harvested = new() { ["lettuce"] = 4 }, Sold = new() { ["lettuce"] = 3 },
            Growing = 5, Ready = 2, NeedWater = 1, Empty = 8,
        });
        state.Wallet.Ledger.Earn(CoinFlow.Market, 15);
        state.Wallet.Ledger.Harvested("turnip", 2);
        saves.Repository.Save(1, state);

        var loaded = saves.Repository.Load(1).State!;
        var day = loaded.Records.Find(4)!;
        Assert.Equal(321, day.CoinsAtEnd);
        Assert.Equal(60, day.EarnedBySource[CoinFlow.Store]);
        Assert.Equal(20, day.SpentBySource[CoinFlow.Seeds]);
        Assert.Equal(4, day.Harvested["lettuce"]);
        Assert.Equal(3, day.Sold["lettuce"]);
        Assert.Equal((5, 2, 1, 8), (day.Growing, day.Ready, day.NeedWater, day.Empty));
        Assert.Equal(15, loaded.Wallet.Ledger.Earned(CoinFlow.Market));
        Assert.Equal(15, loaded.Wallet.Ledger.TotalEarned);
        Assert.Equal(2, loaded.Wallet.Ledger.HarvestedCrops["turnip"]);
    }

    [Fact]
    public void Loading_DoesNotCountTheBalanceAsEarnings()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        Assert.Equal(session.State.Wallet.Ledger.TotalEarned, saves.Repository.Load(1).State!.Wallet.Ledger.TotalEarned);
    }

    [Fact]
    public void ASaveWithoutRecords_StillLoads_WithAnEmptyJournal()
    {
        using var saves = new TempSaves();
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();
        root.Remove("records");
        string slot = saves.Repository.SlotDirectory(1);
        Directory.CreateDirectory(slot);
        File.WriteAllText(Path.Combine(slot, "save.json"), root.ToJsonString());

        var loaded = saves.Repository.Load(1);
        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Empty(loaded.State!.Records.Days);
    }
}
