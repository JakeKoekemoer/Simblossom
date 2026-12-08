using System.Globalization;
using System.Text.Json;
using Simblossom.Contracts;

namespace Simblossom.Infrastructure.Content;

/// <summary>
/// Reads content/farm-layout.json (the design's farm data) and content/farm-nav.json (walk blockers) into a
/// <see cref="FarmLayout"/>. Problems are reported with the file and the place, like every other content file.
/// </summary>
public static class FarmLayoutLoader
{
    public const string LayoutFile = "farm-layout.json";
    public const string NavFile = "farm-nav.json";

    public static FarmLayout Load(IContentSource source)
    {
        using var layoutDoc = Open(source, LayoutFile);
        using var navDoc = Open(source, NavFile);
        try
        {
            return Build(layoutDoc.RootElement, navDoc.RootElement) with { DebrisSpots = ReadDebris(source), ClutterSpotList = ReadClutter(source), DecorSpotList = ReadDecor(source), Pond = ReadPond(navDoc.RootElement), BenchPlace = ReadBench(navDoc.RootElement), MapPropList = ReadMapProps(navDoc.RootElement), River = ReadRiver(layoutDoc.RootElement, navDoc.RootElement), Edge = ReadEdge(layoutDoc.RootElement) };
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or FormatException or IndexOutOfRangeException)
        {
            throw new ContentException([$"{LayoutFile} / {NavFile}: {e.Message}"]);
        }
    }

    private static EdgeLayout? ReadEdge(JsonElement layout) =>
        layout.TryGetProperty("edge", out var edge) ? new EdgeLayout(Opt(edge, "inset"), Opt(edge, "spacing"), Opt(edge, "depth"), Opt(edge, "southInset"), Opt(edge, "southDepth")) : null;

    /// <summary>The east section and the footbridge (farm-layout.json) with the water to walk round (farm-nav.json). Optional.</summary>
    private static RiverLayout? ReadRiver(JsonElement layout, JsonElement nav)
    {
        if (!nav.TryGetProperty("river", out var river) || !layout.TryGetProperty("eastMap", out var map)) return null;
        var bridge = river.GetProperty("bridge");
        var foot = layout.GetProperty("footbridge");
        return new RiverLayout(Art(map), river.GetProperty("points").EnumerateArray().Select(Point).ToList(), Opt(river, "halfWidth"),
            BoxOf(foot.GetProperty("box")), Point(bridge.GetProperty("from")), Point(bridge.GetProperty("to")), Opt(bridge, "radius"),
            AssetKey(Str(foot, "broken"))!, AssetKey(Str(foot, "mended"))!);
    }

    /// <summary>The props lifted out of the base map (farm-nav.json "mapProps"), each with the y of the ground it stands on.</summary>
    private static List<MapProp> ReadMapProps(JsonElement nav)
    {
        var list = new List<MapProp>();
        if (!nav.TryGetProperty("mapProps", out var props)) return list;
        foreach (var p in props.EnumerateArray())
            list.Add(new MapProp(p.GetProperty("asset").GetString()!, new Box(Opt(p, "x"), Opt(p, "y"), Opt(p, "w"), Opt(p, "h")), Opt(p, "groundY")));
        return list;
    }

    /// <summary>The pond (the "pond" blocker of farm-nav.json) with its fishing spot and look-at point. Optional: without them there is no pond to fish.</summary>
    private static PondLayout? ReadPond(JsonElement nav)
    {
        if (!nav.GetProperty("blockers").TryGetProperty("pond", out var pond) || !nav.TryGetProperty("pondFishingSpot", out var spot) || !nav.TryGetProperty("pondLookAt", out var look)) return null;
        return new PondLayout(new Pt(Opt(pond, "cx"), Opt(pond, "cy")), Opt(pond, "rx"), Opt(pond, "ry"),
            new Pt(Opt(spot, "x"), Opt(spot, "y")), new Pt(Opt(look, "x"), Opt(look, "y")));
    }

    /// <summary>The bench's look-at point, facing, bell-flowers and visitor places (the "bench" entry of farm-nav.json). Optional.</summary>
    private static BenchLayout? ReadBench(JsonElement nav)
    {
        var bench = nav.GetProperty("bench");
        if (!bench.TryGetProperty("lookAt", out var look)) return null;
        Pt P(JsonElement e, string name) => new(Opt(e.GetProperty(name), "x"), Opt(e.GetProperty(name), "y"));
        List<Pt> Points(string name) => bench.GetProperty(name).EnumerateArray().Select(e => new Pt(Opt(e, "x"), Opt(e, "y"))).ToList();
        string facing = bench.TryGetProperty("facing", out var f) ? f.GetString() ?? "right" : "right";
        return new BenchLayout(new Pt(Opt(look, "x"), Opt(look, "y")), facing == "left", Points("flowers"), P(bench, "robin"), Points("butterfly"),
            P(bench, "hedgehogFrom"), P(bench, "hedgehogTo"), P(bench, "cat"));
    }

