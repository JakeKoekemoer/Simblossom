using Simblossom.Domain.Bench;
using Simblossom.Domain.Content;
using Simblossom.Domain.Player;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Bench;

/// <summary>SB-34: the bench is a building with three levels, shown as level 0, 1 and 2 ("Tree stump seat", "Plank bench", "Garden bench").</summary>
public class BenchLevelsContentTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void TheBenchIsABuildingWithThreeLevels_AndTheContentPassesTheValidator()
    {
        var def = Content.Building(Buildings.Bench);
        Assert.Equal(("farm", 3), (def.Kind, def.MaxLevel));
        Assert.Equal(["Tree stump seat", "Plank bench", "Garden bench"], def.Levels.Select(l => l.Name));
        Assert.Contains(Buildings.Bench, Buildings.All);
        Assert.Empty(ContentValidator.Validate(Content));
    }

    [Fact]
    public void EachUpgradeCostsSomething_TheStartCostsNothing()
    {
        var def = Content.Building(Buildings.Bench);
        Assert.Equal(0, def.Levels[0].Coins);
        Assert.All(def.Levels.Skip(1), l => Assert.True(l.Coins > 0 && l.Needs.Count > 0));
        Assert.True(def.Levels[2].Coins > def.Levels[1].Coins);
    }

    [Fact]
    public void RestGetsFasterWithEachLevel_AndTheTopLevelIsTodaysBench()
    {
        var rules = Content.Bench;
        Assert.Equal(3, rules.Levels.Count);
        Assert.Equal([8, 12, 15], rules.Levels.Select(l => l.RestPerSecond));
    }

    [Fact]
    public void TheFeaturesArriveWithTheLevels()
    {
        var rules = Content.Bench;
        Assert.Equal((false, false, false), (rules.ForLevel(1).Chimes, rules.ForLevel(1).Visitors, rules.ForLevel(1).Rested));
        Assert.Equal((true, true, false), (rules.ForLevel(2).Chimes, rules.ForLevel(2).Visitors, rules.ForLevel(2).Rested));
        Assert.Equal((true, true, true), (rules.ForLevel(3).Chimes, rules.ForLevel(3).Visitors, rules.ForLevel(3).Rested));
    }

    [Fact]
    public void ALevelOutOfRange_UsesTheNearestOne()
    {
        var rules = Content.Bench;
        Assert.Equal(rules.Levels[0], rules.ForLevel(0));
        Assert.Equal(rules.Levels[2], rules.ForLevel(9));
    }

    [Fact]
    public void TheValidatorCatchesBadLevels()
    {
        var bad = Content with { Bench = Content.Bench with { Levels = [new BenchLevelRules(0, false, false, false)] } };
        Assert.Contains(BenchValidator.Validate(bad), e => e.Contains("levels"));
        var slower = Content with { Bench = Content.Bench with { Levels = [new BenchLevelRules(15, false, false, false), new BenchLevelRules(8, true, true, false), new BenchLevelRules(8, true, true, true)] } };
        Assert.Contains(BenchValidator.Validate(slower), e => e.Contains("faster"));
    }

    [Fact]
    public void BenchRefill_UsesTheRateItIsGiven()
    {
        var slow = new Stamina(0, 100);
        var quick = new Stamina(0, 100);
        StaminaService.BenchRefill(slow, 1000, 8);
        StaminaService.BenchRefill(quick, 1000, 15);
        Assert.Equal((8, 15), (slow.Current, quick.Current));
    }
}
