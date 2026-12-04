using Simblossom.Contracts;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine;

/// <summary>
/// P15.5: the one rule for what is drawn in front of what on the farm. Every drawable has a ground-contact y (the line of ground it
/// stands on, not its centre or the top of its art); things are drawn in order of that y, so whatever is nearer the viewer is drawn
/// later. Plain maths with no drawing, so the order can be tested against the real layout.
/// </summary>
public static class DrawOrder
{
    /// <summary>A building's art is anchored a little above the ground line of its body: things standing in front of this line draw over it.</summary>
    public const float BuildingGroundOffset = 20f;

    /// <summary>How far past the cottage's ground line a wall decoration sorts: just over the cottage, under everything that stands in front of it.</summary>
    public const float WallDecorEpsilon = 0.1f;

    /// <summary>A farmer, visitor or flower is drawn a hair after a prop at the same y.</summary>
    public const float StandingBias = 0.5f;

    public static float Building(BuildingLayout building) => building.Origin.Y + BuildingGroundOffset;

    /// <summary>A thing built on a lot is anchored on the lot centre, which is where it meets the ground.</summary>
    public static float LotObject(LotLayout lot) => lot.Centre.Y;

    /// <summary>A prop, bench, debris, clutter, decoration or plot: its own y.</summary>
    public static float Prop(float y) => y;

    /// <summary>The front half of a field's fence sorts at the front corner: over every crop and farmer inside, under whatever stands south of it.</summary>
    public static float FenceFront(FieldLayout field) => FarmWorld.FenceCorners(field).Bottom.Y;

    /// <summary>A prop lifted out of the base map: the y of the ground under it.</summary>
    public static float FromMap(MapProp prop) => prop.GroundY;

    /// <summary>A print on the cottage wall: straight after the cottage, before the bench, the farmer and anything else in front of it.</summary>
    public static float WallDecor(FarmLayout layout) =>
        layout.Buildings.TryGetValue("cottage", out var cottage) ? Building(cottage) + WallDecorEpsilon : float.MinValue;

    public static float Farmer(float y) => y + StandingBias;
}
