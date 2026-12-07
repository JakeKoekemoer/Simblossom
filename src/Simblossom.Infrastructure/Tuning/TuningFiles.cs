using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Simblossom.Contracts;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Infrastructure.Tuning;

/// <summary>One line of tuning-rules.json: which numbers of a file it covers and what the player sees for them.</summary>
internal sealed record TuningRule(
    string File, string Path, string Group, string Name, double Min, double Max,
    string? Dial, bool Inverse, double? Step, bool SkipZero, IReadOnlyList<string>? DialKeys);

/// <summary>Shares inside one object that must add up to a total.</summary>
internal sealed record BalanceRule(string File, string At, IReadOnlyList<string> Keys, int Total);

/// <summary>tuning-rules.json, read by hand (it is small, and the app is trimmed).</summary>
internal sealed class TuningRuleFile
{
    public required IReadOnlyList<string> Groups { get; init; }
    public required IReadOnlyList<TuningDial> Dials { get; init; }
    public required IReadOnlyList<BalanceRule> Balance { get; init; }
    public required HashSet<string> Partial { get; init; }
    public required HashSet<string> Ignore { get; init; }
    public required IReadOnlyList<TuningRule> Rules { get; init; }

    public static TuningRuleFile Read(IContentSource source)
    {
        var root = TuningFiles.Parse(source, "tuning-rules.json")
                   ?? throw new ContentException(["tuning-rules.json: the file is missing."]);
        static IEnumerable<string> Strings(JsonNode? n) => n!.AsArray().Select(x => (string)x!);
        return new TuningRuleFile
        {
            Groups = Strings(root["groups"]).ToList(),
            Dials = root["dials"]!.AsArray().Select(d => new TuningDial((string)d!["id"]!, (string)d["name"]!)).ToList(),
            Balance = root["balance"]!.AsArray().Select(b => new BalanceRule((string)b!["file"]!, (string)b["at"]!, Strings(b["keys"]).ToList(), (int)b["total"]!)).ToList(),
            Partial = Strings(root["partial"]).ToHashSet(StringComparer.Ordinal),
            Ignore = Strings(root["ignore"]).ToHashSet(StringComparer.Ordinal),
            Rules = root["rules"]!.AsArray().Select(r => new TuningRule(
                (string)r!["file"]!, (string)r["path"]!, (string)r["group"]!, (string)r["name"]!, (double)r["min"]!, (double)r["max"]!,
                (string?)r["dial"], (bool?)r["inverse"] ?? false, (double?)r["step"], (bool?)r["skipZero"] ?? false,
                r["dialKeys"] is { } keys ? Strings(keys).ToList() : null)).ToList(),
        };
    }
}

/// <summary>A number found in a content file: where it is written and what its neighbours are called.</summary>
internal sealed record Leaf(string Pattern, string Path, IReadOnlyList<string> Labels, string LastKey, JsonNode Parent, int Index)
{
    private JsonNode Node => Parent is JsonArray a ? a[Index]! : Parent[LastKey]!;

    public double Value => double.Parse(Node.ToJsonString(), CultureInfo.InvariantCulture);

    public void Write(double value)
    {
        JsonNode node = value == Math.Floor(value) ? JsonValue.Create((long)value) : JsonValue.Create(value);
        if (Parent is JsonArray a) a[Index] = node;
        else Parent[LastKey] = node;
    }
}

internal static class TuningFiles
{
    private static readonly JsonDocumentOptions Lenient = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static JsonNode? Parse(IContentSource source, string name)
    {
        using var stream = source.Open(name);
        if (stream is null) return null;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        ReadOnlySpan<byte> bytes = copy.ToArray();
        if (bytes.StartsWith(Encoding.UTF8.Preamble)) bytes = bytes[3..];
        return JsonNode.Parse(bytes, documentOptions: Lenient);
    }

    /// <summary>Every number in a file, in file order.</summary>
    public static IEnumerable<Leaf> Numbers(JsonNode root) => Walk(root, "", "", []);

    private static IEnumerable<Leaf> Walk(JsonNode node, string pattern, string path, IReadOnlyList<string> labels)
    {
        if (node is JsonObject obj)
        {
            foreach (var (key, child) in obj.ToList())
            {
                if (child is null) continue;
                string p = pattern.Length == 0 ? key : pattern + "." + key;
                string k = path.Length == 0 ? key : path + "." + key;
                if (IsNumber(child)) yield return new Leaf(p, k, labels, key, obj, -1);
                else
                    foreach (var leaf in Walk(child, p, k, labels))
                        yield return leaf;
            }
        }
        else if (node is JsonArray array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                var child = array[i];
                if (child is null) continue;
                var (id, label) = Describe(child, i);
                string p = pattern + "[]", k = $"{path}[{id}]";
                var more = labels.Append(label).ToList();
                if (IsNumber(child)) yield return new Leaf(p, k, more, "", array, i);
                else
                    foreach (var leaf in Walk(child, p, k, more))
                        yield return leaf;
            }
        }
    }

    private static bool IsNumber(JsonNode n) => n is JsonValue v && v.GetValueKind() == JsonValueKind.Number;

    /// <summary>How an element of a list is told apart in a key, and what the player reads for it.</summary>
    private static (string Id, string Label) Describe(JsonNode element, int index)
    {
        string ordinal = (index + 1).ToString(CultureInfo.InvariantCulture);
        if (element is not JsonObject o) return (index.ToString(CultureInfo.InvariantCulture), ordinal);
        string? Text(string key) => o[key] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? (string)v! : null;
        string? Whole(string key) => o[key] is { } n && IsNumber(n) ? n.ToJsonString() : null;

        // Building, fence and bench levels read as "Lv 2"; a rod is known by its name.
        if (Whole("level") is { } level) return (level, o["biteWindowBonusMs"] is not null && Text("name") is { } rod ? rod : "Lv " + level);
        string? id = Text("id") ?? Text("key") ?? Text("item") ?? Whole("id") ?? Whole("number");
        if (id is null) return (index.ToString(CultureInfo.InvariantCulture), ordinal);
        string label = Text("name") ?? (Whole("id") is not null || Whole("number") is not null ? id : Pretty(id));
        return (id, label);
    }

    /// <summary>"cafe_owner" → "Cafe owner", "VeryRare" → "Very rare".</summary>
    public static string Pretty(string id)
    {
        var text = new StringBuilder();
        for (int i = 0; i < id.Length; i++)
        {
            char c = id[i];
            if (c == '_') text.Append(' ');
            else if (i > 0 && char.IsUpper(c) && char.IsLower(id[i - 1])) text.Append(' ').Append(char.ToLowerInvariant(c));
            else text.Append(i == 0 ? char.ToUpperInvariant(c) : c);
        }
        return text.ToString();
    }
}
