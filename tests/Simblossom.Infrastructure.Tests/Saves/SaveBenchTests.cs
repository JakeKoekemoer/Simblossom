using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>SB-27, SB-28: the last thoughts and the visitors met are saved in the notes; an older save has none and still loads.</summary>
public class SaveBenchTests
{
    [Fact]
    public void TheAlmanacAndTheRecentThoughts_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        VisitorAlmanac.Record(session.State.Notes, "robin", Season.Spring);
        VisitorAlmanac.Record(session.State.Notes, "cat", Season.Winter);
        session.State.Notes["bench.recent"] = "spring-1,rain-2,ch1-3";
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1).State!;

        var met = VisitorAlmanac.Read(loaded.Notes);
        Assert.Equal((Season.Spring, Season.Winter), (met["robin"], met["cat"]));
        Assert.Equal("spring-1,rain-2,ch1-3", loaded.Notes["bench.recent"]);
    }

    [Fact]
    public void ASaveFromBeforeTheBench_LoadsWithNoVisitorsAndNoThoughts()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        var loaded = saves.Repository.Load(1).State!;
        Assert.Empty(VisitorAlmanac.Read(loaded.Notes));
        Assert.False(loaded.Notes.ContainsKey("bench.recent"));
    }
}

public class SaveRestedTests
{
    [Fact]
    public void TheRestedCharges_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Player.Stamina.RestedCharges = 2;
        saves.Repository.Save(1, session.State);
        Assert.Equal(2, saves.Repository.Load(1).State!.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void AnOlderSave_HasNone()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var root = System.Text.Json.Nodes.JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        root["player"]!.AsObject().Remove("restedCharges");
        Assert.Equal(0, saves.Repository.Parse(root.ToJsonString()).Player.Stamina.RestedCharges);
    }
}

/// <summary>SB-34: a new farm's bench level is saved; a save made before bench levels existed (no entry) keeps the full bench.</summary>
public class SaveBenchLevelTests
{
    [Fact]
    public void TheBenchLevel_SurvivesTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.BuildingLevels[Simblossom.Domain.State.Buildings.Bench] = 2;
        saves.Repository.Save(1, session.State);
        Assert.Equal(2, saves.Repository.Load(1).State!.Level(Simblossom.Domain.State.Buildings.Bench));
    }

    [Fact]
    public void ANewFarmSavedAtLevelOne_LoadsAtLevelOne()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.BuildingLevels[Simblossom.Domain.State.Buildings.Bench] = 1;
        saves.Repository.Save(1, session.State);
        Assert.Equal(1, saves.Repository.Load(1).State!.Level(Simblossom.Domain.State.Buildings.Bench));
    }

    [Fact]
    public void ASaveWithNoBenchEntry_LoadsAtTheTopLevel_SoNobodyLosesTheirBench()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.BuildingLevels.Remove(Simblossom.Domain.State.Buildings.Bench);
        saves.Repository.Save(1, session.State);
        Assert.Equal(3, saves.Repository.Load(1).State!.Level(Simblossom.Domain.State.Buildings.Bench));
    }
}
