using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Svg;

/// <summary>
/// The character creator can recolour any piece of clothing without changing the approved art: a swap puts a chosen colour in place of
/// the piece's main colour and keeps its shades one step darker (or lighter) in the new colour.
/// </summary>
public class ColourSwapTests
{
    private const string Ns = "xmlns=\"http://www.w3.org/2000/svg\"";

    private static readonly SvgColor Oat = new(0xEA, 0xDB, 0xC0), OatShade = new(0xB7, 0xAB, 0x96), Outline = new(0x5A, 0x43, 0x34);
    private static readonly SvgColor Blue = new(0x4C, 0x5E, 0x86);

    private static double Lightness(SvgColor c)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B)) / 255.0, min = Math.Min(c.R, Math.Min(c.G, c.B)) / 255.0;
        return (max + min) / 2;
    }

    private static double Hue(SvgColor c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        if (d < 1e-9) return 0;
        double h = max == r ? ((g - b) / d) % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return (h * 60 + 360) % 360;
    }

    [Fact]
    public void TheMainColour_BecomesTheChosenColour_Exactly()
    {
        var swap = ColourSwap.Build(new SwapRule(Oat, [OatShade]), Blue);

        Assert.Equal(Blue, swap[Oat]);
    }

    [Fact]
    public void AShade_StaysDarkerThanTheMain_AndInTheChosenHue()
    {
        var swap = ColourSwap.Build(new SwapRule(Oat, [OatShade]), Blue);

        Assert.True(Lightness(swap[OatShade]) < Lightness(Blue));
        double difference = Math.Abs(Hue(swap[OatShade]) - Hue(Blue));
        Assert.True(Math.Min(difference, 360 - difference) < 6, $"hue differs by {difference}");
    }

    [Fact]
    public void OnlyTheMainAndItsShades_AreListed_SoTheOutlineIsNeverTouched()
    {
        var swap = ColourSwap.Build(new SwapRule(Oat, [OatShade]), Blue);

        Assert.Equal(2, swap.Count);
        Assert.DoesNotContain(Outline, swap.Keys);
    }

    [Fact]
    public void ASwapToTheSameColour_ChangesNothing()
    {
        var swap = ColourSwap.Build(new SwapRule(Oat, [OatShade]), Oat);

        Assert.Equal(Oat, swap[Oat]);
        Assert.Equal(OatShade, swap[OatShade]);
    }

    [Fact]
    public void AShadeNeverGoesBlackOrWhite_EvenOnAnExtremeColour()
    {
        var swap = ColourSwap.Build(new SwapRule(Oat, [OatShade]), new SvgColor(0, 0, 0));

        Assert.InRange(Lightness(swap[OatShade]), 0.0, 0.5);
        var white = ColourSwap.Build(new SwapRule(Oat, [OatShade]), new SvgColor(255, 255, 255));
        Assert.True(Lightness(white[OatShade]) < 1.0);
    }

    // ---- drawing with a swap ----

    private static DrawList Piece(IReadOnlyDictionary<SvgColor, SvgColor>? swap)
    {
        var doc = SvgParser.Parse(
            $"<svg {Ns} viewBox=\"0 0 20 20\">" +
            "<path d=\"M0 0L10 0L10 10Z\" fill=\"#EADBC0\" stroke=\"#5A4334\" stroke-width=\"1\"/>" +
            "<path d=\"M12 0L18 0L18 6Z\" fill=\"none\" stroke=\"#B7AB96\" stroke-width=\"1\"/>" +
            "<path d=\"M0 12L6 12L6 18Z\" fill=\"#C4553F\" stroke=\"#5A4334\" stroke-width=\"1\"/></svg>", out _);
        return DrawListCompiler.Compile(doc, null, -1, swap);
    }

    private static bool Is(Microsoft.Maui.Graphics.Color? c, SvgColor expected) =>
        c is not null && Math.Abs(c.Red * 255 - expected.R) < 1.1 && Math.Abs(c.Green * 255 - expected.G) < 1.1 && Math.Abs(c.Blue * 255 - expected.B) < 1.1;

    [Fact]
    public void WithoutASwap_ThePieceIsDrawnInItsOwnColours()
    {
        var ops = Piece(null).Ops;

        Assert.True(Is(ops[0].FillColor, Oat));
        Assert.True(Is(ops[1].StrokeColor, OatShade));
    }

    [Fact]
    public void WithASwap_OnlyTheListedColoursChange_OutlineAndAccentsStay()
    {
        var swap = ColourSwap.Build(new SwapRule(Oat, [OatShade]), Blue);

        var ops = Piece(swap).Ops;

        Assert.True(Is(ops[0].FillColor, Blue));                // the main fill
        Assert.True(Is(ops[0].StrokeColor, Outline));           // the outline stays
        Assert.True(Is(ops[1].StrokeColor, swap[OatShade]));    // the shade follows
        Assert.True(Is(ops[2].FillColor, new SvgColor(0xC4, 0x55, 0x3F))); // an accent that is not listed stays
        Assert.True(Is(ops[2].StrokeColor, Outline));
    }
}
