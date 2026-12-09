using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Tests;

/// <summary>P30.29: items stack; a space holds a stack (20 in the satchel, 50 in storage), fish never stack.</summary>
public class StackingTests
{
    private static PlayerInventory Inv(int satchel = 4, int storage = 3, int satchelStack = 20, int storageStack = 50) =>
        new PlayerInventory(satchel, storage).WithStacks(satchelStack, storageStack);

    [Fact]
    public void ASpace_HoldsAWholeStack()
    {
        var c = new Container(2, stackSize: 20);
        Assert.Equal(20, c.AddUpTo("turnip", Quality.Standard, 20));
        Assert.Equal(1, c.Used);
        Assert.Equal(1, c.Free);
    }

    [Fact]
    public void TwentyOne_NeedTwoSpaces()
    {
        var c = new Container(2, stackSize: 20);
        c.AddUpTo("turnip", Quality.Standard, 21);
        Assert.Equal(2, c.Used);
        Assert.Equal(0, c.Free);
    }

    [Fact]
    public void ThePartialStack_IsFilledBeforeANewSpaceIsUsed()
    {
        var c = new Container(1, stackSize: 20);
        c.AddUpTo("turnip", Quality.Standard, 15);
        Assert.Equal(5, c.AddUpTo("turnip", Quality.Standard, 9));   // only 5 more fit in the one space
        Assert.Equal(20, c.Count("turnip"));
        Assert.Equal(0, c.AddUpTo("turnip", Quality.Standard, 1));
    }

    [Fact]
    public void DifferentQualities_DoNotShareASpace()
    {
        var c = new Container(2, stackSize: 20);
        c.AddUpTo("turnip", Quality.Standard, 3);
        c.AddUpTo("turnip", Quality.Fresh, 3);
        Assert.Equal(2, c.Used);
    }

    [Fact]
    public void Room_CountsThePartialStackAndTheFreeSpaces()
    {
        var c = new Container(3, stackSize: 20);
        c.AddUpTo("turnip", Quality.Standard, 15);
        Assert.Equal(5 + 2 * 20, c.Room("turnip", Quality.Standard));
    }

    [Fact]
    public void RemovingSome_FreesASpaceOnlyWhenAStackEmpties()
    {
        var c = new Container(2, stackSize: 20);
        c.AddUpTo("turnip", Quality.Standard, 30);
        c.Remove("turnip", Quality.Standard, 5);
        Assert.Equal(2, c.Used);
        c.Remove("turnip", Quality.Standard, 6);
        Assert.Equal(1, c.Used);
    }

    [Fact]
    public void FishReserveWholeSpaces()
    {
        var c = new Container(3, stackSize: 20) { Reserved = 2 };
        Assert.Equal(1, c.Free);
        Assert.Equal(20, c.AddUpTo("turnip", Quality.Standard, 50));
    }

    [Fact]
    public void TheDefaultStack_IsOne_SoOlderCodeKeepsItsMeaning()
    {
        var c = new Container(5);
        Assert.Equal(1, c.StackSize);
        Assert.Equal(5, c.AddUpTo("turnip", Quality.Standard, 9));
    }

    [Fact]
    public void Add_FillsTheSatchelThenTheShed_ByStacks()
    {
        var inv = Inv(satchel: 1, storage: 1);   // 20 + 50
        var outcome = InventoryService.Add(inv, "turnip", Quality.Standard, 60);
        Assert.True(outcome.Result.Ok);
        Assert.Equal((20, 40), (outcome.ToSatchel, outcome.ToStorage));
        Assert.Contains("sent to the shed", outcome.Result.Note);
    }

    [Fact]
    public void Add_IsRefusedWhenThereIsNotRoomForAll()
    {
        var inv = Inv(satchel: 1, storage: 1);
        var outcome = InventoryService.Add(inv, "turnip", Quality.Standard, 71);
        Assert.False(outcome.Result.Ok);
        Assert.Equal(0, inv.Satchel.Count("turnip") + inv.Storage.Count("turnip"));
    }

    [Fact]
    public void MovingAStack_ToTheShed_FitsMoreThanTheSatchelHeld()
    {
        var inv = Inv(satchel: 2, storage: 1);
        inv.Satchel.AddUpTo("turnip", Quality.Standard, 35);
        var result = InventoryService.MoveStack(inv, fromSatchel: true, "turnip", Quality.Standard);
        Assert.True(result.Ok);
        Assert.Equal(0, inv.Satchel.Count("turnip"));
        Assert.Equal(35, inv.Storage.Count("turnip"));
    }

    [Fact]
    public void AnyRoom_IsASafeLowerBound_InItems()
    {
        var inv = Inv(satchel: 2, storage: 1);
        Assert.Equal(2 * 20 + 1 * 50, InventoryService.AnyRoom(inv));
    }
}

internal static class InventoryTestExtensions
{
    public static PlayerInventory WithStacks(this PlayerInventory inventory, int satchel, int storage)
    {
        inventory.Satchel.StackSize = satchel;
        inventory.Storage.StackSize = storage;
        inventory.Crops.StackSize = storage;
        inventory.Crops.Capacity = 1;
        return inventory;
    }
}
