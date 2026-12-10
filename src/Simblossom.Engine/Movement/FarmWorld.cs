using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Movement;

/// <summary>An extra thing that blocks walking (something built on a lot, debris), added by later systems.</summary>
public sealed record PlacedBlocker(string Id, Blocker Shape);

/// <summary>
/// The farm as a place to walk: the walk grid built from the layout and the state (every object blocks —
/// buildings, fences of every level with one gate per field, trees, the pond, props — while fields and crops
/// are walkable, owner decision Q2), and where to stand to use each target.
/// </summary>
public sealed class FarmWorld
{
    /// <summary>How far outside the outermost plot centres the fence runs, in grid steps.</summary>
    public const float FenceMargin = FarmLayout.FenceMargin;
    public const float FenceHalfThickness = 5f;
    /// <summary>A gate gap is three cells wide (Appendix B6).</summary>
    public const int GateCells = 3;
    /// <summary>The farmer counts as "next to" a target within this distance of its approach point.</summary>
    public const float ArriveDistance = 6f;
    /// <summary>
    /// 31.5: clutter and debris are used from within this distance of the thing itself, not only from its doorstep, so a big finger and a short
    /// walk are enough (play-test feedback). About a farmer-and-a-half of room round it.
    /// </summary>
    public const float ClutterReach = 28f;

    private readonly List<PlacedBlocker> _placed = [];

    public FarmWorld(FarmLayout layout, GameState state)
    {
        Layout = layout;
        Grid = new NavGrid(layout.Width, layout.Height, layout.CellSize);
        Rebuild(state);
    }

    public FarmLayout Layout { get; }

    public NavGrid Grid { get; private set; }

    /// <summary>Each existing field's gate: the middle of the gap, for the renderer and the debug overlay.</summary>
    public Dictionary<string, Vector2> Gates { get; } = new(StringComparer.Ordinal);

    public IReadOnlyList<PlacedBlocker> Placed => _placed;

    public void AddPlaced(PlacedBlocker blocker, GameState state)
    {
        _placed.RemoveAll(b => b.Id == blocker.Id);
        _placed.Add(blocker);
        Rebuild(state);
    }

    public void RemovePlaced(string id, GameState state)
    {
        if (_placed.RemoveAll(b => b.Id == id) > 0) Rebuild(state);
    }

    /// <summary>Builds the grid again. Call after a field appears, a lot is built on, or debris changes.</summary>
    public void Rebuild(GameState state)
    {
        var grid = new NavGrid(Layout.Width, Layout.Height, Layout.CellSize);
        Gates.Clear();

        foreach (var b in Layout.Blockers) Block(grid, b);
        foreach (var b in _placed) Block(grid, b.Shape);

        foreach (var building in Layout.Buildings.Values)
        {
            var foot = BuildingFootprint(building);
            grid.BlockRect(foot.X, foot.Y, foot.W, foot.H);
        }

        foreach (var spot in Layout.Debris)
            if (!state.ClearedDebris.Contains(spot.Id)) grid.BlockEllipse(spot.X, spot.Y, 10, 6);

        // 32.3: the trees, rocks and ore of a play space are in the way; each is used from the ground in front of it.
        foreach (var node in Layout.Resources) grid.BlockEllipse(node.X, node.Y, ResourceNode.BlockRadiusX, ResourceNode.BlockRadiusY);

        foreach (var spot in ClutterField.Present(Layout, state))
            grid.BlockEllipse(spot.X, spot.Y, 10, 6);

        foreach (var (spotId, _) in state.PlacedDecor)
        {
            var spot = Layout.DecorSpots.FirstOrDefault(s => s.Id == spotId);
            if (spot is not null && !spot.Wall) grid.BlockEllipse(spot.X, spot.Y, 10, 6);
        }

        // Things built on lots (a hutch, a shed, a stand…) block the ground under them.
        foreach (var lot in Layout.Lots)
        {
            if (!state.Notes.TryGetValue($"lot.{lot.Key}", out string? built)) continue;
            var item = Layout.BuildMenu.FirstOrDefault(b => b.Key == built);
            if (item is not null) grid.BlockEllipse(lot.Centre.X, lot.Centre.Y, item.W * 0.28f, item.H * 0.14f);
        }

        // The bench blocks its own cell; the farmer sits from the cell in front of it.
        grid.BlockEllipse(Layout.Bench.X, Layout.Bench.Y, 9, 5);

        foreach (var field in state.Fields.Values)
        {
            if (field.Indoor || !Layout.Fields.TryGetValue(field.Id, out var fieldLayout)) continue;
            BlockFence(grid, fieldLayout);
        }

        // The river, with one way over it once the footbridge is mended (B27).
        if (Layout.River is { } river)
        {
            for (int i = 1; i < river.Water.Count; i++)
                grid.BlockSegment(new Vector2(river.Water[i - 1].X, river.Water[i - 1].Y), new Vector2(river.Water[i].X, river.Water[i].Y), river.HalfWidth);
            if (state.Level(FarmLayout.Footbridge) >= 2)
                grid.ClearSegment(new Vector2(river.BridgeFrom.X, river.BridgeFrom.Y), new Vector2(river.BridgeTo.X, river.BridgeTo.Y), river.BridgeRadius);
        }

        // The farmer stops short of the edge of the farm, where the trees stand; in the south, above their tops.
        if (Layout.Edge is { Inset: > 0 } edge)
        {
            grid.BlockRect(0, 0, Layout.Width, edge.Inset);
            grid.BlockRect(0, Layout.Height - edge.SouthStop, Layout.Width, edge.SouthStop);
            grid.BlockRect(0, 0, edge.Inset, Layout.Height);
            grid.BlockRect(Layout.Width - edge.Inset, 0, edge.Inset, Layout.Height);
        }

        // Doorsteps, the bench seat and the order box front are always reachable.
        foreach (var building in Layout.Buildings.Values)
        {
            var door = Doorstep(building);
            var (c, r) = grid.CellAt(door.X, door.Y);
            grid.Set(c, r, false);
        }

        Grid = grid;
    }

