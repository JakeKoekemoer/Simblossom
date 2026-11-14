using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Svg;

/// <summary>SB-12: tint slots, pattern groups, the colour maths and the buckets.</summary>
public class TintTests
{
    private const string Ns = "xmlns=\"http://www.w3.org/2000/svg\"";

    private static SvgDocument Parse(string body) => SvgParser.Parse($"<svg {Ns} viewBox=\"0 0 96 64\">{body}</svg>", out _);

    private const string Fish =
        "<path d=\"M0 0L10 0L10 10Z\" fill=\"#TINT1\" stroke=\"#5A4334\"/>" +
        "<path d=\"M20 0L30 0L30 10Z\" fill=\"#TINT2\"/>" +
        "<path d=\"M40 0L50 0L50 10Z\" fill=\"#123456\"/>" +
        "<g id=\"pattern_0\"><path d=\"M0 20L5 20L5 25Z\" fill=\"#111111\"/></g>" +
        "<g id=\"pattern_1\"><path d=\"M0 30L5 30L5 35Z\" fill=\"#222222\"/></g>" +
        "<g id=\"pattern_2\"><path d=\"M0 40L5 40L5 45Z\" fill=\"#333333\"/></g>";

    // ---- slot parsing ----

    [Fact]
    public void ThePlaceholderFills_AreTintSlots_AndKnownToTheParser()
    {
        var doc = SvgParser.Parse($"<svg {Ns} viewBox=\"0 0 96 64\">{Fish}</svg>", out var report);

        Assert.True(report.IsClean, report.ToString());
        Assert.Equal(new[] { 1, 2 }, doc.TintSlots.Order());
        var first = Assert.IsType<SvgShape>(doc.Root.Children[0]);
        Assert.Equal(SvgPaintKind.Tint, first.Style.Fill.Kind);
        Assert.Equal(1, first.Style.Fill.Slot);
    }

    [Fact]
    public void AnArtWithoutPlaceholders_HasNoSlots_AndNoVariants()
    {
        var doc = Parse("<path d=\"M0 0L5 0L5 5Z\" fill=\"#123456\"/>");
        Assert.Empty(doc.TintSlots);
        Assert.Empty(doc.Variants);
    }

    [Fact]
    public void ThePatternGroups_AreVariants_InOrder()
    {
        var doc = Parse(Fish);
        Assert.Equal(new[] { 0, 1, 2 }, doc.Variants);
        Assert.Equal(-1, SvgParser.ReadVariant("body"));
        Assert.Equal(-1, SvgParser.ReadVariant("pattern_x"));
        Assert.Equal(2, SvgParser.ReadVariant("pattern_2"));
    }

    // ---- bucket maths ----

