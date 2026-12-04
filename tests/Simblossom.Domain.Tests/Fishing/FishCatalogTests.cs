using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;

namespace Simblossom.Domain.Tests.Fishing;

/// <summary>SB-8: which fish are in season and how likely each is.</summary>
public class FishCatalogTests
{
    private static readonly FishRules Rules = TestContent.Real.Fish;

    private static long Of(IReadOnlyList<FishWeight> w, string id) => w.Single(x => x.Fish.Id == id).Weight;

    [Fact]
    public void Winter_LeavesTheSixFishTheTicketNames()
    {
        var ids = FishCatalog.InSeason(Rules, Season.Winter).Select(s => s.Id).Order().ToArray();
        Assert.Equal(["blossom", "gudgeon", "minnow", "perch", "pike", "stickleback"], ids);
    }

    [Fact]
    public void WhenEveryTierHasFish_TheWeightsAddUpToTheWhole()
    {
        var w = FishCatalog.WeightsFor(Rules, Season.Summer, WeatherKind.Cloudy, 1);
        Assert.InRange(w.Sum(x => x.Weight), 1000 * FishCatalog.Scale - 2000, 1000 * FishCatalog.Scale);
    }

    [Fact]
    public void ASpeciesWithItsWeather_CountsDouble()
    {
        var sunny = FishCatalog.WeightsFor(Rules, Season.Summer, WeatherKind.Sunny, 1);
        var cloudy = FishCatalog.WeightsFor(Rules, Season.Summer, WeatherKind.Cloudy, 1);
        // Rudd (Sunny boost) against roach (none), both Common in Summer.
        Assert.InRange(Of(sunny, "rudd") - Of(sunny, "roach") * 2, -2, 2);
        Assert.Equal(Of(cloudy, "roach"), Of(cloudy, "rudd"));
    }

    [Fact]
    public void ATierWithNothingInSeason_HandsItsWeightToTheTierBelow()
    {
        // Winter has no Very rare fish: its 18 per mille joins Rare (pike only), so pike takes 100 + 18.
        var w = FishCatalog.WeightsFor(Rules, Season.Winter, WeatherKind.Rain, 1);
        Assert.DoesNotContain(w, x => x.Fish.Id == "mirror");
        Assert.Equal(118 * FishCatalog.Scale, Of(w, "pike"));
    }

    [Fact]
    public void TheLegendary_IsTwoPerMilleAlways()
    {
        foreach (var season in Enum.GetValues<Season>())
            Assert.Equal(2 * FishCatalog.Scale, Of(FishCatalog.WeightsFor(Rules, season, WeatherKind.Rain, 1), "blossom"));
    }

    [Fact]
    public void TheMendedRod_MovesThirtyPerMilleFromCommonToRare()
    {
        var one = FishCatalog.TierWeightsFor(Rules, 1);
        var two = FishCatalog.TierWeightsFor(Rules, 2);
        Assert.Equal(100, one[FishTier.Rare]);
        Assert.Equal(130, two[FishTier.Rare]);
        Assert.Equal(570, two[FishTier.Common]);
    }

    [Fact]
    public void TheFineRod_RaisesVeryRareFromEighteenToThirty()
    {
        var three = FishCatalog.TierWeightsFor(Rules, 3);
        Assert.Equal(30, three[FishTier.VeryRare]);
        Assert.Equal(556, three[FishTier.Common]); // SB-13: the Fine rod also doubles the Legendary (2 to 4), taken from Common
        Assert.Equal(1000, three.Values.Sum());
        Assert.Equal(2, Rules.Rod(3)!.LegendaryMultiplier);
    }

    [Fact]
    public void RareStirring_IsTrueWhenARareOrBetterFishHasItsWeatherInSeason()
    {
        Assert.True(FishCatalog.RareStirring(Rules, Season.Autumn, WeatherKind.Cloudy)); // pike, trout
        Assert.False(FishCatalog.RareStirring(Rules, Season.Winter, WeatherKind.Rain));
    }
}
