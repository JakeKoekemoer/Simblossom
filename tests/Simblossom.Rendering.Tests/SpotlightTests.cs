using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering.Tests;

/// <summary>
/// The walkthrough's spotlight (13 Nov, owner: "a light gray overlay that makes everything else dim, except for where we want the player to
/// click"). The overlay is a veil over the whole screen with a clear hole round the target and a soft edge. These tests pin down the
/// geometry and the amount of grey at every distance; how it looks is checked on the emulator.
/// </summary>
public class SpotlightTests
{
    private static readonly RectF Target = new(400, 200, 100, 60);

    /// <summary>How much of the veil a point sees: each layer covers everything outside its hole, and layers add up like paint.</summary>
    private static float Veil(IReadOnlyList<Spotlight.Layer> layers, float x, float y)
    {
        float clear = 1f;
        foreach (var layer in layers)
            if (!layer.Openings.Any(o => o.Rect.Contains(x, y))) clear *= 1f - layer.Alpha;
        return 1f - clear;
    }

    // ---- two things at once (SB-5: the harvest step names a plot AND the green Harvest button) ----

    private static readonly RectF Plot = new(300, 150, 120, 70);
    private static readonly RectF Button = new(820, 330, 70, 70);

    [Fact]
    public void TwoTargets_AreBothClear_AndTheSpaceBetweenThemIsVeiled()
    {
        var layers = Spotlight.Layers([Plot, Button], 915, 412, alpha: 0.6f);

        Assert.Equal(0f, Veil(layers, 360, 185), 3);               // the plot
        Assert.Equal(0f, Veil(layers, 855, 365), 3);               // the button
        Assert.Equal(0.6f, Veil(layers, 600, 250), 2);             // the farm between them is dimmed
        Assert.Equal(0.6f, Veil(layers, 20, 20), 2);
        Assert.All(layers, l => Assert.True(l.Openings.Count is 1 or 2));
        Assert.Equal(2, layers.Last().Openings.Count);             // the clearest layer has one opening for each
    }

    [Fact]
    public void TargetsThatWouldOverlap_AreJoinedIntoOneOpening_SoNothingFlipsBackToVeil()
    {
        var a = new RectF(100, 100, 80, 80);
        var b = new RectF(200, 100, 80, 80);      // 20 apart: the margins of the outer layers run into each other
        var layers = Spotlight.Layers([a, b], 915, 412, alpha: 0.6f);

        Assert.True(layers.First().Openings.Count == 1, "the widest layer joins them");
        // No layer has two openings that overlap (an even-odd fill would turn the overlap back into veil).
        foreach (var layer in layers)
            for (int i = 0; i < layer.Openings.Count; i++)
                for (int j = i + 1; j < layer.Openings.Count; j++)
                    Assert.False(layer.Openings[i].Rect.IntersectsWith(layer.Openings[j].Rect));
        // The gap between two close targets is only lightly veiled (the soft edges of both), never the full veil.
        Assert.InRange(Veil(layers, 190, 140), 0f, 0.6f * 0.4f);
        Assert.Equal(0f, Veil(layers, 140, 140), 3);
        Assert.Equal(0f, Veil(layers, 240, 140), 3);
    }

    [Fact]
    public void ATargetThatIsNotThere_IsLeftOut_AndTheRestStillShows()
    {
        var one = Spotlight.Layers([Plot], 915, 412);
        var withMissing = Spotlight.Layers([Plot, new RectF(0, 0, 0, 0), new RectF(5000, 5000, 80, 80)], 915, 412);

        Assert.Equal(one.Count, withMissing.Count);
        Assert.All(withMissing, l => Assert.Single(l.Openings));
        Assert.Equal(Veil(one, 600, 250), Veil(withMissing, 600, 250), 4);
        Assert.Empty(Spotlight.Layers([new RectF(0, 0, 0, 0), new RectF(5000, 5000, 80, 80)], 915, 412));
        Assert.Empty(Spotlight.Layers(Array.Empty<RectF>(), 915, 412));
    }

    [Fact]
    public void ARoundButtonStaysACircle_NextToABigPlot()
    {
        var layers = Spotlight.Layers([Plot, Button], 915, 412);
        var last = layers.Last();

        var circle = last.Openings.Single(o => o.Rect.Contains(855, 365));
        Assert.Equal(Math.Min(circle.Rect.Width, circle.Rect.Height) / 2, circle.Radius, 1);
    }

    [Fact]
    public void ThereIsNothingToShow_ForATargetThatIsNotThere()
    {
        Assert.Empty(Spotlight.Layers(new RectF(0, 0, 0, 0), 915, 412));
        Assert.Empty(Spotlight.Layers(new RectF(10, 10, 1, 40), 915, 412));
        Assert.Empty(Spotlight.Layers(new RectF(2000, 100, 50, 50), 915, 412)); // off to the right
        Assert.Empty(Spotlight.Layers(new RectF(-300, 100, 50, 50), 915, 412)); // off to the left
    }

    [Fact]
    public void TheTargetItself_IsNeverVeiled_AndItsSurroundings_AreVeiledFully()
    {
        var layers = Spotlight.Layers(Target, 915, 412, alpha: 0.6f);

        Assert.Equal(0f, Veil(layers, 450, 230), 3);               // the middle of the target
        Assert.Equal(0f, Veil(layers, 401, 201), 3);               // its very corner
        Assert.Equal(0f, Veil(layers, 395, 195), 3);               // a little padding is still clear
        Assert.Equal(0.6f, Veil(layers, 10, 10), 2);               // far away: the whole veil
        Assert.Equal(0.6f, Veil(layers, 900, 400), 2);
    }

