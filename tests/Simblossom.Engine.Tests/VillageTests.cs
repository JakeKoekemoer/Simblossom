using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Village;
using Simblossom.Engine;
using DomainQuality = Simblossom.Domain.Content.Quality;

namespace Simblossom.Engine.Tests;

public class VillageTests
{
    private static Farm SaturdayFarm()
    {
        var farm = new Farm();
        farm.State.Date = GameDate.Start.AddDays(6); // Saturday
        Assert.Equal(Weekday.Saturday, farm.State.Date.Weekday);
        return farm;
    }

    private static void Stock(Farm farm, string item, int n, DomainQuality q = DomainQuality.Standard) =>
        Assert.Equal(n, farm.State.Inventory.StoreFor(item).AddUpTo(item, q, n));

    [Fact]
    public void Chat_GivesFriendship_OnceADay_AndSaysTheLine()
    {
        var farm = new Farm();

        var first = farm.Do(new ChatWith("shopkeeper"));
        var second = farm.Do(new ChatWith("shopkeeper"));

        Assert.True(first.Ok && second.Ok);
        Assert.Equal("+20 friendship", first.Note);
        Assert.Null(second.Note);
        Assert.Equal(20, farm.State.Resident("shopkeeper").Points);
        Assert.Equal(Farm.Content.Resident("shopkeeper").Lines["ch1"][0], farm.Session.ChatLine("shopkeeper"));
        Assert.Single(farm.Events.OfType<FriendshipChanged>());
    }

    [Fact]
    public void Chat_WithSomeoneUnknown_IsRefused()
    {
        Assert.False(new Farm().Do(new ChatWith("nobody")).Ok);
    }

    [Fact]
    public void Gift_TakesTheItem_AndOnlyOncePerWeek()
    {
        var farm = new Farm();
        Stock(farm, "lettuce", 2);

        var first = farm.Do(new GiveGift("shopkeeper", "lettuce", QualityLevel.Standard));
        var second = farm.Do(new GiveGift("shopkeeper", "lettuce", QualityLevel.Standard));

        Assert.True(first.Ok);
        Assert.False(second.Ok);
        Assert.Equal(FriendshipService.AlreadyGifted, second.Reason);
        Assert.Equal(1, farm.State.Inventory.Crops.Count("lettuce"));
        Assert.Equal(40, farm.State.Resident("shopkeeper").Points);
    }

    [Fact]
    public void Gift_WithNothingToGive_IsRefused_AndCostsNothing()
    {
        var farm = new Farm();

        var result = farm.Do(new GiveGift("shopkeeper", "lettuce", QualityLevel.Exceptional));

        Assert.False(result.Ok);
        Assert.False(FriendshipService.GiftedThisWeek(farm.State.Resident("shopkeeper"), farm.State.Date));
    }

    [Fact]
    public void ThreeHearts_BringTheThankYou_IntoTheSatchel()
    {
        var farm = new Farm();
        farm.State.Resident("shopkeeper").Points = 290;

        farm.Do(new ChatWith("shopkeeper"));

        Assert.Equal(5, farm.State.Inventory.CountEverywhere("compost"));
        Assert.Contains(farm.Events.OfType<ToastEvent>(), t => t.Text.Contains("compost, on the house"));
    }

    [Fact]
    public void ThankYouCoins_AndSeeds_GoWhereTheyBelong()
    {
        var farm = new Farm();
        int coins = farm.State.Wallet.Coins;
        farm.State.Resident("cafe_owner").Points = 495;
        farm.State.Resident("cafe_owner").ThankedHearts = 3;
        farm.State.Resident("market_regular").Points = 495;
        farm.State.Resident("market_regular").ThankedHearts = 3;

        farm.Do(new ChatWith("cafe_owner"));
        farm.Do(new ChatWith("market_regular"));

        Assert.Equal(coins + 300, farm.State.Wallet.Coins);
        Assert.Equal(2, farm.State.Inventory.SeedCount("blueberry"));
    }

