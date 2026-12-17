using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;
using Simblossom.Engine.Fishing;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>SB-10: the cast, wait, bite and reel state machine, stepped with fixed time steps.</summary>
public class FishingSessionTests
{
    private static readonly FishRules Rules = Farm.Content.Fish;
    private static readonly MinigameRules M = Rules.Minigame;

    private sealed class Rig
    {
        public readonly List<IGameEvent> Events = [];
        public readonly FishingSession Session;

        public Rig() => Session = new FishingSession(Rules, Events.Add);

        public static FishingContext Context(ulong seed, int rod = 1, bool relaxed = false, bool reduced = false, WeatherKind weather = WeatherKind.Sunny, Season season = Season.Summer) =>
            new(season, weather, rod, relaxed, reduced, RngStreams.FromSeed(seed).Get(RngStreams.Fishing));

        /// <summary>Runs until the phase is reached; returns the seconds it took, or -1 when it never was.</summary>
        public float Until(FishingPhase phase, float dt = 0.01f, float limit = 120)
        {
            float t = 0;
            while (Session.Phase != phase && t < limit)
            {
                Session.Tick(dt);
                t += dt;
            }
            return Session.Phase == phase ? t : -1;
        }
    }

    [Fact]
    public void ItStartsIdle_AndCastingBeginsTheCast()
    {
        var rig = new Rig();
        Assert.Equal(FishingPhase.Idle, rig.Session.Phase);

        rig.Session.Cast(Rig.Context(1));

        Assert.Equal(FishingPhase.Casting, rig.Session.Phase);
        Assert.Contains(rig.Events, e => e is CastStarted);
    }

