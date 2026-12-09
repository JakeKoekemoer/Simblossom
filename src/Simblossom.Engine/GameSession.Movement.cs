using Simblossom.Domain.Story;
using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Domain.Player;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine;

/// <summary>Where the farmer is and what they are doing right now. Read every frame; not part of the cached snapshot.</summary>
public readonly record struct FarmerPose(float X, float Y, bool FacingLeft, bool Walking, bool Sitting, bool HoldingRod = false);

public sealed partial class GameSession
{
    private List<Vector2>? _path;
    private int _pathIndex;
    private TargetId _walkTarget;
    private ICommand? _onArrival;
    private bool _facingLeft;
    private bool _holdingRod;
    private BenchSession? _bench;

    /// <summary>The bench scene while the farmer sits (SB-25), or null. Read every frame by the App; not part of the cached snapshot.</summary>
    public BenchView? Bench => _bench?.View;

    /// <summary>The farm as a place to walk. Null in rule tests that need no walking: commands then act at once.</summary>
    public FarmWorld? World { get; private set; }

    public bool IsWalking => _path is not null;

    public FarmerPose Farmer => new(State.Player.X, State.Player.Y, _facingLeft, IsWalking, State.Player.Sitting, _holdingRod);

    /// <summary>The rest of the current path, for the debug nav overlay.</summary>
    public IReadOnlyList<Vector2> CurrentPath => _path is null ? [] : _path.Skip(Math.Max(0, _pathIndex - 1)).ToList();

    public void AttachWorld(FarmLayout layout)
    {
        World = new FarmWorld(layout, State);
        _charm = null; // the debris on the meadow now counts
        _charmLabelIndex = -1;
    }

    private List<WorldTarget>? _targets;
    private long _targetsVersion = -1;

    /// <summary>Tappable targets added by later systems (debris, sparkles, built objects).</summary>
    public Func<IEnumerable<WorldTarget>>? ExtraTargets { get; set; }

    /// <summary>What can be tapped on the farm right now, in draw order. Rebuilt when the state changes.</summary>
    public IReadOnlyList<WorldTarget> Targets
    {
        get
        {
            if (World is null) return [];
            if (_targets is null || _targetsVersion != _version)
            {
                _targets = TargetBuilder.Build(World.Layout, State, ExtraTargets?.Invoke());
                _targetsVersion = _version;
            }
            return _targets;
        }
    }

    /// <summary>The top-most target under a world point, or null for open ground.</summary>
    public WorldTarget? TargetAt(float worldX, float worldY) => HitTest.Pick(Targets, worldX, worldY);

    private Vector2 Position => new(State.Player.X, State.Player.Y);

    /// <summary>
    /// The plot whose tile the farmer is standing on, or null on open ground (SB-4: the player does not have to pick a tile; the one
    /// under the farmer is the one the game works on). A tile is the diamond of the field's grid round the plot's centre, so the paths
    /// between the soil squares belong to the nearer one; where two meet, the nearer centre wins. Only the farmer's feet count: the
    /// answer is meant to be read when they stop.
    /// </summary>
    public string? PlotUnderFarmer()
    {
        string? best = null;
        float bestScore = float.MaxValue;
        foreach (var target in Targets)
        {
            if (target.Id.Kind != TargetId.Plot) continue;
            float cx = target.Bounds.X + target.Bounds.W / 2, cy = target.Bounds.Y + target.Bounds.H / 2;
            float score = MathF.Abs(State.Player.X - cx) / FarmLayout.GridStepX + MathF.Abs(State.Player.Y - cy) / FarmLayout.GridStepY;
            if (score <= 1f && score < bestScore)
            {
                bestScore = score;
                best = target.Id.Key;
            }
        }
        return best;
    }

    /// <summary>Is the farmer standing where this target is used from?</summary>
    public bool IsNear(TargetId target)
    {
        if (World is null) return true;
        if (World.ReachCentre(target, State) is { } centre && Vector2.Distance(centre, Position) <= FarmWorld.ClutterReach) return true;   // 31.5
        var stand = World.StandPoint(target, State);
        return stand is not null && Vector2.Distance(stand.Value, Position) <= FarmWorld.ArriveDistance;
    }

    /// <summary>
    /// When the farmer is not at the target yet, starts the walk and remembers the command for arrival.
    /// Returns false when the command should simply run now.
    /// </summary>
    private bool TryWalkFirst(TargetId target, ICommand then, out CommandResult result)
    {
        result = default;
        // SB-35: a command that is running because the farmer just arrived never walks again. Standing as close as the farm allows is
        // enough; walking again from a spot that is already as close as it gets arrived at once, ran the command again, and so on until
        // the stack overflowed (the reported StackOverflowException when clearing debris).
        if (World is null || _arriving || IsNear(target)) return false;
        result = StartWalk(target, then);
        return true;
    }

