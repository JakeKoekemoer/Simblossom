using Simblossom.Contracts;
using Simblossom.Domain.Inventory;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-26: the bell-flowers (and a placed Wind chime) play while sitting; two seconds after the last tap the last eight notes echo.</summary>
public class BenchChimeTests
{
    private static WalkingFarm Seated()
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = 10;
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        w.Farm.Events.Clear();
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds - 1e-4f; t += 0.25f) w.Session.Tick(TimeSpan.FromSeconds(0.25));
    }

    private static List<int> EchoNotes(WalkingFarm w) => w.Farm.Events.OfType<ChimeEcho>().SelectMany(e => e.Notes).ToList();

    [Fact]
    public void ATapOnAFlower_RaisesChimeTapped_WhileSitting()
    {
        var w = Seated();
        Assert.True(w.Farm.Do(new TapChime(2)).Ok);
        Assert.Equal(2, w.Farm.Last<ChimeTapped>().Index);
    }

    [Fact]
    public void TheFlowersAreOnlyPlayableWhileSitting()
    {
        var w = new WalkingFarm();
        Assert.False(w.Farm.Do(new TapChime(0)).Ok);
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        Assert.True(w.Farm.Do(new TapChime(0)).Ok);
        w.Farm.Do(new StandUp());
        Assert.False(w.Farm.Do(new TapChime(0)).Ok);
    }

    [Fact]
    public void AnIndexOutsideTheFiveFlowers_IsRefused()
    {
        var w = Seated();
        Assert.False(w.Farm.Do(new TapChime(-1)).Ok);
        Assert.False(w.Farm.Do(new TapChime(5)).Ok);   // a tube, and no Wind chime stands on the farm
        Assert.False(w.Farm.Do(new TapChime(99)).Ok);
    }

    [Fact]
    public void TheEchoComesExactlyTwoSecondsAfterTheLastTap_NotBefore()
    {
        var w = Seated();
        foreach (int n in new[] { 0, 1, 2 }) w.Farm.Do(new TapChime(n));

        Sit(w, 1.5f);
        Assert.Empty(EchoNotes(w));
        Sit(w, 0.5f);
        Assert.Equal([0, 1, 2], EchoNotes(w));
    }

    [Fact]
    public void FewerThanThreeNotes_NeverEcho()
    {
        var w = Seated();
        w.Farm.Do(new TapChime(0));
        w.Farm.Do(new TapChime(1));
        Sit(w, 10f);
        Assert.Empty(EchoNotes(w));
    }

    [Fact]
    public void ATapRestartsTheTwoSeconds()
    {
        var w = Seated();
        foreach (int n in new[] { 0, 1, 2 }) w.Farm.Do(new TapChime(n));
        Sit(w, 1.5f);
        w.Farm.Do(new TapChime(3));
        Sit(w, 1.5f);
        Assert.Empty(EchoNotes(w));
        Sit(w, 0.5f);
        Assert.Equal([0, 1, 2, 3], EchoNotes(w));
    }

    [Fact]
    public void TheEchoKeepsOnlyTheLastEightNotes_InOrder()
    {
        var w = Seated();
        int[] played = [0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1];
        foreach (int n in played) w.Farm.Do(new TapChime(n));
        Sit(w, 2f);
        Assert.Equal(played.Skip(4), EchoNotes(w));
    }

    [Fact]
    public void AnEchoFiresOnce_ThenNeedsThreeNewNotes()
    {
        var w = Seated();
        foreach (int n in new[] { 0, 1, 2 }) w.Farm.Do(new TapChime(n));
        Sit(w, 10f);
        Assert.Single(w.Farm.Events.OfType<ChimeEcho>());

        w.Farm.Do(new TapChime(4));
        Sit(w, 5f);
        Assert.Single(w.Farm.Events.OfType<ChimeEcho>());
    }

    [Fact]
    public void StandingUp_ClearsTheBuffer()
    {
        var w = Seated();
        foreach (int n in new[] { 0, 1, 2 }) w.Farm.Do(new TapChime(n));
        w.Farm.Do(new StandUp());
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        w.Farm.Do(new TapChime(3));
        w.Farm.Do(new TapChime(4));
        w.Farm.Do(new TapChime(3));
        Sit(w, 2f);
        Assert.Equal([3, 4, 3], EchoNotes(w));
    }

    [Fact]
    public void ThePlacedWindChime_PlaysItsThreeTubes_FromWhereItStands()
    {
        var w = Seated();
        Assert.Null(w.Session.WindChimeSpot);
        var spot = WalkingFarm.Layout.DecorSpots.First(s => s.Lot is null && !s.Wall);
        w.Farm.State.PlacedDecor[spot.Id] = "wind_chime";
        w.Session.Touch();

        Assert.Equal(spot.Id, w.Session.WindChimeSpot!.Id);
        Assert.True(w.Farm.Do(new TapChime(5)).Ok);
        Assert.True(w.Farm.Do(new TapChime(7)).Ok);
        Assert.False(w.Farm.Do(new TapChime(8)).Ok);
    }

    [Fact]
    public void ChimesNeverCostOrChangeAnything()
    {
        var w = Seated();
        int stamina = w.Farm.State.Player.Stamina.Current;
        var coins = w.Farm.State.Wallet.Coins;
        foreach (int n in new[] { 0, 1, 2, 3, 4 }) w.Farm.Do(new TapChime(n));
        Assert.Equal(stamina, w.Farm.State.Player.Stamina.Current);
        Assert.Equal(coins, w.Farm.State.Wallet.Coins);
    }
}
