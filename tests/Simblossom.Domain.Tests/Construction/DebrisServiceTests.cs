using Simblossom.Domain.Construction;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Construction;

public class DebrisServiceTests
{
    [Fact]
    public void Stumps_GiveTwoOrThreeTimber_Rocks_StoneAndSometimesIron_Mushrooms_Mushrooms()
    {
        var amounts = new Dictionary<string, HashSet<int>> { ["timber"] = [], ["stone"] = [], ["mushrooms"] = [] };
        int iron = 0;
        for (ulong seed = 0; seed < 600; seed++)
        {
            foreach (var g in DebrisService.Clear("stump", Pcg32.Seeded(seed, 1), TestContent.Real)) { Assert.Equal("timber", g.Item); amounts["timber"].Add(g.Quantity); }
            foreach (var g in DebrisService.Clear("mushrooms", Pcg32.Seeded(seed, 2), TestContent.Real)) { Assert.Equal("mushrooms", g.Item); amounts["mushrooms"].Add(g.Quantity); }
            foreach (var g in DebrisService.Clear("rock", Pcg32.Seeded(seed, 3), TestContent.Real))
            {
                if (g.Item == "iron") { iron += g.Quantity; Assert.Equal(1, g.Quantity); }
                else { Assert.Equal("stone", g.Item); amounts["stone"].Add(g.Quantity); }
            }
        }

        Assert.All(amounts.Values, set => Assert.Equal([2, 3], set.Order()));
        Assert.InRange(iron, 30, 100); // about 10% of 600
    }

    [Fact]
    public void ClearingIsDeterministic()
    {
        var a = DebrisService.Clear("rock", Pcg32.Seeded(9, 9), TestContent.Real);
        var b = DebrisService.Clear("rock", Pcg32.Seeded(9, 9), TestContent.Real);

        Assert.Equal(a, b);
    }

    [Fact]
    public void Mushrooms_CostOneStamina_TheRestSix()
    {
        Assert.Equal(StaminaAction.Collect, DebrisService.Cost("mushrooms"));
        Assert.Equal(StaminaAction.ClearDebris, DebrisService.Cost("rock"));
        Assert.Equal(StaminaAction.ClearDebris, DebrisService.Cost("stump"));
    }
}
