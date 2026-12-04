using System.Text.Json;
using Simblossom.Engine;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>SB-18: cleared clutter stays cleared after a save and a load, and a save from before clutter existed still loads.</summary>
public class ClutterSaveTests
{
    [Fact]
    public void ClearedClutter_StaysCleared_AfterASaveAndALoad()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.ClearedClutter.Add("yard3");
        session.State.ClearedClutter.Add("yard8");
        saves.Repository.Save(1, session.State);

        var loaded = new GameSession(saves.Repository.Load(1).State!, TempSaves.Content);

        Assert.Equal(["yard3", "yard8"], loaded.State.ClearedClutter.Order());
    }

    [Fact]
    public void ASaveFromBeforeClutterExisted_LoadsWithAllClutterStillThere()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        string path = saves.SaveFile(1);
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        node["village"]!.AsObject().Remove("clearedClutter");
        File.WriteAllText(path, node.ToJsonString());

        var loaded = saves.Repository.Load(1);

        Assert.NotNull(loaded.State);
        Assert.Empty(loaded.State!.ClearedClutter);
    }
}
