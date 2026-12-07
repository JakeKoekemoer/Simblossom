using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>Sprinklers (SPEC 23.17, Appendix B28).</summary>
public class SprinklerTests
{
    private static WalkingFarm Farm(string kind = "sprinkler", int spare = 1)
    {
        var w = new WalkingFarm();
        foreach (var plot in w.Farm.State.Fields["field"].Plots)
        {
            plot.State = PlotState.Empty;
            plot.Crop = null;
            plot.Water = 0;
        }
        if (spare > 0) w.Farm.State.Flags[SprinklerService.SpareKey(kind)] = spare;
        w.Session.Touch();
        return w;
    }

    private static Plot P(WalkingFarm w, string id) => w.Farm.State.FindPlot(id, out _)!;

    private static CommandResult Place(WalkingFarm w, string plot, string kind = "sprinkler") => w.Farm.Do(new PlaceSprinkler(plot, kind));

    private static string[] Watered(WalkingFarm w) =>
        w.Farm.State.Fields["field"].Plots.Where(p => p.Water == 100).Select(p => p.Id).Order().ToArray();

    [Fact]
    public void ASpare_IsPlacedOnEmptyClearedSoil_AndTakesThePlot()
    {
        var w = Farm();

        var result = Place(w, "B2");

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(0, SprinklerService.Spare(w.Farm.State, "sprinkler"));
        Assert.Equal("sprinkler", SprinklerService.At(w.Farm.State, "B2"));
        Assert.Equal("sprinkler", w.Session.Snapshot.Plot("B2")!.Sprinkler);
        w.Farm.State.Inventory.Seeds["lettuce"] = 5;
        var plant = w.Farm.Do(new PlantSeed("B2", "lettuce"));
        Assert.False(plant.Ok);
        Assert.Equal("A sprinkler stands here.", plant.Reason);
    }

    [Fact]
    public void ItCannotGo_OnWeeds_ACrop_AnotherSprinkler_OrWithoutASpare()
    {
        var w = Farm(spare: 3);
        P(w, "A1").State = PlotState.Overgrown;
        P(w, "B1").State = PlotState.Planted;
        P(w, "B1").Crop = new CropInstance { CropId = "lettuce" };
        Place(w, "C1");

        Assert.All(new[] { "A1", "B1", "C1" }, plot => Assert.False(Place(w, plot).Ok));
        Assert.Equal(2, SprinklerService.Spare(w.Farm.State, "sprinkler"));
        Assert.False(Place(w, "D1", "sprinkler_quality").Ok);
    }

    [Fact]
    public void PickingItUp_LosesNothing()
    {
        var w = Farm();
        Place(w, "B2");

        var result = w.Farm.Do(new PickUpSprinkler("B2"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(1, SprinklerService.Spare(w.Farm.State, "sprinkler"));
        Assert.Null(SprinklerService.At(w.Farm.State, "B2"));
    }

    [Fact]
    public void Overnight_ItFillsTheThreeByThreeAroundIt()
    {
        var w = Farm();
        Place(w, "B2");

        NightRunner.Run(w.Session);

        Assert.Equal(["A1", "A2", "A3", "B1", "B2", "B3", "C1", "C2", "C3"], Watered(w));
    }

    [Fact]
    public void TheQualityOne_ReachesTwoPlotSteps()
    {
        var w = Farm("sprinkler_quality");
        Place(w, "A1", "sprinkler_quality");

        NightRunner.Run(w.Session);

        Assert.Equal(["A1", "A2", "A3", "B1", "B2", "B3", "C1", "C2", "C3"], Watered(w));
        w.Farm.Do(new PickUpSprinkler("A1"));
        foreach (var plot in w.Farm.State.Fields["field"].Plots) plot.Water = 0;
        Place(w, "B2", "sprinkler_quality");
        NightRunner.Run(w.Session);
        Assert.Equal(16, Watered(w).Length);
    }

    [Theory]
    [InlineData(1, 1, 1, true)]
    [InlineData(1, 2, 0, false)]
    [InlineData(2, 2, -2, true)]
    [InlineData(2, 0, 3, false)]
    public void Cover_IsMeasuredAlongThePlotGrid_WhicheverTheField(int reach, float across, float down, bool covered) =>
        Assert.Equal(covered, SprinklerService.Covers(reach, across, down));

    [Fact]
    public void IndoorBeds_AreNeverWatered_AndNeverTakeASprinkler()
    {
        var w = Farm(spare: 2);
        w.Session.SyncGreenhouse();
        var bed = w.Farm.State.Fields[GameSession.GreenhouseField].Plots[0];
        bed.Water = 0;

        Assert.False(Place(w, bed.Id).Ok);
        Place(w, "B2");
        NightRunner.Run(w.Session);

        Assert.True(bed.Water < 100);
    }

    [Theory]
    [InlineData("sprinkler", 4, 250, 4, 2)]
    [InlineData("sprinkler_quality", 5, 500, 8, 4)]
    public void TheWorkshop_MakesThem_AndASpareTakesNoRoom(string id, int level, int coins, int iron, int stone)
    {
        var w = Farm(spare: 0);
        w.Farm.State.BuildingLevels[Buildings.Workshop] = level;
        w.Farm.State.Wallet.Coins = 1000;
        w.Farm.State.Inventory.Storage.AddUpTo("iron", Quality.Standard, iron);
        w.Farm.State.Inventory.Storage.AddUpTo("stone", Quality.Standard, stone);
        w.Farm.State.Inventory.Satchel.Restore([]);

        var result = w.Farm.Do(new Craft(id));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(1, SprinklerService.Spare(w.Farm.State, id));
        Assert.Equal(1000 - coins, w.Farm.State.Wallet.Coins);
        Assert.Equal(0, w.Farm.State.Inventory.Satchel.Used);
        Assert.Equal(0, w.Farm.State.Inventory.Storage.Used);
    }

    [Fact]
    public void TheMorning_SaysTheSprinklersRan()
    {
        var w = Farm();
        Place(w, "B2");

        var report = NightRunner.Run(w.Session);

        Assert.Contains(report.ExtraRows, r => r.Text == "Your sprinklers watered 9 plots." && r.Shortcut == "farm");
    }
}
