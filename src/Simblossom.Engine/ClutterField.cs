using Simblossom.Contracts;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>Which clutter spots are on the farm right now (SB-18): not cleared, and not on a parcel the player has not bought.</summary>
public static class ClutterField
{
    public static bool IsPresent(ClutterSpot spot, GameState state) =>
        !state.ClearedClutter.Contains(spot.Id)
        && (spot.Lot is null || state.Flags.GetValueOrDefault(Simblossom.Engine.LotKeys.Owned(spot.Lot)) != 0);

    public static IEnumerable<ClutterSpot> Present(FarmLayout layout, GameState state) => layout.ClutterSpots.Where(s => IsPresent(s, state));

    /// <summary>Spots still standing on a lot the player owns: the lot cannot be built on until they are gone.</summary>
    public static int OnLot(FarmLayout layout, GameState state, string lotKey) => Present(layout, state).Count(s => s.Lot == lotKey);
}
