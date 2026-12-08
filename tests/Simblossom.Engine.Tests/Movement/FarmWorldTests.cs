using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;
using Simblossom.Engine.Movement;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>A farm with the real layout attached, so walking works.</summary>
public sealed class WalkingFarm
{
    public static readonly FarmLayout Layout = FarmLayoutLoader.Load(DirectoryContentSource.ForRepo());

    public WalkingFarm(bool allFields = false, ulong seed = 2026)
    {
        Farm = new Farm(seed);
        if (allFields)
        {
            // Every lot turned into its field, as if farm land had been built on each.
            foreach (var field in Layout.Fields.Values.Where(f => f.Id != FarmLayout.HomeField))
            {
                var state = new FieldState { Id = field.Id, Name = field.Name };
                foreach (var spot in field.Plots) state.Plots.Add(new Plot { Id = spot.Id, FieldId = field.Id });
                Farm.State.Fields[field.Id] = state;
            }
        }
        if (allFields) Farm.State.BuildingLevels[FarmLayout.Footbridge] = 2; // the way over to the new land
        Farm.Session.AttachWorld(Layout);
        Farm.Session.PlaceFarmer(Layout.Spawn.X, Layout.Spawn.Y);
        Farm.Events.Clear();
    }

    public Farm Farm { get; }

    public GameSession Session => Farm.Session;

    public FarmWorld World => Farm.Session.World!;

    /// <summary>Ticks at 60 fps until the farmer stops, and returns the seconds it took.</summary>
    public float WalkUntilStopped(float maxSeconds = 60)
    {
        float t = 0;
        while (Session.IsWalking && t < maxSeconds)
        {
            Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
            t += 1 / 60f;
        }
        return t;
    }
}

public class FarmLayoutTests
{
    private static readonly FarmLayout Layout = WalkingFarm.Layout;

    [Fact]
    public void TheWorld_Is2280By700_WithFiveZoomSteps()
    {
        Assert.Equal((2280f, 700f), (Layout.Width, Layout.Height));
        Assert.Equal([0.5f, 0.65f, 0.8f, 1f, 1.25f], Layout.ZoomSteps);
        Assert.Equal(8, Layout.CellSize);
    }

    [Fact]
    public void Fields_HaveTheDesignsPlotCounts()
    {
        var counts = Layout.Fields.ToDictionary(f => f.Key, f => f.Value.Plots.Count);

        Assert.Equal(16, counts["field"]);
        Assert.Equal(9, counts["north"]);
        Assert.Equal(9, counts["road"]);
        Assert.Equal(12, counts["east"]);
        Assert.Equal(9, counts["west"]);
        Assert.Equal(12, counts["south"]);
    }

    [Fact]
    public void HomePlotIds_MatchTheNewGameDefaults()
    {
        Assert.Equal(NewGame.DefaultHomePlotIds, Layout.Fields["field"].Plots.Select(p => p.Id));
    }

