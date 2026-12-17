using System.Text;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Assets;

public class AssetCatalogTests
{
    /// <summary>Reads package paths ("assets/…") straight from the repo folder.</summary>
    private sealed class RepoSource : IAssetSource
    {
        public Stream? Open(string packagePath)
        {
            string full = Path.Combine(RepoPaths.Root, packagePath.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(full) ? File.OpenRead(full) : null;
        }
    }

    private sealed class MemorySource(Dictionary<string, string> files) : IAssetSource
    {
        public List<string> Opened { get; } = [];

        public Stream? Open(string packagePath)
        {
            Opened.Add(packagePath);
            return files.TryGetValue(packagePath, out var text) ? new MemoryStream(Encoding.UTF8.GetBytes(text)) : null;
        }
    }

    private const string Circle = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><circle cx=\"5\" cy=\"5\" r=\"4\" fill=\"#5E8050\"/></svg>";

    private static string Manifest(params (string Key, string File)[] entries) =>
        "{\"version\":1,\"assets\":[" +
        string.Join(",", entries.Select(e => $"{{\"key\":\"{e.Key}\",\"file\":\"{e.File}\",\"present\":true}}")) + "]}";

    private static readonly AssetCatalog Real = AssetCatalog.Load(new RepoSource());

    [Fact]
    public void RealManifest_ListsAllTheAssets()
    {
        // 345 design assets + the derived base map (Appendix E1) + 10 creator icons added when the character creator was redesigned (12 Nov) + 6 clutter props (SB-18) + 6 decoration props (SB-19) + 4 props lifted out of the base map (P15.6).
        // SB-9 added farmer/item_rod and ui/icons/rod (two SVGs); SB-12 added the five fish bodies under fish/.
        // Phase 17 added sixteen authored farmer pieces (four tops, three bottoms, two shoes, three hats, four held items; scripts/art/gen-farmer-pieces.js).
        // Phase 19 added Grandpa for the practice farm: short grey hair, a moustache, a walking stick and portraits/grandpa (scripts/art/gen-farmer-pieces.js).
        // 0.2.0 added 86 (Appendix E6): 23 dish icons, star and recipe card, 2 sprinklers, the Chef, 5 inn levels, 2 village overlays,
        // the east map, 2 footbridges, 4 lot overlays, 4 farmland overlays and 40 fence halves.
        Assert.Equal(518, Real.Entries.Count);   // + the Foreman's portrait (32.2), + 17 pieces of the approved quarry and iron mine (10 Dec 2026)
        Assert.Equal(515, Real.Entries.Count(e => e.Kind == AssetKind.Svg));
        Assert.Equal(3, Real.Entries.Count(e => e.Kind == AssetKind.Raster));
    }

    [Fact]
    public void RealManifest_KeysAreUnique_AndEveryFileExists()
    {
        Assert.Equal(Real.Entries.Count, Real.Entries.Select(e => e.Key).Distinct(StringComparer.Ordinal).Count());

        var missing = Real.Entries
            .Where(e => !File.Exists(Path.Combine(RepoPaths.Root, e.PackagePath.Replace('/', Path.DirectorySeparatorChar))))
            .Select(e => e.Key)
            .ToArray();
        Assert.Empty(missing);
    }

    [Fact]
    public void RealManifest_EverySvgFileOnDisk_HasAnEntry()
    {
        var files = RepoPaths.AllSvgFiles().Select(f => "assets/" + RepoPaths.Relative(f)).ToHashSet(StringComparer.Ordinal);
        var listed = Real.Entries.Where(e => e.Kind == AssetKind.Svg).Select(e => e.PackagePath).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(files.Except(listed));
        Assert.Empty(listed.Except(files));
    }

    [Fact]
    public void RealCatalog_EverySvgLoads_WithNoFallbacks()
    {
        var catalog = AssetCatalog.Load(new RepoSource());
        var failures = new List<string>();
        catalog.AssetFailed += (key, reason) => failures.Add($"{key}: {reason}");

        foreach (var entry in catalog.Entries.Where(e => e.Kind == AssetKind.Svg))
            Assert.NotEmpty(catalog.GetDrawList(entry.Key).Ops);

        Assert.Empty(failures);
        Assert.Empty(catalog.FailedKeys);
    }

    [Fact]
    public void RealCatalog_HasTheKeysTheSpecNames()
    {
        string[] expected =
        [
            "scenes/farm_world_map_nobuildings", "farmer/shadow", "farmer/skin_0", "farmer/face_woman",
            "farmer/hairf_short_0", "farmer/item_can", "brand/logo",
        ];

        Assert.All(expected, key => Assert.True(Real.Contains(key), key));
    }

