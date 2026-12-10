using System.Text.Json.Nodes;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>32.1: the axe and the pickaxe are saved with the tools; an older save without them still loads, with neither.</summary>
public class SaveToolsTests
{
    [Fact]
    public void TheAxeAndPickaxe_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Tools.AxeLevel = 1;
        session.State.Tools.PickaxeLevel = 1;
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1).State!;

        Assert.Equal(1, loaded.Tools.AxeLevel);
        Assert.Equal(1, loaded.Tools.PickaxeLevel);
    }

    [Fact]
    public void ASaveFromBeforeTheTools_LoadsWithNeither()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var root = JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        var tools = root["inventory"]!["tools"]!.AsObject();
        tools.Remove("axe");
        tools.Remove("pickaxe");

        var loaded = saves.Repository.Parse(root.ToJsonString());

        Assert.Equal(0, loaded.Tools.AxeLevel);
        Assert.Equal(0, loaded.Tools.PickaxeLevel);
    }

    [Fact]
    public void OnlyTheOneToolBought_IsKept()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Tools.PickaxeLevel = 1;
        saves.Repository.Save(1, session.State);
        var loaded = saves.Repository.Load(1).State!;
        Assert.Equal(0, loaded.Tools.AxeLevel);
        Assert.Equal(1, loaded.Tools.PickaxeLevel);
    }
}