    [Fact]
    public void Village_ListsOnlyResidentsWhoHaveArrived_AndWhereTheyAre()
    {
        var farm = new Farm();
        farm.State.Flags[GameSession.ChapterFlag] = 1;

        var village = farm.Session.BuildVillage();

        Assert.Equal(["cafe_owner", "foreman", "school_cook", "shopkeeper"], village.Residents.Select(r => r.Id));   // 32.2: the Foreman is here from the first day
        Assert.Equal("General store", village.Residents.Single(r => r.Id == "shopkeeper").Where);

        farm.State.Flags[GameSession.ChapterFlag] = 3;
        Assert.Equal(8, farm.Session.BuildVillage().Residents.Count);
    }

    [Fact]
    public void Stall_PutAndTake_MoveItemsAndKeepToTheSpaces()
    {
        var farm = SaturdayFarm();
        Stock(farm, "lettuce", 6);
        Stock(farm, "carrot", 3);
        Stock(farm, "potato", 3);
        Stock(farm, "turnip", 3);
        Stock(farm, "tomato", 3);

        Assert.True(farm.Do(new StallPut("lettuce", QualityLevel.Standard, 4)).Ok);
        Assert.True(farm.Do(new StallPut("lettuce", QualityLevel.Standard, 2)).Ok); // same stack, no new space
        Assert.True(farm.Do(new StallPut("carrot", QualityLevel.Standard, 3)).Ok);
        Assert.True(farm.Do(new StallPut("potato", QualityLevel.Standard, 3)).Ok);
        Assert.True(farm.Do(new StallPut("turnip", QualityLevel.Standard, 3)).Ok);

        var full = farm.Do(new StallPut("tomato", QualityLevel.Standard, 3));
        Assert.False(full.Ok);
        Assert.Equal("The stall is full. Take something off first.", full.Reason);
        Assert.Equal(3, farm.State.Inventory.Crops.Count("tomato"));
        Assert.Equal(0, farm.State.Inventory.Crops.Count("lettuce"));
        Assert.Equal(6, farm.State.StallStacks.Single(s => s.ItemId == "lettuce").Quantity);

        Assert.True(farm.Do(new StallTake("lettuce", QualityLevel.Standard)).Ok);
        Assert.Equal(6, farm.State.Inventory.Crops.Count("lettuce"));
        Assert.Equal(3, farm.State.StallStacks.Count);
    }

    [Fact]
    public void Stall_TakesFromTheSatchelFirst_ThenTheShed()
    {
        var farm = SaturdayFarm();
        farm.State.Inventory.Satchel.AddUpTo("lettuce", DomainQuality.Standard, 2);
        Stock(farm, "lettuce", 3);

        Assert.True(farm.Do(new StallPut("lettuce", QualityLevel.Standard, 4)).Ok);

        Assert.Equal(0, farm.State.Inventory.Satchel.Count("lettuce"));
        Assert.Equal(1, farm.State.Inventory.Crops.Count("lettuce"));
        Assert.False(farm.Do(new StallPut("lettuce", QualityLevel.Standard, 5)).Ok);
    }

    [Fact]
    public void Stall_RefusesWhatTheMarketDoesNotBuy_AndZero()
    {
        var farm = SaturdayFarm();
        Stock(farm, "timber", 2);

        Assert.False(farm.Do(new StallPut("timber", QualityLevel.Standard, 2)).Ok);
        Assert.False(farm.Do(new StallPut("lettuce", QualityLevel.Standard, 0)).Ok);
    }

    [Fact]
    public void OpenStall_NeedsAMarketDay_AndSomethingToSell()
    {
        var farm = new Farm();
        farm.State.Date = GameDate.Start.AddDays(2); // Tuesday
        Stock(farm, "lettuce", 3);
        farm.Do(new StallPut("lettuce", QualityLevel.Standard, 3));

        var weekday = farm.Do(new OpenStall());
        Assert.False(weekday.Ok);
        Assert.Equal("The market only opens on Saturday and Sunday.", weekday.Reason);

        farm.State.Date = GameDate.Start.AddDays(6);
        farm.State.StallStacks.Clear();
        Assert.Equal("Put something on the stall first.", farm.Do(new OpenStall()).Reason);
    }

