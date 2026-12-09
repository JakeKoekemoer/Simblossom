using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Tests.Economy;

public class PricingServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Theory]
    [InlineData("lettuce", Quality.Standard, 11)]
    [InlineData("lettuce", Quality.Fresh, 14)]        // 11 × 1.25 = 13.75
    [InlineData("lettuce", Quality.Exceptional, 18)]  // 11 × 1.60 = 17.6
    [InlineData("strawberry", Quality.Standard, 24)]
    [InlineData("strawberry", Quality.Fresh, 30)]
    [InlineData("strawberry", Quality.Exceptional, 38)] // 38.4
    [InlineData("potato", Quality.Fresh, 13)]         // 12.5 rounds away from zero
    [InlineData("egg", Quality.Standard, 9)]
    public void Wholesale_IsBaseTimesQuality(string itemId, Quality quality, int expected)
    {
        Assert.Equal(expected, PricingService.Wholesale(Content.Item(itemId), quality, storeLevel: 1, Content));
    }

    [Theory]
    [InlineData(1, 24)]
    [InlineData(2, 24)]
    [InlineData(3, 26)] // 24 × 1.10 = 26.4
    [InlineData(5, 26)]
    public void TheProduceAnnex_AddsTenPercent_FromStoreLevelThree(int storeLevel, int expected)
    {
        Assert.Equal(expected, PricingService.Wholesale(Content.Item("strawberry"), Quality.Standard, storeLevel, Content));
    }

    [Fact]
    public void Rounding_HappensOnce_AtTheEnd()
    {
        // 11 × 1.25 × 1.10 = 15.125 → 15. Rounding 13.75 to 14 first would give 15.4 → 15 too,
        // so use a case where the order matters: 9 × 1.25 × 1.10 = 12.375 → 12 (not 11.25→11→12.1→12)…
        // turnip Exceptional with annex: 9 × 1.6 × 1.1 = 15.84 → 16; rounding 14.4 → 14 first would give 15.4 → 15.
        Assert.Equal(16, PricingService.Wholesale(Content.Item("turnip"), Quality.Exceptional, 3, Content));
    }

    [Theory]
    [InlineData(PriceSetting.Low, 27)]   // 32 × 0.85 = 27.2
    [InlineData(PriceSetting.Fair, 32)]
    [InlineData(PriceSetting.High, 38)]  // 38.4
    public void Market_IsBaseTimesPriceSetting(PriceSetting setting, int expected)
    {
        Assert.Equal(expected, PricingService.Market(Content.Item("strawberry"), Quality.Standard, setting, Content));
    }

    [Fact]
    public void Market_CombinesQualityAndSetting()
    {
        // 32 × 1.60 × 1.20 = 61.44
        Assert.Equal(61, PricingService.Market(Content.Item("strawberry"), Quality.Exceptional, PriceSetting.High, Content));
        // 14 × 1.25 × 0.85 = 14.875
        Assert.Equal(15, PricingService.Market(Content.Item("lettuce"), Quality.Fresh, PriceSetting.Low, Content));
    }

    [Fact]
    public void TheMarket_AlwaysPaysAtLeastWhatTheStoreDoes_AtAFairPrice()
    {
        foreach (var item in Content.Items.Values.Where(i => i.CanBeSold))
            foreach (Quality q in Enum.GetValues<Quality>())
                Assert.True(PricingService.Market(item, q, PriceSetting.Fair, Content) >= PricingService.Wholesale(item, q, 1, Content), item.Id);
    }

    [Theory]
    [InlineData(5, 2, 3)]   // 2.5 → 3
    [InlineData(7, 2, 4)]   // 3.5 → 4
    [InlineData(4, 2, 2)]
    [InlineData(-5, 2, -3)]
    [InlineData(149, 100, 1)]
    [InlineData(150, 100, 2)]
    public void RoundDivide_RoundsHalvesAwayFromZero(long numerator, long denominator, int expected)
    {
        Assert.Equal(expected, PricingService.RoundDivide(numerator, denominator));
    }
}