    /// <summary>The debris spots (content/farm-debris.json). The file is optional: without it the meadow is clear.</summary>
    private static List<DebrisSpot> ReadDebris(IContentSource source)
    {
        using var stream = source.Open("farm-debris.json");
        if (stream is null) return [];
        using var doc = JsonDocument.Parse(stream);
        var spots = new List<DebrisSpot>();
        foreach (var s in doc.RootElement.GetProperty("spots").EnumerateArray())
        {
            string kind = Str(s, "kind");
            if (kind is not ("rock" or "stump" or "mushrooms")) throw new InvalidOperationException($"debris spot kind '{kind}' must be rock, stump or mushrooms.");
            spots.Add(new DebrisSpot(Str(s, "id"), kind, (float)s.GetProperty("x").GetDouble(), (float)s.GetProperty("y").GetDouble()));
        }
        return spots;
    }

    /// <summary>The starting clutter spots (content/farm-clutter.json "spots"). The file is optional: without it the farm starts tidy.</summary>
    private static List<ClutterSpot> ReadClutter(IContentSource source)
    {
        using var stream = source.Open("farm-clutter.json");
        if (stream is null) return [];
        using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var spots = new List<ClutterSpot>();
        foreach (var s in doc.RootElement.GetProperty("spots").EnumerateArray())
        {
            string? lot = s.TryGetProperty("lot", out var l) ? l.GetString() : null;
            spots.Add(new ClutterSpot(Str(s, "id"), Str(s, "kind"), (float)s.GetProperty("x").GetDouble(), (float)s.GetProperty("y").GetDouble(), lot));
        }
        return spots;
    }

    /// <summary>The decor spots (content/farm-decor.json). The file is optional: without it there is nowhere to place anything.</summary>
    private static List<DecorSpot> ReadDecor(IContentSource source)
    {
        using var stream = source.Open("farm-decor.json");
        if (stream is null) return [];
        using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var spots = new List<DecorSpot>();
        foreach (var s in doc.RootElement.GetProperty("spots").EnumerateArray())
        {
            string? lot = s.TryGetProperty("lot", out var l) ? l.GetString() : null;
            bool wall = s.TryGetProperty("wall", out var w) && w.GetBoolean();
            spots.Add(new DecorSpot(Str(s, "id"), (float)s.GetProperty("x").GetDouble(), (float)s.GetProperty("y").GetDouble(), lot, wall));
        }
        return spots;
    }

