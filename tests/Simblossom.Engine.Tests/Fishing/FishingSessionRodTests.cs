using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;
using Simblossom.Engine.Fishing;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>SB-14: the rod's modifiers, read from content, reach the cast, the bite window and the fish.</summary>
public class FishingSessionRodTests
{
    private static readonly FishRules Rules = Farm.Content.Fish;

    private static (FishingSession Session, List<IGameEvent> Events) Cast(int rod, ulong seed = 5, WeatherKind weather = WeatherKind.Sunny)
    {
        var events = new List<IGameEvent>();
        var session = new FishingSession(Rules, events.Add);
        session.Cast(new FishingContext(Season.Summer, weather, rod, false, false, RngStreams.FromSeed(seed).Get(RngStreams.Fishing)));
        return (session, events);
    }

    private static int UntilBite(FishingSession s)
    {
        int ms = 0;
        while (s.Phase != FishingPhase.Bite && ms < 60000) { s.Tick(0.01f); ms += 10; }
        return ms;
    }

    [Fact]
    public void TheMendedRod_WaitsUpToASecondLess_ThanTheBattered_OnTheSameCast()
    {
        for (ulong seed = 1; seed <= 30; seed++)
        {
            int one = UntilBite(Cast(1, seed).Session), two = UntilBite(Cast(2, seed).Session);
            Assert.InRange(one - two, 500 - 30, 1000 + 30); // a second less, unless the 1.5 s floor takes some of it
        }
    }

    [Fact]
    public void TheBiteWindow_GrowsByTheRodsBonus()
    {
        int Window(int rod)
        {
            var (s, _) = Cast(rod);
            UntilBite(s);
            return s.Snapshot.BiteRemainingMs;
        }
        Assert.Equal(1200, Window(1));
        Assert.Equal(1500, Window(2));
        Assert.Equal(1500, Window(3));
    }

    [Fact]
    public void TheFineRod_FindsMoreRareAndVeryRareFish()
    {
        static (int Rare, int Total) Count(int rod)
        {
            var rng = RngStreams.FromSeed(77).Get(RngStreams.Fishing);
            int rare = 0;
            for (int i = 0; i < 20000; i++)
            {
                var tier = Rules.Find(FishRoller.Roll(Rules, Season.Summer, WeatherKind.Cloudy, rod, rng).SpeciesId)!.Tier;
                if (tier >= FishTier.Rare) rare++;
            }
            return (rare, 20000);
        }
        Assert.True(Count(3).Rare > Count(1).Rare);
        Assert.True(Count(2).Rare > Count(1).Rare);
    }
}