    private static void Block(NavGrid grid, Blocker b)
    {
        if (b.IsEllipse) grid.BlockEllipse(b.X, b.Y, b.W, b.H);
        else grid.BlockRect(b.X, b.Y, b.W, b.H);
    }

    /// <summary>The ground a building stands on: the lower middle of its hit box (its plinth).</summary>
    public static Box BuildingFootprint(BuildingLayout b) =>
        new(b.HitBox.X + b.HitBox.W * 0.14f, b.HitBox.Y + b.HitBox.H * 0.52f, b.HitBox.W * 0.72f, b.HitBox.H * 0.40f);

    /// <summary>Where the farmer stands to use a building: just below the bottom-centre of its hit box.</summary>
    public static Vector2 Doorstep(BuildingLayout b) => new(b.HitBox.X + b.HitBox.W / 2, b.HitBox.Bottom + 4);

    /// <summary>The four corners of a field's fence, in world units: top, right, bottom, left.</summary>
    public static (Vector2 Top, Vector2 Right, Vector2 Bottom, Vector2 Left) FenceCorners(FieldLayout field)
    {
        // Plots sit on an iso grid: u runs right-down (+36.8, +18.4), v runs left-down (−36.8, +18.4).
        var origin = new Vector2(field.Plots[0].X, field.Plots[0].Y);
        float uMin = 0, uMax = 0, vMin = 0, vMax = 0;
        foreach (var p in field.Plots)
        {
            float dx = (p.X - origin.X) / FarmLayout.GridStepX, dy = (p.Y - origin.Y) / FarmLayout.GridStepY;
            float u = (dx + dy) / 2, v = (dy - dx) / 2;
            uMin = MathF.Min(uMin, u); uMax = MathF.Max(uMax, u);
            vMin = MathF.Min(vMin, v); vMax = MathF.Max(vMax, v);
        }
        uMin -= FenceMargin; vMin -= FenceMargin; uMax += FenceMargin; vMax += FenceMargin;

        Vector2 At(float u, float v) => origin + new Vector2((u - v) * FarmLayout.GridStepX, (u + v) * FarmLayout.GridStepY);
        return (At(uMin, vMin), At(uMax, vMin), At(uMax, vMax), At(uMin, vMax));
    }

    private void BlockFence(NavGrid grid, FieldLayout field)
    {
        var (top, right, bottom, left) = FenceCorners(field);
        grid.BlockSegment(top, right, FenceHalfThickness);
        grid.BlockSegment(right, bottom, FenceHalfThickness);
        grid.BlockSegment(bottom, left, FenceHalfThickness);
        grid.BlockSegment(left, top, FenceHalfThickness);

        // The gate: the middle of the front-left (south-west) edge, where the fence art has its gap (Appendix B6).
        var gate = (left + bottom) / 2;
        var along = Vector2.Normalize(bottom - left);
        // The cleared shape is a capsule, so its round ends count towards the three-cell width.
        float radius = FenceHalfThickness + 1.5f;
        float half = MathF.Max(0, GateCells * grid.CellSize / 2f - radius);
        grid.ClearSegment(gate - along * half, gate + along * half, radius);
        Gates[field.Id] = gate;
    }

