using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>SB-27, SB-28: the last thoughts and the visitors met are saved in the notes; an older save has none and still loads.</summary>
public class SaveBenchTests
{
    [Fact]
    public void TheAlmanacAndTheRecentThoughts_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        VisitorAlmanac.Record(session.State.Notes, "robin", Season.Spring);
        VisitorAlmanac.Record(session.State.Notes, "cat", Season.Winter);
        session.State.Notes["bench.recent"] = "spring-1,rain-2,ch1-3";
        saves.Repository.Save(1, session.State);

        var loaded = saves.Repository.Load(1).State!;

        var met = VisitorAlmanac.Read(loaded.Notes);
        Assert.Equal((Season.Spring, Season.Winter), (met["robin"], met["cat"]));
        Assert.Equal("spring-1,rain-2,ch1-3", loaded.Notes["bench.recent"]);
    }

    [Fact]
    public void ASaveFromBeforeTheBench_LoadsWithNoVisitorsAndNoThoughts()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        var loaded = saves.Repository.Load(1).State!;
        Assert.Empty(VisitorAlmanac.Read(loaded.Notes));
        Assert.False(loaded.Notes.ContainsKey("bench.recent"));
    }
}