    [Fact]
    public void PlotIds_AreUniqueAcrossTheFarm()
    {
        var ids = Layout.Fields.Values.SelectMany(f => f.Plots).Select(p => p.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(67 + 64, ids.Count); // and the four parcels across the river
    }

    [Fact]
    public void EveryField_HasFenceArtForAllFiveLevels()
    {
        foreach (var field in Layout.Fields.Values)
        {
            Assert.Equal([1, 2, 3, 4, 5], field.Fences.Keys.Order());
            Assert.All(field.Fences.Values, f => Assert.StartsWith("farm/fences/", f.Back.Asset));
        }
    }

    [Fact]
    public void Lots_HaveTheDesignsPrices_AndOutlines()
    {
        Assert.Equal(["north", "road", "east", "west", "south", "river", "ford", "hillside", "longacre"], Layout.Lots.Select(l => l.Key));
        Assert.Equal([0, 0, 600, 900, 1500, 2500, 3500, 5000, 7500], Layout.Lots.Select(l => l.Price));
        Assert.Equal([false, false, true, true, true, true, true, true, true], Layout.Lots.Select(l => l.IsParcel));
        Assert.All(Layout.Lots, l => Assert.Equal(4, l.Polygon.Count));
        // The outline is in world units: the north lot's top corner.
        Assert.Equal(new Pt(910 + 105.6f, 200), Layout.Lot("north")!.Polygon[0]);
    }

    [Fact]
    public void Buildings_BuildMenu_AndFixedSpots_AreLoaded()
    {
        Assert.Equal(["coop", "cottage", "greenhouse", "shed"], Layout.Buildings.Keys.Order());
        Assert.Equal(0.82f, Layout.Buildings["cottage"].Scale);
        Assert.Equal(["farmland", "polytunnel", "hutch", "shed", "stand", "orchard", "hives"], Layout.BuildMenu.Select(b => b.Key));
        Assert.Equal([100, 400, 250, 200, 300, 350, 220], Layout.BuildMenu.Select(b => b.Cost));
        Assert.Equal(new Pt(1180, 640), Layout.Spawn);
        Assert.Equal(new Pt(700, 250), Layout.Bench);
        Assert.Equal(new Pt(1110, 525), Layout.OrderBox);
        Assert.Equal(18 + 14, Layout.Blockers.Count(b => b.Label.StartsWith("trees", StringComparison.Ordinal)));
    }
}

public class FarmWorldTests
{
    /// <summary>How close a walked path (a polyline) comes to a point.</summary>
    private static float DistanceToPath(IReadOnlyList<Vector2> path, Vector2 point)
    {
        float best = float.MaxValue;
        for (int i = 1; i < path.Count; i++) best = MathF.Min(best, NavGrid.DistanceToSegment(point, path[i - 1], path[i]));
        return best;
    }

    [Fact]
    public void TheSpawnPoint_IsWalkable()
    {
        var w = new WalkingFarm();

        Assert.True(w.World.Grid.IsFreeAt(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y));
    }

    [Fact]
    public void Trees_ThePond_AndBuildings_Block()
    {
        var grid = new WalkingFarm().World.Grid;

        Assert.False(grid.IsFreeAt(544, 27));    // a tree
        Assert.False(grid.IsFreeAt(165, 288));   // the pond
        Assert.False(grid.IsFreeAt(385, 425));   // the scarecrow
        var cottage = FarmWorld.BuildingFootprint(WalkingFarm.Layout.Buildings["cottage"]);
        Assert.False(grid.IsFreeAt(cottage.Centre.X, cottage.Centre.Y));
    }

    [Fact]
    public void FieldsAndCrops_AreWalkable()
    {
        var w = new WalkingFarm();

        foreach (var spot in WalkingFarm.Layout.Fields["field"].Plots)
            Assert.True(w.World.Grid.IsFreeAt(spot.X, spot.Y), spot.Id);
    }

    [Fact]
    public void TheHedgerow_BlocksAtLevelOne_ExceptAtTheGate()
    {
        var w = new WalkingFarm();
        var field = WalkingFarm.Layout.Fields["field"];
        var (top, right, bottom, left) = FarmWorld.FenceCorners(field);
        var grid = w.World.Grid;

        // The middle of the three ungated edges is blocked…
        Assert.False(grid.IsFreeAt((top.X + right.X) / 2, (top.Y + right.Y) / 2));
        Assert.False(grid.IsFreeAt((right.X + bottom.X) / 2, (right.Y + bottom.Y) / 2));
        Assert.False(grid.IsFreeAt((left.X + top.X) / 2, (left.Y + top.Y) / 2));
        // …and the gate, in the middle of the front-left edge, is open.
        var gate = w.World.Gates["field"];
        Assert.True(grid.IsFreeAt(gate.X, gate.Y));
        Assert.Equal((left + bottom) / 2, gate);
    }

    [Fact]
    public void TheFence_SurroundsEveryPlot()
    {
        var field = WalkingFarm.Layout.Fields["field"];
        var (top, right, bottom, left) = FarmWorld.FenceCorners(field);

        foreach (var p in field.Plots)
        {
            Assert.InRange(p.X, left.X, right.X);
            Assert.InRange(p.Y, top.Y, bottom.Y);
        }
    }

    [Fact]
    public void FromOutside_AHomePlotIsOnlyReachableThroughTheGate()
    {
        var w = new WalkingFarm();
        var gate = w.World.Gates["field"];
        var spot = WalkingFarm.Layout.Fields["field"].Plots[0];

        var path = w.World.FindPath(new Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y), new Vector2(spot.X, spot.Y + 7));

