namespace Simblossom.Contracts;

public readonly record struct Pt(float X, float Y);

public readonly record struct Box(float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;
    public Pt Centre => new(X + W / 2, Y + H / 2);
    public bool Contains(float x, float y) => x >= X && x <= Right && y >= Y && y <= Bottom;
}

/// <summary>Where a plot's centre is, in farm-world units (2280 × 700).</summary>
public sealed record PlotSpot(string Id, float X, float Y);

/// <summary>A picture placed on the farm: the asset key and the world rectangle it fills.</summary>
public sealed record PlacedArt(string Asset, Box Rect);

/// <summary>A small prop that used to be baked into the base map and is now a sorted sprite: its art, where it sits and the y of the ground under it.</summary>
public sealed record MapProp(string Asset, Box Rect, float GroundY);

public sealed record FenceLevelArt(PlacedArt Back, PlacedArt Front);

/// <summary>A field: the home field ("field") or the field a lot becomes when farm land is built on it.</summary>
public sealed record FieldLayout(
    string Id,
    string Name,
    Pt Sign,
    Pt Centre,
    IReadOnlyList<PlotSpot> Plots,
    IReadOnlyDictionary<int, FenceLevelArt> Fences);

/// <summary>A build lot: an empty home lot, or a parcel that is for sale first.</summary>
public sealed record LotLayout(
    string Key,
    string Name,
    bool IsParcel,
    Pt Centre,
    Box Box,
    IReadOnlyList<Pt> Polygon,
    int Price,
    Pt? Sign,
    string? OverlayAsset,
    PlacedArt Farmland,
    int Stars = 0,
    string? StarsText = null);

public sealed record BuildingLayout(string Id, string Name, Box HitBox, Pt Origin, float Scale, Pt Sparkle);

public sealed record BuildItemLayout(string Key, string Name, string Effect, int Cost, float W, float H, float AnchorX, float AnchorY, string? Asset);

/// <summary>Something that blocks walking: an ellipse (circle) or a rectangle, in world units.</summary>
/// <summary>A place a decoration can stand (content/farm-decor.json). The wall spot takes wall decorations only; a spot with a <see cref="Lot"/> exists once that parcel is bought.</summary>
public sealed record DecorSpot(string Id, float X, float Y, string? Lot = null, bool Wall = false);

/// <summary>One piece of starting clutter (content/farm-clutter.json). A spot with a <see cref="Lot"/> belongs to that purchasable parcel.</summary>
public sealed record ClutterSpot(string Id, string Kind, float X, float Y, string? Lot = null);

/// <summary>The pond: its water (an ellipse, which also blocks walking), where the farmer fishes from on the south bank, and what they look at (SB-9).</summary>
public sealed record PondLayout(Pt Centre, float Rx, float Ry, Pt FishingSpot, Pt LookAt);

/// <summary>A rock, stump or mushroom patch on the meadow (content/farm-debris.json).</summary>
public sealed record DebrisSpot(string Id, string Kind, float X, float Y);

/// <summary>
/// What the cottage bench looks at and the small things round it (SB-25 to SB-28): the point the camera frames while sitting, which way the
/// farmer faces, the five bell-flowers at the bench's feet, and the places the visitors come to (the robin's perch, the butterfly's three
/// points, the hedgehog's start and end, the cat's place beside the farmer).
/// </summary>
public sealed record BenchLayout(Pt LookAt, bool FacingLeft, IReadOnlyList<Pt> Flowers, Pt Robin, IReadOnlyList<Pt> Butterfly, Pt HedgehogFrom, Pt HedgehogTo, Pt Cat);

/// <summary>
/// The river that splits the farm (0.2.0): the east map section, the water's centre line and half width, and the
/// footbridge: its art, the box that is tapped and the deck that can be walked once it is mended.
/// </summary>
public sealed record RiverLayout(
    PlacedArt Map,
    IReadOnlyList<Pt> Water,
    float HalfWidth,
    Box BridgeBox,
    Pt BridgeFrom,
    Pt BridgeTo,
    float BridgeRadius,
    string BrokenAsset,
    string MendedAsset);

