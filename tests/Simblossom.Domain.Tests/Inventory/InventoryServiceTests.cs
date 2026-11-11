using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Inventory;

public class InventoryServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static PlayerInventory New(int satchel = 40, int storage = 60) => new(satchel, storage);

    [Theory]
    [InlineData(1, 40)]
    [InlineData(2, 60)]
    [InlineData(3, 80)]
    public void SatchelSizes(int level, int expected)
    {
        Assert.Equal(expected, InventoryService.SatchelCapacity(level, Content));
    }

    [Theory]
    [InlineData(1, 0, 0, 60)]
    [InlineData(2, 0, 0, 120)]
    [InlineData(3, 0, 0, 200)]
    [InlineData(4, 0, 0, 320)]
    [InlineData(5, 0, 0, 500)]
    [InlineData(1, 1, 0, 120)]  // +60 per storage shed built on a lot
    [InlineData(1, 0, 2, 100)]  // +20 per harvest crates
    [InlineData(2, 2, 1, 260)]
    public void StorageSizes(int shedLevel, int sheds, int crates, int expected)
    {
        Assert.Equal(expected, InventoryService.StorageCapacity(shedLevel, sheds, crates, Content));
    }

    [Fact]
    public void EveryItem_UsesOneSpace()
    {
        var inv = New();

        InventoryService.Add(inv, "lettuce", Quality.Standard, 7);
        InventoryService.Add(inv, "timber", Quality.Standard, 5);

        Assert.Equal(12, inv.Satchel.Used);
        Assert.Equal(28, inv.Satchel.Free);
    }

    [Fact]
    public void Stacks_ArePerItemAndQuality()
    {
        var inv = New();

        InventoryService.Add(inv, "lettuce", Quality.Standard, 2);
        InventoryService.Add(inv, "lettuce", Quality.Fresh, 3);
        InventoryService.Add(inv, "lettuce", Quality.Standard, 1);

        Assert.Equal(2, inv.Satchel.Stacks.Count);
        Assert.Equal(3, inv.Satchel.Count("lettuce", Quality.Standard));
        Assert.Equal(3, inv.Satchel.Count("lettuce", Quality.Fresh));
        Assert.Equal(6, inv.Satchel.Count("lettuce"));
    }

    [Fact]
    public void Seeds_UseNoSpace()
    {
        var inv = New();

        InventoryService.AddSeeds(inv, "lettuce", 12);
        InventoryService.AddSeeds(inv, "turnip", 6);

        Assert.Equal(0, inv.Satchel.Used);
        Assert.Equal(12, inv.SeedCount("lettuce"));
        Assert.Equal(6, inv.SeedCount("turnip"));
    }

    [Fact]
    public void UseSeed_CountsDown_AndIsRefusedAtZero()
    {
        var inv = New();
        InventoryService.AddSeeds(inv, "lettuce", 2);

        Assert.True(InventoryService.UseSeed(inv, "lettuce").Ok);
        Assert.True(InventoryService.UseSeed(inv, "lettuce").Ok);
        var third = InventoryService.UseSeed(inv, "lettuce");

        Assert.False(third.Ok);
        Assert.Equal("You have none of those seeds.", third.Reason);
        Assert.False(inv.Seeds.ContainsKey("lettuce"));
    }

    [Fact]
    public void Add_WithRoom_GoesToTheSatchel_WithNoNote()
    {
        var inv = New();

        var outcome = InventoryService.Add(inv, "lettuce", Quality.Fresh, 3);

        Assert.True(outcome.Result.Ok);
        Assert.Null(outcome.Result.Note);
        Assert.Equal((3, 0), (outcome.ToSatchel, outcome.ToStorage));
    }

    [Fact]
    public void Add_WhenTheSatchelIsFull_OverflowsToTheShed_AndSaysSo()
    {
        var inv = New();
        InventoryService.Add(inv, "potato", Quality.Standard, 38);

        var outcome = InventoryService.Add(inv, "lettuce", Quality.Standard, 5);

        Assert.True(outcome.Result.Ok);
        Assert.Equal((2, 3), (outcome.ToSatchel, outcome.ToStorage));
        Assert.Equal("Satchel full · 3 sent to the shed", outcome.Result.Note);
        Assert.Equal(40, inv.Satchel.Used);
        Assert.Equal(3, inv.Storage.Count("lettuce"));
    }

    [Fact]
    public void Add_WhenBothAreFull_IsRefused_AndNothingChanges()
    {
        var inv = New(satchel: 40, storage: 60);
        InventoryService.Add(inv, "potato", Quality.Standard, 40);
        InventoryService.MoveStack(inv, fromSatchel: true, "potato", Quality.Standard);
        InventoryService.Add(inv, "potato", Quality.Standard, 58); // satchel 40, shed 58: 2 free in total

        var outcome = InventoryService.Add(inv, "lettuce", Quality.Standard, 3);

        Assert.False(outcome.Result.Ok);
        Assert.Equal("Your satchel and the shed are both full. Make some room first.", outcome.Result.Reason);
        Assert.Equal(0, inv.CountEverywhere("lettuce"));
        Assert.Equal(2, inv.Satchel.Free + inv.Storage.Free);
    }

    [Fact]
    public void HarvestRefusedForLackOfRoom_KeepsTheCropReady()
    {
        var inv = New(satchel: 1, storage: 0);
        InventoryService.Add(inv, "potato", Quality.Standard, 1);
        var plot = Farming.Plots.Ready(TestContent.Lettuce);

        var offer = HarvestService.Prepare(plot, Content, Pace.Relaxed, 1, Pcg32.Seeded(1, 1));
        var added = InventoryService.Add(inv, offer.ItemId, offer.Quality, offer.Quantity);

        Assert.False(added.Result.Ok);
        Assert.True(plot.IsReady(Content)); // the Engine does not call CompleteHarvest when the add is refused
        Assert.Equal(offer.Quantity, HarvestService.Prepare(plot, Content, Pace.Relaxed, 1, Pcg32.Seeded(99, 99)).Quantity);
    }

    [Fact]
    public void MoveStack_MovesTheWholeStack_ToTheOtherSide()
    {
        var inv = New();
        InventoryService.Add(inv, "lettuce", Quality.Fresh, 6);

        Assert.True(InventoryService.MoveStack(inv, fromSatchel: true, "lettuce", Quality.Fresh).Ok);
        Assert.Equal(0, inv.Satchel.Count("lettuce"));
        Assert.Equal(6, inv.Storage.Count("lettuce", Quality.Fresh));

        Assert.True(InventoryService.MoveStack(inv, fromSatchel: false, "lettuce", Quality.Fresh).Ok);
        Assert.Equal(6, inv.Satchel.Count("lettuce", Quality.Fresh));
        Assert.Equal(0, inv.Storage.Used);
    }

    [Fact]
    public void MoveStack_OnlyMovesThatQuality()
    {
        var inv = New();
        InventoryService.Add(inv, "lettuce", Quality.Fresh, 2);
        InventoryService.Add(inv, "lettuce", Quality.Standard, 4);

        InventoryService.MoveStack(inv, true, "lettuce", Quality.Fresh);

        Assert.Equal(4, inv.Satchel.Count("lettuce"));
        Assert.Equal(2, inv.Storage.Count("lettuce"));
    }

    [Fact]
    public void MoveStack_WhenOnlyPartFits_MovesThatPart_AndSaysSo()
    {
        var inv = New(satchel: 40, storage: 4);
        InventoryService.Add(inv, "lettuce", Quality.Standard, 10);

        var result = InventoryService.MoveStack(inv, true, "lettuce", Quality.Standard);

        Assert.True(result.Ok);
        Assert.Equal("4 moved · 6 stayed: no more room", result.Note);
        Assert.Equal(6, inv.Satchel.Count("lettuce"));
        Assert.Equal(4, inv.Storage.Count("lettuce"));
    }

    [Fact]
    public void MoveStack_WhenNothingFits_IsRefused()
    {
        var inv = New(satchel: 40, storage: 0);
        InventoryService.Add(inv, "lettuce", Quality.Standard, 10);

        var result = InventoryService.MoveStack(inv, true, "lettuce", Quality.Standard);

        Assert.False(result.Ok);
        Assert.Equal("The shed is full.", result.Reason);
        Assert.Equal(10, inv.Satchel.Count("lettuce"));
    }

    [Fact]
    public void StoreAllProduce_MovesCropsAndGatheredItems_NotMaterialsOrGoods()
    {
        var inv = New();
        InventoryService.Add(inv, "lettuce", Quality.Fresh, 5);
        InventoryService.Add(inv, "egg", Quality.Standard, 2);
        InventoryService.Add(inv, "timber", Quality.Standard, 4);
        InventoryService.Add(inv, "compost", Quality.Standard, 1);

        var (moved, left) = InventoryService.StoreAllProduce(inv, Content);

        Assert.Equal((7, 0), (moved, left));
        Assert.Equal(5, inv.Satchel.Used);
        Assert.Equal(4, inv.Satchel.Count("timber"));
        Assert.Equal(7, inv.Storage.Used);
    }

    [Fact]
    public void StoreAllProduce_StopsWhenTheShedIsFull_AndLosesNothing()
    {
        var inv = New(satchel: 40, storage: 6);
        InventoryService.Add(inv, "lettuce", Quality.Fresh, 5);
        InventoryService.Add(inv, "potato", Quality.Standard, 5);

        var (moved, left) = InventoryService.StoreAllProduce(inv, Content);

        Assert.Equal((6, 4), (moved, left));
        Assert.Equal(10, inv.CountEverywhere("lettuce") + inv.CountEverywhere("potato"));
    }

    [Fact]
    public void Take_UsesTheSatchelFirst_ThenTheShed_LowestQualityFirst()
    {
        var inv = New();
        InventoryService.Add(inv, "strawberry", Quality.Exceptional, 2);
        InventoryService.Add(inv, "strawberry", Quality.Standard, 1);
        inv.Storage.AddUpTo("strawberry", Quality.Fresh, 4);

        var taken = InventoryService.Take(inv, "strawberry", 4);

        Assert.NotNull(taken);
        Assert.Equal(
            [new ItemStack("strawberry", Quality.Standard, 1), new ItemStack("strawberry", Quality.Exceptional, 2), new ItemStack("strawberry", Quality.Fresh, 1)],
            taken);
        Assert.Equal(3, inv.CountEverywhere("strawberry"));
    }

    [Fact]
    public void Take_MoreThanThereIs_TakesNothing()
    {
        var inv = New();
        InventoryService.Add(inv, "strawberry", Quality.Standard, 2);

        Assert.Null(InventoryService.Take(inv, "strawberry", 3));
        Assert.Equal(2, inv.CountEverywhere("strawberry"));
    }

    [Fact]
    public void AddToStorageFirst_SpillsIntoTheSatchel_WhenTheShedIsFull()
    {
        var inv = New(satchel: 40, storage: 3);

        var outcome = InventoryService.AddToStorageFirst(inv, "lettuce", Quality.Standard, 5);

        Assert.True(outcome.Result.Ok);
        Assert.Equal((2, 3), (outcome.ToSatchel, outcome.ToStorage));
    }

    [Fact]
    public void Container_Remove_IsAllOrNothing()
    {
        var c = new Container(10);
        c.AddUpTo("egg", Quality.Standard, 3);

        Assert.False(c.Remove("egg", Quality.Standard, 4));
        Assert.Equal(3, c.Count("egg"));
        Assert.True(c.Remove("egg", Quality.Standard, 3));
        Assert.Empty(c.Stacks);
    }

    [Fact]
    public void Container_Restore_PutsSavedStacksBack()
    {
        var c = new Container(40);

        c.Restore([new ItemStack("egg", Quality.Standard, 3), new ItemStack("lettuce", Quality.Fresh, 0)]);

        Assert.Equal([new ItemStack("egg", Quality.Standard, 3)], c.Stacks);
    }

    [Fact]
    public void RaisingCapacity_MakesRoom()
    {
        var inv = New(satchel: 2, storage: 0);
        InventoryService.Add(inv, "egg", Quality.Standard, 2);
        Assert.False(InventoryService.Add(inv, "egg", Quality.Standard, 1).Result.Ok);

        inv.Satchel.Capacity = InventoryService.SatchelCapacity(2, Content);

        Assert.True(InventoryService.Add(inv, "egg", Quality.Standard, 1).Result.Ok);
    }
}
