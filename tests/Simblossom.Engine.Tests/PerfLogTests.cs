using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>The arithmetic and the page behind the Debug builds' performance report.</summary>
public class PerfLogTests
{
    private static PerfLog Log() => new();

    [Fact]
    public void AnArea_KeepsItsCountTotalAverageAndWorst()
    {
        var log = Log();
        foreach (double ms in new[] { 2.0, 4.0, 6.0 }) log.Record("farm.draw", ms, atSeconds: 1, where: "farm");

        var area = Assert.Single(log.Areas());

        Assert.Equal(("farm.draw", 3, 12.0, 4.0, 6.0), (area.Name, area.Count, area.TotalMs, area.AverageMs, area.WorstMs));
    }

    [Fact]
    public void TheNinetyFifthPercentile_IsCloseToTheTruth()
    {
        var log = Log();
        for (int i = 1; i <= 100; i++) log.Record("x", i, i, "farm");

        Assert.InRange(log.Areas()[0].P95Ms, 93, 100);
    }

    [Fact]
    public void TheNinetyFifthPercentile_OfVerySlowTimes_IsNotCutOffAtASecond()
    {
        var log = Log();
        log.Record("startup", 17885, 1, "title");

        Assert.Equal(17885, log.Areas()[0].P95Ms);
    }

    [Fact]
    public void TimesOverAnAreasBudget_AreCounted()
    {
        var log = Log();
        log.Budget("farm.draw", 16.6);
        foreach (double ms in new[] { 5.0, 20.0, 40.0 }) log.Record("farm.draw", ms, 1, "farm");

        var area = log.Areas()[0];

        Assert.Equal((2, 16.6), (area.OverBudget, area.BudgetMs));
    }

    [Fact]
    public void TheBiggestHitsComeFirst()
    {
        var log = Log();
        log.Record("small", 1, 1, "farm");
        for (int i = 0; i < 10; i++) log.Record("often", 5, 1, "farm");
        log.Record("once", 30, 1, "farm");

        Assert.Equal(["often", "once", "small"], log.Areas().Select(a => a.Name).ToArray());
    }

    [Fact]
    public void TheSlowestSingleMoments_AreKept_WithWhereAndWhen()
    {
        var log = Log();
        for (int i = 0; i < 500; i++) log.Record("farm.draw", i % 100, i, "farm");
        log.Record("screen.open:store", 900, 42, "store");

        var worst = log.Worst();

        Assert.Equal(PerfLog.WorstKept, worst.Count);
        Assert.Equal(("screen.open:store", 900.0, 42.0, "store"), (worst[0].Area, worst[0].Ms, worst[0].AtSeconds, worst[0].Where));
        Assert.Equal(worst.Select(m => m.Ms).OrderDescending(), worst.Select(m => m.Ms));
    }

    [Fact]
    public void RecordingAfterTheFirstTime_DoesNotAllocate()
    {
        var log = Log();
        log.Record("audio.block", 1, 0, "farm");
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int i = 0; i < 1000; i++) log.Record("audio.block", i % 20, i, "farm");

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void TheReport_ShowsTheHits_TheWorstMoments_AndMemory()
    {
        var log = Log();
        log.Budget("farm.draw", 16.6);
        log.Record("farm.draw", 25, 3, "farm");
        log.Sample(atSeconds: 5, where: "farm", totalMb: 355, managedMb: 40, collections: 2);

        string html = log.ToHtml("A phone, Android 16", ["Built without the interpreter."], seconds: 60);

        Assert.StartsWith("<!doctype html>", html);
        Assert.Contains("A phone, Android 16", html);
        Assert.Contains("Built without the interpreter.", html);
        Assert.Contains("farm.draw", html);
        Assert.Contains("355", html);
    }

    [Fact]
    public void TextInTheReport_IsEscaped()
    {
        var log = Log();
        log.Record("<b>&", 1, 1, "farm");

        string html = log.ToHtml("<device>", [], 1);

        Assert.Contains("&lt;b&gt;&amp;", html);
        Assert.DoesNotContain("<device>", html);
    }

    [Fact]
    public void AnEmptyLog_StillMakesAReport() => Assert.Contains("Nothing was recorded", Log().ToHtml("d", [], 0));
    [Fact]
    public void TheJsonReport_CarriesAreasWorstMomentsAndMemoryForAScript()
    {
        var log = Log();
        log.Budget("farm: draw a frame", 16.6);
        foreach (double ms in new[] { 10.0, 20.0 }) log.Record("farm: draw a frame", ms, atSeconds: 2, where: "farm");
        log.Sample(5, "farm", totalMb: 210.5, managedMb: 30.25, collections: 7);

        using var doc = System.Text.Json.JsonDocument.Parse(log.ToJson("Pixel \"X\" (emulator)", ["a note"], seconds: 90));
        var root = doc.RootElement;

        Assert.Equal("Pixel \"X\" (emulator)", root.GetProperty("device").GetString());
        Assert.Equal(90, root.GetProperty("seconds").GetDouble());
        Assert.Equal("a note", root.GetProperty("notes")[0].GetString());
        var area = root.GetProperty("areas")[0];
        Assert.Equal("farm: draw a frame", area.GetProperty("name").GetString());
        Assert.Equal(2, area.GetProperty("count").GetInt32());
        Assert.Equal(15.0, area.GetProperty("averageMs").GetDouble());
        Assert.Equal(20.0, area.GetProperty("worstMs").GetDouble());
        Assert.Equal(16.6, area.GetProperty("budgetMs").GetDouble());
        Assert.Equal(1, area.GetProperty("overBudget").GetInt32());
        Assert.Equal("farm", root.GetProperty("worst")[0].GetProperty("where").GetString());
        var sample = root.GetProperty("samples")[0];
        Assert.Equal(210.5, sample.GetProperty("totalMb").GetDouble());
        Assert.Equal(7, sample.GetProperty("collections").GetInt32());
    }
}
