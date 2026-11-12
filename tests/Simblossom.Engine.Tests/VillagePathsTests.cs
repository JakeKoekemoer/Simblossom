using Simblossom.Engine.Movement;

namespace Simblossom.Engine.Tests;

public class VillagePathsTests
{
    [Fact]
    public void EveryPlace_CanReachEveryOtherPlace()
    {
        foreach (string from in VillagePaths.Places)
        {
            foreach (string to in VillagePaths.Places)
            {
                var route = VillagePaths.Route(from, to);
                Assert.NotEmpty(route);
                Assert.Equal(VillagePaths.Position(from), route[0]);
                Assert.Equal(VillagePaths.Position(to), route[^1]);
            }
        }
    }

    [Fact]
    public void ARoute_IsTheSameLengthBothWays()
    {
        foreach (string a in VillagePaths.Places)
        {
            foreach (string b in VillagePaths.Places)
            {
                double forward = VillagePaths.Length(VillagePaths.Route(a, b));
                double back = VillagePaths.Length(VillagePaths.Route(b, a));
                Assert.Equal(forward, back, 3);
            }
        }
    }

    [Fact]
    public void FarmToCafe_GoesThroughTheJunctions_NotAcrossTheMap()
    {
        var route = VillagePaths.Route("farm", "cafe");

        Assert.Equal(4, route.Count); // farm, west junction, centre junction, café
    }

    [Fact]
    public void StayingPut_IsASinglePoint_AndUnknownPlacesGiveNothing()
    {
        Assert.Single(VillagePaths.Route("store", "store"));
        Assert.Empty(VillagePaths.Route("store", "moon"));
        Assert.Empty(VillagePaths.Route("moon", "store"));
    }
}
