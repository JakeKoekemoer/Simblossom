using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;

namespace Simblossom.Engine.Tests;

public class BuildingTests
{
    private static Farm RichFarm()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 5000;
        farm.State.Inventory.Storage.Capacity = 2000;
        foreach (string m in new[] { "timber", "stone", "paint", "iron", "wicker" })
            InventoryService.Add(farm.State.Inventory, m, Quality.Standard, 60);
        return farm;
    }

    [Fact]
    public void Upgrade_PaysAtOnce_AndFinishesAfterTwoNights_WithAMorningRow()
    {
        var farm = RichFarm();

        var result = farm.Do(new UpgradeBuilding("cottage"));

        Assert.True(result.Ok);
        Assert.Equal(4750, farm.State.Wallet.Coins);
        Assert.Equal(1, farm.State.Level("cottage"));
        Assert.Contains(farm.Session.BuildUpgrades().Rows, r => r.Id == "cottage" && r.Status.StartsWith("Building"));

        farm.Do(new Sleep());
        Assert.Equal(1, farm.State.Level("cottage"));
        farm.Do(new Sleep());

        Assert.Equal(2, farm.State.Level("cottage"));
        Assert.Equal(110, farm.State.Player.Stamina.Max);
        var finished = farm.Last<BuildingFinished>();
        Assert.Equal(("cottage", 2, "Mended shack"), (finished.BuildingId, finished.Level, finished.Name));
        Assert.Contains(farm.Session.LastMorningSummary!.Rows, r => r.Text.Contains("Mended shack is finished") && r.Shortcut == "upgrades");
    }

    [Fact]
    public void Upgrade_Refused_SaysWhatIsMissing_AndShowsAnError()
    {
        var farm = new Farm();

        var result = farm.Do(new UpgradeBuilding("cottage"));

        Assert.False(result.Ok);
        Assert.StartsWith("You need", result.Reason);
        Assert.Contains(farm.Events.OfType<ErrorEvent>(), e => e.Text.StartsWith("You need"));
    }

    [Fact]
    public void Snapshot_ListsEveryBuilding_WithCostsHaveAndLocks()
    {
        var farm = RichFarm();
        InventoryService.Take(farm.State.Inventory, "timber", 55);

        var rows = farm.Session.BuildUpgrades().Rows;
        var cottage = rows.Single(r => r.Id == "cottage");
        var mill = rows.Single(r => r.Id == "mill");
        var bus = rows.Single(r => r.Id == "bus");

        Assert.Equal(15, rows.Count); // SB-34: the bench joined the eleven buildings; 0.2.0 added the kitchen and the Old Inn
        Assert.Equal(("Tumbledown shack", "Mended shack", 250), (cottage.LevelName, cottage.NextName, cottage.Coins));
        Assert.Equal(new MaterialNeed("timber", "Timber", 10, 5), cottage.Materials.Single());
        Assert.False(cottage.CanAfford);
        Assert.Equal("You need 5 more timber.", cottage.Missing);
        Assert.Equal("Opens in Chapter 3", mill.Locked);
        Assert.False(mill.CanAfford);
        Assert.Equal("You need 5 more timber.", bus.Missing);
    }

    [Fact]
    public void ABuilding_UnderConstruction_CannotBeBookedAgain()
    {
        var farm = RichFarm();
        farm.Do(new UpgradeBuilding("shed"));

        Assert.False(farm.Do(new UpgradeBuilding("shed")).Ok);
        Assert.False(farm.Session.BuildUpgrades().Rows.Single(r => r.Id == "shed").CanAfford);
    }

    [Fact]
    public void ChapterUnlocks_OpenTheStoryProjects()
    {
        var farm = RichFarm();
        Assert.False(farm.Do(new UpgradeBuilding("mill")).Ok);

        farm.State.Flags[GameSession.ChapterFlag] = 2;
        Assert.False(farm.Do(new UpgradeBuilding("mill")).Ok);
        farm.State.Flags[GameSession.ChapterFlag] = 3;

        Assert.True(farm.Do(new UpgradeBuilding("mill")).Ok);
    }

    [Fact]
    public void ConstructionState_IsPartOfTheDigest()
    {
        var a = RichFarm();
        var b = RichFarm();
        a.Do(new UpgradeBuilding("coop"));

        Assert.NotEqual(NightRunner.Digest(a.State), NightRunner.Digest(b.State));
    }
}

public class CafeEngineTests
{
    [Fact]
    public void TheCafe_IsRestoredPieceByPiece_ThenReopens()
    {
        var farm = new Farm();
        farm.State.Flags[GameSession.ChapterFlag] = 2;
        farm.State.Wallet.Coins = 700;
        farm.State.Inventory.Storage.Capacity = 500;
        foreach (var (item, n) in new[] { ("timber", 40), ("stone", 20), ("paint", 6) })
            InventoryService.Add(farm.State.Inventory, item, Quality.Standard, n);

        Assert.False(farm.Session.BuildCafe().AllFull);
        Assert.False(farm.Do(new ReopenCafe()).Ok);

        foreach (string item in new[] { "timber", "stone", "paint", "coins" }) Assert.True(farm.Do(new GiveToCafe(item)).Ok);
        Assert.Equal(100, farm.State.Wallet.Coins);
        Assert.True(farm.Session.BuildCafe().AllFull);

        Assert.True(farm.Do(new ReopenCafe()).Ok);
        Assert.Equal(2, farm.State.Level("cafe"));
        Assert.True(farm.Session.BuildCafe().Open);
        Assert.Equal(("cafe", 2), (farm.Last<BuildingFinished>().BuildingId, farm.Last<BuildingFinished>().Level));
    }

    [Fact]
    public void ProgressOnTheCafe_IsKeptInTheSave()
    {
        var farm = new Farm();
        farm.State.Flags[GameSession.ChapterFlag] = 2;
        farm.State.Wallet.Coins = 300;
        farm.Do(new GiveToCafe("coins"));

        var needs = farm.Session.BuildCafe().Bars;

        Assert.Equal(300, needs.Single(b => b.Item == "coins").Given);
        Assert.Contains("cafe.give.coins", farm.State.Flags.Keys); // flags are part of every save
    }
}
