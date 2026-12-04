using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;

namespace Simblossom.Engine.Tests;

/// <summary>SB-20: the farm's charm changes what produce sells for, on the screen and in the till, and the hint line says why.</summary>
public class CharmPricingEngineTests
{
    private static CharmSnapshot Snap(int score, string label, int index, int percent) => new(score, label, index, percent, [], null, null);

    [Fact]
    public void ANeglectedOrUntidyFarm_SaysWhyPricesAreDown()
    {
        Assert.Equal("Prices −9% · your farm looks Untidy. Tidy up to earn more.", CharmPricing.Hint(Snap(-45, "Untidy", 1, -9)));
        Assert.Equal("Prices −20% · your farm looks Neglected. Tidy up to earn more.", CharmPricing.Hint(Snap(-100, "Neglected", 0, -20)));
    }

    [Fact]
    public void ATidyOrBetterFarm_SaysPricesAreUp()
    {
        Assert.Equal("Prices +6% · your farm looks Lovely.", CharmPricing.Hint(Snap(30, "Lovely", 4, 6)));
        Assert.Equal("Prices +20% · your farm looks Charming.", CharmPricing.Hint(Snap(120, "Charming", 5, 20)));
    }

    [Fact]
    public void APlainFarm_ShowsNoHint() => Assert.Null(CharmPricing.Hint(Snap(4, "Plain", 2, 1)));

    [Fact]
    public void MarketFeedback_AppearsOnlyWhenCharmIsPositive()
    {
        Assert.Equal("Shoppers liked the look of your farm.", CharmPricing.MarketFeedback(Snap(30, "Tidy", 3, 6)));
        Assert.Equal("", CharmPricing.MarketFeedback(Snap(0, "Plain", 2, 0)));
        Assert.Equal("", CharmPricing.MarketFeedback(Snap(-30, "Untidy", 1, -6)));
    }

    private static Farm WeekdayFarm()
    {
        var farm = new Farm();
        while (!farm.State.Date.IsStoreBuyingDay) farm.State.Date = farm.State.Date.Next();
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 7);
        farm.Session.Touch();
        return farm;
    }

    [Fact]
    public void SellingAtTheCounter_PaysTheCharmPrice_ThatTheSatchelShowed()
    {
        var farm = WeekdayFarm();
        int perMille = farm.Session.Charm.MultiplierPerMille;
        int expected = PricingService.WholesaleTotal(Farm.Content.Item("lettuce"), Quality.Standard, 1, 7, perMille, Farm.Content);
        var shown = farm.Session.Snapshot.Inventory.Satchel.Single(s => s.ItemId == "lettuce").SellValue;
        int before = farm.State.Wallet.Coins;

        Assert.True(farm.Do(new SellStack("lettuce", QualityLevel.Standard)).Ok);

        Assert.Equal(expected, shown);
        Assert.Equal(before + expected, farm.State.Wallet.Coins);
        Assert.NotEqual(7 * 11, expected); // the farm is not at neutral charm
    }

    [Fact]
    public void TheFarmStand_SellsAtTheCharmPriceOvernight()
    {
        var farm = new Farm();
        farm.State.Flags[Simblossom.Domain.Construction.AnimalService.StandBuilt] = 1;
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 4);
        Assert.True(Simblossom.Domain.Construction.AnimalService.Stock(farm.State, Farm.Content, "lettuce", Quality.Standard, 4).Ok);
        int perMille = farm.Session.Charm.MultiplierPerMille;
        int expected = PricingService.WholesaleTotal(Farm.Content.Item("lettuce"), Quality.Standard, 1, 4, perMille, Farm.Content);
        int before = farm.State.Wallet.Coins;

        farm.Do(new Sleep());

        Assert.Equal(before + expected, farm.State.Wallet.Coins);
    }

    [Fact]
    public void TheStallPrices_ShowTheCharmPrice()
    {
        var farm = new Farm();
        farm.State.StallStacks.Add(new Simblossom.Domain.Market.StallStack("strawberry", Quality.Standard, 3));
        farm.Session.Touch();
        int perMille = farm.Session.Charm.MultiplierPerMille;
        int expected = PricingService.Market(Farm.Content.Item("strawberry"), Quality.Standard, farm.State.StallPrice, Farm.Content, perMille);

        var stall = farm.Session.BuildStall();

        Assert.Equal(expected, stall.Stacks.Single().SellValue);
    }
}
