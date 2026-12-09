using Simblossom.Contracts;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;

namespace Simblossom.Engine.Tests.Movement;

public class LotTests
{
    private static WalkingFarm Rich(int chapter = 2)
    {
        var w = new WalkingFarm();
        w.Farm.State.Wallet.Coins = 10000;
        w.Farm.State.Flags[GameSession.ChapterFlag] = chapter;
        w.Farm.State.Inventory.Storage.Capacity = 2000;
        return w;
    }

    [Fact]
    public void Land_CannotBeBoughtBeforeChapterTwo_ThenCostsItsPrice()
    {
        var w = Rich(chapter: 1);

        var early = w.Farm.Do(new BuyLand("east"));
        Assert.False(early.Ok);
        Assert.Equal(GameSession.LandOpensChapterMessage, early.Reason);

        w.Farm.State.Flags[GameSession.ChapterFlag] = 2;
        var bought = w.Farm.Do(new BuyLand("east"));

        Assert.True(bought.Ok);
        Assert.Equal(10000 - 600, w.Farm.State.Coins());
        Assert.Equal(1, w.Farm.State.Flags["lot.owned.east"]);
        Assert.False(w.Farm.Do(new BuyLand("east")).Ok);
    }

    [Fact]
    public void Land_NeedsTheMoney_AndSaysHowMuchMore()
    {
        var w = Rich();
        w.Farm.State.Wallet.Coins = 500;

        Assert.Equal("You need 100 more coins.", w.Farm.Do(new BuyLand("east")).Reason);
        Assert.False(w.Farm.Do(new BuyLand("north")).Ok); // a home lot is not for sale
    }

    [Fact]
    public void Building_NeedsOwnedLand()
    {
        var w = Rich();

        var result = w.Farm.Do(new BuildOnLot("east", "hutch"));

        Assert.False(result.Ok);
        Assert.Equal("You don't own this land yet.", result.Reason);
    }

    [Fact]
    public void Farmland_TurnsALotIntoAFieldWithItsPlots()
    {
        var w = Rich();

        var result = w.Farm.Do(new BuildOnLot("north", "farmland"));

        Assert.True(result.Ok);
        var field = w.Farm.State.Fields["north"];
        Assert.Equal(9, field.Plots.Count);
        Assert.All(field.Plots, p => Assert.Equal(PlotState.Empty, p.State));
        Assert.Equal(1, field.FenceLevel);
        Assert.Equal(9900, w.Farm.State.Coins());
        Assert.False(w.Farm.Do(new BuildOnLot("north", "hutch")).Ok); // one building per lot
    }

    [Fact]
    public void AHutch_AddsAHen_AndClearingTheLotRefundsHalf()
    {
        var w = Rich();
        w.Farm.State.Flags["hens.arrived"] = 1;
        int hens = AnimalService.Hens(w.Farm.State);

        Assert.True(w.Farm.Do(new BuildOnLot("north", "hutch")).Ok);
        Assert.Equal(hens + 1, AnimalService.Hens(w.Farm.State));
        Assert.Equal("hutch", w.Session.BuiltOn("north"));

        int before = w.Farm.State.Coins();
        var cleared = w.Farm.Do(new ClearLot("north"));

        Assert.True(cleared.Ok);
        Assert.Equal(before + 125, w.Farm.State.Coins()); // half of 250
        Assert.Equal(hens, AnimalService.Hens(w.Farm.State));
        Assert.Null(w.Session.BuiltOn("north"));
        Assert.True(w.Farm.Do(new BuildOnLot("north", "stand")).Ok); // the lot is free again
    }

    [Fact]
    public void AStorageShed_AddsTwentyFourSpaces_UntilCleared()
    {
        var w = Rich();
        w.Farm.State.Inventory.Storage.Capacity = 24;

        w.Farm.Do(new BuildOnLot("north", "shed"));
        Assert.Equal(48, w.Farm.State.Inventory.Storage.Capacity);

        w.Farm.Do(new ClearLot("north"));
        Assert.Equal(24, w.Farm.State.Inventory.Storage.Capacity);
    }

    [Fact]
    public void ClearingAShed_IsRefused_WhileTheExtraRoomIsInUse()
    {
        var w = Rich();
        w.Farm.State.Inventory.Storage.Capacity = 24;
        w.Farm.Do(new BuildOnLot("north", "shed"));
        InventoryService.AddToStorageFirst(w.Farm.State.Inventory, "lettuce", Quality.Standard, 1300);

        var result = w.Farm.Do(new ClearLot("north"));

        Assert.False(result.Ok);
        Assert.Equal("shed", w.Session.BuiltOn("north"));
    }

    [Fact]
    public void TheFarmStand_IsLimitedToOne_AndStocksThroughTheEngine()
    {
        var w = Rich();
        InventoryService.Add(w.Farm.State.Inventory, "lettuce", Quality.Standard, 5);

        Assert.True(w.Farm.Do(new BuildOnLot("north", "stand")).Ok);
        Assert.Equal("One farm stand is plenty.", w.Farm.Do(new BuildOnLot("road", "stand")).Reason);
        Assert.True(w.Farm.Do(new StockStand("lettuce", QualityLevel.Standard, 5)).Ok);
        Assert.Equal(5, AnimalService.StandCount(w.Farm.State));

        w.Farm.Do(new Sleep());

        Assert.Equal(1, AnimalService.StandCount(w.Farm.State));
        Assert.Contains(w.Session.LastMorningSummary!.Rows, r => r.Text.Contains("The farm stand sold 4 items"));
        Assert.True(w.Session.EarnedYesterday > 0);
    }

