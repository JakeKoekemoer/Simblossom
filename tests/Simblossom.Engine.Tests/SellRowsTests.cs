using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>31.3: the Sell list shows the satchel's stock to choose from, and the shed's stock greyed out with the reason.</summary>
public class SellRowsTests
{
    private static StackSnapshot Stack(string id, int qty, int value = 10, string kind = "Produce") =>
        new(id, id, QualityLevel.Standard, qty, value, kind);

    private static FishRow Fish(int index, FishWhere where) =>
        new(index, "perch", "Perch", 26, 100, 40, 40, 7, where, 30, 40, "", false, "");

    private static InventorySnapshot Inventory(StackSnapshot[]? satchel = null, StackSnapshot[]? shed = null, StackSnapshot[]? crops = null, FishRow[]? fish = null) =>
        new(satchel ?? [], 0, 10, shed ?? [], 0, 20, [], new ToolLevelsSnapshot(1, 1, 1, 1), 0, fish, crops);

    [Fact]
    public void SatchelStock_IsEnabledOnAWeekday()
    {
        var row = Assert.Single(StoreCounterPresenter.SellRows(Inventory([Stack("lettuce", 3)]), weekday: true));
        Assert.Equal(SellSource.Satchel, row.Where);
        Assert.True(row.Enabled);
        Assert.Null(row.Reason);
    }

    [Fact]
    public void ShedStock_IsListedButGreyedOut_WithTheReason()
    {
        var rows = StoreCounterPresenter.SellRows(Inventory(shed: [Stack("potato", 5)], crops: [Stack("lettuce", 2)]), weekday: true);

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.False(r.Enabled));
        Assert.All(rows, r => Assert.Equal(StoreCounterPresenter.ShedReason, r.Reason));
        Assert.Contains(rows, r => r.Where == SellSource.Shed);
        Assert.Contains(rows, r => r.Where == SellSource.CropStore);
    }

    [Fact]
    public void TheSatchelComesFirst_ThenTheShed()
    {
        var rows = StoreCounterPresenter.SellRows(Inventory([Stack("a", 1)], [Stack("b", 1)], [Stack("c", 1)]), weekday: true);
        Assert.Equal(["a", "b", "c"], rows.Select(r => r.ItemId));
    }

    [Fact]
    public void TheSameItemInSatchelAndShed_GivesTwoRows_ThatCanBeToldApart()
    {
        var rows = StoreCounterPresenter.SellRows(Inventory([Stack("lettuce", 1)], crops: [Stack("lettuce", 4)]), weekday: true);
        Assert.Equal(2, rows.Count);
        Assert.NotEqual(rows[0].Id, rows[1].Id);
    }

    [Fact]
    public void AtTheWeekend_NothingIsEnabled_AndTheReasonSaysWhere()
    {
        var rows = StoreCounterPresenter.SellRows(Inventory([Stack("lettuce", 3)]), weekday: false);
        var row = Assert.Single(rows);
        Assert.False(row.Enabled);
        Assert.Equal(StoreCounterPresenter.WeekendRefusal, row.Reason);
    }

    [Fact]
    public void ThingsTheStoreDoesNotBuy_AreNotListed() =>
        Assert.Empty(StoreCounterPresenter.SellRows(Inventory([Stack("timber", 3, value: 0, kind: "Material")]), weekday: true));

    [Fact]
    public void Fish_FollowTheSameRules()
    {
        var rows = StoreCounterPresenter.SellFishRows(Inventory(fish: [Fish(0, FishWhere.Satchel), Fish(1, FishWhere.Storage), Fish(2, FishWhere.Stall)]), weekday: true);

        Assert.Equal(2, rows.Count);   // the stall's fish are not the counter's business
        Assert.True(rows[0].Enabled);
        Assert.False(rows[1].Enabled);
        Assert.Equal(StoreCounterPresenter.ShedReason, rows[1].Reason);
    }

    [Theory]
    [InlineData(5, 0, 1)]
    [InlineData(5, 4, 5)]
    [InlineData(5, 5, 5)]
    [InlineData(0, 0, 0)]
    public void AddingToTheBasket_StopsAtWhatTheSatchelHolds(int held, int inBasket, int expected) =>
        Assert.Equal(expected, StoreCounterPresenter.NextQuantity(held, inBasket));

    [Fact]
    public void TheAllChip_TakesTheWholeStack() =>
        Assert.Equal(7, StoreCounterPresenter.AllQuantity(7));
}
