using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>SB-9: the pond is a tap target with a fishing spot on the south bank, and the rod is found in the Prologue.</summary>
public class PondTargetTests
{
    private static PondLayout Pond => WalkingFarm.Layout.Pond!;

    [Fact]
    public void TheLayout_HasAPondWithASpotOnTheSouthBank()
    {
        Assert.NotNull(WalkingFarm.Layout.Pond);
        Assert.True(Pond.FishingSpot.Y > Pond.Centre.Y + Pond.Ry, "the spot is south of the water");
        Assert.InRange(Pond.FishingSpot.X, Pond.Centre.X - Pond.Rx, Pond.Centre.X + Pond.Rx);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(-60f, 0f)]
    [InlineData(60f, 10f)]
    [InlineData(0f, -25f)]
    [InlineData(0f, 25f)]
    public void ATapAnywhereOnThePond_IsThePondTarget(float dx, float dy)
    {
        var farm = new WalkingFarm();
        var hit = farm.Session.TargetAt(Pond.Centre.X + dx, Pond.Centre.Y + dy);
        Assert.Equal(new TargetId(TargetId.Pond), hit?.Id);
    }

    [Fact]
    public void ATapWellAwayFromThePond_IsNotThePond()
    {
        var farm = new WalkingFarm();
        Assert.NotEqual(TargetId.Pond, farm.Session.TargetAt(Pond.Centre.X + Pond.Rx + 60, Pond.Centre.Y)?.Id.Kind);
    }

    [Fact]
    public void TheFishingSpot_IsAFreeCell()
    {
        var farm = new WalkingFarm();
        Assert.True(farm.World.Grid.IsFreeAt(Pond.FishingSpot.X, Pond.FishingSpot.Y));
    }

    [Fact]
    public void TheFishingSpot_IsReachableFromTheSpawn_AndFromInsideEveryField()
    {
        var farm = new WalkingFarm(allFields: true);
        var spot = new System.Numerics.Vector2(Pond.FishingSpot.X, Pond.FishingSpot.Y);
        Assert.NotNull(farm.World.FindPath(new System.Numerics.Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y), spot));
        foreach (var field in WalkingFarm.Layout.Fields.Values)
        {
            var from = new System.Numerics.Vector2(field.Plots[0].X, field.Plots[0].Y + 7);
            Assert.True(farm.World.FindPath(from, spot) is not null, $"no way from field {field.Id}");
        }
    }

    [Fact]
    public void WalkingToThePond_ArrivesAtTheSpot_FacingTheWater_AndRaisesArrived()
    {
        var farm = new WalkingFarm();
        farm.Session.Execute(new WalkTo(new TargetId(TargetId.Pond)));
        farm.WalkUntilStopped();

        Assert.Contains(farm.Farm.Events, e => e is Arrived { Target.Kind: TargetId.Pond });
        Assert.InRange(System.Numerics.Vector2.Distance(
            new System.Numerics.Vector2(farm.Session.Farmer.X, farm.Session.Farmer.Y),
            new System.Numerics.Vector2(Pond.FishingSpot.X, Pond.FishingSpot.Y)), 0f, 10f);
        Assert.Equal(Pond.LookAt.X < Pond.FishingSpot.X, farm.Session.Farmer.FacingLeft);
    }

    [Fact]
    public void CastingBeforeTheRodExists_IsRefusedWithTheReason()
    {
        var farm = new WalkingFarm();
        var result = farm.Session.Execute(new CastLine());
        Assert.False(result.Ok);
        Assert.Equal("You need a rod", result.Reason);
    }

    [Fact]
    public void TheRod_IsFoundWhenTheCottageSceneFinishes_AndShowsAsALevelOneTool()
    {
        var farm = new WalkingFarm();
        Assert.Equal(0, farm.Farm.State.Tools.RodLevel);
        var scene = Farm.Content.Story.Scenes["p1_cottage"];
        string? toast = StoryService.Finish(farm.Farm.State, Farm.Content, scene);
        Assert.Equal(1, farm.Farm.State.Tools.RodLevel);
        Assert.Contains("You found a battered rod", toast);
        Assert.Contains(scene.Lines, l => l.Text.Contains("Behind the door: a battered fishing rod and a tin of hooks."));
    }

    [Fact]
    public void WithTheRod_CastingFromAnywhereWalksToThePondFirst()
    {
        var farm = new WalkingFarm();
        farm.Farm.State.Tools.RodLevel = 1;
        var result = farm.Session.Execute(new CastLine());
        Assert.True(result.Ok);
        Assert.True(farm.Session.IsWalking);
    }

    [Fact]
    public void TheFarmerHoldsTheRod_OnceAtThePondWithOne_AndPutsItDownOnWalkingAway()
    {
        var farm = new WalkingFarm();
        farm.Farm.State.Tools.RodLevel = 1;
        farm.Session.Execute(new WalkTo(new TargetId(TargetId.Pond)));
        farm.WalkUntilStopped();
        Assert.True(farm.Session.Farmer.HoldingRod);

        farm.Session.Execute(new WalkToPoint(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y));
        Assert.False(farm.Session.Farmer.HoldingRod);
    }

    [Theory]
    [InlineData(WeatherKind.Rain, false, "Rain patters on the pond")]
    [InlineData(WeatherKind.Sunny, false, "Still water")]
    [InlineData(WeatherKind.Cloudy, false, "Still water")]
    [InlineData(WeatherKind.Cloudy, true, "Something is moving under the surface")]
    public void ThePondStateLine_IsInWords(WeatherKind weather, bool stirring, string words)
    {
        var mood = Simblossom.Domain.Fishing.PondText.Mood(stirring, weather);
        Assert.Equal(words, Simblossom.Domain.Fishing.PondText.Words(mood));
    }
}
