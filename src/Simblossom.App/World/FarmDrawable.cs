using System.Numerics;
using Simblossom.App.Controls;
using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Engine;
using Simblossom.Engine.Movement;
using Simblossom.Rendering;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.World;

/// <summary>
/// Draws the farm from the session's snapshot (SPEC §5 step 5.1, Appendix E2 draw order):
/// base map → fence back halves → farmland and lot overlays → soil tints → crops, buildings, props and the
/// farmer sorted by ground y → fence front halves → outlines → effects.
/// It reads; it never changes game state. Nothing is allocated per frame.
/// </summary>
public sealed class FarmDrawable : IDrawable
{
    public const float CropScale = 0.78f;
    private const float SprinklerScale = 0.56f;
    public const float TileScale = 0.778f;
    public const float FarmerScale = 0.5f;

    /// <summary>P19: on the practice farm the farmer is a child, three quarters of the size; Grandpa keeps the usual size.</summary>
    public const float ChildSize = 0.75f;
    public const float BenchScale = 0.62f;

    /// <summary>SB-34: the stump seat is drawn a little larger than a bench so it reads at the same size.</summary>
    public const float StumpScale = 0.8f;

    /// <summary>SB-34: the cottage bench's art by level: Tree stump seat, Plank bench, Garden bench.</summary>
    public static string BenchArt(int level) => level switch { <= 1 => "props/stump", 2 => "props/bench_plank", _ => "props/bench" };
    public const float FlowerScale = 0.8f;
    public const float VisitorScale = 0.75f;
    public const float LeaveSeconds = 0.5f;

    /// <summary>SB-28: a visitor that has just left (the robin flies off), fading out for half a second. Set and aged by the farm screen.</summary>
    public (string Id, float X, float Y, bool FacingLeft, float Age)? LeavingVisitor { get; set; }

    /// <summary>SB-26: the lean of each bell-flower (-1 left, 0 still, 1 right), set by the farm screen for a moment after a tap. Never set with Reduced effects.</summary>
    public int[] FlowerBend { get; } = new int[5];
    public const float DebrisScale = 0.62f;
    public const float ClutterScale = 0.62f;
    private const float CullMargin = 64f;
    private const int MaxSprites = 256;

    private static readonly Color Meadow = Color.FromArgb("#A5BF7A");
    private static readonly Color Ink = Color.FromArgb("#5A4334");
    private static readonly Color Berry = Color.FromArgb("#C4553F");   // the palette's Berry
    private static readonly Color Page = Color.FromArgb("#FBF5E8");
    private static readonly float[] DashPattern = [3f, 2.2f];
    private static readonly Color WetSoil = Color.FromRgba(46, 30, 20, 92);
    private static readonly PathF UnitDiamond = MakeUnitDiamond();

    private static PathF MakeUnitDiamond()
    {
        var path = new PathF();
        path.MoveTo(0, -1);
        path.LineTo(1, 0);
        path.LineTo(0, 1);
        path.LineTo(-1, 0);
        path.Close();
        return path;
    }

    private enum SpriteKind : byte { Crop, Building, Prop, Farmer, Built, Art, Companion }

    private struct Sprite
    {
        public float SortY, X, Y, Scale, Alpha;
        public bool Mirror;
        public string Key;
        public PlacedArt? Art;
        public SpriteKind Kind;
    }

    private readonly SpriteStore _sprites;
    private readonly MapTileRenderer _tiles;
    private readonly PointF _mapOrigin;
    private readonly Sprite[] _batch = new Sprite[MaxSprites];
    private int _count;

    /// <param name="mapOrigin">Where the world's (0, 0) sits in the map art, for the overlays cut from it.</param>
    public FarmDrawable(SpriteStore sprites, MapTileRenderer tiles, Camera camera, FarmLayout layout, PointF mapOrigin)
    {
        _sprites = sprites;
        _tiles = tiles;
        Camera = camera;
        Layout = layout;
        // One new ground tile a frame (about 17 ms each in a Debug build): the last finished zoom step stands in for the rest.
        _tiles.RenderBudgetPerFrame = 1;
        _mapOrigin = mapOrigin;
    }

    public Camera Camera { get; }

    public FarmLayout Layout { get; }

    /// <summary>32.5: set when this drawable shows a play space (forest, quarry, mine): its trees, rocks and ore are drawn, and the farm's bench is not.</summary>
    public PlaySpace? Space { get; init; }

    public GameSession? Session { get; set; }

    /// <summary>The plot with the dashed selection outline, or null.</summary>
    public string? SelectedPlotId { get; set; }

    /// <summary>Seconds of animation time, driven by the view's clock (walk bob, breathing).</summary>
    public float Time { get; set; }

    public bool ReducedEffects { get; set; }

    /// <summary>The Legendary catch's golden glow, 0 to about 0.35 (SB-13).</summary>
    public float ShimmerAlpha { get; set; }

    /// <summary>The decorations by id (art, scale), set by the farm screen.</summary>
    public Simblossom.Domain.Charm.DecorRules? DecorDefs { get; set; }

    /// <summary>SB-19: faint dashed circles on empty decor spots, only while there is something to place or move.</summary>
    public bool ShowEmptyDecorSpots { get; set; }

    /// <summary>31.6: the Tidy sheet's "Show the clutter" is on: every bit of clutter and every empty decor spot is ringed until it is switched off.</summary>
    public bool HighlightClutter { get; set; }

    private GameSnapshot? _marksFor;
    private IReadOnlyList<Simblossom.Engine.TidyMark> _marks = [];

    public bool StrongOutlines { get; set; }

