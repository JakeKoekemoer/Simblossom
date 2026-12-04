using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Bench;

public class ThoughtSelectorTests
{
    private static readonly IReadOnlyDictionary<string, int> NoFacts = new Dictionary<string, int>();

    private static ThoughtContext Ctx(int chapter = 1, Season season = Season.Spring, WeatherKind weather = WeatherKind.Sunny, string set = "farm", params (string, int)[] facts) =>
        new(chapter, season, weather, facts.ToDictionary(f => f.Item1, f => f.Item2), set);

    private static ThoughtDef T(string id, Season? season = null, int? chapter = null, int? until = null, WeatherKind? weather = null, string set = "farm", params string[] when) =>
        new(id, id, set, season, chapter, until, weather, when.Length == 0 ? null : when);

    [Theory]
    [InlineData("pondFished", 0, false)]
    [InlineData("pondFished", 1, true)]
    [InlineData("!pondFished", 0, true)]
    [InlineData("!pondFished", 1, false)]
    [InlineData("pondFished>0", 3, true)]
    [InlineData("pondFished>=3", 3, true)]
    [InlineData("pondFished<3", 3, false)]
    [InlineData("pondFished=3", 3, true)]
    public void ConditionsReadFacts(string condition, int fact, bool expected) =>
        Assert.Equal(expected, ThoughtCondition.Holds(condition, new Dictionary<string, int> { ["pondFished"] = fact }));

    [Fact]
    public void AMalformedConditionNeverHolds()
    {
        Assert.Null(ThoughtCondition.Parse(""));
        Assert.Null(ThoughtCondition.Parse("a>b"));
        Assert.False(ThoughtCondition.Holds("a>b", NoFacts));
    }

    [Fact]
    public void FiltersBySeasonWeatherChapterAndFlags()
    {
        var all = new[]
        {
            T("spring", season: Season.Spring),
            T("winter", season: Season.Winter),
            T("rain", weather: WeatherKind.Rain),
            T("ch3", chapter: 3),
            T("ch1only", chapter: 1, until: 1),
            T("pond", when: "!pondFished"),
            T("village", set: "village"),
        };
        var rng = Pcg32.Seeded(1, 1);
        var seen = new HashSet<string>();
        for (int i = 0; i < 200; i++) seen.Add(ThoughtSelector.Pick(all, Ctx(chapter: 1), [], rng)!.Id);

        Assert.Equal(new[] { "ch1only", "pond", "spring" }, seen.OrderBy(x => x));
    }

    [Fact]
    public void ALineFromAnEarlierChapter_StaysAvailableLater_ButNotOneFromALaterChapter()
    {
        var all = new[] { T("early", chapter: 0), T("late", chapter: 4) };
        var rng = Pcg32.Seeded(1, 1);
        for (int i = 0; i < 50; i++) Assert.Equal("early", ThoughtSelector.Pick(all, Ctx(chapter: 2), [], rng)!.Id);
    }

    [Fact]
    public void NeverRepeatsAnyOfTheLastFive()
    {
        var all = Enumerable.Range(1, 9).Select(i => T("t" + i)).ToList();
        var recent = new List<string>();
        var rng = Pcg32.Seeded(7, 1);
        for (int i = 0; i < 300; i++)
        {
            var pick = ThoughtSelector.Pick(all, Ctx(), recent, rng)!;
            Assert.DoesNotContain(pick.Id, recent);
            recent.Add(pick.Id);
            if (recent.Count > 5) recent.RemoveAt(0);
        }
    }

    [Fact]
    public void SameSeed_SameChoices()
    {
        var all = Enumerable.Range(1, 12).Select(i => T("t" + i)).ToList();
        List<string> Run()
        {
            var rng = Pcg32.Seeded(99, 3);
            return Enumerable.Range(0, 20).Select(_ => ThoughtSelector.Pick(all, Ctx(), [], rng)!.Id).ToList();
        }
        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void WhenEveryMatchIsRecent_ItFallsBackToThePlainSeasonLines()
    {
        var all = new[] { T("a", season: Season.Spring), T("b", season: Season.Spring), T("only", when: "pondFished") };
        var facts = new[] { ("pondFished", 1) };
        var pick = ThoughtSelector.Pick(all, Ctx(set: "farm", facts: facts), ["only", "a", "b"], Pcg32.Seeded(1, 1));
        Assert.Contains(pick!.Id, new[] { "a", "b" });
    }

    [Fact]
    public void WithNothingAtAll_ThereIsNoThought() =>
        Assert.Null(ThoughtSelector.Pick([T("v", set: "village")], Ctx(), [], Pcg32.Seeded(1, 1)));

    [Fact]
    public void TheVillageSet_IsSeparate()
    {
        var all = new[] { T("farm1"), T("v1", set: "village") };
        Assert.Equal("v1", ThoughtSelector.Pick(all, Ctx(set: "village"), [], Pcg32.Seeded(1, 1))!.Id);
    }
}
