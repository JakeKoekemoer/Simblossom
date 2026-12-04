using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>
/// P15.3: the owner could not reach the cottage bench on the farm. The cottage's hit box (drawn after the bench in the target order)
/// covered the bench, so a tap on the bench opened the cottage. The bench must be tappable, reachable and sittable in every farm state.
/// </summary>
public class BenchReachableTests
{
    private static readonly FarmLayout Layout = WalkingFarm.Layout;

    private static (float X, float Y) BenchTapPoint => (Layout.Bench.X, Layout.Bench.Y - 6);

    private static WalkingFarm Farm(bool decorated, bool clutterCleared)
    {
        var w = new WalkingFarm(allFields: true);
        if (decorated)
            foreach (var spot in Layout.DecorSpots) w.Farm.State.PlacedDecor[spot.Id] = "garden_bench";
        if (clutterCleared)
            foreach (var spot in Layout.ClutterSpots) w.Farm.State.ClearedClutter.Add(spot.Id);
        foreach (var d in Layout.Debris) if (clutterCleared) w.Farm.State.ClearedDebris.Add(d.Id);
        w.World.Rebuild(w.Farm.State);
        return w;
    }

    public static IEnumerable<object[]> States() => new[] { new object[] { false, false }, new object[] { true, false }, new object[] { false, true }, new object[] { true, true } };

    [Theory, MemberData(nameof(States))]
    public void TappingTheBench_PicksTheBench(bool decorated, bool cleared)
    {
        var w = Farm(decorated, cleared);
        var (x, y) = BenchTapPoint;
        var pick = HitTest.Pick(TargetBuilder.Build(Layout, w.Farm.State), x, y);
        Assert.NotNull(pick);
        Assert.Equal(TargetId.Bench, pick!.Id.Kind);
        Assert.Equal("", pick.Id.Key);
    }

    [Theory, MemberData(nameof(States))]
    public void TheBenchStandPoint_IsFreeAndReachableFromTheSpawn(bool decorated, bool cleared)
    {
        var w = Farm(decorated, cleared);
        var stand = w.World.StandPoint(new TargetId(TargetId.Bench), w.Farm.State);
        Assert.NotNull(stand);
        var (c, r) = w.World.Grid.CellAt(stand!.Value.X, stand.Value.Y);
        Assert.False(w.World.Grid.IsBlocked(c, r));
        Assert.True(w.Farm.Do(new Sit()).Ok);
        w.WalkUntilStopped();
        Assert.True(w.Session.Farmer.Sitting);
    }

    [Theory, MemberData(nameof(States))]
    public void ATapOnTheBench_ThroughTheTargetList_SitsTheFarmer(bool decorated, bool cleared)
    {
        var w = Farm(decorated, cleared);
        var (x, y) = BenchTapPoint;
        var pick = HitTest.Pick(TargetBuilder.Build(Layout, w.Farm.State), x, y)!;
        Assert.Equal(TargetId.Bench, pick.Id.Kind);
        Assert.True(w.Farm.Do(new Sit(pick.Id.Key)).Ok);
        w.WalkUntilStopped();
        Assert.True(w.Session.Farmer.Sitting);
        Assert.NotNull(w.Session.Bench);
    }

    [Fact]
    public void ANewFarm_SitsAtTheTreeStump()
    {
        var w = new WalkingFarm();
        w.Farm.State.BuildingLevels.Remove(Buildings.Bench);
        Assert.True(w.Farm.Do(new Sit()).Ok);
        w.WalkUntilStopped();
        Assert.True(w.Session.Farmer.Sitting);
    }

    [Fact]
    public void TheCottageIsStillTappableAwayFromTheBench()
    {
        var w = new WalkingFarm();
        var cottage = Layout.Buildings["cottage"];
        float x = cottage.HitBox.X + cottage.HitBox.W * 0.8f, y = cottage.HitBox.Y + cottage.HitBox.H * 0.3f;
        var pick = HitTest.Pick(TargetBuilder.Build(Layout, w.Farm.State), x, y);
        Assert.Equal(TargetId.Building, pick!.Id.Kind);
    }

    /// <summary>The small things a finger must be able to pick must not be buried under a building or a sign (P15.4).</summary>
    [Theory, MemberData(nameof(States))]
    public void EverySmallTarget_CanBePickedAtItsOwnCentre(bool decorated, bool cleared)
    {
        var w = Farm(decorated, cleared);
        var targets = TargetBuilder.Build(Layout, w.Farm.State);
        string[] small = [TargetId.Bench, TargetId.OrderBox, TargetId.Debris, TargetId.Clutter, TargetId.Decor];
        var buried = new List<string>();
        foreach (var t in targets.Where(t => small.Contains(t.Id.Kind)))
        {
            var pick = HitTest.Pick(targets, t.Bounds.Centre.X, t.Bounds.Centre.Y);
            if (pick is null || pick.Id != t.Id) buried.Add($"{t.Id.Kind}:{t.Id.Key} under {pick?.Id.Kind}:{pick?.Id.Key}");
        }
        Assert.Empty(buried);
    }
}
