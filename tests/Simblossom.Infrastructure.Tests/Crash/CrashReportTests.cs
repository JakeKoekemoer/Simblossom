using Simblossom.Infrastructure.Crash;

namespace Simblossom.Infrastructure.Tests.Crash;

/// <summary>SB-35: crash reports are plain files on the phone (nothing is sent anywhere); at most 20 are kept, newest first.</summary>
public sealed class CrashReportTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "simblossom-tests", Guid.NewGuid().ToString("N"), "crash");
    private static readonly DateTime T0 = new(2026, 11, 15, 9, 30, 5);

    private CrashReportStore Store() => new(_folder);

    public void Dispose()
    {
        try { Directory.Delete(Path.GetDirectoryName(_folder)!, true); } catch (IOException) { }
    }

    [Fact]
    public void AWrittenReport_CanBeListedReadAndDeleted()
    {
        var store = Store();
        string name = store.Write(T0, "Crash · NullReferenceException", "the body");

        Assert.Equal("crash-20261115-093005.txt", name);
        var list = store.List();
        Assert.Single(list);
        Assert.Equal(("Crash · NullReferenceException", name), (list[0].Title, list[0].FileName));
        Assert.Contains("the body", store.Read(name));

        Assert.True(store.Delete(name));
        Assert.Empty(store.List());
        Assert.Null(store.Read(name));
        Assert.False(store.Delete(name));
    }

    [Fact]
    public void TwoReportsInTheSameSecond_DoNotOverwriteEachOther()
    {
        var store = Store();
        string a = store.Write(T0, "One", "a");
        string b = store.Write(T0, "Two", "b");
        Assert.NotEqual(a, b);
        Assert.Equal(2, store.List().Count);
    }

    [Fact]
    public void OnlyTheNewestTwentyAreKept_AndTheListIsNewestFirst()
    {
        var store = Store();
        for (int i = 0; i < 25; i++) store.Write(T0.AddMinutes(i), $"Report {i}", "x");

        var list = store.List();
        Assert.Equal(20, list.Count);
        Assert.Equal("Report 24", list[0].Title);
        Assert.Equal("Report 5", list[^1].Title);
    }

    [Fact]
    public void ListAndRead_IgnoreOtherFilesAndPathTricks()
    {
        var store = Store();
        store.Write(T0, "Real", "x");
        File.WriteAllText(Path.Combine(_folder, "notes.txt"), "not a report");
        Assert.Single(store.List());
        Assert.Null(store.Read("../notes.txt"));
        Assert.Null(store.Read("notes.txt"));
        Assert.False(store.Delete("notes.txt"));
        Assert.True(File.Exists(Path.Combine(_folder, "notes.txt")));
    }

    [Fact]
    public void ACorruptFolder_NeverThrows()
    {
        var store = new CrashReportStore(Path.Combine(_folder, "does", "not", "exist"));
        Assert.Empty(store.List());
        Assert.Equal(0, store.Count);
        Assert.Equal("", store.Combined());
    }

    [Fact]
    public void Combined_JoinsEveryReportNewestFirst_WithADividingLine()
    {
        var store = Store();
        store.Write(T0, "Old", "first body");
        store.Write(T0.AddMinutes(1), "New", "second body");
        string all = store.Combined();
        Assert.True(all.IndexOf("second body", StringComparison.Ordinal) < all.IndexOf("first body", StringComparison.Ordinal));
        Assert.Contains("----", all);
    }

    [Fact]
    public void AnExitRecordIsNotRecordedTwice_AndASeenTimestampIsRemembered()
    {
        var store = Store();
        Assert.Equal(0, store.LastExitSeen);
        store.LastExitSeen = 1234567890123;
        Assert.Equal(1234567890123, Store().LastExitSeen);
    }

    [Fact]
    public void HasCrashNear_FindsAManagedReportWrittenJustBefore()
    {
        var store = Store();
        store.Write(T0, "Crash", "x");
        Assert.True(store.HasReportNear(T0.AddSeconds(10), TimeSpan.FromSeconds(30)));
        Assert.False(store.HasReportNear(T0.AddMinutes(10), TimeSpan.FromSeconds(30)));
    }
}

public class CrashFormatTests
{
    private static readonly DeviceFacts Device = new("1.0 (1)", "Android 14 (API 34)", "Google Pixel 7", "PSS 210 MB, 300 MB budget", "main");

    [Fact]
    public void TheReport_HasTheTitleTheDeviceTheDetailAndTheLastBreadcrumbs()
    {
        var crumbs = new Breadcrumbs(3);
        foreach (string c in new[] { "one", "two", "three", "four" }) crumbs.Add(c);

        string text = CrashReportFormatter.Build(new DateTime(2026, 11, 15, 9, 30, 5), "Crash · InvalidOperationException", Device, "System.InvalidOperationException: boom\n   at X.Y()", crumbs.Snapshot());

        Assert.StartsWith("Crash · InvalidOperationException", text);
        Assert.Contains("Android 14 (API 34)", text);
        Assert.Contains("Google Pixel 7", text);
        Assert.Contains("PSS 210 MB", text);
        Assert.Contains("InvalidOperationException: boom", text);
        Assert.DoesNotContain("one", text.Split("Last steps")[1].Split('\n').Select(l => l.Trim())); // the ring of three dropped "one"
        Assert.Contains("four", text);
        Assert.Contains("Nothing in this report was sent anywhere", text);
    }