    private static JsonDocument Open(IContentSource source, string name)
    {
        using var stream = source.Open(name) ?? throw new ContentException([$"{name}: the file is missing."]);
        try
        {
            return JsonDocument.Parse(stream, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            throw new ContentException([$"{name}: not valid JSON: {e.Message}"]);
        }
    }

    private static FarmLayout Build(JsonElement root, JsonElement nav)
    {
        var lotsJson = root.GetProperty("lots");

        // Fields: the home field's plots are the top-level "plots"; every other field takes its lot's plots.
        var fields = new Dictionary<string, FieldLayout>(StringComparer.Ordinal);
        foreach (var f in root.GetProperty("fields").EnumerateObject())
        {
            IReadOnlyList<PlotSpot> plots = f.Name == FarmLayout.HomeField
                ? Plots(root.GetProperty("plots"))
                : Plots(FindLot(lotsJson, f.Name).GetProperty("plots"));

            var fences = new Dictionary<int, FenceLevelArt>();
            foreach (var level in f.Value.GetProperty("fence").EnumerateObject())
                fences[int.Parse(level.Name, CultureInfo.InvariantCulture)] = new FenceLevelArt(Art(level.Value.GetProperty("back")), Art(level.Value.GetProperty("front")));

            fields[f.Name] = new FieldLayout(f.Name, Str(f.Value, "name"), Point(f.Value.GetProperty("sign")), Point(f.Value.GetProperty("c")), plots, fences);
        }

        var lots = new List<LotLayout>();
        foreach (var l in lotsJson.EnumerateArray())
        {
            var box = BoxOf(l.GetProperty("box"));
            // "pts" is the lot's outline relative to the top-left of its box.
            var polygon = Str(l, "pts").Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Split(','))
                .Select(p => new Pt(box.X + Num(p[0]), box.Y + Num(p[1])))
                .ToList();
            lots.Add(new LotLayout(
                Str(l, "key"), Str(l, "name"), Str(l, "kind") == "parcel", Point(l.GetProperty("c")), box, polygon,
                l.TryGetProperty("price", out var price) ? price.GetInt32() : 0,
                l.TryGetProperty("sign", out var sign) ? Point(sign) : null,
                l.TryGetProperty("overlay", out var overlay) ? AssetKey(overlay.GetString()) : null,
                Art(l.GetProperty("farm")),
                l.TryGetProperty("stars", out var stars) ? stars.GetInt32() : 0,
                l.TryGetProperty("starsText", out var starsText) ? starsText.GetString() : null));
        }

        var placement = root.GetProperty("buildingPlacement");
        var sparkles = root.GetProperty("sparkles");
        var buildings = new Dictionary<string, BuildingLayout>(StringComparer.Ordinal);
        foreach (var b in root.GetProperty("buildings").EnumerateObject())
        {
            var place = placement.GetProperty(b.Name);
            buildings[b.Name] = new BuildingLayout(b.Name, Str(b.Value, "name"), BoxOf(b.Value.GetProperty("box")),
                Point(place.GetProperty("origin")), (float)place.GetProperty("scale").GetDouble(), Point(sparkles.GetProperty(b.Name)));
        }

        var buildJson = root.GetProperty("build");
        var buildMenu = new List<BuildItemLayout>();
        foreach (var key in root.GetProperty("order").EnumerateArray())
        {
            var item = buildJson.GetProperty(key.GetString()!);
            buildMenu.Add(new BuildItemLayout(key.GetString()!, Str(item, "name"), Str(item, "effect"), item.GetProperty("cost").GetInt32(),
                Opt(item, "w"), Opt(item, "h"), Opt(item, "ax"), Opt(item, "ay"),
                item.TryGetProperty("img", out var img) ? AssetKey(img.GetString()) : null));
        }

        var blockers = new List<Blocker>();
        foreach (var b in nav.GetProperty("blockers").EnumerateObject())
        {
            if (b.Value.ValueKind == JsonValueKind.Array)
            {
                int i = 0;
                foreach (var shape in b.Value.EnumerateArray()) blockers.Add(Shape($"{b.Name}[{i++}]", shape));
            }
            else if (b.Value.ValueKind == JsonValueKind.Object)
            {
                blockers.Add(Shape(b.Name, b.Value));
            }
            // strings are notes about computed blockers (buildings, fences, placed objects)
        }

        var orderBox = blockers.FirstOrDefault(b => b.Label == "orderBox");
        return new FarmLayout(
            (float)root.GetProperty("W").GetDouble(), (float)root.GetProperty("H").GetDouble(),
            root.GetProperty("zoomSteps").EnumerateArray().Select(z => (float)z.GetDouble()).ToList(),
            fields, lots, buildings, buildMenu, blockers,
            nav.GetProperty("cellSize").GetInt32(),
            new Pt(Opt(nav.GetProperty("spawn"), "x"), Opt(nav.GetProperty("spawn"), "y")),
            new Pt(Opt(nav.GetProperty("bench"), "x"), Opt(nav.GetProperty("bench"), "y")),
            orderBox is null ? new Pt(1110, 525) : new Pt(orderBox.X, orderBox.Y));
    }

    private static JsonElement FindLot(JsonElement lots, string key)
    {
        foreach (var l in lots.EnumerateArray()) if (Str(l, "key") == key) return l;
        throw new KeyNotFoundException($"field '{key}' has no lot with that key.");
    }

    private static List<PlotSpot> Plots(JsonElement array) =>
        array.EnumerateArray().Select(p => new PlotSpot(Str(p, "id"), (float)p.GetProperty("c")[0].GetDouble(), (float)p.GetProperty("c")[1].GetDouble())).ToList();

    private static Blocker Shape(string label, JsonElement e) => Str(e, "shape") switch
    {
        "ellipse" => Blocker.Ellipse(label, Opt(e, "cx"), Opt(e, "cy"), Opt(e, "rx"), Opt(e, "ry")),
        "circle" => Blocker.Ellipse(label, Opt(e, "cx"), Opt(e, "cy"), Opt(e, "r"), Opt(e, "r")),
        "rect" => Blocker.Rect(label, Opt(e, "x"), Opt(e, "y"), Opt(e, "w"), Opt(e, "h")),
        var other => throw new FormatException($"blocker '{label}' has the unknown shape '{other}'."),
    };

    private static PlacedArt Art(JsonElement e) =>
        new(AssetKey(Str(e, "img"))!, new Box(Opt(e, "x"), Opt(e, "y"), Opt(e, "w"), Opt(e, "h")));

    /// <summary>"asset:farm/lots/farmland_east" → "farm/lots/farmland_east".</summary>
    private static string? AssetKey(string? reference) =>
        reference is null ? null : reference.StartsWith("asset:", StringComparison.Ordinal) ? reference[6..] : reference;

    private static Pt Point(JsonElement pair) => new((float)pair[0].GetDouble(), (float)pair[1].GetDouble());

    private static Box BoxOf(JsonElement four) => new((float)four[0].GetDouble(), (float)four[1].GetDouble(), (float)four[2].GetDouble(), (float)four[3].GetDouble());

    private static string Str(JsonElement e, string name) => e.GetProperty(name).GetString() ?? "";

    private static float Opt(JsonElement e, string name) => e.TryGetProperty(name, out var v) ? (float)v.GetDouble() : 0f;

    private static float Num(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
