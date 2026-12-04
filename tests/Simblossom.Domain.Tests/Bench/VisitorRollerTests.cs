using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Bench;

/// <summary>SB-28: who comes to the bench.</summary>
public class VisitorRollerTests
{
    private static readonly VisitorRules Rules = TestContent.Real.Bench.Visitors;

    private static IEnumerable<string> Ids(Season s, int level, string bench = "cottage") => VisitorRoller.Allowed(Rules, s, level, bench).Select(v => v.Id).Order();

    [Fact]
    public void TheContentHasTheFourVisitors_AndPassesTheValidator()
    {
        Assert.Equal(["butterfly", "cat", "hedgehog", "robin"], Rules.Kinds.Select(k => k.Id).Order());
        Assert.Empty(BenchValidator.Validate(TestContent.Real));
        Assert.Equal((4f, 40), (Rules.DelaySeconds, Rules.ChancePercent));
    }

    [Fact]
    public void SeasonFilter()
    {
        Assert.Equal(["butterfly", "robin"], Ids(Season.Spring, 1));
        Assert.Equal(["butterfly", "robin"], Ids(Season.Summer, 1));
        Assert.Equal(["hedgehog", "robin"], Ids(Season.Autumn, 1));
        Assert.Equal(["robin"], Ids(Season.Winter, 1));
    }

    [Fact]
    public void TheCatNeedsFarmhouseLevelThree()
    {
        Assert.DoesNotContain("cat", Ids(Season.Winter, 2));
        Assert.Contains("cat", Ids(Season.Winter, 3));
        Assert.Contains("cat", Ids(Season.Spring, 5));
    }

    [Fact]
    public void TheVillageBench_HasTheRobinOnly()
    {
        foreach (var season in Enum.GetValues<Season>()) Assert.Equal(["robin"], Ids(season, 5, "village"));
    }

    [Fact]
    public void OddsAreFortyPercent_Within_Tolerance_Over10000SeededSits()
    {
        var rng = Pcg32.Seeded(2026, 7);
        int came = 0;
        for (int i = 0; i < 10_000; i++) if (VisitorRoller.Roll(Rules, Season.Spring, 3, "cottage", rng) is not null) came++;
        Assert.InRange(came, 3_800, 4_200);
    }

    [Fact]
    public void WhoComes_IsEvenAmongTheAllowed()
    {
        var rng = Pcg32.Seeded(11, 3);
        var counts = new Dictionary<string, int>();
        for (int i = 0; i < 20_000; i++)
            if (VisitorRoller.Roll(Rules, Season.Spring, 3, "cottage", rng) is { } v) counts[v.Id] = counts.GetValueOrDefault(v.Id) + 1;
        Assert.Equal(["butterfly", "cat", "robin"], counts.Keys.Order());
        Assert.All(counts.Values, n => Assert.InRange(n, 2_450, 2_950)); // a third of about 8,000
    }

    [Fact]
    public void SameSeed_SameVisitors()
    {
        List<string?> Run() { var rng = Pcg32.Seeded(5, 5); return Enumerable.Range(0, 50).Select(_ => VisitorRoller.Roll(Rules, Season.Autumn, 3, "cottage", rng)?.Id).ToList(); }
        Assert.Equal(Run(), Run());
    }
}
