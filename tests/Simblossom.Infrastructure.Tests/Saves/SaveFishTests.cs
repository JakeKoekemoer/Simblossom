using System.Text.Json.Nodes;
using Simblossom.Domain.Fishing;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>SB-11: fish are saved with their length, colour, pattern and place; saves from before fishing still load.</summary>
public class SaveFishTests
{
    private static FishInstance Fish(string id, int cm, int h, int pattern) => new(id, cm, new FishColour(h, 41, 37), pattern, 0);

    [Fact]
    public void ThreeFish_InDifferentPlaces_SurviveTheRoundTrip_AndTheSpacesFollow()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var inv = session.State.Inventory;
        int satchelBefore = inv.Satchel.Used, storageBefore = inv.Storage.Used;
        inv.Fish.Add(new FishItem(Fish("perch", 31, 101, 12), FishPlace.Satchel));
        inv.Fish.Add(new FishItem(Fish("pike", 77, 355, 200), FishPlace.Storage));
        inv.Fish.Add(new FishItem(Fish("blossom", 61, 43, 3), FishPlace.Stall));
        FishInventory.Recount(inv);
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1).State!.Inventory;

        Assert.Equal(3, loaded.Fish.Count);
        Assert.Equal((FishPlace.Satchel, FishPlace.Storage, FishPlace.Stall), (loaded.Fish[0].Place, loaded.Fish[1].Place, loaded.Fish[2].Place));
        Assert.Equal(new FishColour(355, 41, 37), loaded.Fish[1].Fish.Colour);
        Assert.Equal((31, 12), (loaded.Fish[0].Fish.LengthCm, loaded.Fish[0].Fish.PatternSeed));
        Assert.Equal(satchelBefore + 1, loaded.Satchel.Used);
        Assert.Equal(storageBefore + 1, loaded.Storage.Used);
    }

    [Fact]
    public void AFishStillWaitingOnTheCatchCard_IsSaved()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.WaitingCatch = Fish("pike", 77, 355, 200);
        saves.Repository.Save(1, session.State);

        Assert.Equal(Fish("pike", 77, 355, 200), saves.Repository.Load(1).State!.WaitingCatch);
    }

    [Fact]
    public void ASaveWithNoWaitingFish_OrAnUnknownOne_LoadsWithNone()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        Assert.Null(saves.Repository.Parse(SaveRepository.Serialize(session.State)).WaitingCatch);

        session.State.WaitingCatch = Fish("perch", 20, 100, 1);
        var root = JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        root["fishing"]!["waiting"]!["species"] = "sturgeon";
        Assert.Null(saves.Repository.Parse(root.ToJsonString()).WaitingCatch);
    }

    [Fact]
    public void ASaveFromBeforeFishing_StillLoads_WithNoFish()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var root = JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        root["inventory"]!.AsObject().Remove("fish"); // the fixture: a v1 save with no fish array
        var loaded = saves.Repository.Parse(root.ToJsonString());
        Assert.Empty(loaded.Inventory.Fish);
    }

    [Fact]
    public void AFishOfAnUnknownSpecies_IsDropped_NotACrash()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Inventory.Fish.Add(new FishItem(Fish("perch", 20, 100, 1), FishPlace.Satchel));
        var root = JsonNode.Parse(SaveRepository.Serialize(session.State))!.AsObject();
        root["inventory"]!["fish"]![0]!["species"] = "sturgeon";
        Assert.Empty(saves.Repository.Parse(root.ToJsonString()).Inventory.Fish);
    }

    [Fact]
    public void TheAlmanac_SurvivesTheRoundTrip_WithThePityAndTheSeason()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        var r = session.State.FishRecords;
        r.Kept(Fish("perch", 31, 101, 12), TempSaves.Content.Fish);
        r.Kept(Fish("perch", 22, 99, 12), TempSaves.Content.Fish);
        r.Of("pike").Seen = true;
        r.CatchesSinceLegendary = 77;
        r.LegendarySeason = 6;
        r.NewsPending = true;
        r.PrintGiven = true;
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1).State!.FishRecords;

        Assert.Equal((2, 31, new FishColour(101, 41, 37)), (loaded.Find("perch")!.TimesCaught, loaded.Find("perch")!.BestLengthCm, loaded.Find("perch")!.BestColour));
        Assert.True(loaded.Find("pike")!.Seen);
        Assert.Equal((77, 6, true, true), (loaded.CatchesSinceLegendary, loaded.LegendarySeason, loaded.NewsPending, loaded.PrintGiven));
    }

    [Fact]
    public void ASaveWithoutAnAlmanac_StillLoads_Empty()
    {
        using var saves = new TempSaves();
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();
        root.Remove("fishing");
        var loaded = saves.Repository.Parse(root.ToJsonString());
        Assert.Empty(loaded.FishRecords.Species);
        Assert.Equal(-1, loaded.FishRecords.LegendarySeason);
    }
}
