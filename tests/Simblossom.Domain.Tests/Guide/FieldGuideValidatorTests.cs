using Simblossom.Domain.Guide;

namespace Simblossom.Domain.Tests.Guide;

/// <summary>P22.4: the checks on content/guide.json.</summary>
public class FieldGuideValidatorTests
{
    private static readonly GuideArticleDef Good = new("article.good", "basics", "A good page", null, "Water your [[crop.lettuce|lettuce]].");

    private static IReadOnlyList<string> Check(IReadOnlyList<GuideArticleDef> articles, IReadOnlyDictionary<string, GuideNoteDef>? notes = null) =>
        FieldGuideValidator.Validate(TestContent.Real with { GuideArticles = [.. TestContent.Real.GuideArticles, .. articles], GuideNotes = notes ?? TestContent.Real.GuideNotes });

    [Fact]
    public void TheRealGuide_HasNoProblems()
    {
        Assert.Empty(FieldGuideValidator.Validate(TestContent.Real));
    }

    [Fact]
    public void AGoodArticle_HasNoProblems()
    {
        Assert.Empty(Check([Good]));
    }

    [Fact]
    public void TwoArticles_WithOneId_AreAProblem()
    {
        Assert.Contains(Check([Good, Good]), p => p.Contains("used twice"));
    }

    [Fact]
    public void AnUnknownSection_IsAProblem()
    {
        Assert.Contains(Check([Good with { Section = "elsewhere" }]), p => p.Contains("unknown section"));
    }

    [Fact]
    public void ALinkToNoPage_IsAProblem()
    {
        Assert.Contains(Check([Good with { Text = "See [[nowhere]]." }]), p => p.Contains("nowhere"));
    }

    [Fact]
    public void TimedWords_AreAProblem()
    {
        Assert.Contains(Check([Good with { Text = "Hurry before the timer ends." }]), p => p.Contains("timed"));
    }

    [Fact]
    public void ANote_ForNoPage_IsAProblem()
    {
        Assert.Contains(Check([Good], new Dictionary<string, GuideNoteDef> { ["item.nothing"] = new(null, "Hello.") }), p => p.Contains("item.nothing"));
    }

    [Fact]
    public void AnArticleId_MustStartWithArticle()
    {
        Assert.Contains(Check([Good with { Id = "crop.lettuce" }]), p => p.Contains("article."));
    }
}
