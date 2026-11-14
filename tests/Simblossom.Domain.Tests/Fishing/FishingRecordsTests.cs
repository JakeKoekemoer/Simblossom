using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Fishing;

/// <summary>SB-13: the Legendary's odds and pity, the once-a-season rule and the almanac's records.</summary>
public class FishingRecordsTests
{
    private static readonly FishRules Rules = TestContent.Real.Fish;
    private static FishDefinition Def(string id) => Rules.Find(id)!;
    private static FishInstance Fish(string id, int cm) => new(id, cm, new FishColour(10, 20, 30), 1, 0);

    // ---- odds ----

    [Theory]
    [InlineData(1, 0, 2)]
    [InlineData(1, 399, 2)]
    [InlineData(1, 400, 3)]   // 0.1 percent more from 400
    [InlineData(1, 449, 3)]
    [InlineData(1, 450, 4)]   // and 0.1 per further 50
    [InlineData(1, 500, 5)]
    [InlineData(2, 0, 2)]
    [InlineData(3, 0, 4)]     // the Fine rod doubles it
    [InlineData(3, 400, 5)]
    public void TheLegendaryOdds_FollowTheRodAndThePityCurve(int rod, int since, int perMille) =>
        Assert.Equal(perMille, LegendaryOdds.PerMille(Rules, rod, since));

    [Fact]
    public void ThePityCurve_NeverFalls()
    {
        int last = 0;
        for (int c = 0; c < 2000; c += 7)
        {
            int odds = LegendaryOdds.PerMille(Rules, 1, c);
            Assert.True(odds >= last);
            last = odds;
        }
    }

    [Fact]
    public void ThePityOdds_ShowUpInTheWeights_TakenFromCommon()
    {
        var plain = FishCatalog.TierWeightsFor(Rules, 1, new FishLuck(0, false));
        var pity = FishCatalog.TierWeightsFor(Rules, 1, new FishLuck(500, false));
        Assert.Equal(2, plain[FishTier.Legendary]);
        Assert.Equal(5, pity[FishTier.Legendary]);
        Assert.Equal(plain[FishTier.Common] - 3, pity[FishTier.Common]);
        Assert.Equal(1000, pity.Values.Sum());
    }

    [Fact]
    public void ATakenSeason_RemovesTheLegendaryFromTheRoll_Entirely()
    {
        var weights = FishCatalog.WeightsFor(Rules, Season.Summer, WeatherKind.Sunny, 3, new FishLuck(900, true));
        Assert.Equal(0, weights.Single(w => w.Fish.Id == "blossom").Weight);
        var rng = RngStreams.FromSeed(1).Get(RngStreams.Fishing);
        for (int i = 0; i < 30000; i++)
            Assert.NotEqual("blossom", FishRoller.Roll(Rules, Season.Summer, WeatherKind.Sunny, 3, rng, new FishLuck(900, true)).SpeciesId);
    }

    [Fact]
    public void WithAMillionCatchesOfPity_TheLegendaryIsCommonButStillNotCertain()
    {
        var rng = RngStreams.FromSeed(2).Get(RngStreams.Fishing);
        int legends = 0;
        for (int i = 0; i < 2000; i++)
            if (FishRoller.Roll(Rules, Season.Autumn, WeatherKind.Sunny, 1, rng, new FishLuck(600, false)).SpeciesId == "blossom") legends++;
        Assert.InRange(legends, 2, 40); // 6 per mille of 2000 is about 12
    }

    // ---- records ----

    [Fact]
    public void Landing_CountsForThePity_AndASightingEvenIfReleased()
    {
        var r = new FishingRecords();
        r.Landed(Def("minnow"), GameDate.Start);
        r.Landed(Def("roach"), GameDate.Start);
        Assert.Equal(2, r.CatchesSinceLegendary);
        Assert.True(r.Find("minnow")!.Seen);
        Assert.Equal(0, r.Find("minnow")!.TimesCaught);
    }

