using System.Text.Json.Nodes;
using Simblossom.Domain.State;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>32.3: which play space the farmer is in and where they stood in each of the others are saved; an older save has neither and starts on the farm.</summary>
public class SaveSpacesTests
{
    [Fact]
    public void TheSpaceAndTheRememberedPlaces_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Player.Space = "quarry";
        session.State.Player.X = 410.5f;
        session.State.Player.Y = 300.25f;
        session.State.Player.Places["farm"] = new SavedPlace(120f, 340f);
        session.State.Player.Places["forest"] = new SavedPlace(55.5f, 77.75f);
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1).State!;

        Assert.Equal("quarry", loaded.Player.Space);
        Assert.Equal(410.5f, loaded.Player.X);
        Assert.Equal(new SavedPlace(120f, 340f), loaded.Player.Places["farm"]);
        Assert.Equal(new SavedPlace(55.5f, 77.75f), loaded.Player.Places["forest"]);
    }

    [Fact]
    public void ASaveFromBeforeThePlaySpaces_LoadsOnTheFarm_WithNothingRemembered()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var root = JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        var player = root["player"]!.AsObject();
        player.Remove("space");
        player.Remove("places");

        var loaded = saves.Repository.Parse(root.ToJsonString());

        Assert.Null(loaded.Player.Space);
        Assert.Empty(loaded.Player.Places);
    }

    [Fact]
    public void OnTheFarm_NoSpaceIsWritten()
    {
        var session = TempSaves.PlayedFarm();
        var root = JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        Assert.Null(root["player"]!["space"]);
    }
}