    [Fact]
    public void OpenStall_PaysTakings_ReturnsTheUnsold_AndWorksOnceADay()
    {
        var farm = SaturdayFarm();
        Stock(farm, "strawberry", 30);
        Stock(farm, "lettuce", 4, DomainQuality.Fresh);
        farm.Do(new StallPut("strawberry", QualityLevel.Standard, 30));
        farm.Do(new StallPut("lettuce", QualityLevel.Fresh, 4));
        farm.Do(new SetStallPrice(StallPrice.High));
        int before = farm.State.Wallet.Coins;

        Assert.True(farm.Do(new OpenStall()).Ok);

        var report = farm.Last<MarketOpened>().Report;
        Assert.Equal(before + report.Takings, farm.State.Wallet.Coins);
        Assert.Equal(report.Takings, report.Rows.Sum(r => r.Coins));
        Assert.Equal(report.Takings, report.Sales.Sum(s => s.Price));
        Assert.Equal(report.Rows.Sum(r => r.Offered - r.Sold), report.WentBack);
        Assert.Empty(farm.State.StallStacks);
        Assert.Equal(30 - report.Rows[0].Sold, farm.State.Inventory.Crops.Count("strawberry"));
        Assert.Equal(report.Takings, farm.Session.EarnedToday);

        var again = farm.Do(new OpenStall());
        Assert.False(again.Ok);
        Assert.Equal("You've already opened the stall today.", again.Reason);

        // Next market day it works again.
        farm.State.Date = farm.State.Date.Next();
        Stock(farm, "carrot", 2);
        farm.Do(new StallPut("carrot", QualityLevel.Standard, 2));
        Assert.True(farm.Do(new OpenStall()).Ok);
    }

    [Fact]
    public void OpenStall_IsDeterministic_ForTheSameFarm()
    {
        MarketReport Run()
        {
            var farm = SaturdayFarm();
            Stock(farm, "strawberry", 12);
            Stock(farm, "carrot", 12);
            farm.Do(new StallPut("strawberry", QualityLevel.Standard, 12));
            farm.Do(new StallPut("carrot", QualityLevel.Standard, 12));
            farm.Do(new OpenStall());
            return farm.Last<MarketOpened>().Report;
        }

        var a = Run();
        var b = Run();

        Assert.Equal(a.Takings, b.Takings);
        Assert.Equal(a.PreferenceWords, b.PreferenceWords);
        Assert.Equal(a.Sales.Select(s => (s.Visitor, s.ItemId, s.Price)), b.Sales.Select(s => (s.Visitor, s.ItemId, s.Price)));
    }

    [Fact]
    public void ReportedEvents_SeeTheNewSnapshot()
    {
        var farm = SaturdayFarm();
        Stock(farm, "carrot", 3);
        farm.Do(new StallPut("carrot", QualityLevel.Standard, 3));
        long version = farm.Session.Version;
        bool newer = false;
        farm.Session.EventRaised += e => newer |= e is MarketOpened && farm.Session.Version > version;

        farm.Do(new OpenStall());

        Assert.True(newer);
    }

    private static Farm SleptIntoSaturday(ulong seed)
    {
        var farm = new Farm(seed);
        while (farm.State.Date.Weekday != Weekday.Saturday) farm.Do(new Sleep());
        return farm;
    }

    [Fact]
    public void TheFieldGuide_OfAFarm_HasTheTipsAndEveryCrop_WithNoTokensLeft()
    {
        var book = new Farm().Session.FieldGuide();

        Assert.Contains(book.Entries, e => e.Id == "crop.sunflower");
        Assert.Contains(book.Entries, e => e.Id.StartsWith("tip.", StringComparison.Ordinal));
        Assert.DoesNotContain(book.Entries, e => e.Body.Contains("{player}", StringComparison.Ordinal) || e.Body.Contains("{farm}", StringComparison.Ordinal));
    }

