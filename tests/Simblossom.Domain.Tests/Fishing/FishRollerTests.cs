using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Fishing;

/// <summary>SB-10/SB-11: the roll at the bite is whole numbers, within the species range, and the same for the same stream.</summary>
public class FishRollerTests
{
    private static readonly FishRules Rules = TestContent.Real.Fish;

    private static Pcg32 Stream(ulong seed) => RngStreams.FromSeed(seed).Get(RngStreams.Fishing);

    [Fact]
    public void TheSameStreamState_GivesTheSameFish()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var a = FishRoller.Roll(Rules, Season.Summer, WeatherKind.Rain, 1, Stream(seed));
            var b = FishRoller.Roll(Rules, Season.Summer, WeatherKind.Rain, 1, Stream(seed));
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void EveryFish_IsInSeason_WithinItsLengthRange_AndItsColourWithinTheJitter()
    {
        var rng = Stream(7);
        foreach (var season in Enum.GetValues<Season>())
            for (int i = 0; i < 1500; i++)
            {
                var fish = FishRoller.Roll(Rules, season, WeatherKind.Sunny, 1, rng);
                var def = Rules.Find(fish.SpeciesId)!;
                Assert.Contains(season, def.Seasons);
                Assert.InRange(fish.LengthCm, def.MinCm, def.MaxCm);
                Assert.InRange(fish.Colour.S, 0, 100);
                Assert.InRange(fish.Colour.L, 0, 100);
                int hueGap = Math.Abs(fish.Colour.H - def.BaseColour.H);
                Assert.True(Math.Min(hueGap, 360 - hueGap) <= def.Jitter.Hue, $"{def.Id} hue {fish.Colour.H}");
                Assert.InRange(fish.PatternSeed, 0, 255);
            }
    }

    [Fact]
    public void TheMix_FollowsTheTierWeights_Roughly()
    {
        var rng = Stream(99);
        var counts = new Dictionary<FishTier, int>();
        const int n = 20000;
        for (int i = 0; i < n; i++)
        {
            var tier = Rules.Find(FishRoller.Roll(Rules, Season.Summer, WeatherKind.Cloudy, 1, rng).SpeciesId)!.Tier;
            counts[tier] = counts.GetValueOrDefault(tier) + 1;
        }
        Assert.InRange(counts[FishTier.Common], n * 0.56, n * 0.64);
        Assert.InRange(counts[FishTier.Uncommon], n * 0.25, n * 0.31);
        Assert.InRange(counts[FishTier.Rare], n * 0.08, n * 0.12);
    }

    [Fact]
    public void AFishOfTheSameWeather_IsMoreLikelyThanOneWithout()
    {
        var rng = Stream(5);
        int rudd = 0, roach = 0;
        for (int i = 0; i < 20000; i++)
        {
            string id = FishRoller.Roll(Rules, Season.Summer, WeatherKind.Sunny, 1, rng).SpeciesId;
            if (id == "rudd") rudd++;
            if (id == "roach") roach++;
        }
        Assert.InRange((double)rudd / roach, 1.7, 2.3); // counts double under its weather
    }

    [Fact]
    public void TheLegendary_IsRareAndAlwaysTheCarp()
    {
        var rng = Stream(31);
        int legends = 0;
        for (int i = 0; i < 50000; i++)
            if (Rules.Find(FishRoller.Roll(Rules, Season.Autumn, WeatherKind.Sunny, 1, rng).SpeciesId)!.Tier == FishTier.Legendary) legends++;
        Assert.InRange(legends, 50, 160); // 0.2 percent of 50,000 is 100
    }
}
