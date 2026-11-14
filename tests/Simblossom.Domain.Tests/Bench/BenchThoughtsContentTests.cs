using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Tests.Bench;

/// <summary>SB-27: the real bench-thoughts.json meets the writing rules and the minimum counts.</summary>
public class BenchThoughtsContentTests
{
    private static readonly IReadOnlyList<ThoughtDef> All = TestContent.Real.Thoughts;

    [Fact]
    public void TheRealContentPassesTheValidator() => Assert.Empty(BenchValidator.Validate(TestContent.Real));

    [Fact]
    public void EveryIdIsUnique() => Assert.Equal(All.Count, All.Select(t => t.Id).Distinct().Count());

    [Fact]
    public void EverySeasonHasTenPlainLines()
    {
        foreach (var season in Enum.GetValues<Season>())
            Assert.True(All.Count(t => t.Set == "farm" && t.Season == season && t.Chapter is null && t.Weather is null && t.When is null) >= 10, season.ToString());
    }

    [Fact]
    public void EveryChapterHasThreeLines_AndTheVillageTwelve()
    {
        for (int c = 0; c <= 5; c++) Assert.True(All.Count(t => t.Chapter == c) >= 3, "chapter " + c);
        Assert.True(All.Count(t => t.Set == "village") >= 12);
    }

    [Fact]
    public void EveryConditionNamesAKnownFact()
    {
        foreach (var t in All)
            foreach (string w in t.When ?? [])
                Assert.Contains(ThoughtCondition.Parse(w)!.Value.Name, ThoughtFacts.Known);
    }

    [Fact]
    public void NoLineMentionsAClockOrADeadline()
    {
        foreach (var t in All)
            foreach (string word in new[] { "o'clock", "minute", "hour", "countdown", "deadline" })
                Assert.DoesNotContain(word, t.Text, StringComparison.OrdinalIgnoreCase);
    }


    [Fact]
    public void TheValidatorRefusesAnUnknownFact_ADuplicateId_AndAClock()
    {
        var bad = TestContent.Real with
        {
            Thoughts =
            [
                new ThoughtDef("dup", "Fine."),
                new ThoughtDef("dup", "It is four o'clock."),
                new ThoughtDef("x", "Hello.", When: ["moonPhase>1"]),
            ],
        };
        var errors = BenchValidator.Validate(bad);
        Assert.Contains(errors, e => e.Contains("used twice"));
        Assert.Contains(errors, e => e.Contains("o'clock"));
        Assert.Contains(errors, e => e.Contains("moonPhase"));
        Assert.Contains(errors, e => e.Contains("Spring has"));
    }
}
