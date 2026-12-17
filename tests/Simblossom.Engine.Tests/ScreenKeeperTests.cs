using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>P30.23: only the most recently used full screens stay built; the rest are made again when opened.</summary>
public class ScreenKeeperTests
{
    [Fact]
    public void KeepsTheMostRecentlyUsed_AndEvictsTheRest()
    {
        var keeper = new ScreenKeeper(keep: 2);
        foreach (var id in new[] { "a", "b", "c", "d" }) keeper.Used(id);
        var evict = keeper.Evictable(current: "d", protectedIds: []);
        Assert.Equal(["a"], evict);              // d is current, c and b are the two kept... current counts among them
    }

    [Fact]
    public void TheCurrentScreen_NeverCountsAgainstTheKeep_AndIsNeverEvicted()
    {
        var keeper = new ScreenKeeper(keep: 2);
        foreach (var id in new[] { "a", "b", "c" }) keeper.Used(id);
        Assert.Equal([], keeper.Evictable("c", []));       // c current + b + a? keep 2 others: b, a
        keeper.Used("d");
        Assert.Equal(["a"], keeper.Evictable("d", []));    // d current; c, b kept; a goes
    }

    [Fact]
    public void ScreensOnTheBackStack_AreNeverEvicted()
    {
        var keeper = new ScreenKeeper(keep: 1);
        foreach (var id in new[] { "a", "b", "c", "d" }) keeper.Used(id);
        var evict = keeper.Evictable("d", ["a"]);
        Assert.DoesNotContain("a", evict);
        Assert.Equal(["b"], evict);                         // c is the one kept besides current
    }

    [Fact]
    public void UsingAScreenAgain_MovesItToTheFront()
    {
        var keeper = new ScreenKeeper(keep: 1);
        foreach (var id in new[] { "a", "b", "c" }) keeper.Used(id);
        keeper.Used("a");
        Assert.Equal(["b"], keeper.Evictable("a", []));   // a is current, c the one kept
    }

    [Fact]
    public void Forgotten_ScreensLeaveTheList()
    {
        var keeper = new ScreenKeeper(keep: 1);
        keeper.Used("a");
        keeper.Used("b");
        keeper.Forget("a");
        Assert.Empty(keeper.Evictable("b", []));
    }

    [Fact]
    public void WithKeepZero_OnlyTheCurrentScreenAndTheBackStackStayBuilt()
    {
        var keeper = new ScreenKeeper(keep: 0);
        foreach (var id in new[] { "store", "counter", "map", "kitchen" }) keeper.Used(id);
        Assert.Equal(["store", "counter"], keeper.Evictable("kitchen", ["map"]));
        keeper.Forget("store");
        keeper.Forget("counter");
        Assert.Equal(["kitchen"], keeper.Evictable("map", []));   // back to the map: the kitchen goes as soon as it is left
    }
}
