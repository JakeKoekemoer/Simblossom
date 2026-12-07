using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>The real content/tips.json: every place a player first meets has a tip, and the file is valid.</summary>
public class TipContentTests
{
    private static IReadOnlyList<TipDef> Tips => TestContent.Real.Tips;

    /// <summary>Screens and panels the app can open (ScreenHost ids). A tip for anything else would never show.</summary>
    private static readonly string[] KnownPlaces =
    [
        "farm", "plotdetails", "satchel", "storage", "wardrobe", "endofday", "morning", "calendar", "map", "store", "resident",
        "counter", "marketstall", "upgrades", "workshop", "kitchen", "build", "stand", "greenhouse", "cafe", "journal", "deliver",
        "settings", "backup", "restore", "inn",
    ];

    [Fact]
    public void TheShippedFile_IsValid()
    {
        Assert.NotEmpty(Tips);
        Assert.Empty(TipValidator.Validate(Tips));
    }

    [Fact]
    public void EveryTip_IsForAPlaceTheAppCanOpen()
    {
        foreach (var tip in Tips) Assert.Contains(tip.Place, KnownPlaces);
    }

    [Fact]
    public void ANewFarm_StartsWithGettingAround_OnTheFarm()
    {
        var first = TipService.Next(Tips, new Dictionary<string, int>(), "farm");
        Assert.Equal("farm-basics", first?.Id);
    }

    [Theory]
    [InlineData("farm"), InlineData("plotdetails"), InlineData("satchel"), InlineData("endofday"), InlineData("morning")]
    [InlineData("map"), InlineData("store"), InlineData("counter"), InlineData("marketstall"), InlineData("journal")]
    [InlineData("deliver"), InlineData("upgrades"), InlineData("settings")]
    public void ThePlacesAPlayerNeedsExplained_EachHaveATip(string place)
    {
        Assert.Contains(Tips, t => t.Place == place);
    }

    [Fact]
    public void TipsStayShort_SoTheyReadInTenSeconds()
    {
        foreach (var tip in Tips)
        {
            Assert.InRange(tip.Text.Length, 20, 300);
            Assert.InRange(tip.Title.Length, 3, 40);
        }
    }

    [Fact]
    public void TheGuideGroupsAreTheFourTheScreenShows()
    {
        var groups = Tips.Select(t => t.Group).Distinct().ToList();
        Assert.Equal(["Getting started", "On the farm", "Around the village", "Neighbours and story"], groups.OrderBy(g => Array.IndexOf(TipService.Groups.ToArray(), g)).ToList());
        Assert.All(groups, g => Assert.Contains(g, TipService.Groups));
    }
}
