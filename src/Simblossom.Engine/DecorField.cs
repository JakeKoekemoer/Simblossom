using Simblossom.Contracts;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>Which decor spots exist on the farm right now (SB-19): the fixed ones, and those of parcels the player has bought.</summary>
public static class DecorField
{
    public static bool Exists(DecorSpot spot, GameState state) =>
        spot.Lot is null || state.Flags.GetValueOrDefault(Simblossom.Engine.LotKeys.Owned(spot.Lot)) != 0;

    public static IEnumerable<DecorSpot> Present(FarmLayout layout, GameState state) => layout.DecorSpots.Where(s => Exists(s, state));

    /// <summary>Whether the player owns a decoration that is not placed: only then are the empty spots shown.</summary>
    public static bool OwnsUnplaced(GameState state, Domain.Charm.DecorRules rules) =>
        rules.Decorations.Keys.Any(id => state.Inventory.CountEverywhere(id) > 0);
}
