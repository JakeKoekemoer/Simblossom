using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>The farm grows east across a river (SPEC 23.14, Appendix B27).</summary>
public class RiverTests
{
    private static readonly FarmLayout Layout = WalkingFarm.Layout;
    private static readonly string[] NewLand = ["river", "ford", "hillside", "longacre"];

    private static Vector2 Spawn => new(Layout.Spawn.X, Layout.Spawn.Y);

    private static List<Vector2>? ToLot(WalkingFarm w, string key) =>
        w.World.FindPath(Spawn, w.World.ApproachPoint(new TargetId(TargetId.Lot, key), w.Farm.State)!.Value);

    private static WalkingFarm Mended()
    {
        var w = new WalkingFarm();
        w.Farm.State.BuildingLevels["footbridge"] = 2;
        w.World.Rebuild(w.Farm.State);
        w.Session.Touch();
        return w;
    }

    [Fact]
    public void TheFourParcels_AreOnTheMap_WithTheirPlotsAndPrices()
    {
        var found = NewLand.Select(k => (Layout.Lot(k)!, Layout.Fields[k])).ToList();

        Assert.Equal([12, 16, 16, 20], found.Select(f => f.Item2.Plots.Count));
        Assert.Equal([2500, 3500, 5000, 7500], found.Select(f => f.Item1.Price));
        Assert.All(found, f => Assert.True(f.Item1.IsParcel && f.Item1.Box.X > 1480));
        Assert.All(found, f => Assert.Equal(5, f.Item2.Fences.Count));
    }

    [Fact]
    public void TheRiver_CannotBeCrossed_UntilTheFootbridgeIsMended()
    {
        var w = new WalkingFarm();

        Assert.All(NewLand, key => Assert.Null(ToLot(w, key)));
    }

    [Fact]
    public void TheRiver_CutsTheMapFromTopToBottom()
    {
        var w = new WalkingFarm();

        for (float y = 20; y < 700; y += 40)
        {
            var across = w.World.FindPath(Spawn, new Vector2(2180, y));
            Assert.True(across is null || across[^1].X < 1800, $"a way across at y={y}");
        }
    }

    [Fact]
    public void WithTheBridgeMended_EveryParcelIsReachable()
    {
        var w = Mended();

        Assert.All(NewLand, key => Assert.NotNull(ToLot(w, key)));
    }

    [Fact]
    public void TheWestBankBesideTheRiver_IsMeadowYouCanWalkOn()
    {
        var w = new WalkingFarm();

        Assert.NotNull(w.World.FindPath(Spawn, new Vector2(1640, 400)));
    }

    [Fact]
    public void LandAcrossTheRiver_CannotBeTapped_UntilThereIsAWayOver()
    {
        bool Tappable(WalkingFarm w) => w.Session.Targets.Any(t => t.Id.Kind == TargetId.Lot && t.Id.Key == "river");

        Assert.False(Tappable(new WalkingFarm()));
        Assert.True(Tappable(Mended()));
    }

    [Fact]
    public void TheRiverData_HasTheArtAndTheBridge()
    {
        var river = Layout.River!;

        Assert.Equal("scenes/farm_world_map_east", river.Map.Asset);
        Assert.Equal(new Box(1480, 0, 800, 700), river.Map.Rect);
        Assert.Equal("farm/footbridge_broken", river.BrokenAsset);
        Assert.Equal("farm/footbridge_mended", river.MendedAsset);
        Assert.True(river.BridgeBox.Contains(1780, 450));
    }
}
