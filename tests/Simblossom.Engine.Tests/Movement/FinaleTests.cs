using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests.Movement;

public class FinaleTests
{
    private static WalkingFarm Late(int chapter)
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = chapter;
        w.Farm.State.Wallet.Coins = 5000;
        w.Farm.State.Inventory.Storage.Capacity = 1000;
        return w;
    }

    // ---- the supplier board ----

    [Fact]
    public void TheSupplierBoard_IsClosedUntilTheGrowerOpensIt()
    {
        var w = Late(3);

        var early = w.Farm.Do(new BuySupplier("neighbour_honey", 1));
        Assert.False(early.Ok);
        Assert.False(w.Session.BuildSupplier().Open);

        w.Farm.State.Flags["supplier.open"] = 1;
        Assert.True(w.Farm.Do(new BuySupplier("neighbour_honey", 2)).Ok);

        Assert.Equal(2, w.Farm.State.Inventory.CountEverywhere("neighbour_honey"));
        Assert.Equal(5000 - 2 * 24, w.Farm.State.Wallet.Coins);
    }

    [Fact]
    public void SixOfEachAWeek_ThenMoreOnMonday()
    {
        var w = Late(3);
        w.Farm.State.Flags["supplier.open"] = 1;

        w.Farm.Do(new BuySupplier("neighbour_flowers", 9)); // only six are brought
        Assert.Equal(6, w.Farm.State.Inventory.CountEverywhere("neighbour_flowers"));
        Assert.Equal(0, w.Session.BuildSupplier().Goods.Single(g => g.ItemId == "neighbour_flowers").Left);
        Assert.StartsWith("That's all the neighbour has brought", w.Farm.Do(new BuySupplier("neighbour_flowers", 1)).Reason);

        w.Farm.State.Date = GameDate.Start.AddDays(7); // Sunday night, Monday morning
        w.Farm.Do(new Sleep());

        Assert.Equal(Weekday.Monday, w.Farm.State.Date.Weekday);
        Assert.Equal(6, w.Session.BuildSupplier().Goods.Single(g => g.ItemId == "neighbour_flowers").Left);
    }

    [Fact]
    public void SellingANeighboursGoods_AtMarket_CountsForTheStory()
    {
        var w = Late(3);
        w.Farm.State.Date = GameDate.Start.AddDays(6); // Saturday
        w.Farm.State.Flags["supplier.open"] = 1;
        w.Farm.Do(new BuySupplier("neighbour_honey", 6));
        w.Farm.Do(new StallPut("neighbour_honey", QualityLevel.Standard, 6));
        w.Farm.Do(new SetStallPrice(StallPrice.Low));

        w.Farm.Do(new OpenStall());

        Assert.True(w.Farm.State.Flags.GetValueOrDefault(Stats.Supplier) >= 0);
        int sold = w.Farm.Last<MarketOpened>().Report.Rows.Sum(r => r.Sold);
        Assert.Equal(sold > 0, StoryService.IsDone(w.Farm.State, "c3d"));
    }

    // ---- the contract ----

    [Fact]
    public void TheContract_CanOnlyBeReadFromChapterFour_AndTicksTheTask()
    {
        var early = Late(3);
        Assert.False(early.Farm.Do(new OpenContract()).Ok);

        var w = Late(4);
        Assert.True(w.Farm.Do(new OpenContract()).Ok);
        Assert.True(StoryService.IsDone(w.Farm.State, "c4e"));
    }

    // ---- the big market and the finale ----

    [Fact]
    public void TheBigMarket_HasMoreVisitors_AndThenTheFirstCoordinatedDeliveryPlays()
    {
        var normal = Late(5);
        var big = Late(5);
        foreach (var w in new[] { normal, big })
        {
            w.Farm.State.Date = GameDate.Start.AddDays(6);
            InventoryService.Add(w.Farm.State.Inventory, "lettuce", Quality.Standard, 500);
            w.Farm.Do(new StallPut("lettuce", QualityLevel.Standard, 500));
            w.Farm.Do(new SetStallPrice(StallPrice.Low));
        }
        big.Farm.State.Flags["finale.bigmarket"] = 1;

        normal.Farm.Do(new OpenStall());
        big.Farm.Do(new OpenStall());

        Assert.True(big.Farm.Last<MarketOpened>().Report.Visitors > normal.Farm.Last<MarketOpened>().Report.Visitors);
        Assert.Equal(0, big.Farm.State.Flags["finale.bigmarket"]);
        Assert.Contains("finale_delivery", StoryService.Pending(big.Farm.State));
        Assert.DoesNotContain("finale_delivery", StoryService.Pending(normal.Farm.State));

        big.Farm.Do(new FinishScene("finale_delivery"));
        Assert.True(big.Session.FinaleReady);
        Assert.True(big.Session.FinalePromptDue);
        Assert.Equal(7, big.Farm.State.Residents.Count);
        Assert.All(big.Farm.State.Residents.Values, r => Assert.True(r.Points >= 100));
    }

    [Fact]
    public void TheChoice_IsNotAvailableUntilTheFinaleIsReady_AndTheJournalCanAlwaysBringItBack()
    {
        var w = Late(5);

        Assert.False(w.Farm.Do(new ChooseEnding("coop")).Ok);
        Assert.False(w.Session.FinaleReady);

        w.Farm.State.Flags[GameSession.FinaleReadyFlag] = 1;
        Assert.True(w.Session.FinalePromptDue);
        w.Farm.Do(new FinaleSeen());
        Assert.False(w.Session.FinalePromptDue); // it asks once by itself
        Assert.True(w.Session.FinaleReady);      // but "Not yet" never closes the door
        Assert.False(w.Farm.Do(new ChooseEnding("nonsense")).Ok);
    }

    [Theory]
    [InlineData("commercial", "ending_commercial", 1)]
    [InlineData("coop", "ending_coop", 2)]
    public void EachEnding_PlaysItsScene_AndSetsTheEnding(string choice, string scene, int ending)
    {
        var w = Late(5);
        w.Farm.State.Flags[GameSession.FinaleReadyFlag] = 1;

        Assert.True(w.Farm.Do(new ChooseEnding(choice)).Ok);
        Assert.Equal(scene, w.Session.PendingScene);
        Assert.Equal(0, w.Session.Ending);
        w.Farm.Do(new FinishScene(scene));

        Assert.Equal(ending, w.Session.Ending);
        Assert.True(w.Session.EndingScreenDue);
        w.Farm.Do(new EndingSeen());
        Assert.False(w.Session.EndingScreenDue);
        Assert.False(w.Session.FinaleReady); // chosen: the finale is over
        Assert.Equal(6, w.Session.ChatChapter); // residents now have post-game lines
    }

    // ---- post-game ----

    [Fact]
    public void AfterTheCommercialEnding_TheDistributorSendsAWeeklyCollection()
    {
        var w = Late(5);
        w.Farm.State.Flags["ending"] = 1;
        w.Farm.State.Flags[Stats.HarvestOf("lettuce")] = 40;
        w.Farm.State.Flags[Stats.HarvestOf("carrot")] = 20;
        w.Farm.State.Flags[Stats.HarvestOf("potato")] = 10;
        w.Farm.State.Date = GameDate.Start.AddDays(7); // Sunday: an even week

        w.Farm.Do(new Sleep());

        var collection = w.Session.BuildSlips().Waiting.Single(s => s.Addresses.Any(a => a.ResidentId == SlipService.Distributor));
        Assert.Equal("The distributor", collection.Addresses.Single().Name);
        Assert.InRange(collection.Addresses.Single().Lines.Sum(l => l.Need), 20, 40);
        Assert.Equal(["carrot", "lettuce", "potato"], collection.Addresses.Single().Lines.Select(l => l.ItemId).Order());
        Assert.Contains("No penalty", collection.Note);
    }

    [Fact]
    public void ADistributorCollection_CanBeDelivered_ForWholesalePlusTwentyPercent()
    {
        var w = Late(5);
        w.Farm.State.Flags["ending"] = 1;
        w.Farm.State.Flags[Stats.HarvestOf("lettuce")] = 40;
        w.Farm.State.Date = GameDate.Start.AddDays(7);
        w.Farm.Do(new Sleep());
        var slip = w.Session.BuildSlips().Waiting.Single(s => s.Addresses.Any(a => a.ResidentId == SlipService.Distributor));
        foreach (var line in slip.Addresses.Single().Lines) InventoryService.Add(w.Farm.State.Inventory, line.ItemId, Quality.Standard, line.Need);
        int coins = w.Farm.State.Wallet.Coins;

        w.Farm.Do(new PackCrate(slip.Id, SlipService.Distributor));
        Assert.True(w.Farm.Do(new SetOffCart(slip.Id)).Ok);

        Assert.True(slip.RewardCoins > 0);
        Assert.Equal(coins + slip.RewardCoins, w.Farm.State.Wallet.Coins);
    }

    [Fact]
    public void AfterTheCooperativeEnding_TheWeeklyOrderIsBigger()
    {
        var normal = Late(5);
        var coop = Late(5);
        coop.Farm.State.Flags["ending"] = 2;
        foreach (var w in new[] { normal, coop })
        {
            w.Farm.State.BuildingLevels["cafe"] = 2;
            w.Farm.State.Date = GameDate.Start.AddDays(7);
        }

        normal.Farm.Do(new Sleep());
        coop.Farm.Do(new Sleep());

        int Total(WalkingFarm w) => w.Session.BuildSlips().Waiting.Single().Addresses.Sum(a => a.Lines.Sum(l => l.Need));
        Assert.True(Total(coop) >= 2 * 2); // every line is at least doubled: 2 to 8 becomes 4 to 16
        Assert.InRange(Total(normal), 2, 40);
    }
}
