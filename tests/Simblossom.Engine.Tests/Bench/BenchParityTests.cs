using Simblossom.Contracts;
using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-30: the Garden bench gets the sitting view, thoughts, visitors and the rested buff (no bell-flowers); the village bench gets thoughts and the robin only.</summary>
public class BenchParityTests
{
    private static DecorSpot Spot => WalkingFarm.Layout.DecorSpots.First(s => s.Lot is null && !s.Wall);

    private static WalkingFarm WithGardenBench()
    {
        var w = new WalkingFarm();
        w.Farm.State.PlacedDecor[Spot.Id] = "garden_bench";
        w.Session.World!.Rebuild(w.Farm.State);
        w.Session.Touch();
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds - 1e-4f; t += 0.25f) w.Session.Tick(TimeSpan.FromSeconds(0.25));
    }

    [Fact]
    public void TheFarmerWalksToAGardenBench_AndSitsThere()
    {
        var w = WithGardenBench();
        w.Farm.State.Player.Stamina.Current = 20;
        Assert.True(w.Farm.Do(new Sit(Spot.Id)).Ok);
        w.WalkUntilStopped();

        Assert.True(w.Session.Farmer.Sitting);
        Assert.Equal("garden:" + Spot.Id, w.Session.Bench!.BenchId);
        Assert.Equal((Spot.X, Spot.Y), (w.Session.Bench.AnchorX, w.Session.Bench.AnchorY));
        Assert.True(Math.Abs(w.Session.Farmer.Y - Spot.Y) < 30);
    }

    [Fact]
    public void ASpotWithNoGardenBench_IsRefused()
    {
        var w = new WalkingFarm();
        Assert.False(w.Farm.Do(new Sit(Spot.Id)).Ok);
        w.Farm.State.PlacedDecor[Spot.Id] = "bird_bath";
        Assert.False(w.Farm.Do(new Sit(Spot.Id)).Ok);
        Assert.False(w.Farm.Do(new Sit("nonsense")).Ok);
    }

    [Fact]
    public void TheGardenBench_RefillsThinksAndRests_ButHasNoBellFlowers()
    {
        var w = WithGardenBench();
        w.Farm.State.Player.Stamina.Current = 40;
        w.Farm.Do(new Sit(Spot.Id));
        w.WalkUntilStopped();
        w.Farm.Events.Clear();

        Assert.False(w.Farm.Do(new TapChime(0)).Ok, "the chime patch is at the cottage bench only");
        Sit(w, 4.25f);
        Assert.Equal(100, w.Farm.State.Player.Stamina.Current);
        Assert.Contains(w.Farm.Events, e => e is ThoughtShown);
        Assert.DoesNotContain(w.Farm.Events.OfType<ThoughtShown>(), t => t.Id.StartsWith("village-"));
        Sit(w, 10.25f);
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void AVisitorCanComeToTheGardenBench()
    {
        var w = WithGardenBench();
        w.Farm.Do(new Sit(Spot.Id));
        w.WalkUntilStopped();
        Assert.True(w.Session.DebugVisitor("butterfly"));
        Assert.True(w.Farm.Do(new TapVisitor()).Ok);
    }

    [Fact]
    public void AWindChimeIsPlayableFromTheGardenBench()
    {
        var w = WithGardenBench();
        var other = WalkingFarm.Layout.DecorSpots.First(s => s.Lot is null && !s.Wall && s.Id != Spot.Id);
        w.Farm.State.PlacedDecor[other.Id] = "wind_chime";
        w.Session.Touch();
        w.Farm.Do(new Sit(Spot.Id));
        w.WalkUntilStopped();
        Assert.True(w.Farm.Do(new TapChime(6)).Ok);
    }

    [Fact]
    public void ThePlacedBench_IsAWalkableSeat()
    {
        var w = WithGardenBench();
        Assert.NotNull(w.Session.World!.StandPoint(new TargetId(TargetId.Bench, Spot.Id), w.Farm.State));
        Assert.Null(w.Session.World.StandPoint(new TargetId(TargetId.Bench, "nonsense"), w.Farm.State));
    }

    // ---- the village bench ----

    [Fact]
    public void TheVillageBench_NeedsNoWalking_AndHasItsOwnScene()
    {
        var farm = new Farm();
        farm.State.Player.Stamina.Current = 30;
        Assert.True(farm.Do(new Sit(GameSession.VillageBench)).Ok);
        Assert.Equal("village", farm.Session.Bench!.BenchId);
        Assert.False(farm.Do(new Sit(GameSession.VillageBench)).Ok);

        for (float t = 0; t < 3f; t += 0.25f) farm.Session.Tick(TimeSpan.FromSeconds(0.25));
        var thought = farm.Events.OfType<ThoughtShown>().Single();
        Assert.StartsWith("village-", thought.Id);

        Assert.True(farm.Do(new StandUp()).Ok);
        Assert.Null(farm.Session.Bench);
    }

    [Fact]
    public void TheVillageBench_HasNoChimes_AndOnlyTheRobinComes()
    {
        var farm = new Farm();
        farm.Do(new Sit(GameSession.VillageBench));
        Assert.False(farm.Do(new TapChime(0)).Ok);

        var seen = new HashSet<string>();
        farm.State.BuildingLevels["cottage"] = 4;
        foreach (var day in new[] { 0, 28, 56, 84 })
        {
            farm.State.Date = GameDate.Start.AddDays(day);
            for (int i = 0; i < 150; i++)
            {
                farm.Events.Clear();
                farm.Do(new StandUp());
                farm.Do(new Sit(GameSession.VillageBench));
                for (float t = 0; t < 4.25f; t += 0.25f) farm.Session.Tick(TimeSpan.FromSeconds(0.25));
                foreach (var a in farm.Events.OfType<VisitorArrived>()) seen.Add(a.Id);
            }
        }
        Assert.Equal(["robin"], seen);
    }

    [Fact]
    public void TheVillageBench_GivesTheRestedBuffToo()
    {
        var farm = new Farm();
        farm.Do(new Sit(GameSession.VillageBench));
        for (float t = 0; t < 10.25f; t += 0.25f) farm.Session.Tick(TimeSpan.FromSeconds(0.25));
        Assert.Equal(3, farm.State.Player.Stamina.RestedCharges);
    }
}
