using System.Text.Json;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests;

/// <summary>The "state" report the on-device test suite (scripts/e2e) reads: everything it needs to decide what to do next.</summary>
public class TestStateBuilderTests
{
    private static JsonElement Report(Farm farm) => JsonDocument.Parse(TestStateBuilder.Build(farm.Session)).RootElement;

    [Fact]
    public void ANewFarm_ReportsMoneyDateChapterAndTheOpenObjectives()
    {
        var farm = new Farm(NewGame.Create(Farm.Content, new NewGameOptions(2026, StartChapter: 0)));

        var r = Report(farm);

        Assert.Equal(farm.Session.Snapshot.Hud.Coins, r.GetProperty("coins").GetInt32());
        Assert.Equal("Spring", r.GetProperty("date").GetProperty("season").GetString());
        Assert.Equal(1, r.GetProperty("date").GetProperty("day").GetInt32());
        Assert.Equal(0, r.GetProperty("chapter").GetInt32());
        Assert.Contains(r.GetProperty("objectives").EnumerateArray(), o => o.GetProperty("id").GetString() == "p1" && !o.GetProperty("done").GetBoolean());
    }

    [Fact]
    public void TheFinaleAndTheEnding_AreReportedAsNotYetReachedOnANewFarm()
    {
        var r = Report(new Farm());

        Assert.Equal(0, r.GetProperty("ending").GetInt32());
        Assert.False(r.GetProperty("finaleReady").GetBoolean());
    }

    [Fact]
    public void ThePlotsAndSeeds_AreListedWithTheirGrowth()
    {
        var farm = new Farm();

        var r = Report(farm);

        Assert.Equal(farm.Session.Snapshot.Plots.Count, r.GetProperty("plots").GetArrayLength());
        var first = r.GetProperty("plots")[0];
        Assert.Equal(farm.Session.Snapshot.Plots[0].Id, first.GetProperty("id").GetString());
        Assert.True(first.TryGetProperty("status", out _));
        Assert.Contains(r.GetProperty("seeds").EnumerateArray(), s => s.GetProperty("id").GetString() == "turnip" && s.GetProperty("count").GetInt32() == 6);
    }

    [Fact]
    public void TheStoreShelf_ListsOnlyTheSeedsInSeasonForTheStoreLevel()
    {
        var farm = new Farm();

        var shelf = Report(farm).GetProperty("shelf").EnumerateArray().Select(i => i.GetProperty("id").GetString()).ToList();

        Assert.Contains("turnip", shelf);
        Assert.DoesNotContain("pumpkin", shelf); // an autumn crop, and not for a level 1 store
    }

    [Fact]
    public void BuildingLevels_ToolsAndGathering_AreReported()
    {
        var farm = new Farm();
        farm.State.BuildingLevels[Buildings.Shed] = 2;

        var r = Report(farm);

        Assert.Equal(2, r.GetProperty("buildings").GetProperty("shed").GetInt32());
        Assert.Equal(1, r.GetProperty("buildings").GetProperty("cottage").GetInt32());
        Assert.True(r.GetProperty("tools").TryGetProperty("axe", out _));
        Assert.True(r.GetProperty("gather").GetArrayLength() >= 3);
    }

    [Fact]
    public void BuildingTheReport_ChangesNothing()
    {
        var farm = new Farm();
        long before = farm.Session.Version;
        int coins = farm.State.Wallet.Coins;

        TestStateBuilder.Build(farm.Session);
        TestStateBuilder.Build(farm.Session);

        Assert.Equal(before, farm.Session.Version);
        Assert.Equal(coins, farm.State.Wallet.Coins);
    }
}
