using System.Text.Json.Nodes;
using Simblossom.Domain.Content;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>P30.30: the crop store is saved; an older save that kept crops in the shed has them moved, losing nothing.</summary>
public class SaveCropStoreTests
{
    [Fact]
    public void TheCropStore_SurvivesTheRoundTrip()
    {
        using var saves = new TempSaves();
        var state = TempSaves.PlayedFarm().State;
        state.Inventory.Crops.AddUpTo("turnip", Quality.Fresh, 33);
        saves.Repository.Save(1, state);

        var loaded = saves.Repository.Load(1).State!;
        Assert.Equal(33, loaded.Inventory.Crops.Count("turnip", Quality.Fresh));
        Assert.Equal(state.Inventory.Crops.Capacity, loaded.Inventory.Crops.Capacity);
    }

    [Fact]
    public void AnOlderSave_HasItsCropsMovedOutOfTheShed_AndItsGoodsLeftAlone()
    {
        using var saves = new TempSaves();
        var state = TempSaves.PlayedFarm().State;
        state.Inventory.Storage.AddUpTo("turnip", Quality.Standard, 12);
        state.Inventory.Storage.AddUpTo("timber", Quality.Standard, 5);
        var root = JsonNode.Parse(SaveRepository.Serialize(state))!.AsObject();
        var inventory = root["inventory"]!.AsObject();
        inventory.Remove("crops");
        inventory.Remove("cropCapacity");
        string slot = saves.Repository.SlotDirectory(1);
        Directory.CreateDirectory(slot);
        File.WriteAllText(Path.Combine(slot, "save.json"), root.ToJsonString());

        var loaded = saves.Repository.Load(1).State!;

        Assert.Equal(12, loaded.Inventory.Crops.Count("turnip"));
        Assert.Equal(0, loaded.Inventory.Storage.Count("turnip"));
        Assert.Equal(5, loaded.Inventory.Storage.Count("timber"));
    }
}
