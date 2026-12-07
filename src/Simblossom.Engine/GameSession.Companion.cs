using Simblossom.Engine.Companions;

namespace Simblossom.Engine;

/// <summary>P19 (OWN G29 to G33): on the practice farm the farmer is a child, and Grandpa walks beside them.</summary>
public sealed partial class GameSession
{
    private CompanionFollower? _companion;

    /// <summary>True on the practice farm: the farmer is drawn as a child. Nothing about it is saved.</summary>
    public bool FarmerIsChild => IsPractice;

    /// <summary>Where Grandpa is, or null away from the practice farm. Read every frame by the App; not part of the cached snapshot.</summary>
    public CompanionPose? Companion => IsPractice ? Follower().Pose : null;

    private CompanionFollower Follower() => _companion ??= CompanionFollower.Start(State.Player.X, State.Player.Y, _facingLeft, Content.Rules.Feel.CompanionSpeed);

    /// <summary>Moves Grandpa on with the same animation clock as the farmer. Returns true while he is walking, so the farm keeps drawing.</summary>
    private bool TickCompanion(float seconds)
    {
        if (!IsPractice) return false;
        var follower = Follower();
        if (seconds > 0) follower.Tick(seconds, State.Player.X, State.Player.Y, _facingLeft, State.Player.Sitting);
        return follower.Pose.Walking;
    }
}