public class StoreCatalogTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void StoreLevelOne_InSpring_SellsFourSeeds()
    {
        var seeds = StoreCatalog.Seeds(Season.Spring, 1, Content).Select(c => c.Id);

        Assert.Equal(["turnip", "lettuce", "carrot", "potato"], seeds);
    }

    [Fact]
    public void StoreLevelOne_InSummer_HasNoSeeds_ButLevelTwoDoes()
    {
        Assert.Empty(StoreCatalog.Seeds(Season.Summer, 1, Content));
        Assert.Equal(["corn", "tomato", "sunflower", "strawberry", "blueberry"], StoreCatalog.Seeds(Season.Summer, 2, Content).Select(c => c.Id));
    }

    [Fact]
    public void SeedNote_SummerAtLevelOne_SaysThereAreNoSeedsYet_AndWhatRestockedSells()
    {
        Assert.Equal(
            "No summer seeds at this store yet. Upgrade the General store to Restocked to sell corn, tomato, sunflower, strawberry and blueberry.",
            StoreCatalog.SeedNote(Season.Summer, 1, Content));
    }

    [Fact]
    public void SeedNote_SpringAtLevelOne_SaysWhatRestockedAdds()
    {
        Assert.Equal(
            "Upgrade the General store to Restocked to add sunflower, strawberry and blueberry.",
            StoreCatalog.SeedNote(Season.Spring, 1, Content));
    }

    [Theory]
    [InlineData(Season.Summer, 2)]
    [InlineData(Season.Spring, 3)]
    [InlineData(Season.Winter, 1)]
    public void SeedNote_IsEmpty_WhenNoHigherLevelSellsMore(Season season, int level)
    {
        Assert.Null(StoreCatalog.SeedNote(season, level, Content));
    }

    [Fact]
    public void Winter_SellsOnlyTurnipAndCarrot()
    {
        Assert.Equal(["turnip", "carrot"], StoreCatalog.Seeds(Season.Winter, 5, Content).Select(c => c.Id));
    }

    [Fact]
    public void Goods_TimberStonePaintCompostPanel_FromTheStart_IronAndWickerFromLevelTwo()
    {
        var level1 = StoreCatalog.Goods(1, Content).Select(i => i.Id).Order().ToArray();
        var level2 = StoreCatalog.Goods(2, Content).Select(i => i.Id).Order().ToArray();

        Assert.Equal(["compost", "fence_panel", "paint", "stone", "timber"], level1);
        Assert.Equal(["bunting", "compost", "fence_panel", "iron", "paint", "stepping_stones", "stone", "timber", "wicker"], level2); // bunting and stepping stones: SB-19
    }

    [Fact]
    public void UnitPrice_IsNull_ForThingsTheStoreDoesNotSellToday()
    {
        Assert.Equal(10, StoreCatalog.UnitPrice(new BasketLine("lettuce", true, 1), Season.Spring, 1, Content));
        Assert.Null(StoreCatalog.UnitPrice(new BasketLine("lettuce", true, 1), Season.Summer, 1, Content));    // out of season
        Assert.Null(StoreCatalog.UnitPrice(new BasketLine("strawberry", true, 1), Season.Spring, 1, Content)); // store too small
        Assert.Null(StoreCatalog.UnitPrice(new BasketLine("iron", false, 1), Season.Spring, 1, Content));
        Assert.Null(StoreCatalog.UnitPrice(new BasketLine("egg", false, 1), Season.Spring, 5, Content));       // never sold
    }

    [Fact]
    public void APriceOverride_Applies_TimberAtFourWithTheTimberYard()
    {
        var overrides = new Dictionary<string, int> { ["timber"] = 4 };

        Assert.Equal(4, StoreCatalog.UnitPrice(new BasketLine("timber", false, 1), Season.Spring, 1, Content, overrides));
        Assert.Equal(6, StoreCatalog.UnitPrice(new BasketLine("timber", false, 1), Season.Spring, 1, Content));
    }
}

