using Simblossom.Contracts;
using Simblossom.Engine.Movement;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

public class FenceUpgradeTests
{
    [Fact]
    public void Upgrade_CostsPlotsTimesCoinsPerPlot_AndBuildsTheNextLevelAtOnce()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 500;

        var result = farm.Do(new UpgradeFence(NewGame.HomeFieldId));

        Assert.True(result.Ok);
        Assert.Equal(2, farm.State.Fields[NewGame.HomeFieldId].FenceLevel);
        Assert.Equal(500 - 16 * 15, farm.State.Wallet.Coins); // 16 plots × 15
        Assert.Contains(new FenceUpgraded(NewGame.HomeFieldId, 2), farm.Events);
        Assert.Equal("Home field: Rail fence built. Keeps rabbits out: no nibbling.", result.Note);
    }

    [Fact]
    public void Upgrade_WithoutEnoughCoins_SaysHowMuchIsMissing()
    {
        var farm = new Farm(); // 150 coins, the rail fence costs 240

        var result = farm.Do(new UpgradeFence(NewGame.HomeFieldId));

        Assert.False(result.Ok);
        Assert.Equal("You need 90 more coins.", result.Reason);
        Assert.Equal(1, farm.State.Fields[NewGame.HomeFieldId].FenceLevel);
    }

    [Fact]
    public void Upgrades_GoOneLevelAtATime_UpToTheWalledGarden()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 100_000;
        int spent = 0;

        foreach (int perPlot in new[] { 15, 30, 50, 80 })
        {
            Assert.True(farm.Do(new UpgradeFence(NewGame.HomeFieldId)).Ok);
            spent += 16 * perPlot;
        }
        var beyond = farm.Do(new UpgradeFence(NewGame.HomeFieldId));

        Assert.Equal(5, farm.State.Fields[NewGame.HomeFieldId].FenceLevel);
        Assert.Equal(100_000 - spent, farm.State.Wallet.Coins);
        Assert.False(beyond.Ok);
        Assert.Equal("This field already has the best fence.", beyond.Reason);
    }

    [Fact]
    public void Upgrade_AsksForASave()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 500;
        var saves = new List<string>();
        farm.Session.AutosaveRequested += saves.Add;

        farm.Do(new UpgradeFence(NewGame.HomeFieldId));

        Assert.Equal(["upgrade"], saves);
    }

    [Fact]
    public void AnUnknownField_IsRefused()
    {
        Assert.False(new Farm().Do(new UpgradeFence("north")).Ok); // not built yet
    }

    [Fact]
    public void TheFieldSnapshot_ListsFiveLevels_WithWhatIsBuiltAndWhatIsNext()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 500;
        farm.Do(new UpgradeFence(NewGame.HomeFieldId));

        var field = farm.Session.Snapshot.Fields.Single();

        Assert.Equal("Home field · Lv 2", field.SignText);
        Assert.Equal((16, 2, "Rail fence", true, 16 * 30), (field.PlotCount, field.FenceLevel, field.FenceName, field.CanUpgrade, field.UpgradeCost));
        Assert.Equal([0, 240, 480, 800, 1280], field.Levels.Select(l => l.Cost));
        Assert.Equal([true, true, false, false, false], field.Levels.Select(l => l.Built));
        Assert.Equal([false, false, true, false, false], field.Levels.Select(l => l.IsNext));
    }

    [Fact]
    public void TheGate_StaysInTheSameSpot_WhenTheFenceIsUpgraded()
    {
        var w = new WalkingFarm();
        w.Farm.State.Wallet.Coins = 10_000;
        var gate = w.World.Gates[NewGame.HomeFieldId];

        for (int i = 0; i < 4; i++)
        {
            w.Farm.Do(new UpgradeFence(NewGame.HomeFieldId));
            Assert.Equal(gate, w.World.Gates[NewGame.HomeFieldId]);
            Assert.True(w.World.Grid.IsFreeAt(gate.X, gate.Y));
        }
    }

    [Fact]
    public void ABetterFence_ChangesTheRules_ThePicketFenceHoldsWater()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 10_000;
        farm.Do(new UpgradeFence(NewGame.HomeFieldId));
        farm.Do(new UpgradeFence(NewGame.HomeFieldId)); // level 3
        farm.PlantWatered("A1", "lettuce");

        farm.Do(new Sleep());

        // Drained 25 instead of 50 (unless it rained, which fills it).
        Assert.True(farm.Plot("A1").Water is 75 or 100);
    }
}
