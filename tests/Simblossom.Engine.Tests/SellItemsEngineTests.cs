using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests;

/// <summary>31.3: selling from a list. The player picks lines, sees the total, then confirms, like buying.</summary>
public class SellItemsEngineTests
{
    private static Farm Weekday()
    {
        var farm = new Farm();
        farm.State.Date = GameDate.Start.AddDays(1);   // a Monday
        return farm;
    }

    private static SellItems Sell(string id, int quantity, params int[] fish) =>
        new([new SellEntry(id, QualityLevel.Standard, quantity)], fish);

    [Fact]
    public void ASale_PaysForTheChosenQuantity_AndKeepsTheRest()
    {
        var farm = Weekday();
        InventoryService.Add(farm.State.Inventory, "lettuce", Simblossom.Domain.Content.Quality.Standard, 5);
        int before = farm.State.Wallet.Coins;
        int expected = farm.Session.SellTotal(Sell("lettuce", 3));

        var result = farm.Do(Sell("lettuce", 3));

        Assert.True(result.Ok, result.Reason);
        Assert.True(expected > 0);
        Assert.Equal(before + expected, farm.State.Wallet.Coins);
        Assert.Equal(2, farm.State.Inventory.Satchel.Count("lettuce"));
    }

    [Fact]
    public void ASale_RaisesSold_AndCountsForTheTutorialAndStory()
    {
        var farm = Weekday();
        InventoryService.Add(farm.State.Inventory, "lettuce", Simblossom.Domain.Content.Quality.Standard, 2);

        farm.Do(Sell("lettuce", 2));

        var sold = Assert.Single(farm.Events.OfType<Sold>());
        Assert.Equal(("lettuce", 2), (sold.ItemId, sold.Quantity));
        Assert.Equal(2, farm.State.Flags.GetValueOrDefault(Stats.Sold));
        Assert.Equal(2, farm.State.Flags.GetValueOrDefault(Stats.SoldOf("lettuce")));
    }

    [Fact]
    public void StockInTheShed_CannotBeSold_AndNothingMoves()
    {
        var farm = Weekday();
        farm.State.Inventory.Crops.AddUpTo("lettuce", Simblossom.Domain.Content.Quality.Standard, 4);
        int before = farm.State.Wallet.Coins;

        var result = farm.Do(Sell("lettuce", 2));

        Assert.False(result.Ok);
        Assert.Equal(before, farm.State.Wallet.Coins);
        Assert.Equal(4, farm.State.Inventory.Crops.Count("lettuce"));
    }

    [Fact]
    public void AtTheWeekend_ASaleIsRefused()
    {
        var farm = new Farm();
        farm.State.Date = GameDate.Start;   // a Sunday
        InventoryService.Add(farm.State.Inventory, "lettuce", Simblossom.Domain.Content.Quality.Standard, 2);

        Assert.False(farm.Do(Sell("lettuce", 1)).Ok);
        Assert.Equal(2, farm.State.Inventory.Satchel.Count("lettuce"));
    }

    [Fact]
    public void FishAreSoldFromTheSameList_AndALaterIndexDoesNotShiftAnEarlierOne()
    {
        var farm = Weekday();
        foreach (string species in new[] { "perch", "perch", "perch" })
            FishInventory.Keep(farm.State.Inventory, new FishInstance(species, 26, new FishColour(100, 40, 40), 7, 0));
        int expected = farm.Session.Snapshot.Inventory.FishList[0].StorePrice + farm.Session.Snapshot.Inventory.FishList[2].StorePrice;
        int before = farm.State.Wallet.Coins;

        var result = farm.Do(new SellItems([], [0, 2]));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(before + expected, farm.State.Wallet.Coins);
        Assert.Single(farm.State.Inventory.Fish);
    }

    [Fact]
    public void ABadFishIndex_RefusesTheWholeSale()
    {
        var farm = Weekday();
        InventoryService.Add(farm.State.Inventory, "lettuce", Simblossom.Domain.Content.Quality.Standard, 2);

        var result = farm.Do(new SellItems([new SellEntry("lettuce", QualityLevel.Standard, 2)], [7]));

        Assert.False(result.Ok);
        Assert.Equal(2, farm.State.Inventory.Satchel.Count("lettuce"));
    }

    [Fact]
    public void TheTotalShownEqualsTheCoinsPaid()
    {
        var farm = Weekday();
        InventoryService.Add(farm.State.Inventory, "lettuce", Simblossom.Domain.Content.Quality.Standard, 7);
        var command = Sell("lettuce", 7);
        int shown = farm.Session.SellTotal(command);
        int before = farm.State.Wallet.Coins;

        farm.Do(command);

        Assert.Equal(shown, farm.State.Wallet.Coins - before);
    }
}
