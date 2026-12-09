using Simblossom.Contracts;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

public class HitTestTests
{
    [Theory]
    [InlineData(100, 50, true)]      // centre
    [InlineData(118.4f, 50, true)]   // right tip
    [InlineData(100, 40.8f, true)]   // top tip
    [InlineData(109.2f, 45.4f, true)] // on the edge
    [InlineData(112, 44, false)]     // inside the bounding box, outside the diamond
    [InlineData(119, 50, false)]
    [InlineData(100, 60, false)]
    public void Diamond_OfAPlot(float x, float y, bool expected)
    {
        Assert.Equal(expected, HitTest.InDiamond(x, y, 100, 50, 18.4f, 9.2f));
    }

    [Fact]
    public void Diamond_WithNoSize_ContainsNothing()
    {
        Assert.False(HitTest.InDiamond(0, 0, 0, 0, 0, 0));
    }

    [Theory]
    [InlineData(10, 20, true)]
    [InlineData(40, 60, true)]
    [InlineData(41, 30, false)]
    [InlineData(20, 19, false)]
    public void Box_IncludesItsEdges(float x, float y, bool expected)
    {
        Assert.Equal(expected, HitTest.InBox(x, y, new Box(10, 20, 30, 40)));
    }

    [Fact]
    public void Polygon_OfALot()
    {
        var north = WalkingFarm.Layout.Lot("north")!;

        Assert.True(HitTest.InPolygon(north.Centre.X, north.Centre.Y, north.Polygon));
        Assert.False(HitTest.InPolygon(north.Box.X + 4, north.Box.Y + 4, north.Polygon)); // a corner of the box, outside the diamond
        Assert.False(HitTest.InPolygon(north.Box.X - 10, north.Centre.Y, north.Polygon));
    }

    [Fact]
    public void Polygon_WorksForEitherWinding_AndForASlantedLot()
    {
        Pt[] clockwise = [new(0, 0), new(10, 0), new(10, 10), new(0, 10)];
        Pt[] counter = [new(0, 10), new(10, 10), new(10, 0), new(0, 0)];
        Assert.True(HitTest.InPolygon(5, 5, clockwise));
        Assert.True(HitTest.InPolygon(5, 5, counter));
        Assert.False(HitTest.InPolygon(15, 5, clockwise));

        var east = WalkingFarm.Layout.Lot("east")!; // a 3 × 4 lot: not a symmetric diamond
        Assert.True(HitTest.InPolygon(east.Centre.X, east.Centre.Y, east.Polygon));
        Assert.False(HitTest.InPolygon(east.Box.Right - 3, east.Box.Bottom - 3, east.Polygon));
    }

    [Fact]
    public void Pick_TakesTheTopMost_TheLastInDrawOrder()
    {
        WorldTarget[] targets =
        [
            WorldTarget.Rect(new TargetId("under"), new Box(0, 0, 100, 100), "under"),
            WorldTarget.Rect(new TargetId("over"), new Box(40, 40, 20, 20), "over"),
        ];

        Assert.Equal("over", HitTest.Pick(targets, 50, 50)!.Id.Kind);
        Assert.Equal("under", HitTest.Pick(targets, 10, 10)!.Id.Kind);
        Assert.Null(HitTest.Pick(targets, 200, 200));
    }
}

public class TargetBuilderTests
{
    [Fact]
    public void ANewFarm_HasItsPlotsBuildingsLotsSignBenchAndOrderBox()
    {
        var w = new WalkingFarm();

        var kinds = w.Session.Targets.GroupBy(t => t.Id.Kind).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(16, kinds[TargetId.Plot]);
        Assert.Equal(4, kinds[TargetId.Building]);
        Assert.Equal(5, kinds[TargetId.Lot]);
        Assert.Equal(1, kinds[TargetId.Sign]);
        Assert.Equal(1, kinds[TargetId.Bench]);
        Assert.Equal(1, kinds[TargetId.OrderBox]);
    }

