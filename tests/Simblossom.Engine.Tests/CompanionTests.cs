using System.Numerics;
using Simblossom.Domain.Tips;
using Simblossom.Engine;
using Simblossom.Engine.Companions;

namespace Simblossom.Engine.Tests;

/// <summary>P19 (OWN G29 to G33): Grandpa follows the child round the practice farm, sits beside them on the bench, and is only there on the practice farm.</summary>
public class CompanionTests
{
    private const float Dt = 1f / 30f;

    private static Vector2 At(CompanionPose p) => new(p.X, p.Y);

    /// <summary>Walks the farmer along straight legs at the walking pace, ticking the follower every frame; returns every pose Grandpa had.</summary>
    private static List<CompanionPose> Walk(CompanionFollower follower, ref Vector2 farmer, bool facingLeft, params Vector2[] legs)
    {
        var poses = new List<CompanionPose>();
        foreach (var leg in legs)
        {
            while (Vector2.Distance(farmer, leg) > 0.01f)
            {
                float step = Math.Min(Farm.Content.Rules.Feel.WalkSpeed * Dt, Vector2.Distance(farmer, leg));
                farmer += Vector2.Normalize(leg - farmer) * step;
                follower.Tick(Dt, farmer.X, farmer.Y, facingLeft, farmerSitting: false);
                poses.Add(follower.Pose);
            }
        }
        return poses;
    }

    private static void Idle(CompanionFollower follower, Vector2 farmer, bool facingLeft, bool sitting, float seconds)
    {
        for (float t = 0; t < seconds; t += Dt) follower.Tick(Dt, farmer.X, farmer.Y, facingLeft, sitting);
    }

    [Fact]
    public void Grandpa_StartsBesideTheFarmer_OnTheSideTheyAreNotFacing_AndStandsStill()
    {
        var farmer = new Vector2(400, 300);
        var follower = CompanionFollower.Start(farmer.X, farmer.Y, facingLeft: true, speed: Farm.Content.Rules.Feel.CompanionSpeed);

        Assert.Equal(farmer.X + CompanionFollower.Lag, follower.Pose.X, 3);
        Assert.Equal(farmer.Y, follower.Pose.Y, 3);
        var before = follower.Pose;

        Idle(follower, farmer, facingLeft: true, sitting: false, seconds: 5);

        Assert.Equal(before.X, follower.Pose.X, 3);
        Assert.Equal(before.Y, follower.Pose.Y, 3);
        Assert.False(follower.Pose.Walking);
        Assert.False(follower.Pose.Sitting);
    }

    [Fact]
    public void Grandpa_FacesTheFarmer_WhenHeIsStanding()
    {
        var farmer = new Vector2(400, 300);
        var onTheRight = CompanionFollower.Start(farmer.X, farmer.Y, facingLeft: true, speed: Farm.Content.Rules.Feel.CompanionSpeed);
        var onTheLeft = CompanionFollower.Start(farmer.X, farmer.Y, facingLeft: false, speed: Farm.Content.Rules.Feel.CompanionSpeed);

        Idle(onTheRight, farmer, true, false, 1);
        Idle(onTheLeft, farmer, false, false, 1);

        Assert.True(onTheRight.Pose.FacingLeft);   // he is to the right of the farmer, so he looks left at them
        Assert.False(onTheLeft.Pose.FacingLeft);
    }

    [Fact]
    public void Grandpa_FollowsAcrossTheFarm_AndEndsCloseBehind_NotWalkingOnceTheFarmerStops()
    {
        var farmer = new Vector2(100, 300);
        var follower = CompanionFollower.Start(farmer.X, farmer.Y, facingLeft: false, speed: Farm.Content.Rules.Feel.CompanionSpeed);

        var poses = Walk(follower, ref farmer, facingLeft: false, new Vector2(700, 300));
        Assert.Contains(poses, p => p.Walking);

        Idle(follower, farmer, false, false, 4);

        Assert.True(Vector2.Distance(At(follower.Pose), farmer) <= CompanionFollower.Lag + 1f);
        Assert.True(At(follower.Pose).X < farmer.X);   // behind them, on the way they came
        Assert.False(follower.Pose.Walking);
    }

