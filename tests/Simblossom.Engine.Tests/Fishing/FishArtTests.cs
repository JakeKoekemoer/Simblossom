using System.Text.Json;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>SB-8/SB-12: the art keys in fish.json resolve in asset-manifest.json now that the art exists.</summary>
public class FishArtTests
{
    private static HashSet<string> ManifestKeys()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Simblossom.sln"))) dir = dir.Parent;
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "assets", "asset-manifest.json")));
        return manifest.RootElement.GetProperty("assets").EnumerateArray().Select(a => a.GetProperty("key").GetString()!).ToHashSet();
    }

    [Fact]
    public void EveryShapeFamily_AndTheFixedArt_ResolveInTheManifest()
    {
        var keys = ManifestKeys();
        foreach (var (family, key) in Farm.Content.Fish.Shapes) Assert.True(keys.Contains(key), $"{family}: {key}");
        Assert.Contains(Simblossom.Domain.Fishing.FishRules.FixedColourArt, keys);
    }

    [Fact]
    public void EverySpecies_HasAnArtKey_ThatResolves()
    {
        var keys = ManifestKeys();
        foreach (var species in Farm.Content.Fish.Species) Assert.Contains(Farm.Content.Fish.ArtKey(species), keys);
    }

    [Fact]
    public void OnlyTheGoldenCarp_UsesFixedColours()
    {
        Assert.Equal(["blossom"], Farm.Content.Fish.Species.Where(s => s.FixedColours).Select(s => s.Id));
    }
}