    [Fact]
    public void TheNight_FixesSaturdaysCrowdWish_FromWhatThePlayerCanSell()
    {
        var farm = SleptIntoSaturday(2026);

        Assert.Equal(farm.State.Date.DayIndex, farm.State.Flags[GameSession.CrowdDayFlag]);
        Assert.Contains((Simblossom.Domain.Content.MarketCategory)farm.State.Flags[GameSession.CrowdFlag], farm.Session.SellableCategories());
    }

    [Fact]
    public void AnEarlyFarm_IsNeverAskedForFlowers()   // preserves are possible from 0.2.0: a lettuce salad needs only the hearth
    {
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var farm = SleptIntoSaturday(seed);
            string words = farm.Session.BuildStall().PreferenceWords;
            Assert.DoesNotContain("flowers", words);
        }
    }

    [Fact]
    public void TheCrowdWish_StaysTheSameAllDay_EvenWhenThePlayerGetsSomethingNew()
    {
        var farm = SleptIntoSaturday(7);
        string before = farm.Session.BuildStall().PreferenceWords;

        farm.State.BuildingLevels["store"] = 2;
        farm.State.Inventory.Seeds["sunflower"] = 5;
        Stock(farm, "jam_strawberry", 2);

        Assert.Equal(before, farm.Session.BuildStall().PreferenceWords);
    }

    [Fact]
    public void TheCrowdPreference_ShownOnTheStall_IsTheOneTheMarketThenUses()
    {
        var farm = SaturdayFarm();
        Stock(farm, "carrot", 3);
        farm.Do(new StallPut("carrot", QualityLevel.Standard, 3));

        string first = farm.Session.BuildStall().PreferenceWords;
        string second = farm.Session.BuildStall().PreferenceWords; // looking twice uses up nothing
        farm.Do(new OpenStall());

        Assert.Equal(first, second);
        Assert.Equal(first, farm.Last<MarketOpened>().Report.PreferenceWords);
    }

    [Fact]
    public void Shelf_ListsSeedsInSeason_ThenGoods_WithPrices()
    {
        var farm = new Farm();

        var shelf = farm.Session.BuildShelf();

        Assert.Contains(shelf, s => s is { Id: "lettuce", IsSeed: true, Price: > 0 });
        Assert.Contains(shelf, s => s is { Id: "compost", IsSeed: false });
        Assert.Equal(2 * shelf.First(s => s.Id == "lettuce").Price,
            farm.Session.BasketTotal([new BasketEntry("lettuce", true, 2)]));
    }

    [Fact]
    public void ShelfNote_InSummer_AtTheFirstStoreLevel_ExplainsTheEmptySeedShelf()
    {
        var farm = new Farm();
        farm.Session.State.Date = GameDate.Start.AddDays(GameDate.DaysPerSeason); // Summer day 1

        Assert.DoesNotContain(farm.Session.BuildShelf(), s => s.IsSeed);
        Assert.StartsWith("No summer seeds at this store yet. Upgrade the General store to Restocked", farm.Session.ShelfNote());

        farm.Session.State.BuildingLevels["store"] = 2;
        Assert.Null(farm.Session.ShelfNote());
    }

    [Fact]
    public void StallSnapshot_ShowsSpacesPriceAndMarketDay()
    {
        var farm = SaturdayFarm();
        Stock(farm, "strawberry", 5);
        farm.Do(new StallPut("strawberry", QualityLevel.Standard, 5));

        var stall = farm.Session.BuildStall();

        Assert.Equal(4, stall.Spaces);
        Assert.True(stall.MarketDay);
        Assert.False(stall.OpenedToday);
        Assert.Equal(StallPrice.Fair, stall.Price);
        Assert.Equal("Saturday", stall.Weekday);
        Assert.Equal(("strawberry", 5), (stall.Stacks[0].ItemId, stall.Stacks[0].Quantity));
    }
}