    [Fact]
    public void Grandpa_WalksTheFarmersTrail_SoHeNeverCutsAcrossACorner()
    {
        // The farmer goes up round something that is in the way (a fence at x = 400 from y = 0 to y = 280), then back down. A straight chase would cut the corner.
        var farmer = new Vector2(300, 200);
        var follower = CompanionFollower.Start(farmer.X, farmer.Y, facingLeft: false, speed: Farm.Content.Rules.Feel.CompanionSpeed);
        Vector2[] legs = [new(300, 320), new(520, 320), new(520, 200)];

        var poses = Walk(follower, ref farmer, false, legs);
        Idle(follower, farmer, false, false, 4);

        var polyline = new[] { new Vector2(300 - CompanionFollower.Lag, 200), new Vector2(300, 200), legs[0], legs[1], legs[2] };
        foreach (var pose in poses) Assert.True(DistanceToPath(At(pose), polyline) < 3f, $"Grandpa left the trail at {pose.X:0},{pose.Y:0}");
        Assert.True(DistanceToPath(At(follower.Pose), polyline) < 3f);
    }

    private static float DistanceToPath(Vector2 p, Vector2[] path)
    {
        float best = float.MaxValue;
        for (int i = 1; i < path.Length; i++)
        {
            var a = path[i - 1];
            var ab = path[i] - a;
            float t = ab.LengthSquared() == 0 ? 0 : Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
            best = Math.Min(best, Vector2.Distance(p, a + ab * t));
        }
        return best;
    }

    [Fact]
    public void Grandpa_SitsBesideTheFarmerOnTheBench_AndGetsUpWhenTheyDo()
    {
        var farmer = new Vector2(500, 250);
        var follower = CompanionFollower.Start(farmer.X, farmer.Y, facingLeft: false, speed: Farm.Content.Rules.Feel.CompanionSpeed);
        Walk(follower, ref farmer, false, new Vector2(560, 250));

        Idle(follower, farmer, facingLeft: false, sitting: true, seconds: 5);

        Assert.True(follower.Pose.Sitting);
        Assert.Equal(farmer.X - CompanionFollower.SeatOffset, follower.Pose.X, 1);
        Assert.Equal(farmer.Y, follower.Pose.Y, 1);

        follower.Tick(Dt, farmer.X, farmer.Y, false, farmerSitting: false);

        Assert.False(follower.Pose.Sitting);
    }

    [Fact]
    public void Grandpa_IsDeterministic_TheSameWalkGivesTheSamePoses()
    {
        List<CompanionPose> Run()
        {
            var farmer = new Vector2(100, 100);
            var f = CompanionFollower.Start(farmer.X, farmer.Y, false, speed: Farm.Content.Rules.Feel.CompanionSpeed);
            return Walk(f, ref farmer, false, new Vector2(500, 100), new Vector2(500, 400), new Vector2(120, 380));
        }

        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void Grandpa_CatchesUpAfterTheFarmerIsPlacedSomewhereElse()
    {
        var farmer = new Vector2(100, 100);
        var follower = CompanionFollower.Start(farmer.X, farmer.Y, false, speed: Farm.Content.Rules.Feel.CompanionSpeed);

        farmer = new Vector2(1200, 600);
        follower.Reset(farmer.X, farmer.Y, facingLeft: true);

        Assert.True(Vector2.Distance(At(follower.Pose), farmer) <= CompanionFollower.Lag + 0.01f);
    }

    // ---- on the session ----

    private static Farm Practice() => new(PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player));

    [Fact]
    public void OnlyThePracticeFarm_HasAChildAndAGrandpa()
    {
        var real = new Farm();
        var practice = Practice();

        Assert.False(real.Session.FarmerIsChild);
        Assert.Null(real.Session.Companion);
        Assert.True(practice.Session.FarmerIsChild);
        Assert.NotNull(practice.Session.Companion);
    }

    [Fact]
    public void OnThePracticeFarm_GrandpaStartsNextToTheFarmer_AndTicksKeepHimThere()
    {
        var practice = Practice();
        var farmer = practice.Session.Farmer;

        var start = practice.Session.Companion!.Value;
        for (int i = 0; i < 90; i++) practice.Session.Tick(TimeSpan.FromSeconds(Dt));

        Assert.True(Vector2.Distance(new Vector2(start.X, start.Y), new Vector2(farmer.X, farmer.Y)) <= CompanionFollower.Lag + 0.01f);
        Assert.Equal(start, practice.Session.Companion!.Value);
    }
}