    [Fact]
    public void TappingAPlotsCentre_PicksThatPlot()
    {
        var w = new WalkingFarm();

        foreach (var spot in WalkingFarm.Layout.Fields["field"].Plots)
            Assert.Equal(TargetId.ForPlot(spot.Id), w.Session.TargetAt(spot.X, spot.Y)!.Id);
    }

    [Fact]
    public void NeighbouringPlots_DoNotOverlap()
    {
        var w = new WalkingFarm();
        var a1 = WalkingFarm.Layout.FindPlot("A1")!;
        var b1 = WalkingFarm.Layout.FindPlot("B1")!;

        // Half-way between two neighbours is nobody's diamond (the tap diamonds are half the grid step).
        var between = w.Session.TargetAt((a1.X + b1.X) / 2, (a1.Y + b1.Y) / 2 - 6);

        Assert.True(between is null || between.Id.Kind != TargetId.Plot);
    }

    [Fact]
    public void Buildings_AreTappedByTheirHitBox()
    {
        var w = new WalkingFarm();
        var cottage = WalkingFarm.Layout.Buildings["cottage"];

        Assert.Equal(new TargetId(TargetId.Building, "cottage"), w.Session.TargetAt(cottage.HitBox.Centre.X, cottage.HitBox.Centre.Y)!.Id);
    }

    [Fact]
    public void TheFieldSign_IsOnTopOfWhateverIsUnderIt()
    {
        var w = new WalkingFarm();
        var sign = WalkingFarm.Layout.Fields["field"].Sign;

        Assert.Equal(new TargetId(TargetId.Sign, "field"), w.Session.TargetAt(sign.X, sign.Y)!.Id);
        Assert.Equal(TargetId.Sign, w.Session.Targets[^1].Id.Kind);
    }

    [Fact]
    public void Lots_SayWhetherTheyAreForSale()
    {
        var w = new WalkingFarm();

        Assert.Equal("Lot behind the cottage", w.Session.Targets.Single(t => t.Id == new TargetId(TargetId.Lot, "north")).Label);
        Assert.Equal("East meadow · for sale", w.Session.Targets.Single(t => t.Id == new TargetId(TargetId.Lot, "east")).Label);
    }

    [Fact]
    public void ALotWithAFieldOnIt_IsNoLongerALotTarget_ItsPlotsAre()
    {
        var w = new WalkingFarm(allFields: true);

        Assert.DoesNotContain(w.Session.Targets, t => t.Id.Kind == TargetId.Lot);
        Assert.Equal(131, w.Session.Targets.Count(t => t.Id.Kind == TargetId.Plot));
        Assert.Equal(10, w.Session.Targets.Count(t => t.Id.Kind == TargetId.Sign));
    }

    [Fact]
    public void OpenMeadow_IsNoTarget()
    {
        var w = new WalkingFarm();

        Assert.Null(w.Session.TargetAt(1300, 260));   // 31.5: moved off the rock beside it, whose tap target is bigger now
    }

    [Fact]
    public void Targets_AreCached_UntilTheStateChanges()
    {
        var w = new WalkingFarm();
        var first = w.Session.Targets;

        Assert.Same(first, w.Session.Targets);
        w.Farm.Do(new ClearPlot("A1"));
        Assert.NotSame(first, w.Session.Targets);
        Assert.Equal("Empty plot", w.Session.Targets.Single(t => t.Id == TargetId.ForPlot("A1")).Label);
    }

    [Fact]
    public void ExtraTargets_FromLaterSystems_AreIncluded()
    {
        var w = new WalkingFarm();
        w.Session.ExtraTargets = () => [WorldTarget.Rect(new TargetId(TargetId.Debris, "1"), new Box(1300, 190, 24, 24), "Rock")];
        w.Session.Touch();

        Assert.Equal(new TargetId(TargetId.Debris, "1"), w.Session.TargetAt(1310, 200)!.Id);
    }

    [Fact]
    public void WithoutAWorld_ThereAreNoTargets()
    {
        Assert.Empty(new Farm().Session.Targets);
    }
}