    private CommandResult StartWalk(TargetId target, ICommand? then)
    {
        if (World is null) return CommandResult.Refused("There is nowhere to walk yet.");

        var stand = World.StandPoint(target, State);
        if (stand is null) return CommandResult.Refused("That isn't on the farm.");
        return StartWalkTo(stand.Value, target, then);
    }

    private CommandResult StartWalkTo(Vector2 destination, TargetId target, ICommand? then)
    {
        if (State.Player.Sitting) StandNow();
        // A tap on the world while the line is out reels it in quietly; once a fish is on, the reel comes first.
        if (_fishing is { Phase: Contracts.FishingPhase.Reeling }) return CommandResult.Refused("Finish reeling in first.");
        _fishing?.Interrupt();
        _holdingRod = false;

        // Tapping during a walk re-targets from where the farmer is now.
        var path = World!.FindPath(Position, destination);
        if (path is null) return CommandResult.Refused("There's no way to get there.");

        _path = path;
        _pathIndex = 1;
        _walkTarget = target;
        _onArrival = then;
        Raise(new WalkStarted(target));
        if (path.Count < 2 || Pathfinder.Length(path) < 0.5f)
        {
            // Nowhere to walk: the farmer is already at the end of the path (or stands in a spot that has since been blocked, so the
            // path starts at the nearest free cell). Stand on that end point rather than arriving somewhere else.
            State.Player.X = path[^1].X;
            State.Player.Y = path[^1].Y;
            Arrive();
        }
        return CommandResult.Done;
    }

    private CommandResult DoWalkTo(TargetId target) => StartWalk(target, null);

    private CommandResult DoWalkToPoint(float x, float y)
    {
        if (World is null) return CommandResult.Refused("There is nowhere to walk yet.");
        x = Math.Clamp(x, 0, World.Layout.Width - 1);
        y = Math.Clamp(y, 0, World.Layout.Height - 1);
        return StartWalkTo(new Vector2(x, y), new TargetId(TargetId.Ground), null);
    }

    /// <summary>The market square bench on the village map: no walking, no camera, only the overlay (SB-30).</summary>
    public const string VillageBench = "village";

    private CommandResult DoSit(string spot)
    {
        if (spot == VillageBench)
        {
            if (State.Player.Sitting) return CommandResult.Refused("You're already sitting.");
            BeginSit(NewBenchSession(VillageBench, "village", default));
            return CommandResult.Done;
        }

        // A Garden bench is a decoration standing on a decor spot; the cottage bench is the one with no spot.
        DecorSpot? garden = null;
        if (spot.Length > 0)
        {
            garden = PresentDecorSpot(spot);
            if (garden is null || State.PlacedDecor.GetValueOrDefault(spot) != "garden_bench") return CommandResult.Refused("There is no bench there.");
        }

        var bench = new TargetId(TargetId.Bench, spot);
        if (TryWalkFirst(bench, new Sit(spot), out var walking)) return walking;
        if (State.Player.Sitting) return CommandResult.Refused("You're already sitting.");

        var anchor = garden is null ? World?.Layout.Bench ?? default : new Pt(garden.X, garden.Y);
        BeginSit(NewBenchSession(garden is null ? "cottage" : "garden:" + spot, "farm", anchor));
        _facingLeft = World?.Layout.BenchPlace?.FacingLeft ?? false;
        return CommandResult.Done;
    }

    private void BeginSit(BenchSession scene)
    {
        State.Player.Sitting = true;
        State.Player.Stamina.RefillRemainderMs = 0;
        _bench = scene;
        Raise(new SatDown());
    }

    private CommandResult DoStandUp()
    {
        if (!State.Player.Sitting) return CommandResult.Refused("You're not sitting.");
        StandNow();
        return CommandResult.Done;
    }

    /// <summary>
    /// P20 (owner play-test): leaving the farm for the village map puts the farmer at the road edge, the spawn point where the bus left them. Whatever they
    /// were doing is put away first: a walk (it would carry on to its target), the bench, the fishing line. It is not an arrival, so nothing the farmer
    /// reaches is counted. With no farm world to walk in (a rule test) there is nowhere to go and nothing happens.
    /// </summary>
    private CommandResult DoLeaveFarm()
    {
        if (World is null) return CommandResult.Done;
        _fishing?.Abandon();
        _holdingRod = false;
        _path = null;
        _onArrival = null;
        if (State.Player.Sitting) StandNow();
        var spawn = World.Layout.Spawn;
        PlaceFarmer(spawn.X, spawn.Y);   // also puts Grandpa beside the child again on the practice farm
        return CommandResult.Done;
    }

