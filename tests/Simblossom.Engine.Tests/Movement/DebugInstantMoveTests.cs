#if SB_HOOKS
using Simblossom.Contracts;
using Simblossom.Domain.Farming;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>The Debug "Instant move" switch: a walk lands at once, and the job it was for runs in the same call (test builds only).</summary>
public class DebugInstantMoveTests
{
    [Fact]
    public void A_walk_lands_on_the_destination_at_once()
    {
        var w = new WalkingFarm();
        w.Session.DebugInstantMove = true;
        var stand = w.World.StandPoint(TargetId.ForPlot("B2"), w.Farm.State)!.Value;

        var result = w.Farm.Do(new WalkTo(TargetId.ForPlot("B2")));

        Assert.True(result.Ok);
        Assert.False(w.Session.IsWalking);
        Assert.Equal(stand.X, w.Farm.State.Player.X, 0.01f);
        Assert.Equal(stand.Y, w.Farm.State.Player.Y, 0.01f);
        Assert.Contains(w.Farm.Events, e => e is Arrived);
    }

    [Fact]
    public void The_job_the_walk_was_for_is_done_in_the_same_call()
    {
        var w = new WalkingFarm();
        w.Session.DebugInstantMove = true;
        w.Farm.Do(new SelectTool(Tool.Hoe));

        w.Farm.Do(new UseTool("B2"));

        Assert.False(w.Session.IsWalking);
        Assert.Equal(PlotState.Empty, w.Farm.Plot("B2").State);
        Assert.Contains(new PlotCleared("B2"), w.Farm.Events);
    }

    [Fact]
    public void Off_by_default_so_the_farmer_still_walks()
    {
        var w = new WalkingFarm();
        Assert.False(w.Session.DebugInstantMove);
        w.Farm.Do(new SelectTool(Tool.Hoe));

        w.Farm.Do(new UseTool("B2"));

        Assert.True(w.Session.IsWalking);
        Assert.Equal(PlotState.Overgrown, w.Farm.Plot("B2").State);
    }

    [Fact]
    public void A_tap_on_open_ground_lands_there()
    {
        var w = new WalkingFarm();
        w.Session.DebugInstantMove = true;
        var spawn = WalkingFarm.Layout.Spawn;
        float x = spawn.X + 200, y = spawn.Y;
        Assert.True(w.World.Grid.IsFreeAt(x, y));

        w.Farm.Do(new WalkToPoint(x, y));

        Assert.False(w.Session.IsWalking);
        Assert.Equal(x, w.Farm.State.Player.X, 8f);
        Assert.Equal(y, w.Farm.State.Player.Y, 8f);
        Assert.False(w.Session.Farmer.FacingLeft);
    }
}
#endif
