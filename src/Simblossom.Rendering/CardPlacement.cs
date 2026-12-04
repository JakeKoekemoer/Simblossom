using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering;

/// <summary>
/// P20 (owner play-test): where the walkthrough card goes so that it never covers the control the player is asked to press. The card has four
/// places (top left, bottom left, top right, bottom right, the author's "top", "bottom", "right" and "bottomright"); the author's choice stands
/// unless it would sit over a lit control, and then the card goes to the nearest free place: the other side at the same height, then the other
/// height. If nothing is free the least covered place is taken. Geometry only: the app places the card, and it never touches the game.
/// </summary>
public static class CardPlacement
{
    /// <summary>Breathing room kept between the card and a lit control, in dp.</summary>
    public const float Gap = 10f;

    /// <summary>One of the card's four places.</summary>
    public readonly record struct Spot(bool Right, bool Bottom)
    {
        /// <summary>The walkthrough's name for it: top, bottom, right or bottomright.</summary>
        public string Position => (Right, Bottom) switch
        {
            (false, false) => "top",
            (false, true) => "bottom",
            (true, false) => "right",
            _ => "bottomright",
        };
    }

    /// <summary>The place the author asked for ("top", "bottom", "right", "bottomright"); anything else, such as "centre", falls back to the top left.</summary>
    public static Spot FromPosition(string position) => position switch
    {
        "bottom" => new Spot(false, true),
        "right" => new Spot(true, false),
        "bottomright" => new Spot(true, true),
        _ => new Spot(false, false),
    };

    /// <summary>The rectangle the card fills in a place.</summary>
    public static RectF CardRect(Spot spot, float cardWidth, float cardHeight, float viewWidth, float viewHeight, float sideMargin, float topMargin, float bottomMargin) =>
        new(spot.Right ? viewWidth - sideMargin - cardWidth : sideMargin,
            spot.Bottom ? viewHeight - bottomMargin - cardHeight : topMargin,
            cardWidth, cardHeight);

    /// <summary>The place for the card, given the lit controls to keep clear of (in dp, in the same frame as the view).</summary>
    public static Spot Choose(IReadOnlyList<RectF> avoid, float cardWidth, float cardHeight, float viewWidth, float viewHeight,
        float sideMargin, float topMargin, float bottomMargin, string preferred)
    {
        var first = FromPosition(preferred);
        // The author's place, then the other side at the same height, then the other height on the author's side, then the far corner.
        Spot[] order =
        [
            first,
            first with { Right = !first.Right },
            first with { Bottom = !first.Bottom },
            new Spot(!first.Right, !first.Bottom),
        ];

        Spot best = first;
        float bestCovered = float.MaxValue;
        foreach (var spot in order)
        {
            var card = CardRect(spot, cardWidth, cardHeight, viewWidth, viewHeight, sideMargin, topMargin, bottomMargin);
            float covered = 0;
            foreach (var r in avoid)
            {
                var padded = new RectF(r.X - Gap, r.Y - Gap, r.Width + 2 * Gap, r.Height + 2 * Gap);
                if (!card.IntersectsWith(padded)) continue;
                var cut = RectF.Intersect(card, padded);
                covered += Math.Max(1f, cut.Width * cut.Height);
            }
            if (covered == 0) return spot;       // the first free place in order of preference
            if (covered < bestCovered)
            {
                bestCovered = covered;
                best = spot;
            }
        }
        return best;
    }
}
