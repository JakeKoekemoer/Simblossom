using Simblossom.Contracts;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Engine.Tests;

/// <summary>P30.11: the farm draw asks for every plot every frame, so the lookup is a dictionary and gives the same answer as the old search.</summary>
public class FindPlotTests
{
    private static readonly FarmLayout Layout = FarmLayoutLoader.Load(DirectoryContentSource.ForRepo());

    [Fact]
    public void EveryPlot_IsFound_AsTheSameObjectTheFieldHolds()
    {
        foreach (var field in Layout.Fields.Values)
            foreach (var plot in field.Plots)
                Assert.Same(plot, Layout.FindPlot(plot.Id));
    }

    [Fact]
    public void AnUnknownPlot_IsNull() => Assert.Null(Layout.FindPlot("no-such-plot"));

    [Fact]
    public void AskingAgain_AllocatesNothing()
    {
        string id = Layout.Fields.Values.First().Plots[0].Id;
        Layout.FindPlot(id);   // builds the index
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) Layout.FindPlot(id);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
