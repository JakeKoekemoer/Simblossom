using Simblossom.Rendering;

namespace Simblossom.Rendering.Tests;

/// <summary>A pinch reports one thing to the walkthrough, where it ended up, however many zoom steps it passed through.</summary>
public class PinchZoomTrackerTests
{
    [Theory]
    [InlineData(2, 3, 1)]
    [InlineData(2, 4, 1)]
    [InlineData(3, 1, -1)]
    [InlineData(3, 2, -1)]
    public void APinchThatEndsFurtherInOrOut_ReportsThatDirection(int start, int end, int expected)
    {
        var tracker = new PinchZoomTracker();
        tracker.Begin(start);

        Assert.Equal(expected, tracker.End(end));
    }

    [Fact]
    public void APinchThatEndsWhereItStarted_ReportsNothing_SoItCannotPassBothZoomLessons()
    {
        var tracker = new PinchZoomTracker();
        tracker.Begin(3);

        // In to the limit and back out again: the walkthrough must not hear "zoom in" and "zoom out".
        Assert.Equal(0, tracker.End(3));
    }

    [Fact]
    public void EndingWithoutBeginning_ReportsNothing()
    {
        Assert.Equal(0, new PinchZoomTracker().End(4));
    }

    [Fact]
    public void EachPinchStartsFresh()
    {
        var tracker = new PinchZoomTracker();
        tracker.Begin(2);
        Assert.Equal(1, tracker.End(3));

        Assert.Equal(0, tracker.End(1)); // the first pinch is over; ending again reports nothing
        tracker.Begin(3);
        Assert.Equal(-1, tracker.End(2));
    }
}