    [Fact]
    public void DrawList_IsParsedOnce_ThenServedFromMemory()
    {
        var source = new MemorySource(new()
        {
            ["assets/asset-manifest.json"] = Manifest(("props/bush", "assets/props/bush.svg")),
            ["assets/props/bush.svg"] = Circle,
        });
        var catalog = AssetCatalog.Load(source);

        var a = catalog.GetDrawList("props/bush");
        var b = catalog.GetDrawList("props/bush");

        Assert.Same(a, b);
        Assert.Equal(1, source.Opened.Count(p => p.EndsWith("bush.svg", StringComparison.Ordinal)));
    }

    [Fact]
    public void ItCountsWhatItKeepsInMemory()
    {
        var source = new MemorySource(new()
        {
            ["assets/asset-manifest.json"] = Manifest(("props/bush", "assets/props/bush.svg"), ("props/tree", "assets/props/tree.svg")),
            ["assets/props/bush.svg"] = Circle,
            ["assets/props/tree.svg"] = Circle,
        });
        var catalog = AssetCatalog.Load(source);
        Assert.Equal((0, 0), (catalog.CachedDrawLists, catalog.CachedDocuments));

        catalog.GetDrawList("props/bush");
        catalog.GetDrawList("props/tree");
        catalog.GetDrawList("props/bush");
        catalog.GetDocument("props/tree");

        Assert.Equal(2, catalog.CachedDrawLists);
        Assert.Equal(1, catalog.CachedDocuments);
    }

    [Fact]
    public void MissingFile_GivesFallbackArt_AndReportsOnce()
    {
        var source = new MemorySource(new()
        {
            ["assets/asset-manifest.json"] = Manifest(("props/bush", "assets/props/bush.svg")),
        });
        var catalog = AssetCatalog.Load(source);
        var reports = new List<string>();
        catalog.AssetFailed += (key, _) => reports.Add(key);

        var first = catalog.GetDrawList("props/bush");
        var second = catalog.GetDrawList("props/bush");

        Assert.NotEmpty(first.Ops);
        Assert.Same(first, second);
        Assert.Equal(["props/bush"], reports);
        Assert.Contains("props/bush", catalog.FailedKeys);
    }

    [Fact]
    public void UnknownKey_GivesFallbackArt_AndReportsOnce()
    {
        var catalog = AssetCatalog.Load(new MemorySource(new() { ["assets/asset-manifest.json"] = Manifest() }));
        var reports = new List<string>();
        catalog.AssetFailed += (key, _) => reports.Add(key);

        Assert.NotEmpty(catalog.GetDrawList("crops/dragonfruit_s9").Ops);
        Assert.NotEmpty(catalog.GetDrawList("crops/dragonfruit_s9").Ops);

        Assert.Single(reports);
    }

    [Fact]
    public void BrokenSvg_GivesFallbackArt()
    {
        var source = new MemorySource(new()
        {
            ["assets/asset-manifest.json"] = Manifest(("ui/icon_x", "assets/ui/icon_x.svg")),
            ["assets/ui/icon_x.svg"] = "<svg><path",
        });
        var catalog = AssetCatalog.Load(source);

        var list = catalog.GetDrawList("ui/icon_x");

        Assert.NotEmpty(list.Ops);
        Assert.Contains("ui/icon_x", catalog.FailedKeys);
    }

    [Fact]
    public void MissingManifest_Throws_WithAUsefulMessage()
    {
        var e = Assert.Throws<InvalidOperationException>(() => AssetCatalog.Load(new MemorySource(new())));

        Assert.Contains("asset-manifest.json", e.Message);
    }

    [Fact]
    public void ManifestFilePaths_BecomePackagePaths()
    {
        var entry = Real.Entries.Single(e => e.Key == "scenes/village_map");

        Assert.Equal("assets/scenes/village_map.svg", entry.PackagePath);
    }

    [Theory]
    [InlineData("crops/anything_s1", -48f, -130f, 96f, 156f)]
    [InlineData("farmer/hat_new", -54f, -110f, 110f, 122f)]
    [InlineData("ui/icon_new", 0f, 0f, 48f, 48f)]
    [InlineData("tiles/soil_new", -47.4f, -10.2f, 94.6f, 70.4f)]
    public void FallbackArt_UsesTheFootprintOfTheKeysFamily(string key, float x, float y, float w, float h)
    {
        var list = FallbackArt.Create(key);

        Assert.Equal(new SvgViewBox(x, y, w, h), list.ViewBox);
        Assert.NotEmpty(list.Ops);
    }

    [Fact]
    public void FallbackArt_UsesInkOutlines_AndPaletteFills()
    {
        var prop = FallbackArt.Create("props/unknown").Ops[0];
        var fence = FallbackArt.Create("farm/fences/fence_home_9_f").Ops[0];

        // Ink #5A4334 at 1.6 units with round joins (Appendix E4).
        Assert.Equal(1.6f, prop.StrokeWidth, 3);
        Assert.Equal(0x5A / 255f, prop.StrokeColor!.Red, 2);
        Assert.Equal(Microsoft.Maui.Graphics.LineJoin.Round, prop.Join);
        // Timber #9C7650 for fences.
        Assert.Equal(0x9C / 255f, fence.FillColor!.Red, 2);
    }
}
