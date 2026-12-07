using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>Mending the footbridge and the note from across the river (SPEC 23.15, Appendix B27, C13).</summary>
public class FootbridgeTests
{
    private static WalkingFarm Ready(int chapter = 2)
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = chapter;
        w.Farm.State.Wallet.Coins = 1000;
        w.Farm.State.Inventory.Storage.Capacity = 500;
        w.Farm.State.Inventory.Storage.AddUpTo("timber", Quality.Standard, 30);
        w.Farm.State.Inventory.Storage.AddUpTo("stone", Quality.Standard, 20);
        w.Session.Touch();
        return w;
    }

    private static bool Tappable(WalkingFarm w) => w.Session.Targets.Any(t => t.Id.Kind == TargetId.Footbridge);

    private static bool Across(WalkingFarm w) =>
        w.World.FindPath(new Vector2(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y), new Vector2(2000, 450)) is not null;

    [Fact]
    public void ItCannotBeBooked_BeforeChapterTwo()
    {
        var w = Ready(chapter: 1);

        var result = w.Farm.Do(new UpgradeBuilding("footbridge"));

        Assert.False(result.Ok);
        Assert.Equal(1000, w.Farm.State.Wallet.Coins);
    }

    [Fact]
    public void Mending_TakesTheMaterials_AndTwoNights_ThenYouCanWalkOver()
    {
        var w = Ready();

        var result = w.Farm.Do(new UpgradeBuilding("footbridge"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(200, w.Farm.State.Wallet.Coins);
        Assert.Equal(0, w.Farm.State.Inventory.CountEverywhere("timber"));
        Assert.Equal(0, w.Farm.State.Inventory.CountEverywhere("stone"));
        NightRunner.Run(w.Session);
        Assert.False(Across(w));

        var report = NightRunner.Run(w.Session);

        Assert.True(Across(w));
        Assert.Contains(report.ExtraRows, r => r.Text.Contains("Footbridge") && r.Shortcut == "farm");
    }

    [Fact]
    public void TheBridge_CanBeTapped_OnlyWhileItIsBroken()
    {
        var w = Ready();
        Assert.True(Tappable(w));

        w.Farm.Do(new UpgradeBuilding("footbridge"));
        NightRunner.Run(w.Session);
        NightRunner.Run(w.Session);

        Assert.False(Tappable(w));
    }

    [Fact]
    public void WalkingToTheBridge_EndsOnTheNearBank()
    {
        var w = Ready();

        Assert.True(w.Farm.Do(new WalkTo(new TargetId(TargetId.Footbridge))).Ok);
        w.WalkUntilStopped();

        Assert.InRange(w.Session.Farmer.X, 1660, 1740);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(4, true)]
    public void ANoteFromAcrossTheRiver_ArrivesOnceLandIsForSale(int chapter, bool expected)
    {
        var w = Ready(chapter);

        NightRunner.Run(w.Session);

        Assert.Equal(expected, StoryService.Pending(w.Farm.State).Contains("footbridge_note"));
    }
}
