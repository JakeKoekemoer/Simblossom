using Simblossom.Contracts;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>SB-35: a command that walks first and runs on arrival must never loop (an arrival that is still "not near" used to walk again, and again, until the stack overflowed).</summary>
public class ArrivalLoopTests
{
    [Fact]
    public void AFarmerInsideABlockedCell_ArrivesOnTheNearestFreeSpot_AndTheCommandRunsOnce()
    {
        var spot = WalkingFarm.Layout.Debris[0];
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 100;
        float x = spot.X, y = spot.Y; // the rock itself is a blocked cell
        Assert.False(w.World.Grid.IsFreeAt(x, y));
        w.Session.PlaceFarmer(x, y);
        w.Farm.Do(new ClearDebris(spot.Id));
        w.WalkUntilStopped();
        Assert.True(w.Farm.State.ClearedDebris.Contains(spot.Id));
        Assert.Single(w.Farm.Events.OfType<DebrisCleared>());
    }

    [Fact]
    public void ClearingEveryDebrisSpot_FromEveryCellAroundIt_NeverLoops()
    {
        int tried = 0, fromBlocked = 0;
        foreach (var spot in WalkingFarm.Layout.Debris)
        {
            for (float dy = -40; dy <= 40; dy += 4)
            {
                for (float dx = -40; dx <= 40; dx += 4)
                {
                    var w = new WalkingFarm();
                    w.Farm.State.Player.Stamina.Current = 100;
                    w.Session.PlaceFarmer(spot.X + dx, spot.Y + dy);
                    if (!w.World.Grid.IsFreeAt(spot.X + dx, spot.Y + dy)) fromBlocked++;
                    w.Farm.Do(new ClearDebris(spot.Id));
                    w.WalkUntilStopped();
                    tried++;
                }
            }
        }
        Assert.True(tried > 100);
        Assert.True(fromBlocked > 0, "the sweep must include farmers standing inside a blocked cell (the case that used to loop)");
    }
}
