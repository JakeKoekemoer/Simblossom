using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>SB-19: decor spots, placing, moving and putting away decorations, and what they do to charm and walking.</summary>
public class DecorTests
{
    private static IReadOnlyList<DecorSpot> Spots => WalkingFarm.Layout.DecorSpots;
    private static IEnumerable<DecorSpot> Ordinary => Spots.Where(s => s.Lot is null && !s.Wall);

    private static void Give(WalkingFarm w, string id, int n = 1) => InventoryService.Add(w.Farm.State.Inventory, id, Quality.Standard, n);

    private static void PlaceAndWalk(WalkingFarm w, string spot, string id)
    {
        Give(w, id);
        Assert.True(w.Farm.Do(new PlaceDecoration(spot, id)).Ok);
        w.WalkUntilStopped();
    }

    [Fact]
    public void ThereAreFourteenOrdinarySpots_OneWallSpot_AndTwoPerParcel()
    {
        Assert.Equal(14, Ordinary.Count());
        Assert.Equal(1, Spots.Count(s => s.Wall));
        foreach (var lot in WalkingFarm.Layout.Lots.Where(l => l.IsParcel))
            Assert.Equal(2, Spots.Count(s => s.Lot == lot.Key));
        Assert.Equal(Spots.Count, Spots.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void EveryOrdinarySpot_IsOnOpenMeadow_AwayFromEverythingElse()
    {
        var layout = WalkingFarm.Layout;
        foreach (var spot in Ordinary)
        {
            Assert.InRange(spot.X, 0, layout.Width);
            Assert.InRange(spot.Y, 0, layout.Height);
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
            foreach (var d in layout.Debris)
                Assert.True(Math.Abs(d.X - spot.X) > 40 || Math.Abs(d.Y - spot.Y) > 30, $"{spot.Id} is on debris {d.Id}");
            foreach (var c in layout.ClutterSpots.Where(c => c.Lot is null))
                Assert.True(Math.Abs(c.X - spot.X) > 40 || Math.Abs(c.Y - spot.Y) > 30, $"{spot.Id} is on clutter {c.Id}");
            foreach (var other in Ordinary.Where(o => o.Id != spot.Id))
                Assert.True(Math.Abs(other.X - spot.X) > 40 || Math.Abs(other.Y - spot.Y) > 30, $"{spot.Id} is on spot {other.Id}");
        }
    }

    [Fact]
    public void EveryOrdinarySpot_IsReachable_AndATapTarget_AndFreeUntilSomethingStandsThere()
    {
        var w = new WalkingFarm();
        foreach (var spot in Ordinary)
        {
            var target = new TargetId(TargetId.Decor, spot.Id);
            var stand = w.World.StandPoint(target, w.Farm.State);
            Assert.NotNull(stand);
            Assert.True(w.World.FindPath(new System.Numerics.Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y), stand!.Value) is not null, $"{spot.Id} cannot be reached");
            Assert.Contains(w.Session.Targets, t => t.Id == target);
            Assert.True(w.World.Grid.IsFreeAt(spot.X, spot.Y), $"{spot.Id} should be free while empty");
        }
    }

    [Fact]
    public void ParcelSpots_ExistOnlyOnceTheParcelIsBought()
    {
        var w = new WalkingFarm();
        var spot = Spots.First(s => s.Lot == "east");
        var target = new TargetId(TargetId.Decor, spot.Id);
        Assert.DoesNotContain(w.Session.Targets, t => t.Id == target);
        Give(w, "bird_bath");
        Assert.False(w.Farm.Do(new PlaceDecoration(spot.Id, "bird_bath")).Ok);

        w.Farm.State.Flags["lot.owned.east"] = 1;
        w.World.Rebuild(w.Farm.State);
        w.Session.Touch();

        Assert.Contains(w.Session.Targets, t => t.Id == target);
    }

    [Fact]
    public void Placing_WalksThere_ThenStandsTheDecoration_RaisesCharm_AndBlocksTheCell()
    {
        var w = new WalkingFarm();
        int before = w.Session.Charm.Score;
        var spot = Ordinary.First();
        Give(w, "bird_bath");

        var result = w.Farm.Do(new PlaceDecoration(spot.Id, "bird_bath"));
        Assert.True(result.Ok);
        Assert.True(w.Session.IsWalking);
        w.WalkUntilStopped();

        Assert.Equal("bird_bath", w.Farm.State.PlacedDecor[spot.Id]);
        Assert.Equal(0, w.Farm.State.Inventory.CountEverywhere("bird_bath"));
        Assert.Equal(before + 8, w.Session.Charm.Score);
        Assert.Equal(8, w.Session.Charm.Lines.Single(l => l.Name == "Decorations").Value);
        Assert.False(w.World.Grid.IsFreeAt(spot.X, spot.Y));
        Assert.Contains(w.Farm.Events, e => e is DecorationPlaced p && p.SpotId == spot.Id && p.DecorationId == "bird_bath");
        Assert.Contains(w.Session.Targets, t => t.Id == new TargetId(TargetId.Decor, spot.Id));
    }

    [Fact]
    public void PlacingWhatYouDoNotOwn_IsRefused()
    {
        var w = new WalkingFarm();
        var result = w.Farm.Do(new PlaceDecoration(Ordinary.First().Id, "bird_bath"));
        Assert.False(result.Ok);
    }

    [Fact]
    public void OneDecorationPerSpot()
    {
        var w = new WalkingFarm();
        var spot = Ordinary.First();
        PlaceAndWalk(w, spot.Id, "bird_bath");
        Give(w, "scarecrow");
        Assert.False(w.Farm.Do(new PlaceDecoration(spot.Id, "scarecrow")).Ok);
        Assert.Equal(1, w.Farm.State.Inventory.CountEverywhere("scarecrow"));
    }

    [Fact]
    public void Bunting_SetsTheBuntingFlag_AndPuttingItAwayClearsIt()
    {
        var w = new WalkingFarm();
        var spot = Ordinary.First();
        PlaceAndWalk(w, spot.Id, "bunting");
        Assert.Equal(1, w.Farm.State.Flags.GetValueOrDefault("bunting_placed"));

        Assert.True(w.Farm.Do(new PutAwayDecoration(spot.Id)).Ok);
        Assert.Equal(0, w.Farm.State.Flags.GetValueOrDefault("bunting_placed"));
    }

    [Fact]
    public void Moving_KeepsTheCharm_AndMovesTheBlocker()
    {
        var w = new WalkingFarm();
        var from = Ordinary.First();
        var to = Ordinary.Skip(1).First();
        PlaceAndWalk(w, from.Id, "scarecrow");
        int charm = w.Session.Charm.Score;

        Assert.True(w.Farm.Do(new MoveDecoration(from.Id, to.Id)).Ok);

        Assert.False(w.Farm.State.PlacedDecor.ContainsKey(from.Id));
        Assert.Equal("scarecrow", w.Farm.State.PlacedDecor[to.Id]);
        Assert.Equal(charm, w.Session.Charm.Score);
        Assert.True(w.World.Grid.IsFreeAt(from.X, from.Y));
        Assert.False(w.World.Grid.IsFreeAt(to.X, to.Y));
        Assert.Contains(w.Farm.Events, e => e is DecorationMoved m && m.FromSpotId == from.Id && m.ToSpotId == to.Id);
    }

    [Fact]
    public void MovingOntoATakenSpot_IsRefused()
    {
        var w = new WalkingFarm();
        var a = Ordinary.First();
        var b = Ordinary.Skip(1).First();
        PlaceAndWalk(w, a.Id, "scarecrow");
        PlaceAndWalk(w, b.Id, "bird_bath");
        Assert.False(w.Farm.Do(new MoveDecoration(a.Id, b.Id)).Ok);
    }

    [Fact]
    public void PuttingAway_ReturnsItToStorage_LowersCharm_AndFreesTheCell()
    {
        var w = new WalkingFarm();
        var spot = Ordinary.First();
        int bare = w.Session.Charm.Score;
        PlaceAndWalk(w, spot.Id, "lantern_post");

        Assert.True(w.Farm.Do(new PutAwayDecoration(spot.Id)).Ok);

        Assert.Equal(bare, w.Session.Charm.Score);
        Assert.Equal(1, w.Farm.State.Inventory.Storage.Count("lantern_post"));
        Assert.True(w.World.Grid.IsFreeAt(spot.X, spot.Y));
        Assert.Empty(w.Farm.State.PlacedDecor);
        Assert.Contains(w.Farm.Events, e => e is DecorationPutAway p && p.SpotId == spot.Id);
    }

    [Fact]
    public void TheFramedPrint_HangsOnTheWall_CountsAsSpecial_AndNeverBlocks()
    {
        var w = new WalkingFarm();
        var wall = Spots.Single(s => s.Wall);
        Give(w, "framed_print");

        Assert.False(w.Farm.Do(new PlaceDecoration(Ordinary.First().Id, "framed_print")).Ok);
        Assert.True(w.Farm.Do(new PlaceDecoration(wall.Id, "framed_print")).Ok);
        w.WalkUntilStopped();

        Assert.Equal(10, w.Session.Charm.Lines.Single(l => l.Name == "Special").Value);
        Assert.Equal(0, w.Session.Charm.Lines.Single(l => l.Name == "Decorations").Value);
        Assert.Equal(w.World.Grid.IsFreeAt(wall.X, wall.Y), new WalkingFarm().World.Grid.IsFreeAt(wall.X, wall.Y));
    }

    [Fact]
    public void ARoundOfDecorating_ReachesPlain_FromAnUntidyFarm()
    {
        // The journey of SB-23 in small: clear everything and place a bird bath and bunting.
        var w = new WalkingFarm();
        foreach (var c in WalkingFarm.Layout.ClutterSpots.Where(c => c.Lot is null)) w.Farm.State.ClearedClutter.Add(c.Id);
        foreach (var d in WalkingFarm.Layout.Debris) w.Farm.State.ClearedDebris.Add(d.Id);
        foreach (var (_, plot) in w.Farm.State.AllPlots()) plot.State = Simblossom.Domain.Farming.PlotState.Empty;
        w.Session.Touch();
        Assert.Equal(0, w.Session.Charm.Score);

        PlaceAndWalk(w, Ordinary.First().Id, "bird_bath");
        PlaceAndWalk(w, Ordinary.Skip(1).First().Id, "bunting");

        Assert.Equal(12, w.Session.Charm.Score);
        Assert.Equal("Plain", w.Session.Charm.Label);
    }
}
