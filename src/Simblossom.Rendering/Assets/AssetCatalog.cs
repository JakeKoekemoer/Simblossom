using System.Text.Json;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Assets;

/// <summary>Where asset bytes come from. The App reads its package; tests read the repo folder.</summary>
public interface IAssetSource
{
    /// <summary>Opens a package path such as "assets/crops/lettuce_s3.svg", or returns null when it does not exist.</summary>
    Stream? Open(string packagePath);
}

public enum AssetKind : byte { Svg, Raster }

/// <summary>One line of <c>assets/asset-manifest.json</c>.</summary>
public sealed record AssetEntry(string Key, string PackagePath, AssetKind Kind);

/// <summary>
/// Every asset by key (SPEC §5 step 2.5). SVGs are parsed and compiled on first use and kept; anything that
/// fails to load is replaced by <see cref="FallbackArt"/> and reported once through <see cref="AssetFailed"/>.
/// </summary>
public sealed class AssetCatalog
{
    public const string ManifestPath = "assets/asset-manifest.json";

    private readonly IAssetSource _source;
    private readonly Dictionary<string, AssetEntry> _byKey;
    private readonly Dictionary<string, DrawList> _drawLists = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failed = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    private AssetCatalog(IAssetSource source, List<AssetEntry> entries)
    {
        _source = source;
        Entries = entries;
        _byKey = new Dictionary<string, AssetEntry>(entries.Count, StringComparer.Ordinal);
        foreach (var e in entries) _byKey[e.Key] = e;
    }

    public IReadOnlyList<AssetEntry> Entries { get; }

    /// <summary>How many compiled draw lists are kept in memory (plain, recoloured and shadow art). They are never let go.</summary>
    public int CachedDrawLists
    {
        get { lock (_gate) return _drawLists.Count; }
    }

    /// <summary>How many parsed SVG documents are kept in memory (for recolouring). They are never let go.</summary>
    public int CachedDocuments
    {
        get { lock (_gate) return _documents.Count; }
    }

    /// <summary>Raised the first time a key cannot be loaded: (key, reason).</summary>
    public event Action<string, string>? AssetFailed;

    public IReadOnlyCollection<string> FailedKeys
    {
        get { lock (_gate) return _failed.ToArray(); }
    }

    public static AssetCatalog Load(IAssetSource source)
    {
        using var stream = source.Open(ManifestPath)
            ?? throw new InvalidOperationException($"The asset manifest '{ManifestPath}' is missing from the package.");

        using var json = JsonDocument.Parse(stream);
        if (!json.RootElement.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException($"'{ManifestPath}' has no \"assets\" list.");

        var entries = new List<AssetEntry>(assets.GetArrayLength());
        foreach (var item in assets.EnumerateArray())
        {
            string? key = item.TryGetProperty("key", out var k) ? k.GetString() : null;
            string? file = item.TryGetProperty("file", out var f) ? f.GetString() : null;
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(file))
                throw new InvalidOperationException($"'{ManifestPath}' has an entry without a key or a file.");

            string path = file.Replace('\\', '/');
            var kind = path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ? AssetKind.Svg : AssetKind.Raster;
            entries.Add(new AssetEntry(key, path, kind));
        }
        return new AssetCatalog(source, entries);
    }

    public bool Contains(string key) => _byKey.ContainsKey(key);

    /// <summary>Added to a key to draw the art as a one-colour silhouette.</summary>
    public const string ShadowSuffix = "!shadow";

    public AssetEntry? Find(string key) => _byKey.GetValueOrDefault(key);