    [Fact]
    public void ClearingTheStandsLot_ReturnsItsStock()
    {
        var w = Rich();
        InventoryService.Add(w.Farm.State.Inventory, "lettuce", Quality.Standard, 3);
        w.Farm.Do(new BuildOnLot("north", "stand"));
        w.Farm.Do(new StockStand("lettuce", QualityLevel.Standard, 3));

        Assert.True(w.Farm.Do(new ClearLot("north")).Ok);

        Assert.Equal(3, w.Farm.State.Inventory.CountEverywhere("lettuce"));
        Assert.Equal(0, AnimalService.StandCount(w.Farm.State));
    }

    [Fact]
    public void Eggs_AreCollectedByCommand_AndSpendOneStamina()
    {
        var w = Rich();
        w.Farm.State.Flags["hens.arrived"] = 1;
        w.Farm.State.Flags[AnimalService.EggTray] = 3;
        w.Farm.State.Player.Stamina.Current = 50;

        var result = w.Farm.Do(new CollectEggs());

        Assert.True(result.Ok);
        Assert.Equal(3, w.Farm.State.Inventory.CountEverywhere("egg"));
        Assert.True(w.Farm.State.Player.Stamina.Current < 50);

        w.Farm.Do(new Sleep());
        Assert.Contains(w.Session.LastMorningSummary!.Rows, r => r.Text.Contains("waiting in the coop") && r.Shortcut == "collecteggs");
    }

    [Fact]
    public void HoneyAndApples_AreCollectedByCommand()
    {
        var w = Rich();
        w.Farm.State.Flags[AnimalService.Hives] = 1;
        w.Farm.State.Flags[AnimalService.HoneyTray] = 2;
        w.Farm.State.Flags[AnimalService.AppleTray] = 5;

        Assert.True(w.Farm.Do(new CollectHoney()).Ok);
        Assert.True(w.Farm.Do(new CollectApples()).Ok);

        Assert.Equal(2, w.Farm.State.Inventory.CountEverywhere("honey"));
        Assert.Equal(5, w.Farm.State.Inventory.CountEverywhere("apple"));
        Assert.False(w.Farm.Do(new CollectHoney()).Ok);
    }

    [Fact]
    public void ABeehive_GivesNearbyPlotsAYieldBonus_FarOnesNone()
    {
        var w = Rich();
        // Put hives on the lot nearest to plot A1.
        var a1 = WalkingFarm.Layout.FindPlot("A1")!;
        var nearest = WalkingFarm.Layout.Lots.OrderBy(l => Math.Pow(l.Centre.X - a1.X, 2) + Math.Pow(l.Centre.Y - a1.Y, 2)).First();
        w.Farm.State.Flags["lot.owned." + nearest.Key] = 1;
        foreach (var clutter in WalkingFarm.Layout.ClutterSpots.Where(c => c.Lot == nearest.Key)) w.Farm.State.ClearedClutter.Add(clutter.Id);
        w.Farm.Do(new BuildOnLot(nearest.Key, "hives"));

        Assert.Equal(1, w.Farm.State.Flags[AnimalService.Hives]);
        var field = w.Farm.State.Fields["field"];
        foreach (var spot in WalkingFarm.Layout.Fields["field"].Plots)
        {
            bool within = Math.Pow(nearest.Centre.X - spot.X, 2) + Math.Pow(nearest.Centre.Y - spot.Y, 2) <= 140 * 140;
            Assert.Equal(within, w.Session.NearAHive(field.Plots.Single(p => p.Id == spot.Id)));
        }

        // No hive on the lot any more: nobody is near one.
        w.Farm.Do(new ClearLot(nearest.Key));
        Assert.All(field.Plots, p => Assert.False(w.Session.NearAHive(p)));
    }

    [Fact]
    public void ThePolytunnel_AddsThreeIndoorBeds_AndTheGreenhouseSyncsTheRest()
    {
        var w = Rich();
        w.Farm.Do(new BuildOnLot("north", "polytunnel"));

        var field = w.Farm.State.Fields[GameSession.GreenhouseField];
        Assert.True(field.Indoor);
        Assert.Equal(6, field.Plots.Count); // 3 from the polytunnel building + 3 from the greenhouse at level 1
        Assert.All(field.Plots, p => Assert.True(p.Indoor));

        w.Farm.State.BuildingLevels["greenhouse"] = 2;
        w.Session.SyncGreenhouse();
        Assert.Equal(9, field.Plots.Count); // never removed, only added
    }

    [Fact]
    public void BuildLotSnapshot_ListsEveryItem_WithReasons()
    {
        var w = Rich();
        w.Farm.State.Wallet.Coins = 250;

        var lot = w.Session.BuildLot("north");

        Assert.Equal(7, lot.Options.Count);
        Assert.Null(lot.Options.Single(o => o.Key == "hutch").Reason);
        Assert.Equal("Need 150 more", lot.Options.Single(o => o.Key == "polytunnel").Reason);
        Assert.Null(lot.Built);
    }
}

internal static class StateExtensions
{
    public static int Coins(this Simblossom.Domain.State.GameState s) => s.Wallet.Coins;
}
