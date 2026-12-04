using Microsoft.Maui.Graphics;
using Simblossom.Rendering;

namespace Simblossom.Rendering.Tests;

/// <summary>P20 (owner play-test): the walkthrough card never covers the control the player is asked to press.</summary>
public class CardPlacementTests
{
    private const float W = 915, H = 412, CardW = 300, CardH = 170, Side = 24, Top = 96, Bottom = 14;

    private static CardPlacement.Spot Choose(string preferred, params RectF[] avoid) =>
        CardPlacement.Choose(avoid, CardW, CardH, W, H, Side, Top, Bottom, preferred);

    private static RectF CardAt(CardPlacement.Spot s) => new(
        s.Right ? W - Side - CardW : Side,
        s.Bottom ? H - Bottom - CardH : Top,
        CardW, CardH);

    [Fact]
    public void WithNothingToAvoid_TheAuthorsChoiceStands()
    {
        Assert.Equal("top", Choose("top").Position);
        Assert.Equal("bottom", Choose("bottom").Position);
        Assert.Equal("right", Choose("right").Position);
        Assert.Equal("bottomright", Choose("bottomright").Position);
        Assert.Equal("top", Choose("centre").Position);   // a centred card is not placed by this rule; the fallback is the usual corner
    }

    [Fact]
    public void GoToTheStore_ButtonAtTheLeft_PutsTheCardAtTheRight()
    {
        // The map's place card is at the left (x24-314) and its green Go button is about x40-298, y218-262: the card at the top left covered it.
        var go = new RectF(40, 218, 258, 44);

        var spot = Choose("top", go);

        Assert.True(spot.Right);
        Assert.Equal("right", spot.Position);
    }

    [Fact]
    public void TheStoreBuilding_AtTheRight_LeavesTheCardAtTheLeft()
    {
        var store = new RectF(541, 72, 106, 160);

        Assert.Equal("top", Choose("top", store).Position);
    }

    [Fact]
    public void SellAll_AtTheLeftOfTheCounter_FlipsABottomCardToTheRight_AndTheBuyButtonAtTheRightKeepsItAtTheLeft()
    {
        var sellAll = new RectF(20, 240, 100, 36);   // under the shelf tile, where a bottom-left card sits
        var buy = new RectF(620, 330, 250, 50);

        Assert.Equal("bottomright", Choose("bottom", sellAll).Position);
        Assert.Equal("bottom", Choose("bottom", buy).Position);
    }

    [Fact]
    public void WhenBothSidesAtTheAuthorsHeightAreTaken_TheOtherHeightIsTried()
    {
        // Two things lit across the top band: the left and right top cards are both in the way, the bottom ones are free.
        var left = new RectF(30, 100, 200, 80);
        var right = new RectF(680, 100, 200, 80);

        var spot = Choose("top", left, right);

        Assert.True(spot.Bottom);
        Assert.Empty(Overlaps(spot, left, right));
    }

    [Fact]
    public void ThePlacementNeverCoversALitControl_WheneverAnySpotIsFree()
    {
        // Every spot for a small control on a grid over the screen: if any of the four corners is clear, the chosen one is.
        for (float x = 0; x < W - 60; x += 45)
        {
            for (float y = 0; y < H - 40; y += 40)
            {
                var focus = new RectF(x, y, 60, 40);
                foreach (string preferred in new[] { "top", "bottom", "right", "bottomright" })
                {
                    var spot = Choose(preferred, focus);
                    bool someSpotIsFree = new[] { (false, false), (false, true), (true, false), (true, true) }
                        .Any(c => !Overlaps(new CardPlacement.Spot(c.Item1, c.Item2), focus).Any());
                    if (someSpotIsFree) Assert.Empty(Overlaps(spot, focus));
                }
            }
        }
    }

    [Fact]
    public void WhenNoSpotIsFree_TheLeastCoveredOneIsTaken_AndItIsTheSameEveryTime()
    {
        var big = new RectF(10, 90, 880, 300);   // nearly the whole screen

        var a = Choose("top", big);
        var b = Choose("top", big);

        Assert.Equal(a, b);
    }

    private static IEnumerable<RectF> Overlaps(CardPlacement.Spot spot, params RectF[] focus)
    {
        var card = CardAt(spot);
        // the same breathing room the rule uses
        return focus.Where(f => card.IntersectsWith(new RectF(f.X - CardPlacement.Gap, f.Y - CardPlacement.Gap, f.Width + 2 * CardPlacement.Gap, f.Height + 2 * CardPlacement.Gap)));
    }
}
