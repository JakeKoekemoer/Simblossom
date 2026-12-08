using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Market;

/// <summary>What the neighbours sold beside the player's stall, and the player's share of it.</summary>
public readonly record struct NeighbourDay(int Offered, int Sold, int Commission);

/// <summary>
/// The neighbours' produce (Appendix B18): a few stacks of their own, sold apart from the player's goods so they take no
/// stall space and no customers. The player earns a commission on what sells.
/// </summary>
public static class NeighbourStall
{
    /// <summary>The Covered market (stall Lv5) from Chapter 3, or the cooperative ending at any stall (C9).</summary>
    public static bool Comes(GameState s, int chapter) =>
        s.Flags.GetValueOrDefault("ending") == 2 || (s.Level(Buildings.Stall) >= 5 && chapter >= 3);

    public static NeighbourDay Run(GameContent content, IReadOnlyList<string> goods, Pcg32 marketRng)
    {
        var perks = content.Rules.Perks;
        var left = goods.ToList();
        int offered = 0, sold = 0;
        long takings = 0;
        for (int stack = 0; stack < perks.NeighbourStacks && left.Count > 0; stack++)
        {
            int pick = marketRng.NextInt(left.Count);
            var item = content.Item(left[pick]);
            left.RemoveAt(pick);
            for (int one = 0; one < perks.NeighbourStackSize; one++)
            {
                offered++;
                if (!marketRng.ChancePerMille(content.Market.PurchaseChancePerMille)) continue;
                sold++;
                takings += item.Market;
            }
        }
        return new NeighbourDay(offered, sold, PricingService.RoundDivide(takings * perks.NeighbourCommissionPercent, 100));
    }
}
