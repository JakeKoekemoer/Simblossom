using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>The real content/tutorial.json: it teaches look-around, zoom, the cottage, clearing, planting, watering, picking, the satchel and sleeping, in order.</summary>
public class TutorialContentTests
{
    private static TutorialDef Tutorial => TestContent.Real.Tutorial;

    private static int IndexOf(string id) => Tutorial.Steps.ToList().FindIndex(s => s.Id == id);

    [Fact]
    public void TheShippedFile_IsValid()
    {
        Assert.NotEmpty(Tutorial.Steps);
        Assert.Empty(TutorialValidator.Validate(Tutorial, TestContent.Real.Tips));
    }

    [Fact]
    public void ItStartsWithAWelcome_ThenTeachesPanAndZoomBeforeAnythingElse()
    {
        var ids = Tutorial.Steps.Select(s => s.Id).ToList();

        Assert.Equal("welcome", ids[0]);
        Assert.Equal(["pan", "zoom-in", "zoom-out"], ids.Skip(1).Take(3));
        Assert.Equal(["pan", "zoom.in", "zoom.out"], Tutorial.Steps.Skip(1).Take(3).Select(s => s.Wait));
    }

    [Fact]
    public void PanAndZoom_SayTheirMessageInTheMiddleOfTheScreen()
    {
        foreach (string id in new[] { "welcome", "pan", "zoom-in", "zoom-out", "done" })
            Assert.Equal("centre", Tutorial.Steps.Single(s => s.Id == id).Position);
    }

    [Fact]
    public void TheCamera_FliesToTheCottage_AndWaitsForATapOnIt()
    {
        var cottage = Tutorial.Steps.Single(s => s.Id == "cottage");

        Assert.Equal("building:cottage", cottage.Camera);
        Assert.Equal("world:building:cottage", cottage.Focus);
        Assert.Equal("arrived.building.cottage", cottage.Wait);
        Assert.True(IndexOf("cottage") > IndexOf("zoom-out"));
    }

    [Fact]
    public void ThenItTeachesTheFieldWork_InTheOrderYouDoIt()
    {
        string[] order = ["field", "tap-plot", "clear", "seeds", "plant", "can", "water", "basket", "harvest", "satchel", "moon", "sleep"];
        var positions = order.Select(IndexOf).ToList();

        Assert.All(positions, p => Assert.True(p >= 0));
        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
        Assert.Equal(["arrived.plot", "plot.cleared", "tool.seeds", "planted", "tool.can", "watered", "tool.basket", "harvested", "panel.satchel", "panel.endofday", "slept"],
            order.Skip(1).Select(id => Tutorial.Steps.Single(s => s.Id == id).Wait));
    }

    [Fact]
    public void EveryTapStep_PointsAtTheThingToTap()
    {
        foreach (string id in new[] { "zoom-in", "zoom-out", "cottage", "tap-plot", "clear", "seeds", "plant", "can", "water", "basket", "harvest", "satchel", "moon" })
            Assert.False(string.IsNullOrEmpty(Tutorial.Steps.Single(s => s.Id == id).Focus), id);
    }

    [Fact]
    public void ThePickingLesson_PointsAtARipePlot()
    {
        Assert.Equal("world:plot-ripe", Tutorial.Steps.Single(s => s.Id == "harvest").Focus);
        Assert.Equal("world:plot-overgrown", Tutorial.Steps.Single(s => s.Id == "tap-plot").Focus);
    }

    [Fact]
    public void ItEndsByHandingOverToTheRealFarm()
    {
        var last = Tutorial.Steps[^1];

        Assert.Equal("done", last.Id);
        Assert.Equal("next", last.Wait);
        Assert.Equal("Go to my farm", last.Button);
        Assert.Contains("real farm", last.Text);
    }

    [Fact]
    public void WhenItEnds_TheCardsItAlreadyTaughtAreMarkedRead()
    {
        foreach (string tip in new[] { "farm-basics", "farm-tools", "farm-stamina", "plot-card", "satchel", "end-of-day", "morning" })
            Assert.Contains(tip, Tutorial.CompletesTips);
    }
}
