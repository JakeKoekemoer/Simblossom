using Simblossom.Contracts;

namespace Simblossom.Engine.Tests.Movement;

public class FootstepTests
{
    [Fact]
    public void Walking_MakesAFootstepEverySecondStep_AndStandingStillMakesNone()
    {
        var w = new WalkingFarm();
        var stand = w.Session.World!.StandPoint(new TargetId(TargetId.Building, "cottage"), w.Farm.State)!.Value;
        w.Farm.Events.Clear();

        w.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "cottage")));
        w.WalkUntilStopped();
        int steps = w.Farm.Events.OfType<Footstep>().Count();
        w.Farm.Events.Clear();
        w.Session.Tick(TimeSpan.FromSeconds(1));

        Assert.True(steps > 3, $"only {steps} footsteps");
        Assert.Empty(w.Farm.Events.OfType<Footstep>());
        Assert.NotEqual(default, stand);
    }

    [Fact]
    public void TheNumberOfFootsteps_FollowsTheDistanceWalked()
    {
        var w = new WalkingFarm();
        float startX = w.Farm.State.Player.X, startY = w.Farm.State.Player.Y;
        w.Farm.Events.Clear();

        w.Farm.Do(new WalkTo(new TargetId(TargetId.Building, "cottage")));
        w.WalkUntilStopped();
        float walked = MathF.Sqrt(MathF.Pow(w.Farm.State.Player.X - startX, 2) + MathF.Pow(w.Farm.State.Player.Y - startY, 2));
        int steps = w.Farm.Events.OfType<Footstep>().Count();

        Assert.InRange(steps, (int)(walked / 30f) - 1, (int)(walked / 20f) + 2); // a path is longer than the straight line
    }
}