    /// <summary>
    /// Where the farmer stands to use a target, or null when the target is not on the farm.
    /// A plot: just south of its centre, inside the field. A building: its doorstep. Anything else: beside it.
    /// </summary>
    public Vector2? ApproachPoint(TargetId target, GameState state)
    {
        switch (target.Kind)
        {
            case TargetId.Plot:
            {
                if (state.FindPlot(target.Key, out _) is null) return null;
                var spot = Layout.FindPlot(target.Key);
                return spot is null ? null : new Vector2(spot.X, spot.Y + 7);
            }
            case TargetId.Building:
                return Layout.Buildings.TryGetValue(target.Key, out var building) ? Doorstep(building) : null;
            case TargetId.Lot:
            {
                var lot = Layout.Lot(target.Key);
                // Stand at the lot's front corner (the bottom point of its outline).
                return lot is null ? null : new Vector2(lot.Polygon.MaxBy(p => p.Y).X, lot.Polygon.Max(p => p.Y) + 6);
            }
            case TargetId.Sign:
                return Layout.Fields.TryGetValue(target.Key, out var field) ? new Vector2(field.Sign.X - 8, field.Sign.Y + 12) : null;
            case TargetId.Bench:
            {
                // The cottage bench (no key), or a Garden bench standing on a decor spot (the key is the spot).
                if (target.Key.Length == 0) return new Vector2(Layout.Bench.X, Layout.Bench.Y + 10);
                var spot = Layout.DecorSpots.FirstOrDefault(s => s.Id == target.Key);
                return spot is null || !DecorField.Exists(spot, state) ? null : new Vector2(spot.X, spot.Y + 14);
            }
            case TargetId.Debris:
            {
                var spot = Layout.Debris.FirstOrDefault(d => d.Id == target.Key);
                return spot is null || state.ClearedDebris.Contains(spot.Id) ? null : new Vector2(spot.X, spot.Y + 14);
            }
            case TargetId.Clutter:
            {
                var spot = Layout.ClutterSpots.FirstOrDefault(c => c.Id == target.Key);
                return spot is null || !ClutterField.IsPresent(spot, state) ? null : new Vector2(spot.X, spot.Y + 14);
            }
            case TargetId.Decor:
            {
                var spot = Layout.DecorSpots.FirstOrDefault(s => s.Id == target.Key);
                if (spot is null || !DecorField.Exists(spot, state)) return null;
                return spot.Wall && Layout.Buildings.TryGetValue("cottage", out var cottage) ? Doorstep(cottage) : new Vector2(spot.X, spot.Y + 14);
            }
            case TargetId.OrderBox:
                return new Vector2(Layout.OrderBox.X, Layout.OrderBox.Y + 12);
            case TargetId.Footbridge:
                // The near end of the deck.
                return Layout.River is { } river ? new Vector2(river.BridgeFrom.X - 6, river.BridgeFrom.Y + 4) : null;
            case TargetId.Resource:
            {
                var node = Layout.Resources.FirstOrDefault(r => r.Id == target.Key);
                return node is null ? null : new Vector2(node.X, node.Y + ResourceNode.StandOffset);
            }
            case TargetId.Pond:
                return Layout.Pond is { } pond ? new Vector2(pond.FishingSpot.X, pond.FishingSpot.Y) : null;
            default:
                return null;
        }
    }

    /// <summary>The middle of a clutter or debris spot, or null for anything else (those are used from within <see cref="ClutterReach"/> of it).</summary>
    public Vector2? ReachCentre(TargetId target, GameState state)
    {
        switch (target.Kind)
        {
            case TargetId.Clutter:
            {
                var spot = Layout.ClutterSpots.FirstOrDefault(c => c.Id == target.Key);
                return spot is null || !ClutterField.IsPresent(spot, state) ? null : new Vector2(spot.X, spot.Y);
            }
            case TargetId.Debris:
            {
                var spot = Layout.Debris.FirstOrDefault(d => d.Id == target.Key);
                return spot is null || state.ClearedDebris.Contains(spot.Id) ? null : new Vector2(spot.X, spot.Y);
            }
            default:
                return null;
        }
    }

    /// <summary>The walkable point the farmer actually ends on for a target: the approach point, or the nearest free cell to it.</summary>
    public Vector2? StandPoint(TargetId target, GameState state)
    {
        var approach = ApproachPoint(target, state);
        if (approach is null) return null;
        if (Grid.IsFreeAt(approach.Value.X, approach.Value.Y)) return approach;
        var cell = Grid.NearestFree(approach.Value.X, approach.Value.Y);
        return cell is null ? null : Grid.Centre(cell.Value.Col, cell.Value.Row);
    }

    public List<Vector2>? FindPath(Vector2 from, Vector2 to) => Pathfinder.FindPath(Grid, from, to);
}
