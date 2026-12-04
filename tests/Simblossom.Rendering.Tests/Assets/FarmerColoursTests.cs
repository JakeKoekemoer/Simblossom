using System.Text.RegularExpressions;
using Simblossom.Domain.State;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Assets;

/// <summary>Every piece of clothing and every held item can be recoloured with the same ten swatches, without changing the approved art.</summary>
public class FarmerColoursTests
{
    private sealed class RepoSource : IAssetSource
    {
        public Stream? Open(string packagePath)
        {
            string full = Path.Combine(RepoPaths.Root, packagePath.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(full) ? File.OpenRead(full) : null;
        }
    }

    private static readonly AssetCatalog Real = AssetCatalog.Load(new RepoSource());

    private static readonly string[] PiecePrefixes = ["top_", "legs_", "shoes_", "hat_", "item_"];

    private static IEnumerable<string> PieceKeys() =>
        Directory.EnumerateFiles(Path.Combine(RepoPaths.Assets, "farmer"), "*.svg")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .Where(n => PiecePrefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal)))
            .OrderBy(n => n, StringComparer.Ordinal)
            .Select(n => "farmer/" + n);

    private static SvgColor Hex(string hex) => new(Convert.ToByte(hex[1..3], 16), Convert.ToByte(hex[3..5], 16), Convert.ToByte(hex[5..7], 16));

    [Fact]
    public void ThereAreTenSwatches_WithDistinctNamesAndColours_AsManyAsTheLookAllows()
    {
        Assert.Equal(FarmerLook.ColourCount, FarmerColours.Palette.Length);
        Assert.Equal(FarmerColours.Palette.Length, FarmerColours.Palette.Select(p => p.Name).Distinct().Count());
        Assert.Equal(FarmerColours.Palette.Length, FarmerColours.Palette.Select(p => p.Colour).Distinct().Count());
    }

    [Fact]
    public void EveryPieceOfClothingAndEveryHeldItem_CanBeRecoloured()
    {
        var keys = PieceKeys().ToList();

        Assert.NotEmpty(keys);
        Assert.All(keys, key => Assert.True(FarmerColours.CanRecolour(key), key + " has no colour rule"));
    }

    [Fact]
    public void EveryRule_NamesColoursThatReallyAreInItsArt()
    {
        foreach (string key in PieceKeys())
        {
            string svg = File.ReadAllText(Path.Combine(RepoPaths.Assets, key.Replace('/', Path.DirectorySeparatorChar) + ".svg"));
            var present = Regex.Matches(svg, "#[0-9A-Fa-f]{6}").Select(m => Hex(m.Value)).ToHashSet();
            var rule = FarmerColours.RuleFor(key)!;

            Assert.Contains(rule.Main, present);
            Assert.All(rule.Shades, shade => Assert.Contains(shade, present));
        }
    }

    [Fact]
    public void TheKey_IsUnchangedForTheOriginalColour_AndForArtThatIsNotRecoloured()
    {
        Assert.Equal("farmer/top_oat", FarmerColours.Key("farmer/top_oat", -1));
        Assert.Equal("farmer/top_oat@6", FarmerColours.Key("farmer/top_oat", 6));
        Assert.Equal("farmer/skin_2", FarmerColours.Key("farmer/skin_2", 6));
        Assert.Equal("farmer/hairf_short_0", FarmerColours.Key("farmer/hairf_short_0", 3));
        Assert.Equal("farmer/top_oat", FarmerColours.Key("farmer/top_oat", 99)); // not a swatch
    }

    [Fact]
    public void ARecolouredKey_DrawsTheMainColourInTheSwatch_AndKeepsTheOutline()
    {
        var plain = Real.GetDrawList("farmer/legs_olive");
        var green = Real.GetDrawList(FarmerColours.Key("farmer/legs_olive", 3));
        var swatch = FarmerColours.Palette[3].Colour;

        Assert.Equal(plain.Ops.Count, green.Ops.Count);
        bool main = false;
        for (int i = 0; i < plain.Ops.Count; i++)
        {
            Assert.Equal(plain.Ops[i].StrokeColor, green.Ops[i].StrokeColor); // the outline is unchanged
            if (plain.Ops[i].FillColor != green.Ops[i].FillColor)
            {
                main = true;
                var now = green.Ops[i].FillColor!;
                Assert.True(Math.Abs(now.Red * 255 - swatch.R) < 1.1 && Math.Abs(now.Green * 255 - swatch.G) < 1.1 && Math.Abs(now.Blue * 255 - swatch.B) < 1.1);
            }
        }
        Assert.True(main, "no fill took the swatch colour");
    }

    [Fact]
    public void EveryPiece_LooksDifferentInASwatch_SoTheChoiceAlwaysShows()
    {
        foreach (string key in PieceKeys())
        {
            var plain = Real.GetDrawList(key);
            var other = Real.GetDrawList(FarmerColours.Key(key, 5));

            bool changed = plain.Ops.Select((op, i) => op.FillColor != other.Ops[i].FillColor || op.StrokeColor != other.Ops[i].StrokeColor).Any(x => x);
            Assert.True(changed, key + " does not change colour");
        }
    }

    [Fact]
    public void EachSwatchGivesItsOwnDrawing_AndAKeyIsCompiledOnce()
    {
        var a = Real.GetDrawList(FarmerColours.Key("farmer/hat_straw", 1));
        var b = Real.GetDrawList(FarmerColours.Key("farmer/hat_straw", 5));

        Assert.NotEqual(a.Ops[0].FillColor, b.Ops[0].FillColor);
        Assert.Same(a, Real.GetDrawList(FarmerColours.Key("farmer/hat_straw", 1)));
    }

    [Fact]
    public void TheSharedFrame_IsKept_WhateverTheColour()
    {
        var plain = Real.GetDrawList("farmer/legs_denim");
        var green = Real.GetDrawList(FarmerColours.Key("farmer/legs_denim", 4));

        Assert.Equal(plain.ViewBox, green.ViewBox);
    }
}