public class TransactionServiceTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static readonly GameDate Monday = new(1, Season.Spring, 2);
    private static readonly GameDate Saturday = new(1, Season.Spring, 7);

    private static PlayerInventory Inventory() => new(40, 60);

    [Fact]
    public void Buy_TakesCoins_AndGivesSeedsAndGoods()
    {
        var wallet = new Wallet(150);
        var inv = Inventory();
        BasketLine[] basket = [new("lettuce", true, 3), new("compost", false, 2)];

        var result = TransactionService.Buy(wallet, inv, basket, Season.Spring, 1, Content);

        Assert.True(result.Ok);
        Assert.Equal(150 - 30 - 30, wallet.Coins);
        Assert.Equal(3, inv.SeedCount("lettuce"));
        Assert.Equal(2, inv.Satchel.Count("compost"));
    }

    [Fact]
    public void BasketTotal_AddsUpTheLines()
    {
        BasketLine[] basket = [new("lettuce", true, 3), new("potato", true, 1), new("timber", false, 5)];

        Assert.Equal(30 + 12 + 30, TransactionService.BasketTotal(basket, Season.Spring, 1, Content));
    }

    [Fact]
    public void Buy_TooCostly_IsRefused_WithTheMissingAmount_AndNothingChanges()
    {
        var wallet = new Wallet(25);
        var inv = Inventory();

        var result = TransactionService.Buy(wallet, inv, [new("lettuce", true, 3)], Season.Spring, 1, Content);

        Assert.False(result.Ok);
        Assert.Equal("You need 5 more coins.", result.Reason);
        Assert.Equal(25, wallet.Coins);
        Assert.Equal(0, inv.SeedCount("lettuce"));
    }

    [Fact]
    public void Buy_WithExactlyEnough_Works_AndLeavesZero()
    {
        var wallet = new Wallet(30);

        Assert.True(TransactionService.Buy(wallet, Inventory(), [new("lettuce", true, 3)], Season.Spring, 1, Content).Ok);
        Assert.Equal(0, wallet.Coins);
    }

    [Fact]
    public void Buy_AnEmptyBasket_IsRefused()
    {
        var result = TransactionService.Buy(new Wallet(100), Inventory(), [], Season.Spring, 1, Content);

        Assert.False(result.Ok);
        Assert.Equal("Your basket is empty.", result.Reason);
    }

    [Fact]
    public void Buy_SomethingNotOnTheShelves_IsRefused()
    {
        var result = TransactionService.Buy(new Wallet(500), Inventory(), [new("tomato", true, 1)], Season.Spring, 2, Content);

        Assert.False(result.Ok);
    }

    [Fact]
    public void Buy_GoodsWithNoRoomAnywhere_IsRefused_ButSeedsAlwaysFit()
    {
        var wallet = new Wallet(500);
        var inv = new PlayerInventory(1, 0);
        InventoryService.Add(inv, "egg", Quality.Standard, 1);

        Assert.False(TransactionService.Buy(wallet, inv, [new("compost", false, 1)], Season.Spring, 1, Content).Ok);
        Assert.Equal(500, wallet.Coins);
        Assert.True(TransactionService.Buy(wallet, inv, [new("lettuce", true, 5)], Season.Spring, 1, Content).Ok);
    }

    [Fact]
    public void Buy_GoodsOverflowToTheShed_WithANote()
    {
        var wallet = new Wallet(500);
        var inv = new PlayerInventory(2, 60);

        var result = TransactionService.Buy(wallet, inv, [new("timber", false, 5)], Season.Spring, 1, Content);

        Assert.True(result.Ok);
        Assert.Equal("Satchel full · 3 sent to the shed", result.Note);
        Assert.Equal(5, inv.CountEverywhere("timber"));
    }

    [Fact]
    public void SellStack_OnAWeekday_PaysWholesaleTimesQuality_ForTheWholeStack()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "strawberry", Quality.Fresh, 4);

        var sale = TransactionService.SellStack(wallet, inv, "strawberry", Quality.Fresh, Monday, 1, Content);

        Assert.True(sale.Result.Ok);
        Assert.Equal((120, 4), (sale.Coins, sale.Quantity)); // 30 each
        Assert.Equal(120, wallet.Coins);
        Assert.Equal(0, inv.Satchel.Count("strawberry"));
    }

    [Fact]
    public void SellStack_OnTheWeekend_IsRefused_WithTheDesignsWords()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "strawberry", Quality.Fresh, 4);

        var sale = TransactionService.SellStack(wallet, inv, "strawberry", Quality.Fresh, Saturday, 1, Content);

        Assert.False(sale.Result.Ok);
        Assert.Equal("The store buys produce and fish on weekdays. At the weekend, sell them at the market stall.", sale.Result.Reason);
        Assert.Equal(0, wallet.Coins);
        Assert.Equal(4, inv.Satchel.Count("strawberry"));
    }

    [Fact]
    public void SellStack_HasNoDailyLimit()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        for (int i = 0; i < 5; i++)
        {
            InventoryService.Add(inv, "potato", Quality.Standard, 40);
            Assert.True(TransactionService.SellStack(wallet, inv, "potato", Quality.Standard, Monday, 1, Content).Result.Ok);
        }

        Assert.Equal(5 * 40 * 10, wallet.Coins);
    }

    // ---- 31.3: selling from a list, like buying ----

    [Fact]
    public void SellItems_PaysOnlyForTheQuantityChosen_AndLeavesTheRest()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "strawberry", Quality.Fresh, 4);

        var sale = TransactionService.SellItems(wallet, inv, [new SellLine("strawberry", Quality.Fresh, 3)], Monday, 1, Content);

        Assert.True(sale.Result.Ok);
        Assert.Equal((90, 3), (sale.Coins, sale.Quantity)); // 30 each
        Assert.Equal(90, wallet.Coins);
        Assert.Equal(1, inv.Satchel.Count("strawberry"));
    }

    [Fact]
    public void SellItems_OnTheWeekend_IsRefused_AndNothingMoves()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "strawberry", Quality.Fresh, 4);

        var sale = TransactionService.SellItems(wallet, inv, [new SellLine("strawberry", Quality.Fresh, 2)], Saturday, 1, Content);

        Assert.False(sale.Result.Ok);
        Assert.Equal(TransactionService.WeekendSelling, sale.Result.Reason);
        Assert.Equal(0, wallet.Coins);
        Assert.Equal(4, inv.Satchel.Count("strawberry"));
    }

    [Fact]
    public void SellItems_NeverTouchesTheShed()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        inv.Storage.AddUpTo("potato", Quality.Standard, 5);

        var sale = TransactionService.SellItems(wallet, inv, [new SellLine("potato", Quality.Standard, 2)], Monday, 1, Content);

        Assert.False(sale.Result.Ok);
        Assert.Contains("satchel", sale.Result.Reason);
        Assert.Equal(5, inv.Storage.Count("potato"));
        Assert.Equal(0, wallet.Coins);
    }

    [Fact]
    public void SellItems_AskingForMoreThanTheSatchelHolds_IsRefused()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "potato", Quality.Standard, 2);

        var sale = TransactionService.SellItems(wallet, inv, [new SellLine("potato", Quality.Standard, 3)], Monday, 1, Content);

        Assert.False(sale.Result.Ok);
        Assert.Equal(2, inv.Satchel.Count("potato"));
    }

    [Fact]
    public void SellItems_IsAllOrNothing_AcrossLines()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "potato", Quality.Standard, 5);

        var sale = TransactionService.SellItems(wallet, inv,
            [new SellLine("potato", Quality.Standard, 2), new SellLine("strawberry", Quality.Fresh, 1)], Monday, 1, Content);

        Assert.False(sale.Result.Ok);
        Assert.Equal(5, inv.Satchel.Count("potato"));   // the good line was not sold either
        Assert.Equal(0, wallet.Coins);
    }

    [Fact]
    public void SellItems_RoundsOncePerLine_AsSellStackDoes()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "lettuce", Quality.Standard, 7);

        var total = TransactionService.SaleTotal([new SellLine("lettuce", Quality.Standard, 7)], 1, Content, 920);
        var sale = TransactionService.SellItems(wallet, inv, [new SellLine("lettuce", Quality.Standard, 7)], Monday, 1, Content, 920);

        Assert.Equal(total, sale.Coins);
        Assert.Equal(PricingService.WholesaleTotal(Content.Item("lettuce"), Quality.Standard, 1, 7, 920, Content), sale.Coins);
    }

    [Fact]
    public void SellItems_WithNothingChosen_IsRefused()
    {
        var sale = TransactionService.SellItems(new Wallet(0), Inventory(), [], Monday, 1, Content);
        Assert.False(sale.Result.Ok);
    }

    [Fact]
    public void SellItems_TwoLinesOfTheSameStack_AreCountedTogether()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "potato", Quality.Standard, 3);

        var sale = TransactionService.SellItems(wallet, inv,
            [new SellLine("potato", Quality.Standard, 2), new SellLine("potato", Quality.Standard, 2)], Monday, 1, Content);

        Assert.False(sale.Result.Ok);   // 4 asked, 3 held
        Assert.Equal(3, inv.Satchel.Count("potato"));
    }

    [Fact]
    public void SellStack_OnlySellsThatQuality()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        InventoryService.Add(inv, "lettuce", Quality.Standard, 2);
        InventoryService.Add(inv, "lettuce", Quality.Exceptional, 1);

        TransactionService.SellStack(wallet, inv, "lettuce", Quality.Exceptional, Monday, 1, Content);

        Assert.Equal(18, wallet.Coins);
        Assert.Equal(2, inv.Satchel.Count("lettuce"));
    }

    [Fact]
    public void Materials_CannotBeSold()
    {
        var inv = Inventory();
        InventoryService.Add(inv, "timber", Quality.Standard, 3);

        var sale = TransactionService.SellStack(new Wallet(0), inv, "timber", Quality.Standard, Monday, 1, Content);

        Assert.False(sale.Result.Ok);
        Assert.Equal("The store doesn't buy that.", sale.Result.Reason);
    }

    [Fact]
    public void SaleValue_IsWhatSellAllShows()
    {
        Assert.Equal(33, TransactionService.SaleValue(new ItemStack("lettuce", Quality.Standard, 3), 1, Content));
        Assert.Equal(79, TransactionService.SaleValue(new ItemStack("strawberry", Quality.Standard, 3), 3, Content)); // annex: 3 x 24 x 1.1 = 79.2, rounded once for the line (SB-20)
    }

    [Fact]
    public void Pay_TakesTheCost_OrSaysHowMuchIsMissing()
    {
        var wallet = new Wallet(250);

        Assert.True(TransactionService.Pay(wallet, 200).Ok);
        Assert.Equal(50, wallet.Coins);

        var refused = TransactionService.Pay(wallet, 600);
        Assert.False(refused.Ok);
        Assert.Equal("You need 550 more coins.", refused.Reason);
        Assert.Equal(50, wallet.Coins);
    }

    [Fact]
    public void FirstHarvest_PaysForItself()
    {
        // 12 lettuce seeds (a gift) give at least 24 Fresh lettuce: 24 x 11 x 1.25 = 330 coins at the counter (rounded once for the line, SB-20).
        var wallet = new Wallet(150);
        var inv = Inventory();
        InventoryService.Add(inv, "lettuce", Quality.Fresh, 24);

        TransactionService.SellStack(wallet, inv, "lettuce", Quality.Fresh, Monday, 1, Content);

        Assert.Equal(150 + 330, wallet.Coins);
    }
}