    [Fact]
    public void TheBreadcrumbRing_KeepsTheLastFew_OldestFirst()
    {
        var crumbs = new Breadcrumbs(3);
        for (int i = 1; i <= 5; i++) crumbs.Add($"c{i}");
        Assert.Equal(["c3", "c4", "c5"], crumbs.Snapshot());
    }

    [Fact]
    public void TheTitle_NamesTheExceptionTypeOnly_NotItsMessage()
    {
        Assert.Equal("Crash · InvalidOperationException", CrashReportFormatter.Title(new InvalidOperationException("farm 'Bramble' broke")));
    }

    [Theory]
    [InlineData(3, "Closed by Android · low memory")]
    [InlineData(4, "Crash · reported by Android")]
    [InlineData(5, "Crash · native code")]
    [InlineData(6, "Closed by Android · not responding")]
    public void ExitReasonsThatAreNotANormalExit_AreWorded(int reason, string title)
    {
        Assert.Equal(title, ExitReasons.Title(reason));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(13)]
    [InlineData(16)]
    public void NormalExits_AreNotReported(int reason)
    {
        Assert.Null(ExitReasons.Title(reason));
    }

    [Fact]
    public void TheReportNeverContainsAFarmNameOrSaveData_BecauseNoneIsPassedIn()
    {
        string text = CrashReportFormatter.Build(DateTime.Now, "Crash · X", Device, "detail", ["Breadcrumb"]);
        Assert.DoesNotContain("save.json", text);
        Assert.DoesNotContain("farmName", text, StringComparison.OrdinalIgnoreCase);
    }
}

public class CrashListPresenterTests
{
    [Fact]
    public void TheListLine_IsTheTitleAndTheDate()
    {
        var s = new CrashSummary("crash-20261115-093005.txt", "Crash · NullReferenceException", new DateTime(2026, 11, 15, 9, 30, 5));
        Assert.Equal("Crash · NullReferenceException", CrashListPresenter.Title(s));
        Assert.Equal("15 Nov 2026 · 09:30", CrashListPresenter.When(s));
    }

    [Fact]
    public void TheEmptyAndCountWords()
    {
        Assert.Equal("No crash reports. That is good news.", CrashListPresenter.Empty);
        Assert.Equal("1 report", CrashListPresenter.Count(1));
        Assert.Equal("3 reports", CrashListPresenter.Count(3));
        Assert.Equal("Nothing is sent anywhere. Share a report only if you want to.", CrashListPresenter.Privacy);
    }
}

/// <summary>SB-35: a stack overflow's trace is hundreds of thousands of identical frames; the report keeps one lap of the loop and says how many there were.</summary>
public class CompactTraceTests
{
    [Fact]
    public void ARepeatedFrame_IsShownOnce_WithTheCount()
    {
        var lines = new List<string> { "System.StackOverflowException: boom" };
        lines.AddRange(Enumerable.Repeat("   at X.Recurse(Int32 depth)", 5000));
        lines.Add("   at X.Start()");

        string text = CrashReportFormatter.CompactTrace(string.Join('\n', lines));

        Assert.Equal(1, text.Split('\n').Count(l => l.Contains("X.Recurse")));
        Assert.Contains("repeated 4999 more times", text);
        Assert.Contains("X.Start()", text);
        Assert.StartsWith("System.StackOverflowException: boom", text);
    }

    [Fact]
    public void ALoopOfSeveralFrames_IsShownOneLap()
    {
        var lines = new List<string> { "System.StackOverflowException" };
        for (int i = 0; i < 3000; i++) { lines.Add("   at A.Go()"); lines.Add("   at B.Arrive()"); lines.Add("   at C.Execute()"); }
        lines.Add("   at Main()");

        string text = CrashReportFormatter.CompactTrace(string.Join('\n', lines));

        Assert.Equal(1, text.Split('\n').Count(l => l.Contains("A.Go()")));
        Assert.Contains("these 3 lines repeated 2999 more times", text);
        Assert.Contains("at Main()", text);
    }

    [Fact]
    public void AShortTrace_IsLeftAlone_AndALongOneIsCapped()
    {
        string small = "Boom\n   at A()\n   at B()\n   at C()";
        Assert.Equal(small, CrashReportFormatter.CompactTrace(small));

        string big = string.Join('\n', Enumerable.Range(0, 1000).Select(i => $"   at Frame{i}()"));
        var capped = CrashReportFormatter.CompactTrace(big).Split('\n');
        Assert.True(capped.Length <= 130);
        Assert.Contains("more lines not shown", capped[^1]);
    }
}