    private void StandNow()
    {
        State.Player.Sitting = false;
        _bench?.End();
        _bench = null;
        Raise(new StoodUp());
    }

    /// <summary>
    /// Moves the walk and the bench rest forward by real elapsed time (from the App's animation clock).
    /// The game date never moves here. Returns true while something is still animating.
    /// </summary>
    public bool Tick(TimeSpan dt)
    {
        bool farmer = TickFarmer(dt);
        bool companion = TickCompanion((float)Math.Clamp(dt.TotalSeconds, 0, 0.25));   // P19: Grandpa on the practice farm
        return farmer || companion;
    }

    private bool TickFarmer(TimeSpan dt)
    {
        float seconds = (float)Math.Clamp(dt.TotalSeconds, 0, 0.25); // a long stall never teleports the farmer
        if (seconds <= 0) return IsWalking || State.Player.Sitting || FishingActive;

        // SB-10: the line moves on with the same animation clock. Fishing never moves the date and costs nothing.
        if (_fishing is { Active: true }) _fishing.Tick(seconds);

        if (State.Player.Sitting)
        {
            int before = State.Player.Stamina.Current;
            bool full = StaminaService.BenchRefill(State.Player.Stamina, (int)MathF.Round(seconds * 1000f), _bench?.RestPerSecond ?? Content.Bench.Top.RestPerSecond);
            if (State.Player.Stamina.Current != before)
            {
                Touch();
                RaiseStamina();
            }
            // SB-25: a full bar no longer stands the farmer up; they stay until a tap or Get up.
            _bench?.Tick(seconds, full);
            return State.Player.Sitting;
        }

        if (_path is null) return FishingActive;

        float budget = Content.Rules.Feel.WalkSpeed * seconds;
        var position = Position;
        while (budget > 0 && _pathIndex < _path.Count)
        {
            var next = _path[_pathIndex];
            float distance = Vector2.Distance(position, next);
            if (distance <= budget)
            {
                Face(next.X - position.X);
                position = next;
                budget -= distance;
                _pathIndex++;
            }
            else
            {
                Face(next.X - position.X);
                position += (next - position) / distance * budget;
                budget = 0;
            }
        }
        // Every second step (about every 30 world units) makes a very soft sound.
        _stepDistance += Vector2.Distance(Position, position);
        if (_stepDistance >= StrideUnits * 2)
        {
            _stepDistance -= StrideUnits * 2;
            Raise(new Footstep());
        }
        State.Player.X = position.X;
        State.Player.Y = position.Y;

        // 31.5: walking to clutter or debris ends as soon as the farmer is in reach of it, not at its doorstep.
        if (_pathIndex >= _path.Count || (World?.ReachCentre(_walkTarget, State) is { } centre && Vector2.Distance(centre, position) <= FarmWorld.ClutterReach)) Arrive();
        return IsWalking || State.Player.Sitting;
    }

    private const float StrideUnits = 15f;
    private float _stepDistance;

    private void Face(float dx)
    {
        if (dx < -0.01f) _facingLeft = true;
        else if (dx > 0.01f) _facingLeft = false;
    }

    /// <summary>True while the command remembered for an arrival is running (see <see cref="TryWalkFirst"/>).</summary>
    private bool _arriving;

    private void Arrive()
    {
        var target = _walkTarget;
        var then = _onArrival;
        _path = null;
        _onArrival = null;
        Touch();
        Stats.Bump(State, Stats.Arrived(target.ToString()));
        if (target.Kind == TargetId.Pond && World?.Layout.Pond is { } pond)
        {
            Face(pond.LookAt.X - State.Player.X);
            _holdingRod = State.Tools.RodLevel > 0;
        }
        Raise(new Arrived(target));
        RunStory();
        if (then is null) return;
        bool outer = _arriving;
        _arriving = true;
        try { Execute(then); }
        finally { _arriving = outer; }
    }

    /// <summary>Puts the farmer somewhere at once (new farm, loading, debug teleport).</summary>
    public void PlaceFarmer(float x, float y)
    {
        _path = null;
        _onArrival = null;
        _companion = null;   // P19: Grandpa is beside the farmer again
        State.Player.X = x;
        State.Player.Y = y;
        Touch();
    }
}
