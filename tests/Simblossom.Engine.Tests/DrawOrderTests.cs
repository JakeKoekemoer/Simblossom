using Simblossom.Contracts;
using Simblossom.Engine.Movement;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>P15.5: z-order against the real layout. Whatever stands nearer the viewer (larger ground y) is drawn later.</summary>
public class DrawOrderTests
{
    private static readonly FarmLayout Layout = WalkingFarm.Layout;

    private static bool Inside(Box b, float x, float y) => x > b.X && x < b.Right && y > b.Y && y < b.Bottom;

    [Fact]
    public void HivesOnTheWestLot_AreDrawnOverTheGreenhouse()
    {
        // The owner saw the hives cut off by the greenhouse behind them: the hives were ground art, drawn before every sprite.
        var hives = Layout.BuildMenu.Single(b => b.Key == "hives");
        var west = Layout.Lots.Single(l => l.Key == "west");
        var art = new Box(west.Centre.X - hives.AnchorX, west.Centre.Y - hives.AnchorY, hives.W, hives.H);
        var greenhouse = Layout.Buildings["greenhouse"];
        Assert.True(art.X < greenhouse.HitBox.Right && art.Right > greenhouse.HitBox.X && art.Y < greenhouse.HitBox.Bottom && art.Bottom > greenhouse.HitBox.Y, "the art really overlaps the greenhouse");
        Assert.True(DrawOrder.LotObject(west) > DrawOrder.Building(greenhouse));
    }

    [Fact]
    public void EveryBuildableThing_OnEveryLot_OverlappingABuilding_HasADifferentKeyFromIt()
    {
        foreach (var lot in Layout.Lots.Where(l => l.Key != FarmLayout.HomeField))
            foreach (var item in Layout.BuildMenu.Where(m => m.Asset is not null))
            {
                var art = new Box(lot.Centre.X - item.AnchorX, lot.Centre.Y - item.AnchorY, item.W, item.H);
                foreach (var b in Layout.Buildings.Values)
                {
                    bool overlap = art.X < b.HitBox.Right && art.Right > b.HitBox.X && art.Y < b.HitBox.Bottom && art.Bottom > b.HitBox.Y;
                    if (overlap) Assert.NotEqual(DrawOrder.Building(b), DrawOrder.LotObject(lot));
                }
            }
    }

    [Fact]
    public void NoSmallThingStandsInsideABuildingsFootprint_ExceptTheBench()
    {
        // If one did, its order against the building would be a guess. The bench is the one deliberate case (it stands in front of the cottage wall).
        foreach (var b in Layout.Buildings.Values)
        {
            var foot = FarmWorld.BuildingFootprint(b);
            foreach (var d in Layout.Debris) Assert.False(Inside(foot, d.X, d.Y), $"debris {d.Id} in {b.Id}");
            foreach (var c in Layout.ClutterSpots) Assert.False(Inside(foot, c.X, c.Y), $"clutter {c.Id} in {b.Id}");
            foreach (var s in Layout.DecorSpots.Where(s => !s.Wall)) Assert.False(Inside(foot, s.X, s.Y), $"decor {s.Id} in {b.Id}");
            foreach (var l in Layout.Lots) Assert.False(Inside(foot, l.Centre.X, l.Centre.Y), $"lot {l.Key} in {b.Id}");
            Assert.False(Inside(foot, Layout.OrderBox.X, Layout.OrderBox.Y), $"order box in {b.Id}");
        }
    }

    [Fact]
    public void TheBench_IsDrawnInFrontOfTheCottage()
    {
        Assert.True(DrawOrder.Prop(Layout.Bench.Y) > DrawOrder.Building(Layout.Buildings["cottage"]));
    }

    [Fact]
    public void TheWallPrint_IsOverTheCottage_ButUnderTheBenchTheFarmerAndEverythingInFront()
    {
        float wall = DrawOrder.WallDecor(Layout);
        var cottage = Layout.Buildings["cottage"];
        Assert.True(wall > DrawOrder.Building(cottage));
        Assert.True(wall < DrawOrder.Prop(Layout.Bench.Y));
        Assert.True(wall < DrawOrder.Farmer(cottage.HitBox.Bottom - 10), "a farmer standing in front of the cottage is drawn over the print");
        // Nothing that stands behind the cottage's ground line may be drawn over the print.
        Assert.True(wall > DrawOrder.Prop(cottage.Origin.Y));
    }

    [Fact]
    public void AFarmersFeet_BeatAPropAtTheSameY()
    {
        Assert.True(DrawOrder.Farmer(300) > DrawOrder.Prop(300));
    }

    [Fact]
    public void EveryFencesFrontHalf_IsDrawnAfterEveryPlotInItsField()
    {
        foreach (var field in Layout.Fields.Values)
        {
            float front = DrawOrder.FenceFront(field);
            Assert.All(field.Plots, p => Assert.True(front > DrawOrder.Prop(p.Y), $"{field.Id} plot {p.Id}"));
        }
    }

    [Fact]
    public void AFarmerSouthOfAFence_IsDrawnOverItsFrontHalf_AndOneInsideIsNot()
    {
        foreach (var field in Layout.Fields.Values)
        {
            float front = DrawOrder.FenceFront(field);
            Assert.True(DrawOrder.Farmer(front + 2) > front);
            float lastPlot = field.Plots.Max(p => p.Y);
            Assert.True(DrawOrder.Farmer(lastPlot) < front);
        }
    }

    [Fact]
    public void BuildingKeys_FollowTheirGroundLine()
    {
        // A tall building is sorted by where its body meets the ground, not by the top of its art: the cottage is behind the greenhouse's neighbours only by y.
        foreach (var b in Layout.Buildings.Values)
        {
            Assert.True(DrawOrder.Building(b) > b.HitBox.Y, b.Id);
            Assert.True(DrawOrder.Building(b) <= FarmWorld.BuildingFootprint(b).Bottom, b.Id);
        }
    }
}
