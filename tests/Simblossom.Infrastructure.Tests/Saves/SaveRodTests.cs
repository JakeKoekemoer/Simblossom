using System.Text.Json.Nodes;
using Simblossom.Domain.Story;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>SB-9: the rod level is saved with the tools; an older save without it still loads.</summary>
public class SaveRodTests
{
    [Fact]
    public void TheRodLevel_SurvivesTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Tools.RodLevel = 2;
        saves.Repository.Save(1, session.State);

        Assert.Equal(2, saves.Repository.Load(1).State!.Tools.RodLevel);
    }

    private static string WithoutRod(Simblossom.Domain.State.GameState state)
    {
        var root = JsonNode.Parse(SaveRepository.Serialize(state))!.AsObject();
        root["inventory"]!["tools"]!.AsObject().Remove("rod");
        return root.ToJsonString();
    }

    [Fact]
    public void ASaveWithoutARod_StillLoads_WithNoRod()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Tools.RodLevel = 0;
        var loaded = saves.Repository.Parse(WithoutRod(session.State));
        Assert.Equal(0, loaded.Tools.RodLevel);
    }

    [Fact]
    public void ASaveThatAlreadySawTheCottageScene_FindsTheRodOnLoad()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Tools.RodLevel = 0;
        StoryService.MarkSeen(session.State, "p1_cottage");
        var loaded = saves.Repository.Parse(WithoutRod(session.State));
        Assert.Equal(1, loaded.Tools.RodLevel);
    }
}
