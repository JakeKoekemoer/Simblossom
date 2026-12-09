using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>31.4/31.5: clutter and debris are used from a little further away, so a big finger and a short walk are enough.</summary>
public class ClutterReachTests
{
    private static ClutterSpot Spot => WalkingFarm.Layout.ClutterSpots.First(s => s.Lot is null);

    private static float DistanceToSpot(WalkingFarm w, ClutterSpot spot) =>
        Vector2.Distance(new Vector2(w.Farm.State.Player.X, w.Farm.State.Player.Y), new Vector2(spot.X, spot.Y));

    [Fact]
    public void TheReach_IsWiderThanTheOldStandPointTolerance() =>
        Assert.True(FarmWorld.ClutterReach >= FarmWorld.ArriveDistance * 4);

    [Fact]
    public void StandingWithinReach_ClearsAtOnce_WithoutWalking()
    {
        var w = new WalkingFarm();
        var spot = Spot;
        var free = w.World.Grid.NearestFree(spot.X, spot.Y + FarmWorld.ClutterReach - 6)!.Value;
        var at = w.World.Grid.Centre(free.Col, free.Row);
        w.Session.PlaceFarmer(at.X, at.Y);
        Assert.InRange(DistanceToSpot(w, spot), 0, FarmWorld.ClutterReach);
        w.Farm.Events.Clear();

        var result = w.Farm.Do(new ClearClutter(spot.Id));

        Assert.True(result.Ok, result.Reason);
        Assert.False(w.Session.IsWalking);
        Assert.Contains(w.Farm.Events, e => e is ClutterCleared);
    }

    [Fact]
    public void FromFarAway_TheFarmerStopsAsSoonAsHeIsInReach_NotAtTheDoorstep()
    {
        var w = new WalkingFarm();
        var spot = Spot;
        w.Farm.Do(new ClearClutter(spot.Id));
        Assert.True(w.Session.IsWalking);

        w.WalkUntilStopped();

        Assert.Contains(w.Farm.Events, e => e is ClutterCleared);
        // The old walk ended within 6 units of the spot's front; the new one ends as it comes into reach.
        Assert.InRange(DistanceToSpot(w, spot), FarmWorld.ClutterReach - 8, FarmWorld.ClutterReach);
    }

    [Fact]
    public void JustOutsideReach_StillWalksFirst()
    {
        var w = new WalkingFarm();
        var spot = Spot;
        var free = w.World.Grid.NearestFree(spot.X, spot.Y + FarmWorld.ClutterReach + 30)!.Value;
        var at = w.World.Grid.Centre(free.Col, free.Row);
        w.Session.PlaceFarmer(at.X, at.Y);
        Assert.True(DistanceToSpot(w, spot) > FarmWorld.ClutterReach);

        w.Farm.Do(new ClearClutter(spot.Id));

        Assert.True(w.Session.IsWalking);
    }

    [Fact]
    public void Debris_HasTheSameReach()
    {
        var w = new WalkingFarm();
        var spot = WalkingFarm.Layout.Debris[0];
        var free = w.World.Grid.NearestFree(spot.X, spot.Y + FarmWorld.ClutterReach - 6)!.Value;
        var at = w.World.Grid.Centre(free.Col, free.Row);
        w.Session.PlaceFarmer(at.X, at.Y);

        Assert.True(w.Session.IsNear(new TargetId(TargetId.Debris, spot.Id)));
    }

    [Fact]
    public void TheTapTarget_IsBiggerThanItWas()
    {
        var w = new WalkingFarm();
        var spot = Spot;
        var target = w.Session.Targets.First(t => t.Id == new TargetId(TargetId.Clutter, spot.Id));
        Assert.True(target.Bounds.W >= 50 && target.Bounds.H >= 44, $"{target.Bounds}");
        // A tap 22 units to the side, which missed before, now finds it.
        Assert.Equal(target.Id, w.Session.TargetAt(spot.X + 22, spot.Y - 8)?.Id);
    }

    [Fact]
    public void TheBiggerTarget_NeverCoversAPlot()
    {
        var w = new WalkingFarm();   // clutter on a parcel is gone once the parcel is built as a field, so only the home field counts
        foreach (var lot in WalkingFarm.Layout.Lots.Where(l => l.IsParcel)) w.Farm.State.Flags["lot.owned." + lot.Key] = 1;
        w.World.Rebuild(w.Farm.State);
        w.Session.Touch();

        var plots = WalkingFarm.Layout.Fields[FarmLayout.HomeField].Plots;
        foreach (var target in w.Session.Targets.Where(t => t.Id.Kind is TargetId.Clutter or TargetId.Debris))
            foreach (var plot in plots)
                Assert.False(target.Bounds.Contains(plot.X, plot.Y), $"{target.Id} covers plot {plot.Id}");
    }
}
