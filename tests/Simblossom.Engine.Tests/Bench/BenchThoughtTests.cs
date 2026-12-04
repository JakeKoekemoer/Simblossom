using Simblossom.Contracts;
using Simblossom.Domain.Bench;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-27: one thought a sit, after two seconds, for six; never one of the last five.</summary>
public class BenchThoughtTests
{
    private static WalkingFarm Seated(ulong seed = 2026)
    {
        var w = new WalkingFarm(seed: seed);
        w.Farm.State.Player.Stamina.Current = 10;
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds; t += 1 / 60f) w.Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
    }

    [Fact]
    public void NoThoughtBeforeTwoSeconds_ThenOne_ForSixSeconds()
    {
        var w = Seated();
        Sit(w, 1.8f);
        Assert.Null(w.Session.Bench!.ThoughtText);
        Assert.DoesNotContain(w.Farm.Events, e => e is ThoughtShown);

        Sit(w, 0.4f);
        Assert.NotNull(w.Session.Bench!.ThoughtText);
        Assert.Single(w.Farm.Events.OfType<ThoughtShown>());

        Sit(w, 5.5f);
        Assert.NotNull(w.Session.Bench!.ThoughtText);
        Sit(w, 1f);
        Assert.Null(w.Session.Bench!.ThoughtText);
    }

    [Fact]
    public void OnlyOneThoughtPerSit()
    {
        var w = Seated();
        Sit(w, 40f);
        // SB-29 adds the one-off "You feel properly rested." once the bar has been full for a while; the ordinary thought is still one.
        Assert.Single(w.Farm.Events.OfType<ThoughtShown>(), t => t.Id != "rested");
    }

    [Fact]
    public void ANewSitGivesANewThought_NeverOneOfTheLastFive()
    {
        var w = Seated();
        var shown = new List<string>();
        for (int i = 0; i < 25; i++)
        {
            Sit(w, 3f);
            shown.Add(w.Farm.Events.OfType<ThoughtShown>().Last().Id);
            w.Farm.Do(new StandUp());
            w.Farm.Do(new Sit());
            w.WalkUntilStopped();
        }
        for (int i = 5; i < shown.Count; i++)
            Assert.DoesNotContain(shown[i], shown.Skip(i - 5).Take(5));
    }

    [Fact]
    public void TheRecentIds_AreKeptInTheSave()
    {
        var w = Seated();
        Sit(w, 3f);
        string id = w.Farm.Events.OfType<ThoughtShown>().Single().Id;
        Assert.Equal(id, w.Farm.State.Notes[GameSession.RecentThoughtsNote]);
    }

    [Fact]
    public void SameSeed_SameFirstThought()
    {
        string First(ulong seed) { var w = Seated(seed); Sit(w, 3f); return w.Farm.Events.OfType<ThoughtShown>().Single().Id; }
        Assert.Equal(First(5), First(5));
    }

    [Fact]
    public void TheFactsAreWorkedOutFromTheGame()
    {
        var w = Seated();
        var facts = w.Session.ThoughtFactsNow();
        Assert.Equal(0, facts[ThoughtFacts.PondFished]);
        Assert.Equal(0, facts[ThoughtFacts.LegendaryCaught]);
        Assert.True(facts[ThoughtFacts.ClutterRemaining] > 0);
        Assert.Equal(0, facts[ThoughtFacts.CafeOpen]);

        w.Farm.State.Tools.RodLevel = 1;
        Assert.Equal(1, w.Session.ThoughtFactsNow()[ThoughtFacts.HasRod]);
    }

    [Fact]
    public void ANewFarm_NeverHearsAboutThingsItHasNotMet()
    {
        // Fresh farm, Prologue: no café, no hens, no golden carp, no finale.
        var w = Seated();
        var ids = new HashSet<string>();
        for (int i = 0; i < 60; i++)
        {
            Sit(w, 3f);
            ids.Add(w.Farm.Events.OfType<ThoughtShown>().Last().Id);
            w.Farm.Do(new StandUp());
            w.Farm.Do(new Sit());
            w.WalkUntilStopped();
        }
        Assert.DoesNotContain("nudge-cafe", ids);
        Assert.DoesNotContain("nudge-hen", ids);
        Assert.DoesNotContain("nudge-legend", ids);
        Assert.DoesNotContain(ids, id => id.StartsWith("finale") || id.StartsWith("ch4") || id.StartsWith("ch5"));
        Assert.DoesNotContain(ids, id => id.StartsWith("village"));
    }
}
