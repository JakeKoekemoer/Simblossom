using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-29: stay seated ten seconds after the bar is full and the next three tool actions cost nothing.</summary>
public class BenchRestedTests
{
    private static WalkingFarm Seated(int stamina = 100, Pace pace = Pace.Classic)
    {
        var w = new WalkingFarm();
        w.Farm.State.Pace = pace;
        w.Farm.State.Player.Stamina.Current = stamina;
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        w.Farm.Events.Clear();
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds - 1e-4f; t += 0.25f) w.Session.Tick(TimeSpan.FromSeconds(0.25));
    }

    [Fact]
    public void TheCounterIsSetExactlyTenSecondsAfterTheBarIsFull_NotBefore()
    {
        var w = Seated();
        Sit(w, 9.75f);
        Assert.Equal(0, w.Farm.State.Player.Stamina.RestedCharges);
        Sit(w, 0.25f);
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void TheTenSecondsStartWhenTheBarFills_NotWhenTheFarmerSits()
    {
        var w = Seated(70); // 30 points to go: two seconds
        Sit(w, 11.5f);
        Assert.Equal(0, w.Farm.State.Player.Stamina.RestedCharges);
        Sit(w, 1f);
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void ItIsGrantedOncePerSit_AndTheThoughtCardSaysSo()
    {
        var w = Seated();
        Sit(w, 20f);
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
        Assert.Single(w.Farm.Events.OfType<RestedGranted>());
        Assert.Contains(w.Farm.Events.OfType<ThoughtShown>(), t => t.Text == "You feel properly rested.");
    }

    [Fact]
    public void TheRestedThought_OverridesTheOneShowing()
    {
        var w = Seated();
        Sit(w, 3f);
        Assert.NotNull(w.Session.Bench!.ThoughtText);
        Assert.NotEqual("You feel properly rested.", w.Session.Bench.ThoughtText);
        Sit(w, 7f);
        Assert.Equal("You feel properly rested.", w.Session.Bench!.ThoughtText);
    }

    [Fact]
    public void StandingUpKeepsIt_AndTheNextThreeActionsAreFree()
    {
        var w = Seated();
        Sit(w, 10f);
        w.Farm.Do(new StandUp());
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);

        w.Farm.Do(new SelectTool(Tool.Hoe));
        foreach (string plot in new[] { "A1", "A2", "A3" })
        {
            Assert.True(w.Farm.Do(new ClearPlot(plot)).Ok);
            w.WalkUntilStopped();
        }
        Assert.Equal(100, w.Farm.State.Player.Stamina.Current);
        Assert.Equal(0, w.Farm.State.Player.Stamina.RestedCharges);

        Assert.True(w.Farm.Do(new ClearPlot("A4")).Ok);
        w.WalkUntilStopped();
        Assert.True(w.Farm.State.Player.Stamina.Current < 100);
    }

    [Fact]
    public void FreeActions_DoNotUseUpACharge()
    {
        var w = Seated();
        Sit(w, 10f);
        w.Farm.Do(new StandUp());
        w.Farm.Do(new WalkTo(TargetId.ForPlot("A1")));
        w.WalkUntilStopped();
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void BothPacesGetIt()
    {
        foreach (var pace in new[] { Pace.Classic, Pace.Relaxed })
        {
            var w = Seated(pace: pace);
            Sit(w, 10f);
            Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
        }
    }

    [Fact]
    public void SleepingClearsIt()
    {
        var w = Seated();
        Sit(w, 10f);
        w.Farm.Do(new Sleep());
        Assert.Equal(0, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void ItCannotBeRefreshedWhileActive_ANewSitDoesNotTopItUp()
    {
        var w = Seated();
        Sit(w, 10f);
        w.Farm.State.Player.Stamina.RestedCharges = 1; // as if two had been used
        w.Farm.Do(new StandUp());
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        Sit(w, 20f);
        Assert.Equal(1, w.Farm.State.Player.Stamina.RestedCharges);
    }

    [Fact]
    public void AnActionThatWouldCost_UsesExactlyOneCharge()
    {
        var w = Seated();
        Sit(w, 10f);
        w.Farm.Do(new StandUp());
        Assert.Equal(3, w.Farm.State.Player.Stamina.RestedCharges);
        w.Farm.Do(new ClearPlot("A1")); // uses one
        Assert.Equal(2, w.Farm.State.Player.Stamina.RestedCharges);
    }
}