        Assert.NotNull(path);
        Assert.True(DistanceToPath(path, gate) < 16, $"the path does not go through the gate {gate}: " + string.Join(" > ", path) + $" corners {FarmWorld.FenceCorners(WalkingFarm.Layout.Fields["field"])}");
    }

    [Fact]
    public void FieldsThatDoNotExistYet_HaveNoFence()
    {
        var w = new WalkingFarm();
        var north = WalkingFarm.Layout.Fields["north"];
        var (top, right, _, _) = FarmWorld.FenceCorners(north);

        Assert.True(w.World.Grid.IsFreeAt((top.X + right.X) / 2, (top.Y + right.Y) / 2));
        Assert.False(w.World.Gates.ContainsKey("north"));
    }

    [Theory]
    [InlineData(4, 350)]
    [InlineData(2276, 350)]
    [InlineData(700, 4)]
    [InlineData(700, 696)]
    public void TheFarmerStopsShortOfTheEdge(float x, float y)
    {
        var w = new WalkingFarm();

        Assert.False(w.World.Grid.IsFreeAt(x, y));
    }

    [Theory]
    [InlineData(700, 668)]
    [InlineData(1100, 668)]
    public void TheFarmerStopsAboveTheSouthernTrees(float x, float y)
    {
        var w = new WalkingFarm();

        Assert.False(w.World.Grid.IsFreeAt(x, y));
    }

    [Fact]
    public void EveryTarget_IsReachableFromTheSpawnPoint()
    {
        var w = new WalkingFarm(allFields: true);
        var spawn = new Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y);
        var targets = new List<TargetId>();
        targets.AddRange(WalkingFarm.Layout.Fields.Values.SelectMany(f => f.Plots).Select(p => TargetId.ForPlot(p.Id)));
        targets.AddRange(WalkingFarm.Layout.Buildings.Keys.Select(b => new TargetId(TargetId.Building, b)));
        targets.AddRange(WalkingFarm.Layout.Lots.Select(l => new TargetId(TargetId.Lot, l.Key)));
        targets.AddRange(WalkingFarm.Layout.Fields.Keys.Select(f => new TargetId(TargetId.Sign, f)));
        targets.Add(new TargetId(TargetId.Bench));
        targets.Add(new TargetId(TargetId.OrderBox));

        var unreachable = new List<string>();
        foreach (var target in targets)
        {
            var stand = w.World.StandPoint(target, w.Farm.State);
            if (stand is null || w.World.FindPath(spawn, stand.Value) is null) unreachable.Add(target.ToString());
        }

        Assert.True(unreachable.Count == 0, "Unreachable: " + string.Join(", ", unreachable));
        Assert.Equal(131 + 4 + 9 + 10 + 2, targets.Count);
    }

    [Fact]
    public void EveryFieldsPlots_AreInsideItsFence_AndReachedThroughItsGate()
    {
        var w = new WalkingFarm(allFields: true);
        var spawn = new Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y);

        foreach (var field in WalkingFarm.Layout.Fields.Values)
        {
            var gate = w.World.Gates[field.Id];
            var spot = field.Plots[field.Plots.Count / 2];
            var path = w.World.FindPath(spawn, w.World.StandPoint(TargetId.ForPlot(spot.Id), w.Farm.State)!.Value);
            Assert.NotNull(path);
            Assert.True(DistanceToPath(path, gate) < 16, $"{field.Id}: the path misses the gate");
        }
    }

    [Fact]
    public void PlotStandPoints_AreInsideTheField_JustSouthOfThePlot()
    {
        var w = new WalkingFarm();
        var spot = WalkingFarm.Layout.Fields["field"].Plots[5];

        var stand = w.World.StandPoint(TargetId.ForPlot(spot.Id), w.Farm.State)!.Value;

        Assert.Equal(spot.X, stand.X, 1);
        Assert.InRange(stand.Y - spot.Y, 0, 12);
    }

    [Fact]
    public void ATargetThatIsNotOnTheFarm_HasNoStandPoint()
    {
        var w = new WalkingFarm();

        Assert.Null(w.World.StandPoint(TargetId.ForPlot("NA1"), w.Farm.State)); // the north field isn't built
        Assert.Null(w.World.StandPoint(new TargetId(TargetId.Building, "castle"), w.Farm.State));
    }

    [Fact]
    public void APlacedObject_Blocks_AndIsRemovedAgain()
    {
        var w = new WalkingFarm();
        Assert.True(w.World.Grid.IsFreeAt(1000, 600));

        w.World.AddPlaced(new PlacedBlocker("lot:road", Blocker.Ellipse("hutch", 1000, 600, 30, 14)), w.Farm.State);
        Assert.False(w.World.Grid.IsFreeAt(1000, 600));

        w.World.RemovePlaced("lot:road", w.Farm.State);
        Assert.True(w.World.Grid.IsFreeAt(1000, 600));
    }
}

