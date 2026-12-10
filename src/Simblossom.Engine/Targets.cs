using Simblossom.Contracts;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>The maths of "what did that tap land on" (SPEC §3.5).</summary>
public static class HitTest
{
    /// <summary>Inside a diamond: |dx|/hw + |dy|/hh ≤ 1 (the edge counts; a hair of tolerance absorbs float rounding at the tips).</summary>
    public static bool InDiamond(float x, float y, float cx, float cy, float halfWidth, float halfHeight) =>
        halfWidth > 0 && halfHeight > 0 && MathF.Abs(x - cx) / halfWidth + MathF.Abs(y - cy) / halfHeight <= 1.0001f;

    public static bool InBox(float x, float y, Box box) => box.Contains(x, y);

    /// <summary>Inside a closed outline (even-odd rule, any winding).</summary>
    public static bool InPolygon(float x, float y, IReadOnlyList<Pt> outline)
    {
        bool inside = false;
        for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
        {
            var a = outline[i];
            var b = outline[j];
            if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return inside;
    }

    public static bool Contains(WorldTarget target, float x, float y) => target.Shape switch
    {
        TargetShape.Diamond => InDiamond(x, y, target.Bounds.Centre.X, target.Bounds.Centre.Y, target.Bounds.W / 2, target.Bounds.H / 2),
        TargetShape.Polygon => target.Outline is not null && target.Bounds.Contains(x, y) && InPolygon(x, y, target.Outline),
        _ => InBox(x, y, target.Bounds),
    };

    /// <summary>The top-most target under a point: the last in draw order that contains it. Null for open ground.</summary>
    public static WorldTarget? Pick(IReadOnlyList<WorldTarget> targetsInDrawOrder, float x, float y)
    {
        for (int i = targetsInDrawOrder.Count - 1; i >= 0; i--)
            if (Contains(targetsInDrawOrder[i], x, y)) return targetsInDrawOrder[i];
        return null;
    }
}

/// <summary>Lists what can be tapped on the farm right now, in draw order.</summary>
public static class TargetBuilder
{
    public const float SignWidth = 64, SignHeight = 22, PropSize = 26;

