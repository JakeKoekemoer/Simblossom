using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Tests;

/// <summary>P30.30: crops, fruit and flowers have a store of their own; goods and materials keep the shed.</summary>
public class CropStoreTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static PlayerInventory Inv(int satchel = 1, int shed = 1, int crops = 1)
    {
        var inv = new PlayerInventory(satchel, shed, crops);
        InventoryService.Configure(inv, Content);
        return inv;
    }

    [Fact]
    public void ACropThatOverflowsTheSatchel_GoesToTheCropStore()
    {
        var inv = Inv();
        var outcome = InventoryService.Add(inv, "turnip", Quality.Standard, 30);

        Assert.True(outcome.Result.Ok);
        Assert.Equal(20, inv.Satchel.Count("turnip"));
        Assert.Equal(10, inv.Crops.Count("turnip"));
        Assert.Equal(0, inv.Storage.Count("turnip"));
        Assert.Contains("crop store", outcome.Result.Note);
    }

    [Fact]
    public void Goods_StillOverflowToTheShed()
    {
        var inv = Inv();
        InventoryService.Add(inv, "timber", Quality.Standard, 30);

        Assert.Equal(10, inv.Storage.Count("timber"));
        Assert.Equal(0, inv.Crops.Count("timber"));
    }

    [Fact]
    public void ACrop_IsRefused_WhenTheCropStoreIsFull_EvenWithRoomInTheShed()
    {
        var inv = Inv(satchel: 1, shed: 10, crops: 1);
        var outcome = InventoryService.Add(inv, "turnip", Quality.Standard, 20 + 50 + 1);

        Assert.False(outcome.Result.Ok);
        Assert.Equal(0, inv.Satchel.Count("turnip"));
    }

    [Fact]
    public void TheCropStoreIsNotRoomForGoods()
    {
        var inv = Inv(satchel: 1, shed: 1, crops: 5);
        Assert.False(InventoryService.Add(inv, "timber", Quality.Standard, 20 + 50 + 1).Result.Ok);
    }

    [Fact]
    public void AddToStorageFirst_PutsCropsInTheCropStore()
    {
        var inv = Inv();
        InventoryService.AddToStorageFirst(inv, "turnip", Quality.Standard, 5);
        Assert.Equal(5, inv.Crops.Count("turnip"));
    }

    [Fact]
    public void MovingAStack_FromTheStorageSide_FindsTheCropInTheCropStore()
    {
        var inv = Inv(satchel: 2);
        inv.Crops.AddUpTo("turnip", Quality.Standard, 12);

        var result = InventoryService.MoveStack(inv, fromSatchel: false, "turnip", Quality.Standard);

        Assert.True(result.Ok);
        Assert.Equal(12, inv.Satchel.Count("turnip"));
        Assert.Equal(0, inv.Crops.Count("turnip"));
    }

    [Fact]
    public void MovingACrop_FromTheSatchel_GoesToTheCropStore()
    {
        var inv = Inv();
        inv.Satchel.AddUpTo("turnip", Quality.Standard, 7);

        Assert.True(InventoryService.MoveStack(inv, fromSatchel: true, "turnip", Quality.Standard).Ok);
        Assert.Equal(7, inv.Crops.Count("turnip"));
    }

    [Fact]
    public void StoreAllProduce_SendsCropsToTheCropStore_AndGatheredGoodsToTheShed()
    {
        var inv = Inv(satchel: 3);
        inv.Satchel.AddUpTo("turnip", Quality.Standard, 4);
        inv.Satchel.AddUpTo("egg", Quality.Standard, 2);

        var (moved, left) = InventoryService.StoreAllProduce(inv, Content);

        Assert.Equal((6, 0), (moved, left));
        Assert.Equal(4, inv.Crops.Count("turnip"));
        Assert.Equal(2, inv.Storage.Count("egg"));
    }

    [Fact]
    public void CountEverywhere_AndTake_SeeTheCropStore()
    {
        var inv = Inv();
        inv.Satchel.AddUpTo("turnip", Quality.Standard, 3);
        inv.Crops.AddUpTo("turnip", Quality.Standard, 4);

        Assert.Equal(7, inv.CountEverywhere("turnip"));
        var taken = InventoryService.Take(inv, "turnip", 6);
        Assert.NotNull(taken);
        Assert.Equal(1, inv.CountEverywhere("turnip"));
    }

    [Theory]
    [InlineData(1, 16)]
    [InlineData(3, 36)]
    [InlineData(5, 80)]
    public void CropStoreSize_FollowsTheShedLevel(int level, int expected) =>
        Assert.Equal(expected, InventoryService.CropCapacity(level, Content));
}
