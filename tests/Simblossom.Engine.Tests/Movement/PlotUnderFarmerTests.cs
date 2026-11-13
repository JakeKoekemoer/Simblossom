using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>
/// SB-4 (13 Nov): the player should not have to pick a tile. When the farmer is standing on a farm tile, that tile is the one the
/// game works on: the engine can say which plot is under the farmer's feet, and the app selects it when they stop.
/// </summary>
public class PlotUnderFarmerTests
{
    private static readonly FarmLayout Layout = WalkingFarm.Layout;
    private static readonly IReadOnlyList<PlotSpot> HomePlots = Layout.Fields[FarmLayout.HomeField].Plots;

    private static (WalkingFarm Farm, PlotSpot Spot) Farm(int plot = 0) => (new WalkingFarm(), HomePlots[plot]);

    [Fact]
    public void StandingOnAPlotsCentre_IsStandingOnThatPlot()
    {
        var (farm, spot) = Farm();

        farm.Session.PlaceFarmer(spot.X, spot.Y);

        Assert.Equal(spot.Id, farm.Session.PlotUnderFarmer());
    }

    [Fact]
    public void WhereTheFarmerStopsToUseAPlot_IsThatPlot_ForEveryPlotOfTheHomeField()
    {
        var farm = new WalkingFarm();

        foreach (var spot in HomePlots)
        {
            var stand = farm.World.StandPoint(TargetId.ForPlot(spot.Id), farm.Farm.State)!.Value;
            farm.Session.PlaceFarmer(stand.X, stand.Y);

            Assert.Equal(spot.Id, farm.Session.PlotUnderFarmer());
        }
    }

    [Fact]
    public void OnOpenGround_ThereIsNoPlotUnderTheFarmer()
    {
        var farm = new WalkingFarm();

        farm.Session.PlaceFarmer(Layout.Spawn.X, Layout.Spawn.Y);
        Assert.Null(farm.Session.PlotUnderFarmer());

        var first = HomePlots[0];
        farm.Session.PlaceFarmer(first.X - 200, first.Y); // well to the side of the field
        Assert.Null(farm.Session.PlotUnderFarmer());
    }

    [Fact]
    public void TheEdgeOfATile_IsInsideTheTile_AndJustPastItIsNot()
    {
        var (farm, spot) = Farm();

        // A tile is a diamond of the grid (one grid step wide each side of its centre), not the smaller tap target: the green paths
        // between the soil squares belong to a tile too, or the farmer would stand on nothing when standing between squares.
        farm.Session.PlaceFarmer(spot.X + FarmLayout.GridStepX - 2, spot.Y);
        Assert.Equal(spot.Id, farm.Session.PlotUnderFarmer());

        farm.Session.PlaceFarmer(spot.X + FarmLayout.GridStepX + 40, spot.Y);
        Assert.NotEqual(spot.Id, farm.Session.PlotUnderFarmer());

        // The corners of the bounding box are not on the tile: it is a diamond, not a rectangle.
        farm.Session.PlaceFarmer(spot.X + FarmLayout.GridStepX - 3, spot.Y + FarmLayout.GridStepY - 3);
        Assert.NotEqual(spot.Id, farm.Session.PlotUnderFarmer());
    }

    [Fact]
    public void OnTheLineBetweenTwoTiles_TheNearerCentreWins()
    {
        var farm = new WalkingFarm();
        var a = HomePlots[0];
        var b = HomePlots.Where(p => p.Id != a.Id).OrderBy(p => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(a.X, a.Y))).First();

        // Three quarters of the way from a to b: closer to b.
        var point = Vector2.Lerp(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y), 0.75f);
        farm.Session.PlaceFarmer(point.X, point.Y);
        Assert.Equal(b.Id, farm.Session.PlotUnderFarmer());

        point = Vector2.Lerp(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y), 0.25f);
        farm.Session.PlaceFarmer(point.X, point.Y);
        Assert.Equal(a.Id, farm.Session.PlotUnderFarmer());
    }

    [Fact]
    public void WalkingToAPointOnTheField_EndsOnThatTile_AndSaysSo()
    {
        var farm = new WalkingFarm();
        var spot = HomePlots[HomePlots.Count / 2];
        var from = farm.World.StandPoint(TargetId.ForPlot(HomePlots[0].Id), farm.Farm.State)!.Value;
        farm.Session.PlaceFarmer(from.X, from.Y);
        farm.Farm.Events.Clear();

        farm.Session.Execute(new WalkToPoint(spot.X, spot.Y));
        farm.WalkUntilStopped();

        Assert.Equal(spot.Id, farm.Session.PlotUnderFarmer());
        // The walk ends with an arrival on open ground: that is what makes the app select the tile.
        Assert.Contains(farm.Farm.Events, e => e is Arrived { Target.Kind: TargetId.Ground });
    }

    [Fact]
    public void WalkingPastTilesOnTheWayToAnother_DoesNotChangeTheAnswerUntilTheFarmerStops()
    {
        var farm = new WalkingFarm();
        var start = HomePlots[0];
        var end = HomePlots[^1];
        farm.Session.PlaceFarmer(start.X, start.Y);

        farm.Session.Execute(new WalkToPoint(end.X, end.Y));
        farm.Session.Tick(TimeSpan.FromSeconds(0.1));

        Assert.True(farm.Session.IsWalking);
        farm.WalkUntilStopped();
        Assert.False(farm.Session.IsWalking);
        Assert.Equal(end.Id, farm.Session.PlotUnderFarmer());
    }

    [Fact]
    public void WithNoWorld_ThereIsNothingUnderTheFarmer()
    {
        var farm = new Simblossom.Engine.Tests.Farm(); // rule tests have no world attached

        Assert.Null(farm.Session.PlotUnderFarmer());
    }
}