    public static List<WorldTarget> Build(FarmLayout layout, GameState state, IEnumerable<WorldTarget>? extras = null)
    {
        var targets = new List<WorldTarget>();

        // The practice farm has no lots for sale, no debris and no clutter to clear: the field, the buildings, the pond, the bench and the decor spots are what the lessons need.
        bool practice = PracticeFarm.IsPractice(state.Flags);

        // Lots that have no field on them yet: empty home lots, and parcels (for sale or bought).
        bool bridge = state.Level(FarmLayout.Footbridge) >= 2;
        foreach (var lot in layout.Lots.OrderBy(l => l.Centre.Y).Where(l => !practice && (bridge || !layout.AcrossRiver(l))))
        {
            if (state.Fields.ContainsKey(lot.Key)) continue;
            bool forSale = lot.IsParcel && state.Flags.GetValueOrDefault($"lot.owned.{lot.Key}") == 0;
            string? built = state.Notes.GetValueOrDefault($"lot.{lot.Key}");
            string label = built is not null
                ? layout.BuildMenu.FirstOrDefault(b => b.Key == built)?.Name ?? lot.Name
                : forSale ? $"{lot.Name} · for sale" : lot.Name;
            targets.Add(WorldTarget.Polygon(new TargetId(TargetId.Lot, lot.Key), lot.Polygon, label));
        }

        // The broken footbridge (B27) is something to look at; once mended you just walk over it.
        if (layout.River is { } river && !bridge && !practice)
        {
            var box = river.BridgeBox;
            targets.Add(WorldTarget.Polygon(new TargetId(TargetId.Footbridge),
                [new Pt(box.X, box.Y), new Pt(box.Right, box.Y), new Pt(box.Right, box.Bottom), new Pt(box.X, box.Bottom)], "The broken footbridge"));
        }

        // The pond (SB-9): a tap anywhere on the water walks to the fishing spot on the bank.
        if (layout.Pond is { } pond) targets.Add(WorldTarget.Polygon(new TargetId(TargetId.Pond), PondOutline(pond), "The pond"));

        // Plots of every field that exists, back to front.
        foreach (var field in state.Fields.Values)
        {
            if (!layout.Fields.TryGetValue(field.Id, out var fieldLayout)) continue;
            foreach (var spot in fieldLayout.Plots.OrderBy(p => p.Y))
            {
                var plot = field.Plots.FirstOrDefault(p => p.Id == spot.Id);
                if (plot is null) continue;
                targets.Add(WorldTarget.Diamond(TargetId.ForPlot(spot.Id), spot.X, spot.Y, FarmLayout.PlotHalfWidth, FarmLayout.PlotHalfHeight, PlotLabel(plot)));
            }
        }

        foreach (var building in layout.Buildings.Values.OrderBy(b => b.HitBox.Bottom))
            targets.Add(WorldTarget.Rect(new TargetId(TargetId.Building, building.Id), building.HitBox, building.Name));

        // P15.3: small props (debris, clutter, the bench, the order box) come after the buildings so a building's big hit box never
        // buries them: the bench stands in front of the cottage and a tap on it must reach the bench, not the cottage.
        foreach (var spot in layout.Debris.OrderBy(d => d.Y).Where(_ => !practice))
        {
            if (state.ClearedDebris.Contains(spot.Id)) continue;
            targets.Add(WorldTarget.Rect(new TargetId(TargetId.Debris, spot.Id), Around(spot.X, spot.Y - 8, PropSize + 28, PropSize + 22), Domain.Construction.DebrisService.Name(spot.Kind)));
        }

        foreach (var spot in ClutterField.Present(layout, state).OrderBy(c => c.Y).Where(_ => !practice))
            targets.Add(WorldTarget.Rect(new TargetId(TargetId.Clutter, spot.Id), Around(spot.X, spot.Y - 8, PropSize + 28, PropSize + 22), "Clutter"));

        targets.Add(WorldTarget.Rect(new TargetId(TargetId.Bench), Around(layout.Bench.X, layout.Bench.Y - 6, PropSize + 8, PropSize), "Bench"));
        targets.Add(WorldTarget.Rect(new TargetId(TargetId.OrderBox), Around(layout.OrderBox.X, layout.OrderBox.Y - 12, PropSize, PropSize + 8), "Order box"));

        if (extras is not null) targets.AddRange(extras);

        // Decor spots: empty ones (the farmer can tap them to place something) and those with a decoration standing on them.
        foreach (var spot in DecorField.Present(layout, state))
            targets.Add(WorldTarget.Rect(new TargetId(TargetId.Decor, spot.Id), Around(spot.X, spot.Y - 8, PropSize + 6, PropSize + 6), state.PlacedDecor.ContainsKey(spot.Id) ? "Decoration" : "Decor spot"));

        // Field signs sit on top of everything.
        foreach (var field in state.Fields.Values)
        {
            if (layout.Fields.TryGetValue(field.Id, out var fieldLayout))
                targets.Add(WorldTarget.Rect(new TargetId(TargetId.Sign, field.Id), Around(fieldLayout.Sign.X, fieldLayout.Sign.Y, SignWidth, SignHeight), field.Name));
        }

        return targets;
    }

    /// <summary>The water as a 24-sided outline, a little wider than the nav blocker so a tap on the shore reeds still counts.</summary>
    public static List<Pt> PondOutline(PondLayout pond)
    {
        var points = new List<Pt>(24);
        for (int i = 0; i < 24; i++)
        {
            double a = i * Math.PI * 2 / 24;
            points.Add(new Pt(pond.Centre.X + (float)Math.Cos(a) * (pond.Rx + 4), pond.Centre.Y + (float)Math.Sin(a) * (pond.Ry + 3)));
        }
        return points;
    }

    /// <summary>32.4: what can be tapped in a play space: its trees, rocks and ore (the tap box stands on the node's base).</summary>
    public static List<WorldTarget> BuildSpace(PlaySpace space)
    {
        var targets = new List<WorldTarget>(space.Resources.Count);
        foreach (var node in space.Resources.OrderBy(n => n.Y))
            targets.Add(WorldTarget.Rect(new TargetId(TargetId.Resource, node.Id), Around(node.X, node.Y - 22, ResourceNode.TapWidth, ResourceNode.TapHeight), NodeLabel(node.Kind)));
        return targets;
    }

    public static string NodeLabel(string kind) => kind switch { ResourceNode.Tree => "Tree", ResourceNode.Rock => "Rock", ResourceNode.Ore => "Iron ore", _ => "Resource" };

    private static Box Around(float cx, float cy, float w, float h) => new(cx - w / 2, cy - h / 2, w, h);

    private static string PlotLabel(Plot plot) => plot.State switch
    {
        PlotState.Overgrown => "Overgrown plot",
        PlotState.Empty => "Empty plot",
        _ => $"Plot with {plot.Crop!.CropId}",
    };
}
