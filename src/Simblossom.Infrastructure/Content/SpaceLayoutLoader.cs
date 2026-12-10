using System.Text.Json;
using Simblossom.Contracts;

namespace Simblossom.Infrastructure.Content;

/// <summary>
/// 32.3: reads content/spaces.json into the play spaces (forest, quarry, iron mine and whatever is added later). Each becomes a
/// <see cref="FarmLayout"/> with no fields, lots or buildings, so the farm's walking, camera and targets work in it unchanged.
/// Problems are reported with the file and the space, like every other content file.
/// </summary>
public static class SpaceLayoutLoader
{
    public const string File = "spaces.json";

    public static IReadOnlyList<PlaySpace> Load(IContentSource source)
    {
        using var stream = source.Open(File);
        if (stream is null) return [];   // optional: a build without the file simply has no places to walk
        JsonDocument doc;
        try { doc = JsonDocument.Parse(stream, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException e) { throw new ContentException([$"{File}: not valid JSON: {e.Message}"]); }

        using (doc)
        {
            var spaces = new List<PlaySpace>();
            var problems = new List<string>();
            foreach (var s in doc.RootElement.GetProperty("spaces").EnumerateArray())
            {
                string id = s.TryGetProperty("id", out var idElement) ? idElement.GetString() ?? "" : "";
                try { spaces.Add(Build(s)); }
                catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or FormatException)
                {
                    problems.Add($"{File}: space '{id}': {e.Message}");
                }
            }
            foreach (var group in spaces.GroupBy(p => p.Id).Where(g => g.Count() > 1)) problems.Add($"{File}: space '{group.Key}' appears twice.");
            if (problems.Count > 0) throw new ContentException(problems);
            return spaces;
        }
    }

    private static PlaySpace Build(JsonElement s)
    {
        string id = Str(s, "id");
        var cliff = s.TryGetProperty("cliff", out var c)
            ? new CliffArc(Num(c, "cx"), Num(c, "cy"), Num(c, "rx"), Num(c, "ry"), Num(c, "thickness"), Num(c, "start"), Num(c, "end"))
            : null;

        var resources = new List<ResourceNode>();
        foreach (var r in s.GetProperty("resources").EnumerateArray())
        {
            string kind = Str(r, "kind");
            if (kind is not (ResourceNode.Tree or ResourceNode.Rock or ResourceNode.Ore)) throw new InvalidOperationException($"resource '{Str(r, "id")}' has kind '{kind}'; use tree, rock or ore.");
            resources.Add(new ResourceNode(Str(r, "id"), kind, Num(r, "x"), Num(r, "y"), Str(r, "art"), r.TryGetProperty("spentArt", out var spent) ? spent.GetString() : null));
        }
        if (resources.Select(r => r.Id).Distinct().Count() != resources.Count) throw new InvalidOperationException("two resources share an id.");

        var blockers = new List<Blocker>();
        if (s.TryGetProperty("blockers", out var extra))
            foreach (var b in extra.EnumerateArray())
                blockers.Add(Str(b, "shape") == "ellipse"
                    ? Blocker.Ellipse(Str(b, "label"), Num(b, "cx"), Num(b, "cy"), Num(b, "rx"), Num(b, "ry"))
                    : Blocker.Rect(Str(b, "label"), Num(b, "x"), Num(b, "y"), Num(b, "w"), Num(b, "h")));
        if (cliff is not null) blockers.AddRange(cliff.Blockers("cliff"));

        var edge = s.TryGetProperty("edge", out var e)
            ? new EdgeLayout(Num(e, "inset"), Num(e, "spacing"), Num(e, "depth"), Opt(e, "southInset"), Opt(e, "southDepth"))
            : null;

        float width = Num(s, "width"), height = Num(s, "height");
        var spawn = new Pt(Num(s.GetProperty("spawn"), "x"), Num(s.GetProperty("spawn"), "y"));
        if (spawn.X < 0 || spawn.X > width || spawn.Y < 0 || spawn.Y > height) throw new InvalidOperationException("the spawn point is outside the map.");

        var layout = new FarmLayout(
            width, height,
            s.GetProperty("zoomSteps").EnumerateArray().Select(z => (float)z.GetDouble()).ToList(),
            new Dictionary<string, FieldLayout>(StringComparer.Ordinal), [], new Dictionary<string, BuildingLayout>(StringComparer.Ordinal), [], blockers,
            s.GetProperty("cellSize").GetInt32(), spawn,
            Bench: new Pt(0, 0), OrderBox: new Pt(0, 0),
            Edge: edge, ResourceList: resources);

        var scenery = new List<SceneryPiece>();
        if (s.TryGetProperty("scenery", out var pieces))
            foreach (var p in pieces.EnumerateArray())
                scenery.Add(new SceneryPiece(Str(p, "art"), Num(p, "x"), Num(p, "y"), p.TryGetProperty("scale", out var scale) ? (float)scale.GetDouble() : 1));
        string? backdrop = s.TryGetProperty("backdrop", out var picture) ? picture.GetString() : null;

        int startZoom = s.TryGetProperty("startZoom", out var z) ? z.GetInt32() : 2;
        return new PlaySpace(id, Str(s, "name"), layout, resources, cliff, Str(s, "ground"), backdrop, scenery,
            Math.Clamp(startZoom, 0, layout.ZoomSteps.Count - 1));
    }

    private static string Str(JsonElement e, string name) => e.GetProperty(name).GetString() ?? "";

    private static float Num(JsonElement e, string name) => (float)e.GetProperty(name).GetDouble();

    private static float Opt(JsonElement e, string name) => e.TryGetProperty(name, out var v) ? (float)v.GetDouble() : 0f;
}
