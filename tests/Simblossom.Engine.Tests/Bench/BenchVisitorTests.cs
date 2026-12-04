using Simblossom.Contracts;
using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Bench;

/// <summary>SB-28: one roll four seconds in, one visitor at most a sit, gone when the farmer stands, recorded in the almanac when tapped.</summary>
public class BenchVisitorTests
{
    private static WalkingFarm Seated(ulong seed = 2026)
    {
        var w = new WalkingFarm(seed: seed);
        w.Farm.State.Player.Stamina.Current = 10;
        w.Farm.Do(new Sit());
        w.WalkUntilStopped();
        w.Farm.Events.Clear();
        return w;
    }

    private static void Sit(WalkingFarm w, float seconds)
    {
        for (float t = 0; t < seconds - 1e-4f; t += 0.25f) w.Session.Tick(TimeSpan.FromSeconds(0.25));
    }

    private static void SitAgain(WalkingFarm w)
    {
        w.Farm.Events.Clear();
        w.Farm.Do(new StandUp());
        w.Farm.Do(new Sit());
        w.Farm.Events.Clear();
    }

    [Fact]
    public void NoVisitorBeforeFourSeconds()
    {
        var w = Seated();
        Sit(w, 3.75f);
        Assert.Null(w.Session.Bench!.VisitorId);
        Assert.DoesNotContain(w.Farm.Events, e => e is VisitorArrived);
    }

    [Fact]
    public void AboutFortyPercentOfSitsBringAVisitor_NeverMoreThanOne()
    {
        var w = Seated();
        w.Farm.State.BuildingLevels["cottage"] = 3;
        int visitors = 0, most = 0;
        for (int i = 0; i < 10_000; i++)
        {
            Sit(w, 4.25f);
            int here = w.Farm.Events.OfType<VisitorArrived>().Count();
            visitors += here;
            most = Math.Max(most, here);
            SitAgain(w);
        }
        Assert.InRange(visitors, 3_700, 4_300);
        Assert.Equal(1, most);
    }

    [Fact]
    public void ThereIsNeverAVisitorOutOfSeason_OrACatBelowFarmhouseThree()
    {
        var w = Seated();
        w.Farm.State.Date = GameDate.Start.AddDays(84); // winter
        var seen = new HashSet<string>();
        for (int i = 0; i < 400; i++)
        {
            Sit(w, 4.25f);
            foreach (var a in w.Farm.Events.OfType<VisitorArrived>()) seen.Add(a.Id);
            SitAgain(w);
        }
        Assert.Equal(["robin"], seen);

        w.Farm.State.BuildingLevels["cottage"] = 3;
        for (int i = 0; i < 400; i++)
        {
            Sit(w, 4.25f);
            foreach (var a in w.Farm.Events.OfType<VisitorArrived>()) seen.Add(a.Id);
            SitAgain(w);
        }
        Assert.Equal(["cat", "robin"], seen.Order());
    }

    [Fact]
    public void TheVisitorLeavesWhenTheFarmerStands()
    {
        var w = Seated();
        Assert.True(w.Session.DebugVisitor("robin"));
        Assert.Equal("robin", w.Session.Bench!.VisitorId);
        Assert.False(w.Session.DebugVisitor("cat"), "one at a time");

        w.Farm.Do(new StandUp());
        Assert.Contains(w.Farm.Events, e => e is VisitorLeft { Id: "robin" });
        Assert.Null(w.Session.Bench);
    }

    [Fact]
    public void WalkingAwayAlsoSendsItOff()
    {
        var w = Seated();
        w.Session.DebugVisitor("robin");
        w.Farm.Do(new WalkTo(TargetId.ForPlot("A1")));
        Assert.Contains(w.Farm.Events, e => e is VisitorLeft);
    }

    [Fact]
    public void TappingItMakesItReact_AndRecordsItInTheAlmanacWithTheSeasonFirstSeen()
    {
        var w = Seated();
        w.Session.DebugVisitor("robin");
        Sit(w, 0.5f);
        Assert.Empty(w.Session.VisitorsMet);

        Assert.True(w.Farm.Do(new TapVisitor()).Ok);
        Assert.True(w.Farm.Last<VisitorReacted>().First);
        Assert.True(w.Session.Bench!.VisitorReacting);
        Assert.Equal(Season.Spring, w.Session.VisitorsMet["robin"]);

        // Winter: the same robin again; the almanac keeps the first season.
        w.Farm.State.Date = GameDate.Start.AddDays(84);
        w.Farm.Do(new TapVisitor());
        Assert.False(w.Farm.Last<VisitorReacted>().First);
        Assert.Equal(Season.Spring, w.Session.VisitorsMet["robin"]);

        Sit(w, 2f);
        Assert.False(w.Session.Bench!.VisitorReacting);
    }

    [Fact]
    public void ThereIsNothingToTap_WithoutAVisitor()
    {
        var w = Seated();
        Assert.False(w.Farm.Do(new TapVisitor()).Ok);
    }

    [Fact]
    public void AnUnknownVisitorCannotBeForced()
    {
        var w = Seated();
        Assert.False(w.Session.DebugVisitor("dragon"));
    }