public class WalkingTests
{
    [Fact]
    public void WalkTo_APlot_Walks_AndArrives()
    {
        var w = new WalkingFarm();

        var result = w.Farm.Do(new WalkTo(TargetId.ForPlot("A1")));
        Assert.True(result.Ok);
        Assert.True(w.Session.IsWalking);
        Assert.Contains(new WalkStarted(TargetId.ForPlot("A1")), w.Farm.Events);

        float seconds = w.WalkUntilStopped();

        Assert.False(w.Session.IsWalking);
        Assert.Contains(new Arrived(TargetId.ForPlot("A1")), w.Farm.Events);
        Assert.True(w.Session.IsNear(TargetId.ForPlot("A1")));
        Assert.InRange(seconds, 2f, 12f);
    }

    [Fact]
    public void TheFarmer_MovesAt180UnitsPerSecond()
    {
        var w = new WalkingFarm();
        var start = new Vector2(w.Session.Farmer.X, w.Session.Farmer.Y);
        w.Farm.Do(new WalkToPoint(start.X - 300, start.Y)); // open road westwards

        w.Session.Tick(TimeSpan.FromSeconds(0.1));
        w.Session.Tick(TimeSpan.FromSeconds(0.1));

        float moved = Vector2.Distance(start, new Vector2(w.Session.Farmer.X, w.Session.Farmer.Y));
        Assert.Equal(36f, moved, 0);
    }

    [Fact]
    public void WalkingLeft_FacesLeft_WalkingRight_FacesRight()
    {
        var w = new WalkingFarm();

        w.Farm.Do(new WalkToPoint(w.Session.Farmer.X - 200, w.Session.Farmer.Y));
        w.Session.Tick(TimeSpan.FromSeconds(0.1));
        Assert.True(w.Session.Farmer.FacingLeft);
        Assert.True(w.Session.Farmer.Walking);

        w.Farm.Do(new WalkToPoint(w.Session.Farmer.X + 100, w.Session.Farmer.Y));
        w.Session.Tick(TimeSpan.FromSeconds(0.1));
        Assert.False(w.Session.Farmer.FacingLeft);
    }