    [Theory]
    [InlineData(0, 0)]
    [InlineData(14, 0)]
    [InlineData(15, 1)]
    [InlineData(359, 23)]
    [InlineData(360, 0)] // wraps
    [InlineData(375, 1)]
    [InlineData(-1, 23)]
    public void TheHue_IsQuantisedTo24Steps_AndWraps(int hue, int expectedStep) =>
        Assert.Equal(expectedStep, TintMath.Bucket(hue, 0, 0) / (TintMath.SaturationSteps * TintMath.LightnessSteps));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(24, 0)]
    [InlineData(25, 1)]
    [InlineData(74, 2)]
    [InlineData(75, 3)]
    [InlineData(100, 3)] // the top edge stays in the last bucket
    [InlineData(150, 3)]
    public void SaturationAndLightness_AreQuantisedTo4Steps(int percent, int step)
    {
        Assert.Equal(step, TintMath.Bucket(0, percent, 0) / TintMath.LightnessSteps % TintMath.SaturationSteps);
        Assert.Equal(step, TintMath.Bucket(0, 0, percent) % TintMath.LightnessSteps);
    }

    [Fact]
    public void ThereAre384Buckets_AndEveryColourFallsInRange()
    {
        Assert.Equal(384, TintMath.BucketCount);
        var seen = new HashSet<int>();
        for (int h = 0; h < 360; h += 5)
            for (int s = 0; s <= 100; s += 5)
                for (int l = 0; l <= 100; l += 5)
                {
                    int b = TintMath.Bucket(h, s, l);
                    Assert.InRange(b, 0, 383);
                    seen.Add(b);
                }
        Assert.Equal(384, seen.Count);
    }

    [Fact]
    public void TheCentreOfABucket_FallsBackInTheSameBucket()
    {
        for (int b = 0; b < TintMath.BucketCount; b++)
        {
            var (h, s, l) = TintMath.BucketCentre(b);
            Assert.Equal(b, TintMath.Bucket(h, s, l));
        }
    }

    // ---- colour maths ----

    [Theory]
    [InlineData(0, 100, 50, 255, 0, 0)]
    [InlineData(120, 100, 50, 0, 255, 0)]
    [InlineData(240, 100, 50, 0, 0, 255)]
    [InlineData(360, 100, 50, 255, 0, 0)]
    [InlineData(0, 0, 50, 128, 128, 128)]
    [InlineData(60, 100, 25, 128, 128, 0)]
    [InlineData(0, 0, 100, 255, 255, 255)]
    [InlineData(0, 0, 0, 0, 0, 0)]
    public void HslToRgb_GivesTheKnownColours(int h, int s, int l, int r, int g, int b) =>
        Assert.Equal(new SvgColor((byte)r, (byte)g, (byte)b), TintMath.HslToRgb(h, s, l));

    [Fact]
    public void Lightening_MixesTowardsWhite_ByTheFraction()
    {
        Assert.Equal(new SvgColor(46, 46, 46), TintMath.Lighten(SvgColor.Black, 0.18f));
        Assert.Equal(new SvgColor(255, 255, 255), TintMath.Lighten(new SvgColor(255, 255, 255), 0.18f));
        var set = TintSet.FromHsl(0, 0, 0);
        Assert.Equal(SvgColor.Black, set.Tint1);
        Assert.Equal(new SvgColor(46, 46, 46), set.Tint2);
    }

    // ---- compiling with tints ----

    private static IEnumerable<string> Fills(DrawList list) =>
        list.Ops.Where(o => o.FillColor is not null).Select(o => $"{(int)(o.FillColor!.Red * 255 + 0.5f):X2}{(int)(o.FillColor.Green * 255 + 0.5f):X2}{(int)(o.FillColor.Blue * 255 + 0.5f):X2}");

    [Fact]
    public void CompilingWithTwoTints_FillsTheSlotsWithThoseColours()
    {
        var doc = Parse(Fish);
        var tints = new TintSet(new SvgColor(0x10, 0x20, 0x30), new SvgColor(0xA0, 0xB0, 0xC0));

        var fills = Fills(DrawListCompiler.Compile(doc, tints, -1)).ToList();

        Assert.Contains("102030", fills);
        Assert.Contains("A0B0C0", fills);
        Assert.Contains("123456", fills); // a fixed fill stays as it was
    }

    [Fact]
    public void TheSameDocument_CompilesToDifferentlyColouredLists()
    {
        var doc = Parse(Fish);
        var red = Fills(DrawListCompiler.Compile(doc, TintSet.FromHsl(0, 80, 50), -1)).ToList();
        var blue = Fills(DrawListCompiler.Compile(doc, TintSet.FromHsl(220, 80, 50), -1)).ToList();
        Assert.NotEqual(red, blue);
    }

    [Fact]
    public void WithNoTints_ThePlaceholdersAreANeutralGrey_AndTheDefaultCompileStillDraws()
    {
        var doc = Parse(Fish);
        var list = DrawListCompiler.Compile(doc);
        Assert.Contains("B0B0B0", Fills(list));
    }

    // ---- patterns ----

    [Theory]
    [InlineData(0, "111111")]
    [InlineData(1, "222222")]
    [InlineData(2, "333333")]
    public void OnlyTheChosenPatternGroup_IsDrawn(int pattern, string expected)
    {
        var fills = Fills(DrawListCompiler.Compile(Parse(Fish), TintSet.FromHsl(10, 50, 50), pattern)).ToList();

        string[] all = ["111111", "222222", "333333"];
        Assert.Contains(expected, fills);
        foreach (string other in all.Where(a => a != expected)) Assert.DoesNotContain(other, fills);
    }

    [Fact]
    public void WithNoPattern_NoPatternGroupIsDrawn()
    {
        var fills = Fills(DrawListCompiler.Compile(Parse(Fish), TintSet.FromHsl(10, 50, 50), -1)).ToList();
        Assert.DoesNotContain("111111", fills);
        Assert.DoesNotContain("222222", fills);
        Assert.DoesNotContain("333333", fills);
    }

    // ---- the real art ----

    private static SvgDocument Real(string name) =>
        SvgParser.Parse(File.ReadAllText(Path.Combine(RepoPaths.Assets, "fish", name + ".svg")), out var report).Also(() => Assert.True(report.IsClean, report.ToString()));

    [Theory]
    [InlineData("body_slim")]
    [InlineData("body_round")]
    [InlineData("body_long")]
    [InlineData("body_big")]
    public void EachFishBody_HasBothTintSlots_AndThreePatterns_InA96By64Frame(string name)
    {
        var doc = Real(name);
        Assert.Equal(new SvgViewBox(0, 0, 96, 64), doc.ViewBox);
        Assert.Equal(new[] { 1, 2 }, doc.TintSlots.Order());
        Assert.Equal(new[] { 0, 1, 2 }, doc.Variants);
    }

    [Fact]
    public void TheGoldenBlossomCarp_HasFixedColours_AndIgnoresTheTint()
    {
        var doc = Real("blossom_carp");
        Assert.Empty(doc.TintSlots);
        Assert.Empty(doc.Variants);
        var a = Fills(DrawListCompiler.Compile(doc, TintSet.FromHsl(0, 90, 50), 1)).ToList();
        var b = Fills(DrawListCompiler.Compile(doc, TintSet.FromHsl(200, 20, 30), 2)).ToList();
        Assert.Equal(a, b);
        Assert.Contains("D9B25E", a);
        Assert.Contains("EE97A3", a);
    }

    [Fact]
    public void ARealBody_DrawsMoreWithAPatternThanWithout()
    {
        var doc = Real("body_round");
        int plain = DrawListCompiler.Compile(doc, TintSet.FromHsl(30, 60, 50), -1).Ops.Count;
        Assert.True(DrawListCompiler.Compile(doc, TintSet.FromHsl(30, 60, 50), 1).Ops.Count > plain);
        Assert.True(DrawListCompiler.Compile(doc, TintSet.FromHsl(30, 60, 50), 2).Ops.Count > plain);
    }
}

internal static class TestExtensions
{
    public static T Also<T>(this T value, Action action)
    {
        action();
        return value;
    }
}
