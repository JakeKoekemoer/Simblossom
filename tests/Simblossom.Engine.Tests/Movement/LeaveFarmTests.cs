using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Engine.Companions;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>P20 (owner play-test): leaving the farm for the map puts the farmer at the road edge, the bus-arrival spawn point.</summary>
public class LeaveFarmTests
{
    [Fact]
    public void LeavingTheFarm_PutsTheFarmerAtTheRoadEdge()
    {
        var w = new WalkingFarm();
        w.Session.PlaceFarmer(300, 250);

        var result = w.Session.Execute(new LeaveFarm());

        Assert.True(result.Ok);
        Assert.Equal(w.World.Layout.Spawn.X, w.Session.Farmer.X, 2);
        Assert.Equal(w.World.Layout.Spawn.Y, w.Session.Farmer.Y, 2);
    }

    [Fact]
    public void LeavingTheFarm_StopsAWalkThatIsUnderWay_AndTheFarmerStaysPut()
    {
        var w = new WalkingFarm();
        w.Session.PlaceFarmer(300, 250);
        w.Session.Execute(new WalkToPoint(900, 300));
        w.Session.Tick(TimeSpan.FromSeconds(0.5));
        Assert.True(w.Session.IsWalking);

        w.Session.Execute(new LeaveFarm());
        for (int i = 0; i < 60; i++) w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));

        Assert.False(w.Session.IsWalking);
        Assert.Equal(w.World.Layout.Spawn.X, w.Session.Farmer.X, 2);
        Assert.Equal(w.World.Layout.Spawn.Y, w.Session.Farmer.Y, 2);
    }

    [Fact]
    public void LeavingTheFarm_StandsUpAFarmerOnTheBench()
    {
        var w = new WalkingFarm();
        w.Session.Execute(new Sit());
        w.WalkUntilStopped();
        Assert.True(w.Farm.State.Player.Sitting);

        w.Session.Execute(new LeaveFarm());

        Assert.False(w.Farm.State.Player.Sitting);
        Assert.Equal(w.World.Layout.Spawn.X, w.Session.Farmer.X, 2);
    }

    [Fact]
    public void LeavingTheFarm_PutsTheLineAwayWhenFishing()
    {
        var w = new WalkingFarm();
        w.Farm.State.Tools.RodLevel = 1;
        w.Session.Execute(new CastLine());
        w.WalkUntilStopped();
        Assert.True(w.Session.FishingActive);

        w.Session.Execute(new LeaveFarm());

        Assert.False(w.Session.FishingActive);
        Assert.False(w.Session.Farmer.HoldingRod);
        Assert.Equal(w.World.Layout.Spawn.Y, w.Session.Farmer.Y, 2);
    }

    [Fact]
    public void LeavingTheFarm_IsNotAnArrival_AndChangesNothingElse()
    {
        var w = new WalkingFarm();
        w.Session.PlaceFarmer(300, 250);
        w.Farm.Events.Clear();
        int coins = w.Farm.State.Wallet.Coins;

        w.Session.Execute(new LeaveFarm());

        Assert.DoesNotContain(w.Farm.Events, e => e is Arrived);
        Assert.Equal(coins, w.Farm.State.Wallet.Coins);
    }

    [Fact]
    public void WithNoWorldToWalkIn_LeavingTheFarmIsHarmless()
    {
        var farm = new Farm();   // a rule-test farm: nothing to walk on
        var before = farm.Session.Farmer;

        var result = farm.Session.Execute(new LeaveFarm());

        Assert.True(result.Ok);
        Assert.Equal(before.X, farm.Session.Farmer.X);
    }

    [Fact]
    public void OnThePracticeFarm_GrandpaIsBesideTheFarmerAtTheRoadEdge()
    {
        var practice = new Farm(PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player));
        practice.Session.AttachWorld(WalkingFarm.Layout);
        practice.Session.PlaceFarmer(300, 250);

        practice.Session.Execute(new LeaveFarm());

        var farmer = practice.Session.Farmer;
        var grandpa = practice.Session.Companion!.Value;
        Assert.True(Vector2.Distance(new Vector2(farmer.X, farmer.Y), new Vector2(grandpa.X, grandpa.Y)) <= CompanionFollower.Lag + 0.01f);
    }
}
