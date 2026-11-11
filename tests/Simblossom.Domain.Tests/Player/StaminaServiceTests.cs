using Simblossom.Domain.Content;
using Simblossom.Domain.Player;

namespace Simblossom.Domain.Tests.Player;

public class StaminaServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Theory]
    [InlineData(1, 100)]
    [InlineData(2, 110)]
    [InlineData(4, 130)]
    [InlineData(10, 190)]
    public void Max_GrowsTenPerFarmhouseLevel(int farmhouseLevel, int expected)
    {
        Assert.Equal(expected, StaminaService.Max(farmhouseLevel, Content));
    }

    [Theory]
    [InlineData(StaminaAction.Water, 2)]
    [InlineData(StaminaAction.ClearWeeds, 4)]
    [InlineData(StaminaAction.ClearDebris, 6)]
    [InlineData(StaminaAction.Plant, 1)]
    [InlineData(StaminaAction.Harvest, 1)]
    [InlineData(StaminaAction.DigUp, 1)]
    [InlineData(StaminaAction.Collect, 1)]
    public void ClassicCosts(StaminaAction action, int expected)
    {
        Assert.Equal(expected, StaminaService.Cost(action, Pace.Classic, Content));
    }

    [Theory]
    [InlineData(StaminaAction.Water, 1)]
    [InlineData(StaminaAction.ClearWeeds, 2)]
    [InlineData(StaminaAction.ClearDebris, 3)]
    [InlineData(StaminaAction.Plant, 1)]   // half of 1, rounded up
    [InlineData(StaminaAction.Harvest, 1)]
    public void RelaxedCosts_AreHalf_RoundedUp(StaminaAction action, int expected)
    {
        Assert.Equal(expected, StaminaService.Cost(action, Pace.Relaxed, Content));
    }

    [Fact]
    public void ABetterWateringCan_CostsLess()
    {
        Assert.Equal(2, StaminaService.Cost(StaminaAction.Water, Pace.Classic, Content, wateringCanLevel: 1));
        Assert.Equal(1, StaminaService.Cost(StaminaAction.Water, Pace.Classic, Content, wateringCanLevel: 2));
        // Lv3 waters a row of three for 2 in total.
        Assert.Equal(2, StaminaService.Cost(StaminaAction.WaterRow, Pace.Classic, Content, wateringCanLevel: 3));
        Assert.Equal(1, StaminaService.Cost(StaminaAction.WaterRow, Pace.Relaxed, Content, wateringCanLevel: 3));
    }

    [Fact]
    public void Spend_TakesTheCost()
    {
        var stamina = new Stamina(100, 100);

        Assert.True(StaminaService.Spend(stamina, 4, Content).Ok);
        Assert.Equal(96, stamina.Current);
    }

    [Fact]
    public void AtZero_ToolActionsAreRefused_WithTheWordMessage()
    {
        var stamina = new Stamina(0, 100);

        var result = StaminaService.Spend(stamina, 1, Content);

        Assert.False(result.Ok);
        Assert.Equal("You're worn out. Sit on the bench for a moment, or go to bed.", result.Reason);
        Assert.Equal(0, stamina.Current);
        Assert.False(StaminaService.Check(stamina, Content).Ok);
    }

    [Fact]
    public void WithALittleLeft_TheActionStillHappens_AndTakesWhatRemains()
    {
        var stamina = new Stamina(2, 100);

        Assert.True(StaminaService.Spend(stamina, 6, Content).Ok);
        Assert.Equal(0, stamina.Current);
    }

    [Fact]
    public void FreeActions_CostNothing_EvenAtZero()
    {
        var stamina = new Stamina(0, 100);

        Assert.True(StaminaService.Spend(stamina, 0, Content).Ok);
    }

    [Fact]
    public void Bench_RefillsFifteenPerSecond()
    {
        var stamina = new Stamina(0, 100);

        bool full = StaminaService.BenchRefill(stamina, 1000, Content);

        Assert.False(full);
        Assert.Equal(15, stamina.Current);
    }

    [Fact]
    public void Bench_EmptyToFull_TakesUnderSevenSeconds()
    {
        var stamina = new Stamina(0, 100);
        int ms = 0;

        while (!StaminaService.BenchRefill(stamina, 16, Content)) ms += 16; // 60 fps ticks

        Assert.Equal(100, stamina.Current);
        Assert.InRange(ms, 6000, 7000);
    }

    [Fact]
    public void Bench_SmallTicks_LoseNothing()
    {
        var byTicks = new Stamina(0, 1000);
        var atOnce = new Stamina(0, 1000);

        for (int i = 0; i < 300; i++) StaminaService.BenchRefill(byTicks, 7, Content);
        StaminaService.BenchRefill(atOnce, 2100, Content);

        Assert.Equal(atOnce.Current, byTicks.Current);
        Assert.Equal(31, atOnce.Current); // 2.1 s × 15 = 31.5
    }

    [Fact]
    public void Bench_StopsAtMax_AndSaysFull()
    {
        var stamina = new Stamina(95, 100);

        Assert.True(StaminaService.BenchRefill(stamina, 5000, Content));
        Assert.Equal(100, stamina.Current);
        Assert.True(StaminaService.BenchRefill(stamina, 16, Content)); // already full: stand up at once
    }

    [Fact]
    public void Sleep_RefillsToMax()
    {
        var stamina = new Stamina(3, 130);

        StaminaService.Sleep(stamina);

        Assert.Equal(130, stamina.Current);
    }

    [Fact]
    public void AFarmhouseUpgrade_RaisesTheMax_AndKeepsTheBar()
    {
        var stamina = new Stamina(40, 100);

        StaminaService.SetFarmhouseLevel(stamina, 3, Content);

        Assert.Equal((40, 120), (stamina.Current, stamina.Max));
    }

    [Fact]
    public void Words_ShowNumbers()
    {
        Assert.Equal("Stamina 64 / 100", StaminaService.Words(new Stamina(64, 100)));
    }

    [Fact]
    public void AFullRelaxedDay_OfSixteenPlots_FitsInTheBar()
    {
        // Clearing, planting and watering all 16 home plots on Relaxed: 16 × (2 + 1 + 1) = 64 of 100.
        int total = 16 * (StaminaService.Cost(StaminaAction.ClearWeeds, Pace.Relaxed, Content)
                          + StaminaService.Cost(StaminaAction.Plant, Pace.Relaxed, Content)
                          + StaminaService.Cost(StaminaAction.Water, Pace.Relaxed, Content));

        Assert.Equal(64, total);
        Assert.True(total <= StaminaService.Max(1, Content));
    }
}