    [Fact]
    public void TappingDuringAWalk_ReTargetsFromWhereTheFarmerIs()
    {
        var w = new WalkingFarm();
        w.Farm.Do(new WalkTo(TargetId.ForPlot("A1")));
        for (int i = 0; i < 30; i++) w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
        var midway = new Vector2(w.Session.Farmer.X, w.Session.Farmer.Y);

        w.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "shed")));
        w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));

        Assert.True(Vector2.Distance(midway, new Vector2(w.Session.Farmer.X, w.Session.Farmer.Y)) < 4); // no jump
        w.WalkUntilStopped();
        Assert.Contains(new Arrived(new TargetId(TargetId.Building, "shed")), w.Farm.Events);
        Assert.DoesNotContain(new Arrived(TargetId.ForPlot("A1")), w.Farm.Events);
    }

    [Fact]
    public void TheWalk_NeverStepsOnABlockedCell()
    {
        var w = new WalkingFarm();
        w.Farm.Do(new WalkTo(TargetId.ForPlot("D4")));

        while (w.Session.IsWalking)
        {
            w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
            Assert.True(w.World.Grid.IsFreeAt(w.Session.Farmer.X, w.Session.Farmer.Y), $"blocked at {w.Session.Farmer.X}, {w.Session.Farmer.Y}");
        }
    }

    [Fact]
    public void UseTool_FromFarAway_WalksFirst_ThenDoesTheJob()
    {
        var w = new WalkingFarm();
        w.Farm.Do(new SelectTool(Tool.Hoe));

        var result = w.Farm.Do(new UseTool("B2"));

        Assert.True(result.Ok);
        Assert.Equal(PlotState.Overgrown, w.Farm.Plot("B2").State); // not yet: the farmer is still walking
        w.WalkUntilStopped();
        Assert.Equal(PlotState.Empty, w.Farm.Plot("B2").State);
        Assert.Contains(new PlotCleared("B2"), w.Farm.Events);
    }

    [Fact]
    public void UseTool_WhenAlreadyThere_ActsAtOnce()
    {
        var w = new WalkingFarm();
        w.Farm.Do(new WalkTo(TargetId.ForPlot("B2")));
        w.WalkUntilStopped();
        w.Farm.Do(new SelectTool(Tool.Hoe));

        w.Farm.Do(new UseTool("B2"));

        Assert.False(w.Session.IsWalking);
        Assert.Equal(PlotState.Empty, w.Farm.Plot("B2").State);
    }

    [Fact]
    public void WalkingIsFree_ItCostsNoStamina()
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 0;

        Assert.True(w.Farm.Do(new WalkTo(TargetId.ForPlot("A1"))).Ok);
        w.WalkUntilStopped();

        Assert.Equal(0, w.Farm.State.Player.Stamina.Current);
        Assert.True(w.Session.IsNear(TargetId.ForPlot("A1")));
    }

    [Fact]
    public void Sit_WalksToTheBench_Sits_RefillsStamina_AndKeepsSittingWhenFull()
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 40;

        Assert.True(w.Farm.Do(new Sit()).Ok);
        w.WalkUntilStopped();
        Assert.True(w.Session.Farmer.Sitting);
        Assert.Contains(w.Farm.Events, e => e is SatDown);
        var dateBefore = w.Farm.State.Date;

        float t = 0;
        // SB-25 changed this: a full bar no longer stands the farmer up, so the loop runs until the bar is full.
        while (w.Farm.State.Player.Stamina.Current < 100 && t < 20)
        {
            w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
            t += 1 / 60f;
        }

        Assert.Equal(100, w.Farm.State.Player.Stamina.Current);
        Assert.True(w.Session.Farmer.Sitting);
        Assert.DoesNotContain(w.Farm.Events, e => e is StoodUp);
        Assert.InRange(t, 3.5f, 4.6f);             // 60 points at 15 a second
        Assert.Equal(dateBefore, w.Farm.State.Date); // resting never moves the date
    }

    [Fact]
    public void StandUp_EndsTheRestEarly_AndWalkingAwayStandsUpToo()
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 10;
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();

        Assert.True(w.Farm.Do(new StandUp()).Ok);
        Assert.False(w.Session.Farmer.Sitting);
        Assert.False(w.Farm.Do(new StandUp()).Ok);

        w.Farm.Do(new Sit());
        Assert.True(w.Session.Farmer.Sitting);
        w.Farm.Do(new WalkTo(TargetId.ForPlot("A1")));
        Assert.False(w.Session.Farmer.Sitting);
    }

    [Fact]
    public void ALongStall_NeverTeleportsTheFarmer()
    {
        var w = new WalkingFarm();
        var start = new Vector2(w.Session.Farmer.X, w.Session.Farmer.Y);
        w.Farm.Do(new WalkTo(TargetId.ForPlot("A1")));

        w.Session.Tick(TimeSpan.FromSeconds(30));

        Assert.True(Vector2.Distance(start, new Vector2(w.Session.Farmer.X, w.Session.Farmer.Y)) <= 180 * 0.25f + 0.5f);
    }

    [Fact]
    public void WithoutAWorld_WalkingIsRefused_ButPlotCommandsStillWork()
    {
        var farm = new Farm();

        Assert.False(farm.Do(new WalkTo(TargetId.ForPlot("A1"))).Ok);
        Assert.True(farm.Do(new UseTool("A1")).Ok);
    }
}