/// <summary>
/// The edge of the farm: the farmer stops <c>Inset</c> short of it; trees <c>Spacing</c> apart stand on it and <c>Depth</c> past it.
/// The south has its own two numbers, because trees there stand in front: the farmer stops above their tops.
/// </summary>
public sealed record EdgeLayout(float Inset, float Spacing, float Depth, float SouthInset = 0, float SouthDepth = 0)
{
    public float SouthStop => SouthInset > 0 ? SouthInset : Inset;

    public float SouthReach => SouthDepth > 0 ? SouthDepth : Depth;
}

public sealed record Blocker(string Label, bool IsEllipse, float X, float Y, float W, float H)
{
    public static Blocker Ellipse(string label, float cx, float cy, float rx, float ry) => new(label, true, cx, cy, rx, ry);
    public static Blocker Rect(string label, float x, float y, float w, float h) => new(label, false, x, y, w, h);
}

/// <summary>The farm screen's data from the approved design (content/farm-layout.json + farm-nav.json).</summary>
public sealed record FarmLayout(
    float Width,
    float Height,
    IReadOnlyList<float> ZoomSteps,
    IReadOnlyDictionary<string, FieldLayout> Fields,
    IReadOnlyList<LotLayout> Lots,
    IReadOnlyDictionary<string, BuildingLayout> Buildings,
    IReadOnlyList<BuildItemLayout> BuildMenu,
    IReadOnlyList<Blocker> Blockers,
    int CellSize,
    Pt Spawn,
    Pt Bench,
    Pt OrderBox,
    IReadOnlyList<DebrisSpot>? DebrisSpots = null,
    IReadOnlyList<ClutterSpot>? ClutterSpotList = null,
    IReadOnlyList<DecorSpot>? DecorSpotList = null,
    PondLayout? Pond = null,
    BenchLayout? BenchPlace = null,
    IReadOnlyList<MapProp>? MapPropList = null,
    RiverLayout? River = null,
    EdgeLayout? Edge = null,
    IReadOnlyList<ResourceNode>? ResourceList = null)
{
    public const string Footbridge = "footbridge";

    /// <summary>Trees, rocks and ore to gather: only in a play space (32.3). The farm has none.</summary>
    public IReadOnlyList<ResourceNode> Resources => ResourceList ?? [];

    public IReadOnlyList<MapProp> MapProps => MapPropList ?? [];

    public const string HomeField = "field";

    public IReadOnlyList<DebrisSpot> Debris => DebrisSpots ?? [];

    public IReadOnlyList<ClutterSpot> ClutterSpots => ClutterSpotList ?? [];

    public IReadOnlyList<DecorSpot> DecorSpots => DecorSpotList ?? [];

    /// <summary>Half the size of a plot's tap diamond (SPEC §3.5).</summary>
    public const float PlotHalfWidth = 18.4f, PlotHalfHeight = 9.2f;

    /// <summary>The step between neighbouring plots along a row and along a column of the iso grid.</summary>
    public const float GridStepX = 36.8f, GridStepY = 18.4f;

    /// <summary>How far past the outer plots (in grid steps) a field's fence stands. The fence is drawn, walked round and, since 31.4, the crop bars are shown by it.</summary>
    public const float FenceMargin = 0.78f;

    /// <summary>Land on the far bank: no way there until the footbridge is mended.</summary>
    public bool AcrossRiver(LotLayout lot) => River is not null && lot.Centre.X > River.BridgeBox.Centre.X;

    public LotLayout? Lot(string key)
    {
        foreach (var lot in Lots) if (lot.Key == key) return lot;
        return null;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FarmLayout, Dictionary<string, PlotSpot>> PlotIndexes = new();

    /// <summary>The plot with this id (P30.11: a dictionary lookup, built once per layout, because the farm draw asks for every plot every frame).</summary>
    public PlotSpot? FindPlot(string plotId)
    {
        var index = PlotIndexes.GetValue(this, static layout =>
        {
            var map = new Dictionary<string, PlotSpot>(StringComparer.Ordinal);
            foreach (var field in layout.Fields.Values)
                foreach (var p in field.Plots) map.TryAdd(p.Id, p);
            return map;
        });
        return index.GetValueOrDefault(plotId);
    }
}