    [Fact]
    public void ALegendaryLanding_ResetsThePity_TakesTheSeason_AndQueuesTheNews()
    {
        var r = new FishingRecords { CatchesSinceLegendary = 123 };
        var today = new GameDate(1, Season.Summer, 5);
        r.Landed(Def("blossom"), today);

        Assert.Equal(0, r.CatchesSinceLegendary);
        Assert.True(r.LegendaryResting(today));
        Assert.True(r.NewsPending);
        Assert.True(r.Luck(today).LegendaryTaken);
    }

    [Fact]
    public void TheLegendary_IsAllowedAgain_WhenTheSeasonChanges()
    {
        var r = new FishingRecords();
        r.Landed(Def("blossom"), new GameDate(1, Season.Summer, 28));
        Assert.False(r.LegendaryResting(new GameDate(1, Season.Autumn, 1)));
        Assert.True(r.LegendaryResting(new GameDate(1, Season.Summer, 3)));
        Assert.False(r.LegendaryResting(new GameDate(2, Season.Summer, 3))); // the same season a year later is a new one
    }

    [Fact]
    public void TheAlmanac_RecordsTheBestLengthAndTheCount_OfKeptFish()
    {
        var r = new FishingRecords();
        Assert.False(r.Kept(Fish("perch", 20), Rules));
        Assert.True(r.Kept(Fish("perch", 31), Rules));    // beat the record
        Assert.False(r.Kept(Fish("perch", 25), Rules));
        var perch = r.Find("perch")!;
        Assert.Equal((3, 31), (perch.TimesCaught, perch.BestLengthCm));
        Assert.True(r.WouldBeRecord("perch", 32));
        Assert.False(r.WouldBeRecord("perch", 31));
        Assert.False(r.WouldBeRecord("roach", 99)); // the first of a species is not "the biggest yet"
    }

    [Fact]
    public void TheBestColour_FollowsTheLongestFish()
    {
        var r = new FishingRecords();
        r.Kept(new FishInstance("perch", 20, new FishColour(1, 2, 3), 0, 0), Rules);
        r.Kept(new FishInstance("perch", 30, new FishColour(4, 5, 6), 0, 0), Rules);
        r.Kept(new FishInstance("perch", 25, new FishColour(7, 8, 9), 0, 0), Rules);
        Assert.Equal(new FishColour(4, 5, 6), r.Find("perch")!.BestColour);
    }

    [Fact]
    public void KeepingAllFourteen_WinsThePrintOnce()
    {
        var r = new FishingRecords();
        foreach (var s in Rules.Species.Take(13)) r.Kept(Fish(s.Id, s.MinCm), Rules);
        Assert.False(r.PrintPending);
        r.Kept(Fish(Rules.Species[13].Id, 55), Rules);
        Assert.True(r.PrintPending);
        Assert.Equal(14, r.CaughtSpecies(Rules));

        r.PrintPending = false;
        r.PrintGiven = true;
        r.Kept(Fish("minnow", 6), Rules);
        Assert.False(r.PrintPending); // never twice
    }

    // ---- words ----

    [Fact]
    public void TheCatchWords_AreThoseOfTheTicket()
    {
        var w = Rules.Words;
        Assert.Equal("31 cm — a good size", Simblossom.Contracts.CatchPresenter.LengthWords(31, 15, 35, false, w.TiddlerBelowPercent, w.GoodSizeFromPercent));
        Assert.Equal("4 cm — a tiddler", Simblossom.Contracts.CatchPresenter.LengthWords(4, 4, 8, false, w.TiddlerBelowPercent, w.GoodSizeFromPercent));
        Assert.Equal("62 cm — the biggest yet!", Simblossom.Contracts.CatchPresenter.LengthWords(62, 50, 70, true, w.TiddlerBelowPercent, w.GoodSizeFromPercent));
        Assert.Equal("About 19 coins at the store", Simblossom.Contracts.CatchPresenter.PriceWords(19));
        Assert.Equal("Autumn and Winter · Likes rain", Simblossom.Contracts.CatchPresenter.Hint(["Autumn", "Winter"], "Rain"));
        Assert.Equal("Any season", Simblossom.Contracts.CatchPresenter.Hint(["Spring", "Summer", "Autumn", "Winter"], null));
    }
}
