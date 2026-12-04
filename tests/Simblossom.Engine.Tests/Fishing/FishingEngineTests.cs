using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>SB-10: the game session casts from the pond, ticks the line with the animation clock, and fishing stays free.</summary>
public class FishingEngineTests
{
    private static WalkingFarm PondFarm(Pace pace = Pace.Relaxed)
    {
        var farm = new WalkingFarm();
        farm.Farm.State.Tools.RodLevel = 1;
        farm.Farm.State.Pace = pace;
        farm.Session.Execute(new WalkTo(new TargetId(TargetId.Pond)));
        farm.WalkUntilStopped();
        farm.Farm.Events.Clear();
        return farm;
    }

    private static void Tick(WalkingFarm farm, float seconds, float dt = 0.02f)
    {
        for (float t = 0; t < seconds; t += dt) farm.Session.Tick(TimeSpan.FromSeconds(dt));
    }

    private static void RunUntil(WalkingFarm farm, FishingPhase phase, float limit = 60)
    {
        for (float t = 0; t < limit && farm.Session.Fishing.Phase != phase; t += 0.02f) farm.Session.Tick(TimeSpan.FromSeconds(0.02));
    }

    [Fact]
    public void CastingAtThePond_StartsTheLine_AndTheSessionKeepsAnimating()
    {
        var farm = PondFarm();
        var result = farm.Session.Execute(new CastLine());

        Assert.True(result.Ok);
        Assert.Equal(FishingPhase.Casting, farm.Session.Fishing.Phase);
        Assert.True(farm.Session.FishingActive);
        Assert.True(farm.Session.Tick(TimeSpan.FromSeconds(0.02)), "Tick returns true while a line is out");
        Assert.Contains(farm.Farm.Events, e => e is CastStarted);
    }

    [Fact]
    public void CastingFromAfar_WalksToThePondFirst_ThenCastsOnArrival()
    {
        var farm = new WalkingFarm();
        farm.Farm.State.Tools.RodLevel = 1;
        farm.Session.Execute(new CastLine());
        Assert.False(farm.Session.FishingActive);

        farm.WalkUntilStopped();

        Assert.Equal(FishingPhase.Casting, farm.Session.Fishing.Phase);
    }

    [Fact]
    public void Fishing_CostsNoStamina_AndNeverMovesTheDate()
    {
        var farm = PondFarm();
        var date = farm.Farm.State.Date;
        int stamina = farm.Farm.State.Player.Stamina.Current;
        int coins = farm.Farm.State.Wallet.Coins;

        farm.Session.Execute(new CastLine());
        RunUntil(farm, FishingPhase.Bite);
        farm.Session.Execute(new TapBite());
        farm.Session.Execute(new HoldReel(true));
        Tick(farm, 90);

        Assert.Equal(date, farm.Farm.State.Date);
        Assert.Equal(stamina, farm.Farm.State.Player.Stamina.Current);
        Assert.Equal(coins, farm.Farm.State.Wallet.Coins);
    }

    [Fact]
    public void ARelaxedCast_EndsInACatch_WhateverThePlayerDoes()
    {
        var farm = PondFarm(Pace.Relaxed);
        farm.Session.Execute(new CastLine());
        RunUntil(farm, FishingPhase.Bite);
        Assert.Equal(FishingPhase.Bite, farm.Session.Fishing.Phase);
        Assert.True(farm.Session.Execute(new TapBite()).Ok);
        Tick(farm, 120);

        Assert.Single(farm.Farm.Events.OfType<FishCaught>());
        Assert.False(farm.Session.FishingActive);
    }

    [Fact]
    public void TappingBeforeABite_IsRefused()
    {
        var farm = PondFarm();
        farm.Session.Execute(new CastLine());
        var result = farm.Session.Execute(new TapBite());
        Assert.False(result.Ok);
    }

    [Fact]
    public void WalkingAway_WhileWaiting_ReelsInQuietly()
    {
        var farm = PondFarm();
        farm.Session.Execute(new CastLine());
        Tick(farm, 1.0f);
        Assert.Equal(FishingPhase.Waiting, farm.Session.Fishing.Phase);

        farm.Session.Execute(new WalkToPoint(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y));

        Assert.False(farm.Session.FishingActive);
        Assert.Contains(farm.Farm.Events, e => e is FishingStopped);
        Assert.False(farm.Session.Farmer.HoldingRod);
    }

    [Fact]
    public void WalkingAway_WhileReeling_IsRefused()
    {
        var farm = PondFarm();
        farm.Session.Execute(new CastLine());
        RunUntil(farm, FishingPhase.Bite);
        farm.Session.Execute(new TapBite());

        var result = farm.Session.Execute(new WalkToPoint(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y));

        Assert.False(result.Ok);
        Assert.Equal(FishingPhase.Reeling, farm.Session.Fishing.Phase);
    }

    [Fact]
    public void StopFishing_ReelsInQuietly_AndIsRefusedWhenThereIsNothingOut()
    {
        var farm = PondFarm();
        Assert.False(farm.Session.Execute(new StopFishing()).Ok);
        farm.Session.Execute(new CastLine());
        Assert.True(farm.Session.Execute(new StopFishing()).Ok);
        Assert.False(farm.Session.FishingActive);
    }

    [Fact]
    public void TheReducedEffectsSwitch_IsReadWhenTheCastIsMade()
    {
        var normal = PondFarm();
        normal.Session.Execute(new CastLine());
        RunUntil(normal, FishingPhase.Bite);
        normal.Session.Execute(new TapBite());

        var reduced = PondFarm();
        reduced.Session.FishingReducedEffects = true;
        reduced.Session.Execute(new CastLine());
        RunUntil(reduced, FishingPhase.Bite);
        reduced.Session.Execute(new TapBite());

        Assert.True(reduced.Session.Fishing.Snapshot.ZoneHeight > normal.Session.Fishing.Snapshot.ZoneHeight);
    }

    [Fact]
    public void TheFishingStream_IsSavedWithTheRest()
    {
        var farm = PondFarm();
        var before = farm.Farm.State.Rng.Export()["fishing"];
        farm.Session.Execute(new CastLine());
        Assert.NotEqual(before, farm.Farm.State.Rng.Export()["fishing"]);
    }
}
