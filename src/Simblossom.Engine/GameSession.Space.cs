using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Domain.Gathering;
using Simblossom.Domain.State;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine;

/// <summary>
/// 32.3 and 32.4: the play spaces (forest, old quarry, iron mine). While the farmer is in one, <see cref="World"/> is that space's walk world and
/// the targets are its trees, rocks and ore; the farm's world is kept as it was and comes back on leaving. Where the farmer stood in each place is
/// kept in <c>State.Player.Places</c> (and saved), so going back puts them where they left off. The stock, the tool and the stamina are the
/// gathering place's rules (<see cref="GatheringService"/>); a node only decides where the farmer stands.
/// </summary>
public sealed partial class GameSession
{
    /// <summary>Where the farmer last stood on the farm, kept under this key in <c>State.Player.Places</c> while they are elsewhere.</summary>
    public const string FarmPlace = "farm";

    private FarmWorld? _farmWorld;
    private FarmWorld? _spaceWorld;
    private PlaySpace? _space;
    private readonly Dictionary<string, PlaySpace> _spaces = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FarmWorld> _spaceWorlds = new(StringComparer.Ordinal);

    /// <summary>The play space the farmer is in, or null on the farm.</summary>
    public PlaySpace? CurrentSpace => _space;

    /// <summary>Every play space the game has, in content order.</summary>
    public IReadOnlyList<PlaySpace> Spaces => _spaces.Values.ToList();

    public PlaySpace? Space(string id) => _spaces.GetValueOrDefault(id);

    /// <summary>
    /// Gives the session its play spaces. A game saved inside one comes back inside it; one saved in a space that no longer exists comes back on the farm
    /// where it left. Safe to call again (the walk worlds are built afresh).
    /// </summary>
    public void AttachSpaces(IReadOnlyList<PlaySpace> spaces)
    {
        _spaces.Clear();
        _spaceWorlds.Clear();
        foreach (var space in spaces) _spaces[space.Id] = space;
        _space = null;
        _spaceWorld = null;

        string? saved = State.Player.Space;
        if (saved is null) return;
        if (_spaces.TryGetValue(saved, out var current))
        {
            _space = current;
            _spaceWorld = WorldOf(current);
            var stand = StandingIn(current, _spaceWorld, new Vector2(State.Player.X, State.Player.Y));
            State.Player.X = stand.X;
            State.Player.Y = stand.Y;
        }
        else
        {
            State.Player.Space = null;
            if (State.Player.Places.TryGetValue(FarmPlace, out var farm))
            {
                State.Player.X = farm.X;
                State.Player.Y = farm.Y;
            }
        }
    }

    private FarmWorld WorldOf(PlaySpace space)
    {
        if (!_spaceWorlds.TryGetValue(space.Id, out var world))
            _spaceWorlds[space.Id] = world = new FarmWorld(space.Layout, State);
        return world;
    }

    /// <summary>A remembered spot, or the spawn when it can no longer be stood on or walked back from (a place's layout changed since it was saved).</summary>
    private static Vector2 StandingIn(PlaySpace space, FarmWorld world, Vector2 remembered)
    {
        var spawn = new Vector2(space.Layout.Spawn.X, space.Layout.Spawn.Y);
        return world.Grid.IsFreeAt(remembered.X, remembered.Y) && world.FindPath(spawn, remembered) is not null ? remembered : spawn;
    }

    /// <summary>What is left to gather today in a space (its gathering place's stock), for the HUD and for drawing spent nodes.</summary>
    public int NodeStock(string spaceId) =>
        GatheringService.Find(Content, spaceId) is { } place ? GatheringService.Left(State, place) : 0;

    private string PlaceKey => _space?.Id ?? FarmPlace;

    private CommandResult DoEnterSpace(string spaceId)
    {
        if (IsPractice) return CommandResult.Refused(PracticeGatherRefusal);
        if (!_spaces.TryGetValue(spaceId, out var space) || GatheringService.Find(Content, spaceId) is not { } place)
            return CommandResult.Refused("There is nowhere like that to go.");
        if (!GatheringService.IsOpen(State, place)) return CommandResult.Refused($"{place.Name} opens in chapter {place.OpensChapter}.");

        PutEverythingAway();
        State.Player.Places[PlaceKey] = new SavedPlace(State.Player.X, State.Player.Y);

        _space = space;
        _spaceWorld = WorldOf(space);
        State.Player.Space = space.Id;
        var at = State.Player.Places.TryGetValue(space.Id, out var last) ? new Vector2(last.X, last.Y) : new Vector2(space.Layout.Spawn.X, space.Layout.Spawn.Y);
        at = StandingIn(space, _spaceWorld, at);
        PlaceFarmer(at.X, at.Y);
        Raise(new SpaceChanged(space.Id));
        RequestAutosave("space");
        return CommandResult.Done;
    }

    private CommandResult DoLeaveSpace()
    {
        if (_space is null) return CommandResult.Done;
        PutEverythingAway();
        State.Player.Places[_space.Id] = new SavedPlace(State.Player.X, State.Player.Y);

        _space = null;
        _spaceWorld = null;
        State.Player.Space = null;
        _farmWorld?.Rebuild(State);
        var home = State.Player.Places.TryGetValue(FarmPlace, out var farm) ? farm : new SavedPlace(State.Player.X, State.Player.Y);
        PlaceFarmer(home.X, home.Y);
        Raise(new SpaceChanged(null));
        RequestAutosave("space");
        return CommandResult.Done;
    }

    /// <summary>Whatever the farmer was doing stops: a walk (it would carry on to its target), the bench, the fishing line.</summary>
    private void PutEverythingAway()
    {
        _fishing?.Abandon();
        _holdingRod = false;
        _path = null;
        _onArrival = null;
        if (State.Player.Sitting) StandNow();
    }

    private CommandResult DoGatherNode(string nodeId)
    {
        if (_space is null) return CommandResult.Refused("There is nothing to gather here.");
        if (_space.Node(nodeId) is null) return CommandResult.Refused("That isn't here.");
        if (IsPractice) return CommandResult.Refused(PracticeGatherRefusal);
        var place = GatheringService.Find(Content, _space.Id);
        if (place is null) return CommandResult.Refused("There is nowhere like that to gather.");

        // Say no before walking, so the farmer never trudges over to be told they have no axe.
        if (!_arriving && GatheringService.Refusal(State, Content, place) is { } why) return CommandResult.Refused(why);

        var target = new TargetId(TargetId.Resource, nodeId);
        if (TryWalkFirst(target, new GatherNode(nodeId), out var walking)) return walking;
        var gathered = DoGather(place.Id);
        if (gathered.Ok) Raise(new NodeGathered(_space.Id, nodeId, gathered.Note ?? ""));
        return gathered;
    }
}