    /// <summary>Debug builds: draw the blocked cells and the current path over the farm.</summary>
    public bool ShowNavOverlay { get; set; }

    /// <summary>Debug builds: when set, the next frame writes its sorted draw list ("key@sortY;...") to <see cref="LastOrder"/> and clears this.</summary>
    public bool RecordOrder { get; set; }

    public string LastOrder { get; private set; } = "";

    /// <summary>Puffs, sparkles and the plop of new crops.</summary>
    public FarmEffects? Effects { get; set; }


    /// <summary>True when the last frame left work for the next one (tiles or sprites still to render).</summary>
    public bool NeedsAnotherFrame { get; private set; }

    /// <summary>Raised at the end of such a frame. The frame timer may already have stopped by the time a frame is drawn.</summary>
    public Action? AnotherFrameWanted { get; set; }

    public long LastDrawTicks { get; private set; }

    /// <summary>How long each of the last frames took to draw, for the performance pass (a debug aid; costs two clock reads a frame).</summary>
    public FrameTimes Times { get; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            DrawFrame(canvas, dirtyRect);
        }
        finally
        {
            Times.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            Debugging.Perf.Add("farm: draw a frame", started);
        }
    }

    private void DrawFrame(ICanvas canvas, RectF dirtyRect)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        _sprites.RendersThisFrame = 0;

        canvas.FillColor = Meadow;
        canvas.FillRectangle(dirtyRect);

        var session = Session;
        if (session is null) return;

        var camera = Camera;
        var visible = camera.VisibleWorld;
        var cull = new RectF(visible.X - CullMargin, visible.Y - CullMargin, visible.Width + CullMargin * 2, visible.Height + CullMargin * 2);

        long lap = Debugging.Perf.Start();
        // 1. The ground from cached tiles: both maps and the trees round the edge.
        _tiles.Draw(canvas, visible, camera.Zoom, camera.ZoomIndex, _sprites.Density);
        if (Layout.River is { } river && Intersects(cull, river.BridgeBox))
        {
            bool mended = session.State.Level(FarmLayout.Footbridge) >= 2;
            var around = new Box(river.BridgeBox.X - 22, river.BridgeBox.Y - 22, river.BridgeBox.W + 44, river.BridgeBox.H + 34);
            _sprites.DrawRegion(canvas, camera, mended ? river.MendedAsset : river.BrokenAsset, around, _mapOrigin.X, _mapOrigin.Y);
        }

        Debugging.Perf.Lap("farm draw: map tiles", ref lap);

        var state = session.State;
        var snapshot = session.Snapshot;

        // 2. Farmland for built fields, overlays for land that is still for sale, outlines for empty lots.
        foreach (var lot in Layout.Lots)
        {
            if (!Intersects(cull, lot.Box)) continue;
            if (state.Fields.ContainsKey(lot.Key)) _sprites.DrawArt(canvas, camera, lot.Farmland);
            else if (state.Notes.TryGetValue(LotKeys(lot).Note, out string? noted) && BuiltArt(lot, noted) is not null) { /* P15.5: drawn with the sorted sprites below, so a building behind it cannot cut it off */ }
            else if (state.Flags.GetValueOrDefault(LotKeys(lot).Built) == 0) DrawLotOutline(canvas, lot, forSale: lot.IsParcel && state.Flags.GetValueOrDefault(LotKeys(lot).Owned) == 0);
        }

        // 3. Fence back halves.
        foreach (var field in state.Fields.Values)
        {
            if (!field.Indoor && Layout.Fields.TryGetValue(field.Id, out var fl) && fl.Fences.TryGetValue(field.FenceLevel, out var fence) && Intersects(cull, fence.Back.Rect))
                _sprites.DrawArt(canvas, camera, fence.Back);
        }

        Debugging.Perf.Lap("farm draw: lots and fences", ref lap);

        // 4. Soil: a darker, wet tile under watered plots (never colour alone: the card says "Watered" too).
        _count = 0;
        foreach (var plot in snapshot.Plots)
        {
            var spot = Layout.FindPlot(plot.Id);
            if (spot is null || !cull.Contains(spot.X, spot.Y)) continue;

            if (plot.Status != PlotStatus.Overgrown && plot.Watered)
                DrawWetSoil(canvas, spot);

            if (plot.Status == PlotStatus.Overgrown) Add(SpriteKind.Crop, "farm/plot_overgrown", spot.X, spot.Y, CropScale, spot.Y);
            else if (plot.CropId is not null) Add(SpriteKind.Crop, CropKey(plot.CropId, plot.Stage), spot.X, spot.Y, CropScale * (Effects?.PlopScale(plot.Id) ?? 1f), spot.Y);
            else if (plot.Sprinkler is not null) Add(SpriteKind.Crop, Key("props/", plot.Sprinkler), spot.X, spot.Y + 4, SprinklerScale, spot.Y);
        }

        // 5. Buildings at their level, the bench, things built on lots, and the farmer: sorted by ground y.
        foreach (var building in Layout.Buildings.Values)
        {
            if (!Intersects(cull, building.HitBox)) continue;
            Add(SpriteKind.Building, _sprites.BuildingKey(building.Id, state.Level(building.Id)), building.Origin.X, building.Origin.Y, building.Scale, DrawOrder.Building(building));
        }
        foreach (var lot in Layout.Lots)
        {
            if (state.Fields.ContainsKey(lot.Key) || !Intersects(cull, lot.Box)) continue;
            if (state.Notes.TryGetValue(LotKeys(lot).Note, out string? builtKey) && BuiltArt(lot, builtKey) is { } builtArt)
                AddArt(builtArt, DrawOrder.LotObject(lot));
        }
        // The front half of a fence is part of the sorted scene too: over the crops and the farmer inside, under whatever stands in front of it.
        foreach (var field in state.Fields.Values)
        {
            if (!field.Indoor && Layout.Fields.TryGetValue(field.Id, out var fl) && fl.Fences.TryGetValue(field.FenceLevel, out var fence) && Intersects(cull, fence.Front.Rect))
                AddArt(fence.Front, DrawOrder.FenceFront(fl));
        }
        foreach (var prop in Layout.MapProps)
        {
            if (Intersects(cull, prop.Rect)) AddArt(MapPropArt(prop), DrawOrder.FromMap(prop));
        }
        if (Space is { } space) AddNodes(session, space, cull);
        if (Space is null && cull.Contains(Layout.Bench.X, Layout.Bench.Y)) Add(SpriteKind.Prop, BenchArt(state.Level(Buildings.Bench)), Layout.Bench.X, Layout.Bench.Y, state.Level(Buildings.Bench) == 1 ? StumpScale : BenchScale, Layout.Bench.Y);
        foreach (var spot in Layout.Debris)
        {
            if (state.ClearedDebris.Contains(spot.Id) || !cull.Contains(spot.X, spot.Y)) continue;
            Add(SpriteKind.Prop, spot.Kind switch { "rock" => "props/rock", "stump" => "props/stump", _ => "props/mushrooms" }, spot.X, spot.Y, DebrisScale, spot.Y);
        }
        if (DecorDefs is not null)
        {
            foreach (var spot in Layout.DecorSpots)
            {
                if (!state.PlacedDecor.TryGetValue(spot.Id, out string? decorId) || !DecorDefs.Decorations.TryGetValue(decorId, out var def) || !cull.Contains(spot.X, spot.Y)) continue;
                Add(SpriteKind.Prop, def.Asset, spot.X, spot.Y, def.Scale, spot.Wall ? DrawOrder.WallDecor(Layout) : DrawOrder.Prop(spot.Y));
            }
        }
        var clutter = Layout.ClutterSpots;
        for (int ci = 0; ci < clutter.Count; ci++)
        {
            var spot = clutter[ci];
            if (!cull.Contains(spot.X, spot.Y) || !Simblossom.Engine.ClutterField.IsPresent(spot, state)) continue;
            Add(SpriteKind.Prop, Key("props/clutter_", spot.Kind), spot.X, spot.Y, ClutterScale, spot.Y);
        }

        // SB-26: the bell-flowers at the cottage bench's feet, drawn only while sitting there.
        if (session.Bench is { BenchId: "cottage", HasChimes: true } && Layout.BenchPlace is { } place)
        {
            for (int i = 0; i < place.Flowers.Count && i < FlowerBend.Length; i++)
                Add(SpriteKind.Prop, FlowerBend[i] switch { < 0 => "props/bell_flower_left", > 0 => "props/bell_flower_right", _ => "props/bell_flower_still" },
                    place.Flowers[i].X, place.Flowers[i].Y, FlowerScale, place.Flowers[i].Y);
        }

        // SB-28: the small visitor, if one has come. Its path and frames are pure functions of its age (VisitorMotion).
        if (session.Bench is { VisitorId: { } visitorId } visiting && Layout.BenchPlace is { } visitPlace)
        {
            var pose = VisitorMotion.Pose(visitorId, visitPlace, Layout.Bench, new Pt(visiting.AnchorX, visiting.AnchorY), visiting.VisitorAge, visiting.VisitorReacting, ReducedEffects);
            Add(SpriteKind.Prop, Key("props/visitor_", visitorId, pose.Frame == 0 ? "_a" : "_b"), pose.X, pose.Y, VisitorScale, pose.Y + 0.4f);
            ref var sprite = ref _batch[_count - 1];
            sprite.Alpha = pose.Alpha;
            sprite.Mirror = pose.FacingLeft;
        }
        if (LeavingVisitor is { } leaving)
        {
            float fly = leaving.Id is "robin" or "butterfly" ? leaving.Age * 70f : 0f;
            Add(SpriteKind.Prop, Key("props/visitor_", leaving.Id, "_b"), leaving.X, leaving.Y - fly, VisitorScale, leaving.Y + 0.4f);
            ref var sprite = ref _batch[_count - 1];
            sprite.Alpha = Math.Clamp(1f - leaving.Age / LeaveSeconds, 0f, 1f);
            sprite.Mirror = leaving.FacingLeft;
        }

        var farmer = session.Farmer;
        _childSize = session.FarmerIsChild ? ChildSize : 1f;
        Add(SpriteKind.Farmer, "", farmer.X, farmer.Y, FarmerScale * _childSize, DrawOrder.Farmer(farmer.Y));
        if (session.Companion is { } grandpa)
        {
            _grandpa = grandpa;
            Add(SpriteKind.Companion, "", grandpa.X, grandpa.Y, FarmerScale, DrawOrder.Farmer(grandpa.Y));
        }

        Debugging.Perf.Lap("farm draw: soil and gathering the scene", ref lap);

        SortBatch();
        if (RecordOrder)
        {
            RecordOrder = false;
            var order = new System.Text.StringBuilder();
            for (int i = 0; i < _count; i++) if (_batch[i].Kind != SpriteKind.Crop) order.Append(_batch[i].Kind == SpriteKind.Farmer ? "farmer" : _batch[i].Kind == SpriteKind.Companion ? "grandpa" : _batch[i].Key).Append('@').Append(_batch[i].SortY.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            LastOrder = order.ToString();
        }
        for (int i = 0; i < _count; i++)
        {
            ref var s = ref _batch[i];
            if (s.Kind == SpriteKind.Farmer) DrawFarmer(canvas, state, farmer);
            else if (s.Kind == SpriteKind.Companion) DrawGrandpa(canvas, state, _grandpa);
            else if (s.Kind == SpriteKind.Art) _sprites.DrawArt(canvas, camera, s.Art!);
            else _sprites.DrawSprite(canvas, camera, s.Key, s.X, s.Y, s.Scale, s.Mirror, s.Alpha);
        }
        Debugging.Perf.Lap("farm draw: sprites", ref lap);

        // P30.19: growth and water bars over the crops of the field the farmer is in or near.
        if (ShowCropBars) DrawCropBars(canvas, session, snapshot, farmer.X, farmer.Y);
        Debugging.Perf.Lap("farm draw: crop bars", ref lap);

        // 7. Selection outline, effects, debug overlay.
        if (SelectedPlotId is not null && Layout.FindPlot(SelectedPlotId) is { } selected) DrawPlotOutline(canvas, selected);
        if (ShowEmptyDecorSpots) DrawEmptyDecorSpots(canvas, state, cull);
        if (HighlightClutter) DrawTidyMarks(canvas, session, snapshot, cull);
        if (session.FishingActive && Layout.Pond is { } pond) DrawFishing(canvas, session, pond);
        Effects?.Draw(canvas, camera);
        if (ShimmerAlpha > 0.001f)
        {
            canvas.FillColor = Color.FromRgba(246, 227, 174, (int)(Math.Clamp(ShimmerAlpha, 0f, 1f) * 255));
            canvas.FillRectangle(dirtyRect);
        }
        if (farmer.Sitting && !ReducedEffects) DrawVignette(canvas, dirtyRect);
        if (ShowNavOverlay) DrawNavOverlay(canvas, session, visible);

        Debugging.Perf.Add("farm draw: effects and overlays", lap);

        NeedsAnotherFrame = _tiles.Unfinished;
        if (NeedsAnotherFrame) AnotherFrameWanted?.Invoke();
        LastDrawTicks = System.Diagnostics.Stopwatch.GetTimestamp() - started;
    }

    private static readonly RadialGradientPaint VignettePaint = new(
    [
        new PaintGradientStop(0f, Color.FromRgba(40, 36, 28, 0)),
        new PaintGradientStop(0.62f, Color.FromRgba(40, 36, 28, 0)),
        new PaintGradientStop(1f, Color.FromRgba(40, 36, 28, 46)),
    ])
    { Center = new Point(0.5, 0.5), Radius = 0.85 };

    /// <summary>The bars beside the crops (P30.19, reworked in 31.4). Off in Settings ("Show crop bars"); only for the field the farmer is standing in (<see cref="CropBars.InField"/>).</summary>
    public bool ShowCropBars { get; set; } = true;

    private static readonly Color BarBack = Color.FromRgba(251, 245, 232, 225);
    private static readonly Color GrowthFill = Color.FromRgba(127, 160, 92, 255);
    private static readonly Color ReadyFill = Color.FromRgba(224, 169, 59, 255);
    private static readonly Color WaterFill = Color.FromRgba(79, 141, 184, 255);
    private readonly HashSet<string> _barFields = new(StringComparer.Ordinal);

    // The bars stand in the world right beside the plant, so they scale and move with the farm: no more floating over the crops.
    private const float BarOffsetX = 15f, BarBottom = 3f, BarHeight = 28f, BarWidth = 5f, BarGap = 3f;

    /// <summary>The things to gather in a play space and what stands round them, sorted with everything else. When the day's stock is gone the nodes stand spent (<see cref="NodePictures"/>).</summary>
    private void AddNodes(GameSession session, PlaySpace space, RectF cull)
    {
        bool spent = session.NodeStock(space.Id) <= 0;
        foreach (var node in space.Resources)
        {
            if (!cull.Contains(node.X, node.Y)) continue;
            var (art, scale) = NodePictures.For(node, spent);
            Add(SpriteKind.Prop, art, node.X, node.Y, scale, node.Y);
        }
        var scenery = space.Scenery;
        for (int i = 0; i < scenery.Count; i++)
        {
            var piece = scenery[i];
            if (cull.Contains(piece.X, piece.Y)) Add(SpriteKind.Prop, piece.Art, piece.X, piece.Y, piece.Scale, piece.Y);
        }
    }

    private void DrawCropBars(ICanvas canvas, GameSession session, GameSnapshot snapshot, float farmerX, float farmerY)
    {
        _barFields.Clear();
        foreach (var field in Layout.Fields.Values)
            if (CropBars.InField(farmerX, farmerY, field)) _barFields.Add(field.Id);
        if (_barFields.Count == 0) return;

        int waterFull = session.Content.Farming.Water.Full;
        float zoom = Camera.Zoom;
        float w = MathF.Max(3f, BarWidth * zoom), h = BarHeight * zoom, gap = BarGap * zoom;
        float icon = 9f;
        bool icons = zoom >= 0.8f;   // too small to read below this; the bars keep their places (growth left, water right) and the card says it in words
        var plots = snapshot.Plots;
        for (int i = 0; i < plots.Count; i++)
        {
            var plot = plots[i];
            if (!_barFields.Contains(plot.FieldId) || !CropStatusPresenter.Fractions(plot, waterFull, out float growth, out float water)) continue;
            var spot = Layout.FindPlot(plot.Id);
            if (spot is null) continue;
            var foot = Camera.WorldToScreen(new Vector2(spot.X + BarOffsetX, spot.Y + BarBottom));
            float y = foot.Y - h;
            bool ready = plot.Status == PlotStatus.Ready;
            DrawBar(canvas, foot.X, y, w, h, growth, ready ? ReadyFill : GrowthFill, ready);
            DrawBar(canvas, foot.X + w + gap, y, w, h, water, WaterFill, false);
            if (icons)
            {
                _sprites.DrawFitted(canvas, "ui/icons/seeds", new RectF(foot.X + w / 2f - icon / 2f, y - icon - 1f, icon, icon));
                _sprites.DrawFitted(canvas, "ui/icons/water", new RectF(foot.X + w + gap + w / 2f - icon / 2f, y - icon - 1f, icon, icon));
            }
        }
    }

    /// <summary>A thin upright bar filling from the bottom.</summary>
    private void DrawBar(ICanvas canvas, float x, float y, float w, float h, float fraction, Color fill, bool strong)
    {
        float r = w / 2f;
        canvas.FillColor = BarBack;
        canvas.FillRoundedRectangle(x, y, w, h, r);
        if (fraction > 0.01f)
        {
            float fh = MathF.Max(w, h * fraction);
            canvas.FillColor = fill;
            canvas.FillRoundedRectangle(x, y + h - fh, w, fh, r);
        }
        canvas.StrokeColor = Ink;
        canvas.StrokeSize = strong ? 1.6f : 0.9f;
        canvas.DrawRoundedRectangle(x, y, w, h, r);
    }


    /// <summary>SB-25: a very soft darkening of the edges while sitting (none with Reduced effects). Never a golden-hour tint (A.1 #11).</summary>
    private static void DrawVignette(ICanvas canvas, RectF area)
    {
        canvas.SetFillPaint(VignettePaint, area);
        canvas.FillRectangle(area);
    }

    private readonly Dictionary<(string, string, string), string> _keys = new();

    /// <summary>A sprite key built from three parts, made once (P30.11: these were new strings for every plot, visitor and clutter spot every frame).</summary>
    private string Key(string a, string b, string c = "")
    {
        if (!_keys.TryGetValue((a, b, c), out var key)) _keys[(a, b, c)] = key = string.Concat(a, b, c);
        return key;
    }

    private readonly Dictionary<string, (string Note, string Built, string Owned)> _lotKeys = new(StringComparer.Ordinal);

    private (string Note, string Built, string Owned) LotKeys(LotLayout lot)
    {
        if (!_lotKeys.TryGetValue(lot.Key, out var keys))
            _lotKeys[lot.Key] = keys = ("lot." + lot.Key, "lot.built." + lot.Key, "lot.owned." + lot.Key);
        return keys;
    }

    private string CropKey(string cropId, int stage) => Key("crops/", cropId, stage switch { 0 => "_stage0", 1 => "_stage1", 2 => "_stage2", 3 => "_stage3", _ => "_stage4" });

    private void AddArt(PlacedArt art, float sortY)
    {
        Add(SpriteKind.Art, art.Asset, art.Rect.X, art.Rect.Y, 1f, sortY);
        _batch[_count - 1].Art = art;
    }

    private void Add(SpriteKind kind, string key, float x, float y, float scale, float sortY)
    {
        if (_count >= MaxSprites) return;
        ref var s = ref _batch[_count++];
        s.Kind = kind;
        s.Alpha = 1f;
        s.Mirror = false;
        s.Key = key;
        s.Art = null;
        s.X = x;
        s.Y = y;
        s.Scale = scale;
        s.SortY = sortY;
    }

    /// <summary>Insertion sort by ground y: the list is small and nearly sorted, and this allocates nothing.</summary>
    private void SortBatch()
    {
        for (int i = 1; i < _count; i++)
        {
            var item = _batch[i];
            int j = i - 1;
            while (j >= 0 && _batch[j].SortY > item.SortY)
            {
                _batch[j + 1] = _batch[j];
                j--;
            }
            _batch[j + 1] = item;
        }
    }

    private static bool Intersects(RectF a, Box b) => b.X <= a.Right && b.Right >= a.X && b.Y <= a.Bottom && b.Bottom >= a.Y;

    // ---- the farmer (paper doll, Appendix E2) ----

    private float _childSize = 1f;
    private float _figureScale = FarmerScale;
    private Engine.Companions.CompanionPose _grandpa;

    private void DrawFarmer(ICanvas canvas, GameState state, FarmerPose pose)
    {
        var look = state.Player.Look;
        float x = pose.X, y = pose.Y;
        _figureScale = FarmerScale * _childSize;   // the child is smaller, and so are their bob and their seat on the bench

        // Walk cycle in code: a 2.5-unit bob at 3.2 Hz. Sitting: drawn 6 units lower on the bench.
        float bob = 0;
        if (pose.Walking && !ReducedEffects) bob = MathF.Abs(MathF.Sin(Time * MathF.PI * 3.2f)) * 2.5f * _childSize;
        if (pose.Sitting) y += 6 * _childSize;
        bool mirror = pose.FacingLeft;

        Layer(canvas, "farmer/shadow", x, y, mirror);
        y -= bob;
        if (look.HairStyle is "long" or "pony") Layer(canvas, HairKey("hairb", look.HairStyle, look.HairColor), x, y, mirror);
        Layer(canvas, PieceKey("farmer/legs_", look.Legs, look.LegsColor), x, y, mirror);
        Layer(canvas, PieceKey("farmer/shoes_", look.Shoes, look.ShoesColor), x, y, mirror);
        Layer(canvas, PieceKey("farmer/top_", look.Top, look.TopColor), x, y, mirror);
        Layer(canvas, SkinKey(look.Skin), x, y, mirror);
        Layer(canvas, string.Concat("farmer/face_", look.Face), x, y, mirror);
        Layer(canvas, HairKey("hairf", look.HairStyle, look.HairColor), x, y, mirror);
        if (look.Hat is not null) Layer(canvas, PieceKey("farmer/hat_", look.Hat, look.HatColor), x, y, mirror);

        string? item = state.Tools.Selected switch
        {
            ToolKind.WateringCan => "farmer/item_can",
            ToolKind.Hoe => "farmer/item_hoe",
            ToolKind.Basket => "farmer/item_basket",
            _ => null,
        };
        if (pose.HoldingRod) item = "farmer/item_rod"; // SB-9: at the pond with the rod, it replaces the tool in hand
        if (item is not null && !pose.Sitting) Layer(canvas, item, x, y, mirror);
    }

    /// <summary>
    /// P19: Grandpa, drawn from the same paper-doll frame as the farmer at the usual size, in his fixed look on the player's skin tone. He walks a little
    /// slower than the child bobs, and sits beside them on the bench (without his stick).
    /// </summary>
    private void DrawGrandpa(ICanvas canvas, GameState state, Engine.Companions.CompanionPose pose)
    {
        _figureScale = FarmerScale;
        float x = pose.X, y = pose.Y;
        float bob = pose.Walking && !ReducedEffects ? MathF.Abs(MathF.Sin(Time * MathF.PI * 2.6f)) * 2f : 0f;
        if (pose.Sitting) y += 6;
        Layer(canvas, "farmer/shadow", x, y, pose.FacingLeft);
        y -= bob;
        foreach (string key in DollLayers.Grandpa(state.Player.Look.Skin, withShadow: false, withStick: !pose.Sitting)) Layer(canvas, key, x, y, pose.FacingLeft);
    }

    private void Layer(ICanvas canvas, string key, float x, float y, bool mirror) =>
        _sprites.DrawSprite(canvas, Camera, key, x, y, _figureScale, mirror);

    private static readonly string[] SkinKeys = ["farmer/skin_0", "farmer/skin_1", "farmer/skin_2", "farmer/skin_3", "farmer/skin_4"];
    private readonly Dictionary<(string, string, int), string> _hairKeys = new();

    private static string SkinKey(int skin) => SkinKeys[Math.Clamp(skin, 0, 4)];

    private readonly Dictionary<(string, string, int), string> _pieceKeys = new();

    /// <summary>The asset key of a piece of clothing in its swatch (the plain key for the colour it was drawn in), kept so no string is built every frame.</summary>
    private string PieceKey(string prefix, string id, int swatch)
    {
        var piece = (prefix, id, swatch);
        if (!_pieceKeys.TryGetValue(piece, out var key))
        {
            key = Simblossom.Rendering.Assets.FarmerColours.Key(string.Concat(prefix, id), swatch);
            _pieceKeys[piece] = key;
        }
        return key;
    }

    private string HairKey(string part, string style, int colour)
    {
        var id = (part, style, colour);
        if (!_hairKeys.TryGetValue(id, out var key))
        {
            key = $"farmer/{part}_{style}_{Math.Clamp(colour, 0, 4)}";
            _hairKeys[id] = key;
        }
        return key;
    }

    // ---- fishing (SB-10): the line, the bobber and the ripples; the Engine decides everything, this only draws ----

    private void DrawFishing(ICanvas canvas, GameSession session, PondLayout pond)
    {
        var snap = session.Fishing.Snapshot;
        var farmer = session.Farmer;
        float dir = farmer.FacingLeft ? -1f : 1f;
        var tip = new Vector2(farmer.X + 26f * dir, farmer.Y - 43f);
        var rest = new Vector2(pond.Centre.X + pond.Rx * 0.2f * dir, pond.Centre.Y - pond.Ry * 0.25f);

        var bobber = rest;
        float dip = 0;
        switch (snap.Phase)
        {
            case FishingPhase.Casting:
                bobber = Vector2.Lerp(tip, rest, snap.CastProgress);
                bobber.Y -= MathF.Sin(MathF.PI * snap.CastProgress) * 34f;
                break;
            case FishingPhase.Waiting:
                dip = ReducedEffects ? 0 : MathF.Sin(Time * 2.4f) * 0.8f;
                break;
            case FishingPhase.Bite:
                dip = ReducedEffects ? 2.5f : 2.5f + MathF.Sin(Time * 26f) * 1.6f;
                break;
            case FishingPhase.Reeling:
                dip = ReducedEffects ? 1.5f : MathF.Sin(Time * 18f) * 2.2f;
                break;
        }
        bobber.Y += dip;

        var a = Camera.WorldToScreen(tip);
        var b = Camera.WorldToScreen(bobber);
        canvas.StrokeColor = Colors.White.WithAlpha(0.85f);
        canvas.StrokeSize = MathF.Max(1f, 1.2f * Camera.Zoom);
        canvas.DrawLine(a.X, a.Y, b.X, b.Y);

        // Ripples round the bobber: slow when waiting, quick at a bite and while reeling. Reduced effects: one still ring.
        if (snap.Phase != FishingPhase.Casting)
        {
            var water = Camera.WorldToScreen(rest);
            float pace = snap.Phase == FishingPhase.Waiting ? 0.35f : 1.4f;
            int rings = snap.Phase == FishingPhase.Waiting ? 1 : 2;
            for (int i = 0; i < rings; i++)
            {
                float t = ReducedEffects ? 0.5f : (Time * pace + i * 0.5f) % 1f;
                float rx = (5 + 16 * t) * Camera.Zoom, ry = rx * 0.45f;
                canvas.StrokeColor = Colors.White.WithAlpha(0.75f * (1 - t));
                canvas.StrokeSize = MathF.Max(1f, 1.3f * Camera.Zoom);
                canvas.DrawEllipse(water.X - rx, water.Y - ry, rx * 2, ry * 2);
            }
        }

        float r = 3.4f * Camera.Zoom;
        canvas.FillColor = Color.FromArgb("#C4553F");
        canvas.FillEllipse(b.X - r, b.Y - r, r * 2, r * 2);
        canvas.FillColor = Color.FromArgb("#FBF5E8");
        canvas.FillEllipse(b.X - r * 0.6f, b.Y - r, r * 1.2f, r * 0.9f);
        canvas.StrokeColor = Color.FromArgb("#5A4334");
        canvas.StrokeSize = MathF.Max(1f, 1f * Camera.Zoom);
        canvas.DrawEllipse(b.X - r, b.Y - r, r * 2, r * 2);
    }

    // ---- outlines ----

    /// <summary>
    /// 31.6: clutter gets a bold ring with a cross; an empty decor spot a thin ring with a plus, so the two read apart without colour. The marks are
    /// found again only when the game state has changed (the snapshot is cached until then), so a frame allocates nothing.
    /// </summary>
    private void DrawTidyMarks(ICanvas canvas, GameSession session, GameSnapshot snapshot, RectF cull)
    {
        if (!ReferenceEquals(_marksFor, snapshot))
        {
            _marks = Simblossom.Engine.TidyMarks.Of(Layout, session.State);
            _marksFor = snapshot;
        }
        float zoom = Camera.Zoom;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeLineCap = LineCap.Round;
        for (int i = 0; i < _marks.Count; i++)
        {
            var mark = _marks[i];
            if (!cull.Contains(mark.X, mark.Y)) continue;
            bool clutter = mark.Kind == Simblossom.Engine.TidyMarkKind.Clutter;
            var c = Camera.WorldToScreen(new Vector2(mark.X, mark.Y - (clutter ? 8f : 0f)));
            float rx = (clutter ? 20f : 14f) * zoom, ry = (clutter ? 15f : 9f) * zoom;
            canvas.StrokeColor = Page;
            canvas.StrokeSize = (clutter ? 5f : 4f) * MathF.Max(1f, zoom);
            canvas.DrawEllipse(c.X - rx, c.Y - ry, rx * 2, ry * 2);
            canvas.StrokeColor = clutter ? Berry : Ink;
            canvas.StrokeSize = (clutter ? 2.6f : 1.6f) * MathF.Max(1f, zoom);
            canvas.DrawEllipse(c.X - rx, c.Y - ry, rx * 2, ry * 2);
            float k = MathF.Max(3f, 4f * zoom);
            if (clutter)
            {
                canvas.DrawLine(c.X - k, c.Y - k * 0.7f, c.X + k, c.Y + k * 0.7f);
                canvas.DrawLine(c.X - k, c.Y + k * 0.7f, c.X + k, c.Y - k * 0.7f);
            }
            else
            {
                canvas.DrawLine(c.X - k, c.Y, c.X + k, c.Y);
                canvas.DrawLine(c.X, c.Y - k * 0.7f, c.X, c.Y + k * 0.7f);
            }
        }
    }

    private void DrawEmptyDecorSpots(ICanvas canvas, GameState state, RectF cull)
    {
        canvas.StrokeColor = Page;
        canvas.StrokeSize = (StrongOutlines ? 2.5f : 1.6f) * MathF.Max(1f, Camera.Zoom);
        canvas.StrokeDashPattern = DashPattern;
        var decor = Layout.DecorSpots;
        for (int di = 0; di < decor.Count; di++)
        {
            var spot = decor[di];
            if (state.PlacedDecor.ContainsKey(spot.Id) || !cull.Contains(spot.X, spot.Y) || !Simblossom.Engine.DecorField.Exists(spot, state)) continue;
            var c = Camera.WorldToScreen(new Vector2(spot.X, spot.Y));
            float rx = 13 * Camera.Zoom, ry = 8 * Camera.Zoom;
            canvas.DrawEllipse(c.X - rx, c.Y - ry, rx * 2, ry * 2);
        }
        canvas.StrokeDashPattern = null!;
    }

    private void DrawPlotOutline(ICanvas canvas, PlotSpot spot)
    {
        var c = Camera.WorldToScreen(new Vector2(spot.X, spot.Y));
        float hw = FarmLayout.GridStepX * Camera.Zoom, hh = FarmLayout.GridStepY * Camera.Zoom;
        var path = new PathF();
        path.MoveTo(c.X, c.Y - hh);
        path.LineTo(c.X + hw, c.Y);
        path.LineTo(c.X, c.Y + hh);
        path.LineTo(c.X - hw, c.Y);
        path.Close();

        canvas.StrokeColor = Page;
        canvas.StrokeSize = (StrongOutlines ? 2.5f : 1.8f) * MathF.Max(1f, Camera.Zoom);
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeDashPattern = DashPattern;
        canvas.DrawPath(path);
        canvas.StrokeDashPattern = null!;
    }

    /// <summary>The design's watered look: a darker diamond over the plot's soil.</summary>
    private void DrawWetSoil(ICanvas canvas, PlotSpot spot)
    {
        var c = Camera.WorldToScreen(new Vector2(spot.X, spot.Y));
        float hw = (FarmLayout.GridStepX - 3.5f) * Camera.Zoom, hh = (FarmLayout.GridStepY - 1.8f) * Camera.Zoom;
        // One shared unit diamond, moved and scaled: nothing is allocated per plot.
        canvas.SaveState();
        canvas.Translate(c.X, c.Y);
        canvas.Scale(hw, hh);
        canvas.FillColor = WetSoil;
        canvas.FillPath(UnitDiamond);
        canvas.RestoreState();
    }

    private readonly Dictionary<MapProp, PlacedArt> _propArt = new(ReferenceEqualityComparer.Instance); // by reference: a record would hash every field on every lookup

    private PlacedArt MapPropArt(MapProp prop)
    {
        if (!_propArt.TryGetValue(prop, out var art)) _propArt[prop] = art = new PlacedArt(prop.Asset, prop.Rect);
        return art;
    }

    private readonly Dictionary<(string, string), PlacedArt?> _builtArt = new();

    /// <summary>The picture of a build-menu item standing on a lot, placed so its anchor sits on the lot centre.</summary>
    private PlacedArt? BuiltArt(LotLayout lot, string itemKey)
    {
        var cacheKey = (lot.Key, itemKey);
        if (_builtArt.TryGetValue(cacheKey, out var cached)) return cached;
        var art = BuildingViewPresenter.BuiltItemArt(Layout, lot, itemKey);   // 31.1: the building view draws from the same answer
        _builtArt[cacheKey] = art;
        return art;
    }

    private void DrawLotOutline(ICanvas canvas, LotLayout lot, bool forSale)
    {

        var path = new PathF();
        for (int i = 0; i < lot.Polygon.Count; i++)
        {
            var p = Camera.WorldToScreen(new Vector2(lot.Polygon[i].X, lot.Polygon[i].Y));
            if (i == 0) path.MoveTo(p.X, p.Y);
            else path.LineTo(p.X, p.Y);
        }
        path.Close();
        canvas.StrokeColor = Page;
        canvas.StrokeSize = (StrongOutlines ? 2.5f : 1.6f) * MathF.Max(1f, Camera.Zoom);
        canvas.StrokeDashPattern = DashPattern;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(path);
        canvas.StrokeDashPattern = null!;
    }

    // ---- debug ----

    private void DrawNavOverlay(ICanvas canvas, GameSession session, RectF visible)
    {
        var world = session.World;
        if (world is null) return;
        var grid = world.Grid;
        float cell = grid.CellSize * Camera.Zoom;

        canvas.FillColor = Color.FromRgba(196, 85, 63, 110);
        var (c0, r0) = grid.CellAt(visible.Left, visible.Top);
        var (c1, r1) = grid.CellAt(visible.Right, visible.Bottom);
        for (int r = Math.Max(0, r0); r <= Math.Min(grid.Rows - 1, r1); r++)
        {
            for (int c = Math.Max(0, c0); c <= Math.Min(grid.Columns - 1, c1); c++)
            {
                if (!grid.IsBlocked(c, r)) continue;
                var p = Camera.WorldToScreen(new Vector2(c * grid.CellSize, r * grid.CellSize));
                canvas.FillRectangle(p.X, p.Y, cell - 0.5f, cell - 0.5f);
            }
        }

        canvas.FillColor = Color.FromRgba(246, 227, 174, 220);
        foreach (var gate in world.Gates.Values)
        {
            var p = Camera.WorldToScreen(gate);
            canvas.FillEllipse(p.X - 4, p.Y - 4, 8, 8);
        }

        if (world.Layout.Pond is { } pond)
        {
            // SB-9: the fishing spot and what the farmer looks at.
            canvas.FillColor = Color.FromRgba(110, 154, 148, 230);
            var spot = Camera.WorldToScreen(new Vector2(pond.FishingSpot.X, pond.FishingSpot.Y));
            canvas.FillEllipse(spot.X - 5, spot.Y - 5, 10, 10);
            var look = Camera.WorldToScreen(new Vector2(pond.LookAt.X, pond.LookAt.Y));
            canvas.StrokeColor = Color.FromRgba(110, 154, 148, 230);
            canvas.StrokeSize = 1.5f;
            canvas.DrawLine(spot.X, spot.Y, look.X, look.Y);
        }

        var path = session.CurrentPath;
        if (path.Count > 1)
        {
            canvas.StrokeColor = Colors.White;
            canvas.StrokeSize = 2;
            for (int i = 1; i < path.Count; i++)
            {
                var a = Camera.WorldToScreen(path[i - 1]);
                var b = Camera.WorldToScreen(path[i]);
                canvas.DrawLine(a.X, a.Y, b.X, b.Y);
            }
        }
    }
}

/// <summary>A ring of the draw times of the last 240 frames, with their average, 95th percentile and worst.</summary>
public sealed class FrameTimes
{
    private readonly double[] _ring = new double[240];
    private int _next, _count;

    public void Add(double milliseconds)
    {
        _ring[_next] = milliseconds;
        _next = (_next + 1) % _ring.Length;
        if (_count < _ring.Length) _count++;
    }

    public void Clear() => (_next, _count) = (0, 0);

    public (int Frames, double Average, double P95, double Max) Summary()
    {
        if (_count == 0) return (0, 0, 0, 0);
        var sorted = _ring.Take(_count).Order().ToArray();
        return (_count, sorted.Average(), sorted[(int)(sorted.Length * 0.95)], sorted[^1]);
    }
}