    [Fact]
    public void TheVeil_GrowsSmoothlyAwayFromTheTarget_NeverBackwards()
    {
        var layers = Spotlight.Layers(Target, 915, 412, alpha: 0.6f);

        float previous = -1f;
        for (float x = 450; x <= 900; x += 3)
        {
            float v = Veil(layers, x, 230);
            Assert.True(v >= previous - 1e-5f, $"the veil got lighter again at x={x}");
            previous = v;
        }
        // A soft edge: more than one step between clear and full, and no single step is a big jump.
        var steps = layers.Select(l => l.Alpha).Distinct().Count();
        Assert.InRange(layers.Count, 4, 10);
        Assert.True(steps >= 1);
        float biggest = 0, last = 0;
        for (float x = 450; x <= 900; x += 1) { float v = Veil(layers, x, 230); biggest = Math.Max(biggest, v - last); last = v; }
        Assert.True(biggest < 0.6f / 3, $"the edge has a step of {biggest}");
    }

    [Fact]
    public void TheHoles_AreNested_EachRoundedAndNeverTooRound()
    {
        var layers = Spotlight.Layers(Target, 915, 412);

        for (int i = 1; i < layers.Count; i++)
        {
            Assert.True(layers[i - 1].Hole.Left <= layers[i].Hole.Left || layers[i - 1].Hole.Width >= layers[i].Hole.Width);
            // Every hole holds the one inside it.
            var outer = layers[i - 1].Hole.Width >= layers[i].Hole.Width ? layers[i - 1].Hole : layers[i].Hole;
            var inner = layers[i - 1].Hole.Width >= layers[i].Hole.Width ? layers[i].Hole : layers[i - 1].Hole;
            Assert.True(outer.Left <= inner.Left && outer.Top <= inner.Top && outer.Right >= inner.Right && outer.Bottom >= inner.Bottom);
        }
        Assert.All(layers, l => Assert.InRange(l.Radius, 0f, Math.Min(l.Hole.Width, l.Hole.Height) / 2 + 0.01f));
        Assert.Contains(layers, l => l.Radius > 8);   // rounded, not a hard rectangle
    }

    [Fact]
    public void ASmallButton_IsOutlinedAsACircle_APillAsAPill_AndABuildingAsARoundedRectangle()
    {
        var button = Spotlight.Layers(new RectF(800, 300, 56, 56), 915, 412);
        var dock = Spotlight.Layers(new RectF(30, 340, 260, 56), 915, 412);
        var cottage = Spotlight.Layers(new RectF(300, 40, 280, 250), 915, 412);

        // The clearest hole of a round button is a circle, of the dock a pill (the radius is half the short side).
        var b = button.OrderBy(l => l.Hole.Width).First();
        var d = dock.OrderBy(l => l.Hole.Width).First();
        var c = cottage.OrderBy(l => l.Hole.Width).First();
        Assert.Equal(Math.Min(b.Hole.Width, b.Hole.Height) / 2, b.Radius, 1);
        Assert.Equal(Math.Min(d.Hole.Width, d.Hole.Height) / 2, d.Radius, 1);
        Assert.True(c.Radius < Math.Min(c.Hole.Width, c.Hole.Height) / 4, "a building is a rounded rectangle, not a pill");

        // The ring uses the same rule.
        Assert.Equal(36f, Spotlight.CornerRadius(new RectF(0, 0, 72, 72)), 1);
        Assert.InRange(Spotlight.CornerRadius(new RectF(0, 0, 300, 270)), 14f, 22f);
    }

    [Fact]
    public void TheClearestHole_IsTheTargetWithAMargin()
    {
        var layers = Spotlight.Layers(Target, 915, 412, pad: 8);

        var smallest = layers.OrderBy(l => l.Hole.Width).First().Hole;
        Assert.Equal(Target.Left - 8, smallest.Left, 1);
        Assert.Equal(Target.Top - 8, smallest.Top, 1);
        Assert.Equal(Target.Width + 16, smallest.Width, 1);
        Assert.Equal(Target.Height + 16, smallest.Height, 1);
    }

    [Fact]
    public void ATargetPartlyOffScreen_StillShowsTheVisiblePart()
    {
        var layers = Spotlight.Layers(new RectF(-30, 100, 120, 80), 915, 412);

        Assert.NotEmpty(layers);
        Assert.Equal(0f, Veil(layers, 30, 140), 3);
    }

    [Fact]
    public void AVeryLargeTarget_DoesNotVeilItsOwnInside()
    {
        // The whole home field is bigger than most of the screen.
        var layers = Spotlight.Layers(new RectF(100, 40, 700, 330), 915, 412, alpha: 0.6f);

        Assert.Equal(0f, Veil(layers, 450, 200), 3);
        Assert.Equal(0f, Veil(layers, 120, 60), 3);
    }

    [Fact]
    public void TheAlphaIsWhatWasAskedFor_NotMoreAndNotLess()
    {
        foreach (float alpha in new[] { 0.3f, 0.5f, 0.7f })
            Assert.Equal(alpha, Veil(Spotlight.Layers(Target, 915, 412, alpha: alpha), 5, 5), 2);
    }
}
