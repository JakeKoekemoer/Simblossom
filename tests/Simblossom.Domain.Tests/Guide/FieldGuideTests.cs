using Simblossom.Domain.Content;
using Simblossom.Domain.Guide;

namespace Simblossom.Domain.Tests.Guide;

/// <summary>P22.4: the Field guide, built from the game's own content so it always matches the rules.</summary>
public class FieldGuideTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static readonly GuideBook Book = FieldGuide.Build(Content);

    private static string AllText(GuideEntry e) => Book.PlainText(e);

    [Fact]
    public void Sections_AreTheEightOfTheGuide_InOrder()
    {
        Assert.Equal(["howto", "crops", "items", "fish", "crafting", "buildings", "market", "basics"], Book.Sections.Select(s => s.Id));
        Assert.All(Book.Sections, s => Assert.StartsWith("ui/icons/", s.Icon));
    }

    [Fact]
    public void EveryCrop_ItemFishRecipeBuildingAndTip_HasAPage()
    {
        foreach (var crop in Content.Crops.Keys) Assert.NotNull(Book.Find("crop." + crop));
        foreach (var item in Content.Items.Values.Where(i => i.Kind != ItemKind.Produce)) Assert.NotNull(Book.Find("item." + item.Id));
        foreach (var fish in Content.Fish.Species) Assert.NotNull(Book.Find("fish." + fish.Id));
        foreach (var recipe in Content.Recipes.Keys) Assert.NotNull(Book.Find("recipe." + recipe));
        foreach (var building in Content.Buildings.Keys) Assert.NotNull(Book.Find("building." + building));
        foreach (var tip in Content.Tips) Assert.NotNull(Book.Find("tip." + tip.Id));
    }

    [Fact]
    public void EveryPage_IsInAKnownSection_AndHasAnIdTitleAndText()
    {
        var sections = Book.Sections.Select(s => s.Id).ToHashSet();
        Assert.Equal(Book.Entries.Count, Book.Entries.Select(e => e.Id).Distinct().Count());
        Assert.All(Book.Entries, e =>
        {
            Assert.Contains(e.Section, sections);
            Assert.False(string.IsNullOrWhiteSpace(e.Title));
            Assert.False(string.IsNullOrWhiteSpace(e.Body), e.Id);
        });
    }

    [Fact]
    public void Sunflower_SaysTheStoreMustBeRestocked_AndThatItCountsAsFlowers()
    {
        var sunflower = Book.Find("crop.sunflower")!;
        string text = AllText(sunflower);

        Assert.Contains("Restocked", text);
        Assert.Contains("Flowers", text);
        Assert.Contains("article.crowd", Book.LinksOf(sunflower));
        Assert.Equal("produce/sunflower", sunflower.Icon);
    }

    [Fact]
    public void Lettuce_IsSoldByTheFirstStore()
    {
        string text = AllText(Book.Find("crop.lettuce")!);

        Assert.Contains("General store", text);
        Assert.DoesNotContain("Restocked", text);
        Assert.Contains("Spring", text);
        Assert.Contains("Autumn", text);
    }

    [Fact]
    public void Wicker_ListsTheStoreAndTheBrambles()
    {
        string text = AllText(Book.Find("item.wicker")!);

        Assert.Contains("10 coins", text);
        Assert.Contains("Restocked", text);
        Assert.Contains("bramble", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("parcel", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EveryMaterialAndGatheredItem_SaysHowToGetIt()
    {
        foreach (var item in Content.Items.Values.Where(i => i.Kind is ItemKind.Material or ItemKind.Gathered or ItemKind.Crafted))
            Assert.Contains("How to get it", Book.Find("item." + item.Id)!.Body);
    }

    [Fact]
    public void Timber_IsUsedInRecipesAndBuildings()
    {
        var links = Book.LinksOf(Book.Find("item.timber")!);

        Assert.Contains("recipe.crates", links);
        Assert.Contains("building.store", links);
    }

    [Fact]
    public void ARecipe_NamesWhereItIsMade_AndLinksItsIngredients()
    {
        var bundle = Book.Find("recipe.flower_bundle")!;

        Assert.Contains("Kitchen", AllText(bundle));
        Assert.Contains("crop.sunflower", Book.LinksOf(bundle));
        Assert.Contains("item.flower_bundle", Book.LinksOf(bundle));
    }

    [Fact]
    public void AFish_HasItsSeasonsAndNote()
    {
        var pike = Content.Fish.Species.First(f => f.Id == "pike");
        string text = AllText(Book.Find("fish.pike")!);

        Assert.Contains("Winter", text);
        Assert.Contains(pike.Note, text);
    }

    [Fact]
    public void ABuilding_ListsItsLevels()
    {
        string text = AllText(Book.Find("building.store")!);

        Assert.Contains("Restocked", text);
        Assert.Contains("Produce annex", text);
        Assert.Contains("400 coins", text);
    }

    [Fact]
    public void EveryLink_InTheWholeGuide_GoesToAPage()
    {
        foreach (var entry in Book.Entries)
            foreach (string target in Book.LinksOf(entry))
                Assert.True(Book.Resolve(target) is not null, $"{entry.Id} links to '{target}', which is not a page.");
    }

    [Fact]
    public void Links_CanNameAPageByItsTitle()
    {
        Assert.Equal("item.wicker", Book.Resolve("wicker"));
        Assert.Equal("item.wicker", Book.Resolve("item.wicker"));
        Assert.Null(Book.Resolve("no such page"));
    }

    [Fact]
    public void TheStoreAndCrowdArticles_Exist_AndExplainTheRules()
    {
        Assert.Contains("season", AllText(Book.Find("article.store")!), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("only", AllText(Book.Find("article.crowd")!), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheWelcomePage_LeadsHowToPlay()
    {
        Assert.Equal("article.welcome", Book.Entries.First(e => e.Section == "howto").Id);
        Assert.Equal("tip." + Content.Tips[0].Id, Book.Entries.Where(e => e.Section == "howto").Skip(1).First().Id);
    }

    [Fact]
    public void TheGuide_IsTheSameEveryTime()
    {
        var again = FieldGuide.Build(Content);

        Assert.Equal(Book.Entries.Select(e => e.Id), again.Entries.Select(e => e.Id));
        Assert.Equal(Book.Entries.Select(e => e.Body), again.Entries.Select(e => e.Body));
    }

    [Fact]
    public void Search_PutsTitleMatchesFirst()
    {
        var hits = Book.Search("wicker");

        Assert.Equal("item.wicker", hits[0].EntryId);
        Assert.Contains(hits, h => h.EntryId == "recipe.basket2"); // needs wicker
    }

    [Fact]
    public void Search_IgnoresCaseAndAccents_AndNeedsEveryWord()
    {
        Assert.Contains(Book.Search("CAFE"), h => h.EntryId == "building.cafe");
        Assert.Contains(Book.Search("flower"), h => h.EntryId == "crop.sunflower");
        Assert.Contains(Book.Search("flower"), h => h.EntryId == "item.flower_bundle");
        Assert.DoesNotContain(Book.Search("flower pike"), h => h.EntryId == "crop.sunflower");
        Assert.Empty(Book.Search("zzzz"));
        Assert.Empty(Book.Search("   "));
    }

    [Fact]
    public void Search_Snippets_HaveNoLinkMarkup()
    {
        Assert.All(Book.Search("timber"), h => Assert.DoesNotContain("[[", h.Snippet));
    }
}
