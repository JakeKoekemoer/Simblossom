using Simblossom.Engine;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>SB-19: placed decorations stay where they are after a save and a load.</summary>
public class DecorSaveTests
{
    [Fact]
    public void PlacedDecorations_StayPlaced_AfterASaveAndALoad()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.PlacedDecor["door1"] = "bird_bath";
        session.State.PlacedDecor["wall"] = "framed_print";
        saves.Repository.Save(1, session.State);

        var loaded = new GameSession(saves.Repository.Load(1).State!, TempSaves.Content);

        Assert.Equal("bird_bath", loaded.State.PlacedDecor["door1"]);
        Assert.Equal("framed_print", loaded.State.PlacedDecor["wall"]);
        Assert.Equal(2, loaded.State.PlacedDecor.Count);
    }

    [Fact]
    public void ADecorationThatNoLongerExists_IsDroppedOnLoad_NotCarried()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.PlacedDecor["door1"] = "no_such_thing";
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1);

        Assert.Empty(loaded.State!.PlacedDecor);
    }

    [Fact]
    public void ASaveFromBeforeDecorationsExisted_LoadsWithNothingPlaced()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(saves.SaveFile(1)))!;
        node["village"]!.AsObject().Remove("placedDecor");
        File.WriteAllText(saves.SaveFile(1), node.ToJsonString());

        var loaded = saves.Repository.Load(1);

        Assert.NotNull(loaded.State);
        Assert.Empty(loaded.State!.PlacedDecor);
    }
}
