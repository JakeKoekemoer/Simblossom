using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>SB-18: the starting clutter, how it is cleared, what it gives and how it feeds the charm.</summary>
public class ClutterTests
{
    private static IReadOnlyList<ClutterSpot> Spots => WalkingFarm.Layout.ClutterSpots;
    private static IEnumerable<ClutterSpot> StartSpots => Spots.Where(s => s.Lot is null);

    [Fact]
    public void TheFarmStartsWithTwelveSpots_OfTheSixKinds()
    {
        var start = StartSpots.ToList();
        Assert.Equal(12, start.Count);
        Assert.Equal(3, start.Count(s => s.Kind == "rubbish"));
        Assert.Equal(2, start.Count(s => s.Kind == "crate"));
        Assert.Equal(2, start.Count(s => s.Kind == "tyre"));
        Assert.Equal(1, start.Count(s => s.Kind == "bathtub"));
        Assert.Equal(2, start.Count(s => s.Kind == "branch"));
        Assert.Equal(2, start.Count(s => s.Kind == "bramble"));
        Assert.Equal(Spots.Count, Spots.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void TheStartingSpotsCostSixtyEightCharm()
    {
        int total = StartSpots.Sum(s => Farm.Content.Clutter.Kinds[s.Kind].Penalty);
        Assert.Equal(-68, total);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Simblossom.sln"))) dir = dir.Parent;
        return dir!.FullName;
    }

    [Fact]
    public void EverySpot_HasAKindThatIsDefined_AndAnArtKeyInTheManifest()
    {
        var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "assets", "asset-manifest.json")));
        var keys = manifest.RootElement.GetProperty("assets").EnumerateArray().Select(a => a.GetProperty("key").GetString()).ToHashSet();
        foreach (var spot in Spots)
        {
            Assert.True(Farm.Content.Clutter.Kinds.ContainsKey(spot.Kind), spot.Id);
            Assert.Contains(Farm.Content.Clutter.Kinds[spot.Kind].Asset, keys);
        }
    }

    [Fact]
    public void ParcelsArriveWithThreeOrFourSpotsEach()
    {
        foreach (var lot in WalkingFarm.Layout.Lots.Where(l => l.IsParcel))
            Assert.InRange(Spots.Count(s => s.Lot == lot.Key), 3, 4);
        Assert.All(Spots.Where(s => s.Lot is not null), s => Assert.Contains(WalkingFarm.Layout.Lots, l => l.Key == s.Lot && l.IsParcel));
    }

    [Fact]
    public void EveryStartingSpot_IsOnOpenMeadow_AwayFromFieldsLotsAndBuildings()
    {
        var layout = WalkingFarm.Layout;
        foreach (var spot in StartSpots)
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
            foreach (var other in layout.Debris)
                Assert.True(Math.Abs(other.X - spot.X) > 40 || Math.Abs(other.Y - spot.Y) > 30, $"{spot.Id} is on debris {other.Id}");
        }
    }

    [Fact]
    public void EveryStartingSpot_IsReachable_IsATapTarget_AndBlocksItsOwnCell()
    {
        var w = new WalkingFarm();
        foreach (var spot in StartSpots)
        {
            var target = new TargetId(TargetId.Clutter, spot.Id);
            var stand = w.World.StandPoint(target, w.Farm.State);
            Assert.NotNull(stand);
            Assert.True(w.World.FindPath(new System.Numerics.Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y), stand!.Value) is not null, $"{spot.Id} cannot be reached");
            Assert.Contains(w.Session.Targets, t => t.Id == target);
            Assert.False(w.World.Grid.IsFreeAt(spot.X, spot.Y), $"{spot.Id} should block its own cell");
        }
    }

    [Fact]
    public void ParcelSpots_DoNotExistUntilTheParcelIsBought()
    {
        var w = new WalkingFarm();
        var spot = Spots.First(s => s.Lot == "east");
        var target = new TargetId(TargetId.Clutter, spot.Id);
        Assert.DoesNotContain(w.Session.Targets, t => t.Id == target);
        Assert.True(w.World.Grid.IsFreeAt(spot.X, spot.Y));
        int before = w.Session.Charm.Score;

        w.Farm.State.Flags["lot.owned.east"] = 1;
        w.World.Rebuild(w.Farm.State);
        w.Session.Touch();

        Assert.Contains(w.Session.Targets, t => t.Id == target);
        Assert.False(w.World.Grid.IsFreeAt(spot.X, spot.Y));
        Assert.Equal(before + Spots.Where(s => s.Lot == "east").Sum(s => Farm.Content.Clutter.Kinds[s.Kind].Penalty), w.Session.Charm.Score);
    }

    [Fact]
    public void ANewFarm_ReadsMinusOneHundred_Neglected()
    {
        var w = new WalkingFarm();
        Assert.Equal(-100, w.Session.Charm.Score);
        Assert.Equal("Neglected", w.Session.Charm.Label);
    }

    [Theory]
    [InlineData("rubbish", 0, 0, 0)]
    [InlineData("crate", 2, 2, 0)]
    [InlineData("bathtub", 3, 3, 0)]
    [InlineData("tyre", 0, 0, 4)]
    public void Clearing_WalksThere_ThenGivesWhatTheKindGives_AndSpendsStaminaAndRaisesCharm(string kind, int min, int max, int coins)
    {
        var w = new WalkingFarm();
        w.Farm.State.Pace = Pace.Classic;
        w.Farm.State.Player.Stamina.Current = 60;
        var spot = StartSpots.First(s => s.Kind == kind);
        int charmBefore = w.Session.Charm.Score;
        int coinsBefore = w.Farm.State.Wallet.Coins;

        var result = w.Farm.Do(new ClearClutter(spot.Id));
        Assert.True(result.Ok);
        Assert.True(w.Session.IsWalking);
        w.WalkUntilStopped();

        Assert.Contains(spot.Id, w.Farm.State.ClearedClutter);
        Assert.Equal(57, w.Farm.State.Player.Stamina.Current);
        Assert.Equal(coinsBefore + coins, w.Farm.State.Wallet.Coins);
        string item = Farm.Content.Clutter.Kinds[kind].Items.FirstOrDefault()?.Item ?? "";
        if (item.Length > 0) Assert.InRange(w.Farm.State.Inventory.CountEverywhere(item), min, max);
        Assert.Equal(charmBefore - Farm.Content.Clutter.Kinds[kind].Penalty, w.Session.Charm.Score);
        Assert.Contains(w.Farm.Events, e => e is ClutterCleared c && c.SpotId == spot.Id);
        Assert.DoesNotContain(w.Session.Targets, t => t.Id == new TargetId(TargetId.Clutter, spot.Id));
        Assert.True(w.World.Grid.IsFreeAt(spot.X, spot.Y), "the cell should open up");
    }

    [Fact]
    public void OnRelaxed_ClearingCostsTwoStamina()
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 60;
        Assert.True(w.Farm.Do(new ClearClutter(StartSpots.First().Id)).Ok);
        w.WalkUntilStopped();
        Assert.Equal(58, w.Farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void ABranch_GivesOneOrTwoTimber()
    {
        var w = new WalkingFarm();
        Assert.True(w.Farm.Do(new ClearClutter(StartSpots.First(s => s.Kind == "branch").Id)).Ok);
        w.WalkUntilStopped();
        Assert.InRange(w.Farm.State.Inventory.CountEverywhere("timber"), 1, 2);
    }

    [Fact]
    public void ABramble_GivesOneWicker()
    {
        var w = new WalkingFarm();
        Assert.True(w.Farm.Do(new ClearClutter(StartSpots.First(s => s.Kind == "bramble").Id)).Ok);
        w.WalkUntilStopped();
        Assert.Equal(1, w.Farm.State.Inventory.CountEverywhere("wicker"));
    }

    [Fact]
    public void ClearedClutter_IsRefused_AndNeverGrowsBack()
    {
        var w = new WalkingFarm();
        var spot = StartSpots.First();
        w.Farm.State.ClearedClutter.Add(spot.Id);

        var result = w.Farm.Do(new ClearClutter(spot.Id));

        Assert.False(result.Ok);
        Assert.Contains("already cleared", result.Reason);
    }

    [Fact]
    public void ClearedClutter_SurvivesTheMondayRefill_WhichOnlyRefillsDebris()
    {
        var farm = new Farm();
        var spot = Spots.First();
        farm.State.ClearedClutter.Add(spot.Id);
        farm.State.ClearedDebris.Add("rock1");
        while (farm.State.Date.Weekday != Simblossom.Domain.Calendar.Weekday.Sunday) farm.Do(new Sleep());
        farm.Do(new Sleep());
        Assert.Equal(Simblossom.Domain.Calendar.Weekday.Monday, farm.State.Date.Weekday);
        Assert.Contains(spot.Id, farm.State.ClearedClutter);
        Assert.Empty(farm.State.ClearedDebris);
    }

    [Fact]
    public void ASpotOnAParcelNotYetBought_CannotBeCleared()
    {
        var w = new WalkingFarm();
        var result = w.Farm.Do(new ClearClutter(Spots.First(s => s.Lot == "east").Id));
        Assert.False(result.Ok);
    }

    [Fact]
    public void WithNoRoomToCarryTheReward_NothingIsLost_AndTheSpotStays()
    {
        var w = new WalkingFarm();
        var spot = StartSpots.First(s => s.Kind == "crate");
        var inv = w.Farm.State.Inventory;
        while (inv.Satchel.Free > 0) Simblossom.Domain.Inventory.InventoryService.Add(inv, "stone", Quality.Standard, 1);
        while (inv.Storage.Free > 0) Simblossom.Domain.Inventory.InventoryService.AddToStorageFirst(inv, "stone", Quality.Standard, 1);

        Assert.True(w.Farm.Do(new ClearClutter(spot.Id)).Ok); // walks
        w.WalkUntilStopped();

        Assert.DoesNotContain(spot.Id, w.Farm.State.ClearedClutter);
    }

    [Fact]
    public void ALotWithClutterLeftOnIt_CannotBeBuiltOn_UntilItIsCleared()
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags["lot.owned.east"] = 1;
        w.Farm.State.Wallet.Coins = 5000;
        var refused = w.Farm.Do(new BuildOnLot("east", "shed"));
        Assert.False(refused.Ok);
        Assert.Contains("clutter", refused.Reason);

        foreach (var s in Spots.Where(s => s.Lot == "east")) w.Farm.State.ClearedClutter.Add(s.Id);
        Assert.True(w.Farm.Do(new BuildOnLot("east", "shed")).Ok);
    }
}
