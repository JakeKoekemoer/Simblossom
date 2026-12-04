using Simblossom.Contracts;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-25: sitting is a scene, not a loading bar. The rest still fills at 15 a second and the date never moves.</summary>
public class BenchSessionTests
{
    private static WalkingFarm Seated(int stamina)
    {
        var w = new WalkingFarm();
        w.Farm.State.Player.Stamina.Current = stamina;
        Assert.True(w.Farm.Do(new Sit()).Ok);
        w.WalkUntilStopped();
        Assert.True(w.Session.Farmer.Sitting);
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds; t += 1 / 60f) w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
    }

    [Fact]
    public void ThereIsNoBenchScene_WhileStanding()
    {
        var w = new WalkingFarm();
        Assert.Null(w.Session.Bench);
    }

    [Fact]
    public void SittingStartsTheScene_AndStandingEndsIt()
    {
        var w = Seated(40);
        Assert.NotNull(w.Session.Bench);
        Assert.Equal(0f, w.Session.Bench!.SecondsSat, 0.1f);

        Assert.True(w.Farm.Do(new StandUp()).Ok);
        Assert.Null(w.Session.Bench);
        Assert.False(w.Farm.Do(new StandUp()).Ok);
    }

    [Fact]
    public void TheRefillRateIsUnchanged_FifteenAPointASecond()
    {
        var w = Seated(40);
        Sit(w, 2f);
        Assert.InRange(w.Farm.State.Player.Stamina.Current, 69, 71);
    }

    [Fact]
    public void WhenFull_TheFarmerKeepsSitting_UntilToldToGetUp()
    {
        var w = Seated(90);
        Sit(w, 3f);

        Assert.Equal(100, w.Farm.State.Player.Stamina.Current);
        Assert.True(w.Session.Farmer.Sitting);
        Assert.True(w.Session.Bench!.Full);
        Assert.DoesNotContain(w.Farm.Events, e => e is StoodUp);
        Assert.InRange(w.Session.Bench.SecondsSat, 2.9f, 3.1f);

        Sit(w, 60f);
        Assert.True(w.Session.Farmer.Sitting);
    }

    [Fact]
    public void TheGameDateNeverMoves_WhileSitting()
    {
        var w = Seated(10);
        var date = w.Farm.State.Date;
        Sit(w, 120f);
        Assert.Equal(date, w.Farm.State.Date);
    }

    [Fact]
    public void ATapOnTheWorld_StandsTheFarmerUp_ThenWalks()
    {
        var w = Seated(50);
        w.Farm.Events.Clear();

        Assert.True(w.Farm.Do(new WalkTo(TargetId.ForPlot("A1"))).Ok);

        int stood = w.Farm.Events.FindIndex(e => e is StoodUp);
        int walk = w.Farm.Events.FindIndex(e => e is WalkStarted);
        Assert.True(stood >= 0 && walk > stood, "StoodUp comes first, then WalkStarted");
        Assert.False(w.Session.Farmer.Sitting);
    }

    [Fact]
    public void TheBenchHasALookAtPoint_AndAFacing_InTheLayout()
    {
        var place = WalkingFarm.Layout.BenchPlace;
        Assert.NotNull(place);
        Assert.InRange(place!.LookAt.X, 0, WalkingFarm.Layout.Width);
        Assert.InRange(place.LookAt.Y, 0, WalkingFarm.Layout.Height);
        Assert.Equal(5, place.Flowers.Count);
        Assert.Equal(3, place.Butterfly.Count);
    }

    [Fact]
    public void TheBenchRulesComeFromContent()
    {
        var w = new WalkingFarm();
        Assert.Equal(0.8f, Farm.Content.Bench.Camera.Zoom);
        Assert.Equal(0.6f, Farm.Content.Bench.Camera.EaseSeconds);
        Assert.Equal(0.15f, Farm.Content.Bench.HudFadeSeconds);
    }
}

public class BenchPresenterTests
{
    [Fact]
    public void TheRestBarSaysRestingThenRested() =>
        Assert.Equal(("Resting", "Rested"), (BenchPresenter.RestWords(false), BenchPresenter.RestWords(true)));
}

public class StaminaPresenterTests
{
    [Fact]
    public void ThePillSaysRestedWithTheChargesLeft()
    {
        Assert.Equal("Stamina 64 / 100", StaminaPresenter.Words(64, 100, 0));
        Assert.Equal("Stamina 100 / 100 · Rested ×3", StaminaPresenter.Words(100, 100, 3));
        Assert.Equal("Stamina 100 / 100 · Rested ×1", StaminaPresenter.Words(100, 100, 1));
    }
}