    [Fact]
    public void TheAlmanacRoundTripsThroughItsNote()
    {
        var notes = new Dictionary<string, string>();
        Assert.True(VisitorAlmanac.Record(notes, "cat", Season.Winter));
        Assert.True(VisitorAlmanac.Record(notes, "robin", Season.Spring));
        Assert.False(VisitorAlmanac.Record(notes, "cat", Season.Spring));
        var read = VisitorAlmanac.Read(notes);
        Assert.Equal((Season.Winter, Season.Spring), (read["cat"], read["robin"]));
        Assert.Empty(VisitorAlmanac.Read(new Dictionary<string, string>()));
    }

    [Fact]
    public void SleepingEndsTheSit()
    {
        var w = Seated();
        w.Session.DebugVisitor("robin");
        w.Farm.Do(new Sleep());
        Assert.Null(w.Session.Bench);
        Assert.Contains(w.Farm.Events, e => e is VisitorLeft);
    }
}

public class VisitorMotionTests
{
    private static readonly BenchLayout Place = WalkingFarm.Layout.BenchPlace!;
    private static readonly Pt Cottage = WalkingFarm.Layout.Bench;

    private static VisitorPose Pose(string id, float age, bool reacting = false, bool reduced = false) =>
        VisitorMotion.Pose(id, Place, Cottage, Cottage, age, reacting, reduced);

    [Fact]
    public void TheRobinDropsToItsPerch_ThenStaysNearIt()
    {
        Assert.True(Pose("robin", 0f).Y < Place.Robin.Y - 40);
        var landed = Pose("robin", 1.0f);
        Assert.InRange(landed.Y, Place.Robin.Y - 5, Place.Robin.Y);
        Assert.Equal(Place.Robin.X, landed.X);
    }

    [Fact]
    public void TheButterflyStaysNearItsThreePointPath()
    {
        for (float age = 0; age < 40; age += 0.2f)
        {
            var p = Pose("butterfly", age);
            Assert.InRange(p.X, Place.Butterfly.Min(b => b.X) - 1, Place.Butterfly.Max(b => b.X) + 1);
            Assert.InRange(p.Y, Place.Butterfly.Min(b => b.Y) - 40, Place.Butterfly.Max(b => b.Y));
        }
    }

    [Fact]
    public void TheHedgehogGoesFromOneEndToTheOther_AndBack()
    {
        Assert.Equal(Place.HedgehogFrom.X, Pose("hedgehog", 0).X, 0.5f);
        float length = Math.Abs(Place.HedgehogTo.X - Place.HedgehogFrom.X);
        Assert.Equal(Place.HedgehogTo.X, Pose("hedgehog", length / 14f).X, 1f);
        Assert.Equal(Place.HedgehogFrom.X, Pose("hedgehog", 2 * length / 14f).X, 1f);
    }

    [Fact]
    public void TheHedgehogStopsAndCurlsWhenTapped()
    {
        var moving = Pose("hedgehog", 5f);
        var curled = Pose("hedgehog", 5f, reacting: true);
        Assert.NotEqual(moving.X, curled.X);
        Assert.Equal(1, curled.Frame);
    }

    [Fact]
    public void TheCatWalksUpAndSitsBesideTheFarmer()
    {
        Assert.True(Pose("cat", 0).X > Place.Cat.X + 80);
        var seated = Pose("cat", 5f);
        Assert.Equal((Place.Cat.X, Place.Cat.Y), (seated.X, seated.Y));
        Assert.Equal(1, Pose("cat", 5f, reacting: true).Frame);
    }

    [Fact]
    public void Reduced_NobodyMovesAlongAPath_TheyOnlyFadeIn()
    {
        foreach (string id in new[] { "robin", "butterfly", "hedgehog", "cat" })
        {
            var a = Pose(id, 1f, reduced: true);
            var b = Pose(id, 9f, reduced: true);
            Assert.Equal((a.X, a.Y), (b.X, b.Y));
            Assert.Equal(1f, b.Alpha);
            Assert.True(Pose(id, 0.1f, reduced: true).Alpha < 1f);
        }
    }

    [Fact]
    public void AnotherBench_UsesTheSameOffsetsFromItsOwnSeat()
    {
        var elsewhere = new Pt(Cottage.X + 100, Cottage.Y + 50);
        var home = VisitorMotion.Pose("robin", Place, Cottage, Cottage, 3f, false, true);
        var there = VisitorMotion.Pose("robin", Place, Cottage, elsewhere, 3f, false, true);
        Assert.Equal((home.X + 100, home.Y + 50), (there.X, there.Y));
    }
}

public class VisitorAlmanacSnapshotTests
{
    [Fact]
    public void TheAlmanac_ShowsFourSlots_OnlyMetOnesNamed()
    {
        var w = new WalkingFarm();
        var empty = w.Session.BuildVisitorAlmanac();
        Assert.Equal(4, empty.Total);
        Assert.Equal("0 of 4 visitors met", empty.Summary);
        Assert.All(empty.Slots, s => Assert.Equal(("?", false, "Not met yet"), (s.Name, s.Met, s.FirstSeen)));

        w.Farm.State.Notes[Simblossom.Domain.Bench.VisitorAlmanac.Note] = "hedgehog:Autumn";
        var one = w.Session.BuildVisitorAlmanac();
        var hedgehog = one.Slots.Single(s => s.Id == "hedgehog");
        Assert.Equal(("Hedgehog", true, "First met in Autumn"), (hedgehog.Name, hedgehog.Met, hedgehog.FirstSeen));
        Assert.Equal("1 of 4 visitors met", one.Summary);
    }
}
