using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Fishing;

namespace Simblossom.Domain.Tests.Content;

/// <summary>SB-8: fish.json is checked when the content loads, with a message that names the file and the species.</summary>
public class FishContentTests
{
    private static readonly GameContent Real = TestContent.Real;

    private static void AssertError(FishRules fish, string fragment)
    {
        var errors = ContentValidator.Validate(Real with { Fish = fish });
        Assert.True(errors.Any(e => e.StartsWith("fish.json:", StringComparison.Ordinal) && e.Contains(fragment, StringComparison.Ordinal)),
            $"Expected a fish.json error containing \"{fragment}\" but got:\n" + string.Join("\n", errors));
    }

    private static FishRules WithFirst(Func<FishDefinition, FishDefinition> change) =>
        Real.Fish with { Species = Real.Fish.Species.Select((s, i) => i == 0 ? change(s) : s).ToList() };

    [Fact]
    public void TheRealFile_IsValid() => Assert.DoesNotContain(ContentValidator.Validate(Real), e => e.StartsWith("fish.json:", StringComparison.Ordinal));

    [Fact]
    public void ThereAreFourteenSpecies_WithUniqueIds()
    {
        Assert.Equal(14, Real.Fish.Species.Count);
        Assert.Equal(14, Real.Fish.Species.Select(s => s.Id).Distinct().Count());
    }

    [Theory]
    [InlineData(Season.Spring)]
    [InlineData(Season.Summer)]
    [InlineData(Season.Autumn)]
    [InlineData(Season.Winter)]
    public void EverySeason_HasAtLeastThreeSpeciesInSeason(Season season) =>
        Assert.True(FishCatalog.InSeason(Real.Fish, season).Count >= 3);

    [Fact]
    public void ASpeciesWithNoSeasons_IsRefused() => AssertError(WithFirst(s => s with { Seasons = [] }), "seasons");

    [Fact]
    public void AnUnknownTier_IsRefused() => AssertError(WithFirst(s => s with { Tier = (FishTier)99 }), "unknown tier");

    [Fact]
    public void AMinimumLengthNotBelowTheMaximum_IsRefused() => AssertError(WithFirst(s => s with { MinCm = s.MaxCm }), "minCm");

    [Fact]
    public void AShapeNotInTheList_IsRefused() => AssertError(WithFirst(s => s with { Shape = "spiky" }), "shape 'spiky'");

    [Fact]
    public void TierWeightsThatDoNotAddUp_AreRefused() =>
        AssertError(Real.Fish with { TierWeights = Real.Fish.TierWeights.ToDictionary(p => p.Key, p => p.Key == FishTier.Common ? 590 : p.Value) }, "add up to 1000");

    [Fact]
    public void AShapeWithNoArt_IsRefused() =>
        AssertError(Real.Fish with { Shapes = Real.Fish.Shapes.Where(p => p.Key != "long").ToDictionary(p => p.Key, p => p.Value) }, "'long'");

    [Fact]
    public void ADuplicateId_IsRefused() =>
        AssertError(Real.Fish with { Species = Real.Fish.Species.Select((s, i) => i == 1 ? s with { Id = Real.Fish.Species[0].Id } : s).ToList() }, "used twice");

    [Fact]
    public void ARodThatShiftsCommon_IsRefused() =>
        AssertError(Real.Fish with { Rods = [Real.Fish.Rods[0] with { TierShifts = new Dictionary<FishTier, int> { [FishTier.Common] = 5 } }] }, "cannot name Common");

    [Fact]
    public void TheTableMatchesTheTicket()
    {
        var blossom = Real.Fish.Find("blossom")!;
        Assert.Equal(FishTier.Legendary, blossom.Tier);
        Assert.Equal((800, 1000), (blossom.StorePrice, blossom.MarketBase));
        var pike = Real.Fish.Find("pike")!;
        Assert.Equal(WeatherKind.Cloudy, pike.Weather);
        Assert.Equal([Season.Autumn, Season.Winter], pike.Seasons);
        Assert.Equal((45, 100), (pike.MinCm, pike.MaxCm));
    }

    private static FishRules WithMinigame(Func<MinigameRules, MinigameRules> change) => Real.Fish with { Minigame = change(Real.Fish.Minigame) };

    [Fact]
    public void AWaitRangeThatRunsBackwards_IsRefused() => AssertError(WithMinigame(m => m with { WaitMinMs = 9000 }), "waitMinMs");

    [Fact]
    public void AZoneThatFillsTheBar_IsRefused() => AssertError(WithMinigame(m => m with { ZoneHeightPerMille = 950 }), "zoneHeightPerMille");

    [Fact]
    public void ATierWithNoMarkerRules_IsRefused() =>
        AssertError(WithMinigame(m => m with { Markers = m.Markers.Where(p => p.Key != FishTier.Rare).ToDictionary(p => p.Key, p => p.Value) }), "markers has no entry for Rare");

    [Fact]
    public void TheMinigameNumbers_AreTheTicketsNumbers()
    {
        var m = Real.Fish.Minigame;
        Assert.Equal((600, 2000, 7000, 1500), (m.CastMs, m.WaitMinMs, m.WaitMaxMs, m.WaitFloorMs));
        Assert.Equal((1200, 2500), (m.BiteWindowClassicMs, m.BiteWindowRelaxedMs));
        Assert.Equal((35, 20, 2000), (m.FillPercentPerSecond, m.DrainPercentPerSecondClassic, m.SlipMs));
        Assert.Equal((150, 70), (m.ReducedZoneScalePercent, m.ReducedMarkerSpeedPercent));
        Assert.True(m.Markers[FishTier.Legendary].SpeedPerMillePerSecond > m.Markers[FishTier.Common].SpeedPerMillePerSecond);
    }
}
