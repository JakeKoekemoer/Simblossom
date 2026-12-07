using Simblossom.Contracts;
using Simblossom.Domain.Calendar;

namespace Simblossom.Engine.Tests.Movement;

public class DebrisTests
{
    [Fact]
    public void ThereAreEightSpots_FourRocksThreeStumpsOnePatch()
    {
        var spots = WalkingFarm.Layout.Debris;

        Assert.Equal(8, spots.Count);
        Assert.Equal(4, spots.Count(s => s.Kind == "rock"));
        Assert.Equal(3, spots.Count(s => s.Kind == "stump"));
        Assert.Equal(1, spots.Count(s => s.Kind == "mushrooms"));
        Assert.Equal(spots.Count, spots.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void EverySpot_IsOnOpenMeadow_AwayFromFieldsLotsAndBuildings()
    {
        var layout = WalkingFarm.Layout;
        foreach (var spot in layout.Debris)
        {
            foreach (var plot in layout.Fields.Values.SelectMany(f => f.Plots))
                Assert.True(Math.Abs(plot.X - spot.X) > 60 || Math.Abs(plot.Y - spot.Y) > 45, $"{spot.Id} is on plot {plot.Id}");
            foreach (var lot in layout.Lots)
            {
                bool inside = spot.X > lot.Polygon.Min(p => p.X) - 24 && spot.X < lot.Polygon.Max(p => p.X) + 24
                              && spot.Y > lot.Polygon.Min(p => p.Y) - 24 && spot.Y < lot.Polygon.Max(p => p.Y) + 24;
                Assert.False(inside, $"{spot.Id} is on lot {lot.Key}");
            }
            foreach (var b in layout.Buildings.Values)
            {
                bool inside = spot.X > b.HitBox.X - 24 && spot.X < b.HitBox.X + b.HitBox.W + 24
                              && spot.Y > b.HitBox.Y - 24 && spot.Y < b.HitBox.Y + b.HitBox.H + 24;
                Assert.False(inside, $"{spot.Id} is on the {b.Id}");
            }
        }
    }

    [Fact]
    public void EverySpot_IsReachable_FromTheSpawn_AndIsATapTarget()
    {
        var w = new WalkingFarm(allFields: true);

        foreach (var spot in WalkingFarm.Layout.Debris)
        {
            var target = new TargetId(TargetId.Debris, spot.Id);
            var stand = w.World.StandPoint(target, w.Farm.State);
            Assert.NotNull(stand);
            var path = w.World.FindPath(new System.Numerics.Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y), stand!.Value);
            Assert.True(path is not null, $"{spot.Id} cannot be reached");
            Assert.Contains(w.Session.Targets, t => t.Id == target);
            Assert.False(w.World.Grid.IsFreeAt(spot.X, spot.Y), $"{spot.Id} should block its own cell");
        }
    }

    [Fact]
    public void Clearing_WalksThere_ThenGivesMaterials_AndSpendsStamina()
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 60;
        var stump = WalkingFarm.Layout.Debris.First(d => d.Kind == "stump");

        var result = w.Farm.Do(new ClearDebris(stump.Id));
        Assert.True(result.Ok);
        Assert.True(w.Session.IsWalking);
        w.WalkUntilStopped();

        Assert.Contains(stump.Id, w.Farm.State.ClearedDebris);
        Assert.InRange(w.Farm.State.Inventory.CountEverywhere("timber"), 2, 3);
        Assert.True(w.Farm.State.Player.Stamina.Current < 60);
        Assert.Contains(w.Farm.Events, e => e is DebrisCleared c && c.SpotId == stump.Id);
        Assert.DoesNotContain(w.Session.Targets, t => t.Id == new TargetId(TargetId.Debris, stump.Id));
    }

    [Fact]
    public void TheFirstWildMushrooms_TeachTheMushroomFry()
    {
        var w = new WalkingFarm();
        var patch = WalkingFarm.Layout.Debris.First(d => d.Kind == "mushrooms");
        var fry = Farm.Content.Recipe("mushroom_fry");
        Assert.False(Simblossom.Domain.Kitchen.KitchenService.IsLearned(w.Farm.State, Farm.Content, fry));

        w.Farm.Do(new ClearDebris(patch.Id));
        w.WalkUntilStopped();

        Assert.True(Simblossom.Domain.Kitchen.KitchenService.IsLearned(w.Farm.State, Farm.Content, fry));
        Assert.Contains(w.Farm.Events, e => e is ToastEvent t && t.Text == "You learned the mushroom fry.");
    }

    [Fact]
    public void ClearedSpots_AreRefused_UntilMonday()
    {
        var w = new WalkingFarm();
        var rock = WalkingFarm.Layout.Debris.First(d => d.Kind == "rock");
        w.Farm.State.ClearedDebris.Add(rock.Id);

        var result = w.Farm.Do(new ClearDebris(rock.Id));

        Assert.False(result.Ok);
        Assert.Contains("grows back on Monday", result.Reason);
    }

    [Fact]
    public void MondayMorning_RefillsEverySpot_WithAMorningRow()
    {
        var w = new WalkingFarm();
        foreach (var d in WalkingFarm.Layout.Debris) w.Farm.State.ClearedDebris.Add(d.Id);
        w.Farm.State.Date = GameDate.Start.AddDays(6); // Saturday night → Sunday: nothing yet

        w.Farm.Do(new Sleep());
        Assert.Equal(8, w.Farm.State.ClearedDebris.Count);

        w.Farm.Do(new Sleep()); // Sunday night → Monday
        Assert.Equal(Weekday.Monday, w.Farm.State.Date.Weekday);
        Assert.Empty(w.Farm.State.ClearedDebris);
        Assert.Contains(w.Session.LastMorningSummary!.Rows, r => r.Text.Contains("new rocks, stumps"));
        Assert.Contains(w.Session.Targets, t => t.Id.Kind == TargetId.Debris);
    }

    [Fact]
    public void WithNoRoom_ClearingIsRefused_AndTheSpotStays()
    {
        var w = new WalkingFarm();
        w.Farm.State.Inventory.Satchel.Capacity = 0;
        w.Farm.State.Inventory.Storage.Capacity = 0;
        var spot = WalkingFarm.Layout.Debris.First();
        w.Session.PlaceFarmer(spot.X, spot.Y + 14);

        var result = w.Farm.Do(new ClearDebris(spot.Id));

        Assert.False(result.Ok);
        Assert.DoesNotContain(spot.Id, w.Farm.State.ClearedDebris);
    }
}
