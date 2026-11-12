using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>Which tip card comes next, and what makes a tip file valid (the tutorial, Appendix D "How to play").</summary>
public class TipServiceTests
{
    private static TipDef Tip(string id, string place, string group = "Getting started", params string[] after) =>
        new(id, group, place, $"Title {id}", $"Text for {id}.", after);

    private static readonly IReadOnlyList<TipDef> Tips =
    [
        Tip("a", "farm"),
        Tip("b", "farm", after: "a"),
        Tip("c", "farm", after: "b"),
        Tip("s", "store"),
    ];

    private static Dictionary<string, int> Seen(params string[] ids) => ids.ToDictionary(TipService.FlagFor, _ => 1);

    [Fact]
    public void ThePlaceDecidesWhichTip_AndANewFarmGetsTheFirstOne()
    {
        Assert.Equal("a", TipService.Next(Tips, Seen(), "farm")?.Id);
        Assert.Equal("s", TipService.Next(Tips, Seen(), "store")?.Id);
        Assert.Null(TipService.Next(Tips, Seen(), "map"));
    }

    [Fact]
    public void ASeenTip_IsNeverOfferedAgain_AndTheNextOneInTheChainFollows()
    {
        Assert.Equal("b", TipService.Next(Tips, Seen("a"), "farm")?.Id);
        Assert.Equal("c", TipService.Next(Tips, Seen("a", "b"), "farm")?.Id);
        Assert.Null(TipService.Next(Tips, Seen("a", "b", "c"), "farm"));
    }

    [Fact]
    public void ATipWaitsForTheOnesItComesAfter()
    {
        var flags = Seen("b"); // b was somehow seen, but a was not: c still has to wait for nothing, b is done, a comes first
        Assert.Equal("a", TipService.Next(Tips, flags, "farm")?.Id);
        Assert.Null(TipService.Next([Tip("x", "farm", after: "missing")], Seen(), "farm"));
    }

    [Fact]
    public void TheFlagIsPerTip_AndReadableInTheSavedFlags()
    {
        Assert.Equal("tip.farm-basics", TipService.FlagFor("farm-basics"));
        Assert.False(TipService.IsSeen(Seen(), "a"));
        Assert.True(TipService.IsSeen(Seen("a"), "a"));
    }

    [Fact]
    public void AGoodFile_HasNoProblems()
    {
        Assert.Empty(TipValidator.Validate(Tips));
    }

    [Fact]
    public void BadFiles_AreNamedProblemByProblem()
    {
        Assert.Contains(TipValidator.Validate([Tip("a", "farm"), Tip("a", "store")]), p => p.Contains("'a'") && p.Contains("twice"));
        Assert.Contains(TipValidator.Validate([Tip("a", "farm", after: "nope")]), p => p.Contains("nope"));
        Assert.Contains(TipValidator.Validate([Tip("a", "farm", after: "a")]), p => p.Contains("itself"));
        Assert.Contains(TipValidator.Validate([Tip("a", "farm", after: "b"), Tip("b", "farm", after: "a")]), p => p.Contains("circle"));
        Assert.Contains(TipValidator.Validate([new TipDef("a", "Getting started", "farm", "", "Text.", [])]), p => p.Contains("title"));
        Assert.Contains(TipValidator.Validate([new TipDef("a", "Getting started", "farm", "Title", " ", [])]), p => p.Contains("text"));
        Assert.Contains(TipValidator.Validate([new TipDef("a", "Getting started", "", "Title", "Text.", [])]), p => p.Contains("place"));
        Assert.Contains(TipValidator.Validate([new TipDef("a", "Getting started", "farm", "Title", new string('x', 400), [])]), p => p.Contains("long"));
    }

    [Fact]
    public void TimedLanguage_IsRefused_BecauseTheGameHasNoClocksOrCountdowns()
    {
        foreach (string bad in new[] { "Hurry up and plant.", "A countdown starts.", "Beat the timer.", "Be home by six o'clock." })
            Assert.Contains(TipValidator.Validate([new TipDef("a", "Getting started", "farm", "Title", bad, [])]), p => p.Contains("clock") || p.Contains("timed"));
    }
}
