namespace Simblossom.Contracts;

/// <summary>Something to gather in a play space: a tree, a rock or an ore vein, standing at a spot. The place it belongs to gives the stock and the tool.</summary>
public sealed record ResourceNode(string Id, string Kind, float X, float Y, string Art, string? SpentArt = null)
{
    public const string Tree = "tree", Rock = "rock", Ore = "ore";

    /// <summary>How far round the node the farmer's way is blocked, and the size of its tap box.</summary>
    public const float BlockRadiusX = 12, BlockRadiusY = 7, TapWidth = 44, TapHeight = 52;

    /// <summary>How far in front (south) of a node the farmer stands to use it.</summary>
    public const float StandOffset = 16;
}

/// <summary>Something that stands in a play space and is only looked at: a cart, a sign, a fence. (X, Y) is where it meets the ground; the walking blockers are the space's own.</summary>
public sealed record SceneryPiece(string Art, float X, float Y, float Scale = 1);

/// <summary>Which picture a node shows, and how big. A tree leaves a stump. A seam with its own worked-out picture is drawn as authored; a plain rock only shrinks.</summary>
public static class NodePictures
{
    public const float TreeScale = 0.9f, StumpScale = 0.8f, RockScale = 0.85f, SpentRockScale = 0.55f;

    public static (string Art, float Scale) For(ResourceNode node, bool spent)
    {
        if (node.Kind == ResourceNode.Tree) return spent ? ("props/stump", StumpScale) : (node.Art, TreeScale);
        if (node.SpentArt is { } worked) return (spent ? worked : node.Art, 1);
        return (node.Art, spent ? SpentRockScale : RockScale);
    }
}

/// <summary>
/// A half-crescent cliff face along the back of a mine (32.5): the outer and inner edge are ellipse arcs about one centre, between two angles
/// (degrees, 0 is east and 90 is south, so a crescent opening to the south runs from 200 to 340). The drawing and the walking blockers both come
/// from this one shape, so the cliff you see is the cliff that stops you.
/// </summary>
public sealed record CliffArc(float CentreX, float CentreY, float RadiusX, float RadiusY, float Thickness, float StartDegrees, float EndDegrees)
{
    /// <summary>The closed outline: along the outer arc, back along the inner one.</summary>
    public IReadOnlyList<Pt> Outline(int steps = 24)
    {
        steps = Math.Max(2, steps);
        var points = new List<Pt>(2 * (steps + 1));
        for (int i = 0; i <= steps; i++) points.Add(At(i, steps, 0));
        for (int i = steps; i >= 0; i--) points.Add(At(i, steps, Thickness));
        return points;
    }

    private Pt At(int i, int steps, float inset)
    {
        float degrees = StartDegrees + (EndDegrees - StartDegrees) * i / steps;
        double radians = degrees * Math.PI / 180.0;
        return new Pt(CentreX + (float)Math.Cos(radians) * (RadiusX - inset), CentreY + (float)Math.Sin(radians) * (RadiusY - inset * RadiusY / RadiusX));
    }

    /// <summary>Walking blockers along the middle of the band, close enough together to leave no gap a farmer could squeeze through.</summary>
    public IReadOnlyList<Blocker> Blockers(string label, int steps = 28)
    {
        var list = new List<Blocker>(steps + 1);
        float half = Thickness / 2 + 4;
        for (int i = 0; i <= steps; i++)
        {
            var p = At(i, steps, Thickness / 2);
            list.Add(Blocker.Ellipse($"{label}.{i}", p.X, p.Y, half, half * 0.8f));
        }
        return list;
    }
}

/// <summary>
/// A place to walk besides the farm (32.3): the forest, the old quarry, the iron mine. Each is a <see cref="FarmLayout"/> with no fields or buildings,
/// so the same walking, targets and camera work in it, plus the things to gather and, for the mines, the cliff. <see cref="Id"/> is the gathering place's id.
/// <see cref="Backdrop"/> is a picture in world units laid over the ground (the mines' clearing and rock face); without one the cliff is drawn in code.
/// <see cref="StartZoom"/> is the zoom step the place opens at.
/// </summary>
public sealed record PlaySpace(string Id, string Name, FarmLayout Layout, IReadOnlyList<ResourceNode> Resources, CliffArc? Cliff, string Ground,
    string? Backdrop = null, IReadOnlyList<SceneryPiece>? SceneryList = null, int StartZoom = 2)
{
    public IReadOnlyList<SceneryPiece> Scenery => SceneryList ?? [];

    public ResourceNode? Node(string id) => Resources.FirstOrDefault(r => r.Id == id);
}

/// <summary>The farmer went into a play space ("forest"…), or came back to the farm (null).</summary>
public sealed record SpaceChanged(string? SpaceId) : IGameEvent;

/// <summary>One swing took something from a node: the screen shows a puff and the node may now stand spent.</summary>
public sealed record NodeGathered(string SpaceId, string NodeId, string Note) : IGameEvent;

/// <summary>Go into the forest, the old quarry or the iron mine. The farm's place is kept to come back to.</summary>
public sealed record EnterSpace(string SpaceId) : ICommand;

/// <summary>Come back from a play space to the farm.</summary>
public sealed record LeaveSpace : ICommand;

/// <summary>Gather from this node: walk to it, then take one. The tool, the day's stock and stamina are the gathering place's rules.</summary>
public sealed record GatherNode(string NodeId) : ICommand;
