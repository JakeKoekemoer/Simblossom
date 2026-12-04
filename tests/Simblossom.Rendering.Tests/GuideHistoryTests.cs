using Simblossom.Rendering;

namespace Simblossom.Rendering.Tests;

/// <summary>P22.5: the Field guide's Back and Forward, like a browser.</summary>
public class GuideHistoryTests
{
    [Fact]
    public void ANewHistory_HasOnlyItsFirstPage()
    {
        var h = new GuideHistory("crop.lettuce");

        Assert.Equal("crop.lettuce", h.Current);
        Assert.False(h.CanBack);
        Assert.False(h.CanForward);
    }

    [Fact]
    public void Visiting_ThenBack_ThenForward()
    {
        var h = new GuideHistory("a");
        h.Visit("b");
        h.Visit("c");

        Assert.Equal("b", h.Back());
        Assert.Equal("a", h.Back());
        Assert.False(h.CanBack);
        Assert.Null(h.Back());
        Assert.Equal("a", h.Current);
        Assert.Equal("b", h.Forward());
        Assert.Equal("c", h.Forward());
        Assert.False(h.CanForward);
        Assert.Null(h.Forward());
    }

    [Fact]
    public void VisitingAfterGoingBack_ClearsForward()
    {
        var h = new GuideHistory("a");
        h.Visit("b");
        h.Back();
        h.Visit("c");

        Assert.False(h.CanForward);
        Assert.Equal("a", h.Back());
    }

    [Fact]
    public void VisitingTheCurrentPage_ChangesNothing()
    {
        var h = new GuideHistory("a");
        h.Visit("a");

        Assert.False(h.CanBack);
    }

    [Fact]
    public void History_KeepsAtMostFiftyPages()
    {
        var h = new GuideHistory("p0");
        for (int i = 1; i <= 80; i++) h.Visit("p" + i);

        int backs = 0;
        while (h.Back() is not null) backs++;

        Assert.Equal(GuideHistory.MaxPages - 1, backs);
        Assert.Equal("p31", h.Current);
    }

    [Fact]
    public void Restart_ForgetsEverything()
    {
        var h = new GuideHistory("a");
        h.Visit("b");
        h.Restart("z");

        Assert.Equal("z", h.Current);
        Assert.False(h.CanBack);
        Assert.False(h.CanForward);
    }
}
