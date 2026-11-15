using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-34: a new farm starts with the Tree stump seat; the bench grows through three levels at the shopkeeper.</summary>
public class BenchLevelTests
{
    private static WalkingFarm Seated(int benchLevel, int stamina = 0, ulong seed = 2026)
    {
        var w = new WalkingFarm(seed: seed);
        w.Farm.State.BuildingLevels[Buildings.Bench] = benchLevel;
        w.Farm.State.Player.Stamina.Current = stamina;
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        w.Farm.Events.Clear();
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds - 1e-4f; t += 0.25f) w.Session.Tick(TimeSpan.FromSeconds(0.25));
    }

    [Fact]
    public void ANewFarm_StartsWithTheLowestBench_EveryOtherBuildingAtOne()
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(7));
        Assert.Equal(1, state.Level(Buildings.Bench));
        Assert.All(Buildings.All, b => Assert.Equal(1, state.Level(b)));
    }

    [Theory]
    [InlineData(1, 8)]
    [InlineData(2, 12)]
    [InlineData(3, 15)]
    public void TheRestRateFollowsTheBenchLevel(int level, int perSecond)
    {
        var w = Seated(level);
        Sit(w, 2f);
        Assert.Equal(perSecond * 2, w.Farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void AtLevelZero_ThereAreNoVisitorsAndNoRestedBuff_ButThereIsAThought()
    {
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var w = Seated(1, stamina: 100, seed: seed);
            Sit(w, 25f);
            Assert.Empty(w.Farm.Events.OfType<VisitorArrived>());
            Assert.Equal(0, w.Farm.State.Player.Stamina.RestedCharges);
        }
        var t = Seated(1, stamina: 100);
        Sit(t, 3f);
        Assert.NotEmpty(t.Farm.Events.OfType<ThoughtShown>());
    }

    [Fact]
    public void AtLevelOne_VisitorsComeButTheRestedBuffDoesNot()
    {
        bool anyVisitor = false;
        for (ulong seed = 1; seed <= 30 && !anyVisitor; seed++)
        {
            var w = Seated(2, stamina: 100, seed: seed);
            Sit(w, 25f);
            anyVisitor = w.Farm.Events.OfType<VisitorArrived>().Any();
            Assert.Equal(0, w.Farm.State.Player.Stamina.RestedCharges);
        }
        Assert.True(anyVisitor);
    }

    [Fact]
    public void AtTheTopLevel_TheRestedBuffIsGranted()
    {
        var w = Seated(3, stamina: 100);
        Sit(w, 10.5f);
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void TheBellFlowersNeedLevelOne_AndTheTopBenchHasThem()
    {
        var low = Seated(1);
        Assert.False(low.Farm.Do(new TapChime(0)).Ok);
        var mid = Seated(2);
        Assert.True(mid.Farm.Do(new TapChime(0)).Ok);
    }

    [Fact]
    public void TheBenchUpgradesAtTheShopkeeper_WithTheListedCost()
    {
        var farm = new Farm();
        farm.State.BuildingLevels[Buildings.Bench] = 1;
        var row = farm.Session.BuildUpgrades().Rows.Single(r => r.Id == Buildings.Bench);
        Assert.Equal((1, 3, "Tree stump seat", "Plank bench"), (row.Level, row.MaxLevel, row.LevelName, row.NextName));
        Assert.True(row.Coins > 0);
    }

    [Fact]
    public void AGardenBenchAndTheVillageBench_StayAtTheTopLevel()
    {
        var w = new WalkingFarm();
        w.Farm.State.BuildingLevels[Buildings.Bench] = 1;
        Assert.Equal(15, w.Session.RestPerSecondFor("village"));
        Assert.Equal(15, w.Session.RestPerSecondFor("garden:spot1"));
        Assert.Equal(8, w.Session.RestPerSecondFor("cottage"));
    }
}

public class BenchUpgradeHintTests
{
    [Fact]
    public void TheRestCardPointsToTheUpgradesUntilTheBenchIsAtTheTop()
    {
        Assert.Equal("Upgrade the bench in Buildings & upgrades", BenchPresenter.UpgradeHint(1, 3));
        Assert.Equal("Upgrade the bench in Buildings & upgrades", BenchPresenter.UpgradeHint(2, 3));
        Assert.Equal("", BenchPresenter.UpgradeHint(3, 3));
    }
}
