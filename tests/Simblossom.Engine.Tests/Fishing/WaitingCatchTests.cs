using Simblossom.Contracts;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>29.1: a landed fish is kept unless the player lets it go. Moving on never loses it.</summary>
public class WaitingCatchTests
{
    private static WalkingFarm WithCatch()
    {
        var farm = new WalkingFarm();
        farm.Farm.State.Tools.RodLevel = 1;
        farm.Session.Execute(new WalkTo(new TargetId(TargetId.Pond)));
        farm.WalkUntilStopped();
        Assert.True(farm.Session.DebugCatch("perch"));
        farm.Farm.Events.Clear();
        return farm;
    }

    private static void AssertKept(WalkingFarm farm)
    {
        Assert.Null(farm.Session.PendingCatch);
        Assert.Single(farm.Farm.State.Inventory.Fish);
        Assert.Single(farm.Farm.Events.OfType<FishKept>());
        Assert.Empty(farm.Farm.Events.OfType<FishReleased>());
    }

    private static void AssertStillWaiting(WalkingFarm farm)
    {
        Assert.NotNull(farm.Session.PendingCatch);
        Assert.Empty(farm.Farm.State.Inventory.Fish);
        Assert.Empty(farm.Farm.Events.OfType<FishReleased>());
    }

    [Fact]
    public void CastingAgain_KeepsTheCatch_AndCasts()
    {
        var farm = WithCatch();

        Assert.True(farm.Session.Execute(new CastLine()).Ok);

        AssertKept(farm);
        Assert.True(farm.Session.FishingActive);
    }

    [Fact]
    public void WalkingAway_KeepsTheCatch()
    {
        var farm = WithCatch();

        farm.Session.Execute(new WalkTo(new TargetId(TargetId.Bench)));

        AssertKept(farm);
    }

    [Fact]
    public void Sleeping_KeepsTheCatch()
    {
        var farm = WithCatch();

        Assert.True(farm.Session.Execute(new Sleep()).Ok);

        AssertKept(farm);
    }

    [Fact]
    public void LeavingTheGame_KeepsTheCatch()
    {
        var farm = WithCatch();

        Assert.True(farm.Session.Execute(new SettleCatch()).Ok);

        AssertKept(farm);
    }

    [Fact]
    public void SettlingWithNothingWaiting_IsQuietlyDone()
    {
        var farm = WithCatch();
        farm.Session.Execute(new ReleaseCatch());
        farm.Farm.Events.Clear();

        Assert.True(farm.Session.Execute(new SettleCatch()).Ok);
        Assert.Empty(farm.Farm.State.Inventory.Fish);
        Assert.Empty(farm.Farm.Events.OfType<ErrorEvent>());
    }

    [Fact]
    public void LettingGoOfTheReelButton_DecidesNothing()
    {
        // The finger comes off the button after the Catch card has opened.
        var farm = WithCatch();

        farm.Session.Execute(new HoldReel(false));
        farm.Session.Execute(new TapBite());

        AssertStillWaiting(farm);
    }

    [Fact]
    public void Release_StillLetsItGo()
    {
        var farm = WithCatch();

        Assert.True(farm.Session.Execute(new ReleaseCatch()).Ok);

        Assert.Empty(farm.Farm.State.Inventory.Fish);
        Assert.Single(farm.Farm.Events.OfType<FishReleased>());
        Assert.Empty(farm.Farm.Events.OfType<FishKept>());
    }

    [Fact]
    public void WithNoRoom_CastingIsRefused_AndTheFishStillWaits()
    {
        var farm = WithCatch();
        farm.Farm.State.Inventory.Satchel.Capacity = 0;

        var result = farm.Session.Execute(new CastLine());

        Assert.False(result.Ok);
        Assert.Equal("Your satchel is full. Release this one, or make room first.", result.Reason);
        Assert.False(farm.Session.FishingActive);
        AssertStillWaiting(farm);
    }

    [Fact]
    public void WithNoRoom_KeepIsRefused_UntilThereIsRoom()
    {
        var farm = WithCatch();
        farm.Farm.State.Inventory.Satchel.Capacity = 0;

        Assert.False(farm.Session.Execute(new KeepCatch()).Ok);
        AssertStillWaiting(farm);

        farm.Farm.State.Inventory.Satchel.Capacity = 12;
        Assert.True(farm.Session.Execute(new KeepCatch()).Ok);
        AssertKept(farm);
    }

    [Fact]
    public void WithNoRoom_OtherThingsGoOn_AndTheFishStillWaits()
    {
        var farm = WithCatch();
        farm.Farm.State.Inventory.Satchel.Capacity = 0;

        Assert.True(farm.Session.Execute(new WalkTo(new TargetId(TargetId.Bench))).Ok);
        Assert.True(farm.Session.Execute(new SettleCatch()).Ok);

        AssertStillWaiting(farm);
    }
}