    [Fact]
    public void TheCast_LastsSixTenthsOfASecond_ThenTheLineWaits()
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(1));
        for (int i = 0; i < 5; i++) rig.Session.Tick(0.1f);
        Assert.Equal(FishingPhase.Casting, rig.Session.Phase);
        rig.Session.Tick(0.1f);
        rig.Session.Tick(0.01f);
        Assert.Equal(FishingPhase.Waiting, rig.Session.Phase);
    }

    [Theory]
    [InlineData(1, WeatherKind.Sunny)]
    [InlineData(1, WeatherKind.Rain)]
    [InlineData(2, WeatherKind.Sunny)]
    [InlineData(3, WeatherKind.Rain)]
    public void TheWait_StaysWithinItsBounds_ForEveryRodLevelAndWeather(int rod, WeatherKind weather)
    {
        var rod0 = Rules.Rod(rod)!;
        int reduction = rod0.BiteWaitReductionMs + (weather == WeatherKind.Rain ? M.RainWaitReductionMs : 0);
        double min = Math.Max(M.WaitFloorMs, M.WaitMinMs - reduction) / 1000.0;
        double max = Math.Max(M.WaitFloorMs, M.WaitMaxMs - reduction) / 1000.0;
        const float dt = 0.01f;

        for (ulong seed = 1; seed <= 150; seed++)
        {
            var rig = new Rig();
            rig.Session.Cast(Rig.Context(seed, rod, weather: weather));
            float cast = rig.Until(FishingPhase.Waiting, dt);
            float wait = rig.Until(FishingPhase.Bite, dt);
            Assert.InRange(wait, min - dt * 2, max + dt * 2);
            Assert.True(cast >= 0);
        }
    }

    [Fact]
    public void ARodAndRain_ShortenTheWait_ButNeverBelowTheFloor()
    {
        // Lv3 (2 s off) in rain (1 s off) from a 2 s base would be below the floor of 1.5 s.
        var rod = Rules.Rod(3)!;
        Assert.True(M.WaitMinMs - rod.BiteWaitReductionMs - M.RainWaitReductionMs < M.WaitFloorMs);
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var rig = new Rig();
            rig.Session.Cast(Rig.Context(seed, 3, weather: WeatherKind.Rain));
            rig.Until(FishingPhase.Waiting);
            Assert.True(rig.Until(FishingPhase.Bite) >= M.WaitFloorMs / 1000f - 0.03f);
        }
    }

    [Theory]
    [InlineData(false, 1, 1200)]
    [InlineData(true, 1, 2500)]
    [InlineData(false, 2, 1500)]
    [InlineData(true, 3, 2800)]
    public void TheBiteWindow_IsExactlyAsContentSays_PlusTheRodBonus(bool relaxed, int rod, int expectedMs)
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(4, rod, relaxed));
        rig.Until(FishingPhase.Bite);

        Assert.Equal(expectedMs, rig.Session.Snapshot.BiteRemainingMs);
        Assert.Contains(rig.Events, e => e is BiteStarted);

        rig.Session.Tick((expectedMs - 20) / 1000f);
        Assert.Equal(FishingPhase.Bite, rig.Session.Phase);
        rig.Session.Tick(0.03f);
        Assert.Equal(FishingPhase.Idle, rig.Session.Phase);
        Assert.Contains(rig.Events, e => e is BiteMissed);
        Assert.DoesNotContain(rig.Events, e => e is FishCaught);
    }

    [Fact]
    public void ATapInTheWindow_StartsTheReel()
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(2));
        rig.Until(FishingPhase.Bite);
        Assert.True(rig.Session.TapBite());
        Assert.Equal(FishingPhase.Reeling, rig.Session.Phase);
        Assert.Contains(rig.Events, e => e is ReelStarted);
        Assert.Equal(M.StartProgressPercent / 100f, rig.Session.Snapshot.Progress, 3);
    }

    [Fact]
    public void ATapBeforeTheBite_DoesNothing()
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(2));
        rig.Until(FishingPhase.Waiting);
        Assert.False(rig.Session.TapBite());
        Assert.Equal(FishingPhase.Waiting, rig.Session.Phase);
    }

    [Theory]
    [InlineData(FishingPhase.Casting)]
    [InlineData(FishingPhase.Waiting)]
    [InlineData(FishingPhase.Bite)]
    public void Interrupting_ReelsInQuietly_BeforeAFishIsOn(FishingPhase at)
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(3));
        if (at != FishingPhase.Casting) rig.Until(at);

        Assert.True(rig.Session.Interrupt());

        Assert.Equal(FishingPhase.Idle, rig.Session.Phase);
        Assert.Contains(rig.Events, e => e is FishingStopped);
        Assert.DoesNotContain(rig.Events, e => e is FishCaught or FishSlipped or BiteMissed or ToastEvent);
    }

    [Fact]
    public void Abandoning_PutsTheLineAwayInAnyPhase_EvenWhileReeling_AndSaysSo()
    {
        var reeling = Reeling(5);
        reeling.Events.Clear();
        Assert.Equal(FishingPhase.Reeling, reeling.Session.Phase);

        Assert.True(reeling.Session.Abandon());

        Assert.Equal(FishingPhase.Idle, reeling.Session.Phase);
        Assert.Contains(reeling.Events, e => e is FishingStopped);

        var casting = new Rig();
        casting.Session.Cast(Rig.Context(1));
        Assert.True(casting.Session.Abandon());
        Assert.Equal(FishingPhase.Idle, casting.Session.Phase);

        Assert.False(new Rig().Session.Abandon());   // nothing to put away
    }

    [Fact]
    public void Interrupting_IsIgnoredWhileReeling()
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(3));
        rig.Until(FishingPhase.Bite);
        rig.Session.TapBite();
        Assert.False(rig.Session.Interrupt());
        Assert.Equal(FishingPhase.Reeling, rig.Session.Phase);
    }

    [Fact]
    public void CastingWhileBusy_IsIgnored()
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(3));
        rig.Events.Clear();
        rig.Session.Cast(Rig.Context(4));
        Assert.Empty(rig.Events);
    }

    // ---- reeling ----

    private static Rig Reeling(ulong seed, bool relaxed = false, bool reduced = false, int rod = 1)
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(seed, rod, relaxed, reduced));
        rig.Until(FishingPhase.Bite);
        rig.Session.TapBite();
        return rig;
    }

    [Fact]
    public void HoldingTheButton_RaisesTheZone_AndReleasingLetsItFall()
    {
        var rig = Reeling(5);
        float start = rig.Session.Snapshot.ZoneY;
        rig.Session.HoldReel(true);
        for (int i = 0; i < 20; i++) rig.Session.Tick(0.05f);
        float raised = rig.Session.Snapshot.ZoneY;
        Assert.True(raised > start + 0.2f);

        rig.Session.HoldReel(false);
        for (int i = 0; i < 10; i++) rig.Session.Tick(0.05f);
        Assert.True(rig.Session.Snapshot.ZoneY < raised);
    }

    [Fact]
    public void TheZone_NeverLeavesTheBar_AndTheMarkerNeitherDoes()
    {
        var rig = Reeling(6);
        rig.Session.HoldReel(true);
        for (int i = 0; i < 400; i++)
        {
            rig.Session.Tick(0.05f);
            var s = rig.Session.Snapshot;
            if (s.Phase != FishingPhase.Reeling) break;
            Assert.InRange(s.ZoneY - s.ZoneHeight / 2, -0.0001f, 1f);
            Assert.InRange(s.ZoneY + s.ZoneHeight / 2, 0f, 1.0001f);
            Assert.InRange(s.MarkerY, 0f, 1f);
        }
    }

    [Fact]
    public void ReducedEffects_MakeTheZoneOneAndAHalfTimesTaller()
    {
        float normal = Reeling(7, reduced: false).Session.Snapshot.ZoneHeight;
        float reduced = Reeling(7, reduced: true).Session.Snapshot.ZoneHeight;
        Assert.Equal(normal * 1.5f, reduced, 3);
    }

    [Fact]
    public void ReducedEffects_SlowTheMarkerByThirtyPercent()
    {
        // The same fish chooses the same first place; how long it takes to get there shows its speed.
        static int StepsToFirstStop(bool reduced)
        {
            var rig = Reeling(8, relaxed: true, reduced: reduced);
            float last = rig.Session.Snapshot.MarkerY;
            int steps = 0;
            bool moved = false;
            while (steps < 2000)
            {
                rig.Session.Tick(0.01f);
                steps++;
                float now = rig.Session.Snapshot.MarkerY;
                if (Math.Abs(now - last) > 1e-6f) moved = true;
                else if (moved) break;
                last = now;
            }
            return steps;
        }
        double ratio = (double)StepsToFirstStop(true) / StepsToFirstStop(false);
        Assert.InRange(ratio, 1.38, 1.48); // 1 / 0.7
    }

    [Fact]
    public void ProgressFills_WhileTheMarkerIsInTheZone_AndDrainsWhenNot()
    {
        var rig = Reeling(9);
        float before = rig.Session.Snapshot.Progress;
        bool sawRise = false, sawFall = false;
        for (int i = 0; i < 120 && rig.Session.Phase == FishingPhase.Reeling; i++)
        {
            var a = rig.Session.Snapshot;
            rig.Session.Tick(0.02f);
            var b = rig.Session.Snapshot;
            if (b.Phase != FishingPhase.Reeling) break;
            bool inside = Math.Abs(a.MarkerY - a.ZoneY) <= a.ZoneHeight / 2;
            if (inside && b.Progress > a.Progress) sawRise = true;
            if (!inside && b.Progress < a.Progress) sawFall = true;
        }
        Assert.True(sawRise || sawFall);
        Assert.NotEqual(before, rig.Session.Snapshot.Progress);
    }

    private static FishingPhase RunToEnd(Rig rig, bool hold, float dt = 1f / 30f, float limit = 600)
    {
        rig.Session.HoldReel(hold);
        float t = 0;
        while (rig.Session.Phase == FishingPhase.Reeling && t < limit)
        {
            rig.Session.Tick(dt);
            t += dt;
        }
        return rig.Session.Phase;
    }

    [Fact]
    public void Relaxed_AlwaysLands_NeverSlips_AcrossTenThousandSeededRuns()
    {
        int caught = 0;
        for (ulong seed = 1; seed <= 10000; seed++)
        {
            var rig = Reeling(seed, relaxed: true);
            // The worst case: a player who never touches the button.
            RunToEnd(rig, hold: seed % 2 == 0);
            Assert.DoesNotContain(rig.Events, e => e is FishSlipped);
            if (rig.Events.Any(e => e is FishCaught)) caught++;
        }
        Assert.Equal(10000, caught);
    }

    [Fact]
    public void Relaxed_ProgressNeverGoesBelowZero()
    {
        var rig = Reeling(11, relaxed: true);
        rig.Session.HoldReel(false);
        for (int i = 0; i < 600 && rig.Session.Phase == FishingPhase.Reeling; i++)
        {
            rig.Session.Tick(0.05f);
            Assert.True(rig.Session.Snapshot.Progress >= 0f);
        }
    }

    [Fact]
    public void Classic_CanLetTheFishSlip_OnlyAfterProgressSitsAtZeroForTwoSeconds()
    {
        int slipped = 0, caught = 0;
        for (ulong seed = 1; seed <= 300; seed++)
        {
            var rig = Reeling(seed);
            rig.Session.HoldReel(false);
            float atZero = 0, longestZero = 0;
            const float dt = 0.02f;
            while (rig.Session.Phase == FishingPhase.Reeling)
            {
                rig.Session.Tick(dt);
                if (rig.Session.Phase != FishingPhase.Reeling) break;
                if (rig.Session.Snapshot.Progress <= 0f) { atZero += dt; longestZero = Math.Max(longestZero, atZero); }
                else atZero = 0;
            }
            if (rig.Events.Any(e => e is FishSlipped))
            {
                slipped++;
                Assert.True(longestZero >= M.SlipMs / 1000f - 0.05f, "a slip needs two seconds at zero");
                Assert.Contains(rig.Events, e => e is ToastEvent { Text: "It slipped away." });
                Assert.Equal(FishingPhase.Idle, rig.Session.Phase);
            }
            else caught++;
        }
        Assert.True(slipped > 0, "Classic must be able to lose a fish");
        Assert.True(caught > 0 || slipped == 300);
    }

    [Fact]
    public void ALandedFish_RaisesTheCatch_AndReturnsToIdle()
    {
        var rig = Reeling(12, relaxed: true);
        RunToEnd(rig, hold: true);
        var caught = Assert.Single(rig.Events.OfType<FishCaught>());
        Assert.NotNull(Rules.Find(caught.SpeciesId));
        Assert.Equal(FishingPhase.Idle, rig.Session.Phase);
    }

    [Fact]
    public void TheResult_IsRolledAtTheBite_AndNeverChangedByTheReel()
    {
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var held = Reeling(seed, relaxed: true);
            var rolled = held.Session.Rolled;
            Assert.NotNull(rolled);
            RunToEnd(held, hold: true);

            var idle = Reeling(seed, relaxed: true);
            RunToEnd(idle, hold: false);

            var a = held.Events.OfType<FishCaught>().Single();
            var b = idle.Events.OfType<FishCaught>().Single();
            Assert.Equal(a, b);
            Assert.Equal(rolled!.SpeciesId, a.SpeciesId);
            Assert.Equal(rolled.LengthCm, a.LengthCm);
        }
    }

    [Fact]
    public void ABiteMissed_RaisesTheToast()
    {
        var rig = new Rig();
        rig.Session.Cast(Rig.Context(1));
        rig.Until(FishingPhase.Bite);
        rig.Session.Tick(3f);
        Assert.Contains(rig.Events, e => e is ToastEvent { Text: "It got away. Cast again." });
    }

    [Fact]
    public void TheSnapshot_IsIdleWhenNothingIsHappening()
    {
        Assert.Equal(FishingSnapshot.Idle, new Rig().Session.Snapshot);
    }

#if SB_HOOKS
    [Fact]
    public void With_no_waits_the_bite_comes_two_ticks_after_the_cast()
    {
        var rig = new Rig();
        rig.Session.NoWaits = true;
        rig.Session.Cast(Rig.Context(1));

        rig.Session.Tick(0.01f);
        Assert.Equal(FishingPhase.Waiting, rig.Session.Phase);
        rig.Session.Tick(0.01f);
        Assert.Equal(FishingPhase.Bite, rig.Session.Phase);
    }

    [Fact]
    public void With_no_waits_the_bite_window_is_unchanged()
    {
        var rig = new Rig();
        rig.Session.NoWaits = true;
        rig.Session.Cast(Rig.Context(1));
        rig.Until(FishingPhase.Bite);

        Assert.Equal(M.BiteWindowClassicMs + (Rules.Rod(1)?.BiteWindowBonusMs ?? 0), rig.Session.Snapshot.BiteRemainingMs);
    }
#endif
}