    /// <summary>The compiled art for a key. Never throws and never returns an empty list: failures give fallback art.</summary>
    public DrawList GetDrawList(string key)
    {
        lock (_gate)
        {
            if (_drawLists.TryGetValue(key, out var cached)) return cached;
        }

        // The shape of something not found yet ("dishes/bread!shadow").
        if (key.EndsWith(ShadowSuffix, StringComparison.Ordinal))
        {
            var shadow = GetDocument(key[..^ShadowSuffix.Length]) is { } art ? DrawListCompiler.Compile(art, null, -1, Silhouette.Ink) : GetDrawList(key[..^ShadowSuffix.Length]);
            lock (_gate)
            {
                if (_drawLists.TryGetValue(key, out var raced)) return raced;
                _drawLists[key] = shadow;
            }
            return shadow;
        }

        // A recoloured piece of clothing ("farmer/top_oat@6"): the same art drawn with the swatch swapped in.
        if (key.IndexOf('@') is > 0 and var at && int.TryParse(key.AsSpan(at + 1), out int swatch))
            return GetRecoloured(key, key[..at], swatch);

        DrawList list;
        string? failure = null;
        try
        {
            list = LoadDrawList(key, out failure);
        }
        catch (Exception e) when (e is FormatException or IOException or InvalidOperationException)
        {
            failure = e.Message;
            list = FallbackArt.Create(key);
        }

        bool report = false;
        lock (_gate)
        {
            if (_drawLists.TryGetValue(key, out var raced)) return raced;
            _drawLists[key] = list;
            if (failure is not null) report = _failed.Add(key);
        }
        if (report) AssetFailed?.Invoke(key, failure!);
        return list;
    }

    private readonly Dictionary<string, SvgDocument> _documents = new(StringComparer.Ordinal);

    private DrawList GetRecoloured(string key, string baseKey, int swatch)
    {
        var list = FarmerColours.SwapFor(baseKey, swatch) is { } swap && GetDocument(baseKey) is { } doc
            ? DrawListCompiler.Compile(doc, null, -1, swap)
            : GetDrawList(baseKey); // nothing to swap: the plain art
        lock (_gate)
        {
            if (_drawLists.TryGetValue(key, out var raced)) return raced;
            _drawLists[key] = list;
        }
        return list;
    }

    /// <summary>The parsed document of a tintable SVG (cached), or null when it is missing or not an SVG. Compile it with tints and a pattern.</summary>
    public SvgDocument? GetDocument(string key)
    {
        lock (_gate)
        {
            if (_documents.TryGetValue(key, out var cached)) return cached;
        }
        if (!_byKey.TryGetValue(key, out var entry) || entry.Kind != AssetKind.Svg) return null;
        using var stream = _source.Open(entry.PackagePath);
        if (stream is null) return null;
        using var reader = new StreamReader(stream);
        var doc = SvgParser.Parse(reader.ReadToEnd());
        lock (_gate) _documents[key] = doc;
        return doc;
    }

    /// <summary>Opens a raster asset (the WebP backdrops), or null when it is missing.</summary>
    public Stream? OpenRaster(string key) =>
        _byKey.TryGetValue(key, out var entry) && entry.Kind == AssetKind.Raster ? _source.Open(entry.PackagePath) : null;

    /// <summary>Forgets a compiled list (the bitmap made from it stays in the bitmap cache).</summary>
    public void Release(string key)
    {
        lock (_gate) _drawLists.Remove(key);
    }

    private DrawList LoadDrawList(string key, out string? failure)
    {
        failure = null;
        if (!_byKey.TryGetValue(key, out var entry))
        {
            failure = "not in the asset manifest";
            return FallbackArt.Create(key);
        }
        if (entry.Kind != AssetKind.Svg)
        {
            failure = "not an SVG";
            return FallbackArt.Create(key);
        }

        using var stream = _source.Open(entry.PackagePath);
        if (stream is null)
        {
            failure = $"file '{entry.PackagePath}' is missing";
            return FallbackArt.Create(key);
        }

        using var reader = new StreamReader(stream);
        var list = DrawListCompiler.Compile(SvgParser.Parse(reader.ReadToEnd()));
        if (list.Ops.Count == 0)
        {
            failure = "the SVG draws nothing";
            return FallbackArt.Create(key);
        }
        return list;
    }
}
