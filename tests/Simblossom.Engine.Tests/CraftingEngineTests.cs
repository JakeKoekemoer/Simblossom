using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;

namespace Simblossom.Engine.Tests;

public class CraftingEngineTests
{
    private static Farm Workshop()
    {
        var farm = new Farm();
        farm.State.Wallet.Coins = 3000;
        farm.State.Inventory.Storage.Capacity = 2000;
        farm.State.BuildingLevels["workshop"] = 2;
        foreach (string m in new[] { "timber", "stone", "iron", "wicker" })
            InventoryService.Add(farm.State.Inventory, m, Quality.Standard, 30);
        return farm;
    }

    [Fact]
    public void Craft_StartsTheJob_AndTheNightFinishesIt_WithAMorningRow()
    {
        var farm = Workshop();

        var result = farm.Do(new Craft("can2"));
        Assert.True(result.Ok);
        Assert.Equal(2850, farm.State.Wallet.Coins);
        Assert.Contains(farm.Session.BuildWorkshop("workshop").Jobs, j => j.RecipeId == "can2" && j.Status == "Ready tomorrow");

        farm.Do(new Sleep());

        Assert.Equal(2, farm.State.Tools.CanLevel);
        Assert.Contains(farm.Session.LastMorningSummary!.Rows, r => r.Text == "Workshop: Watering can Lv 2 is ready." && r.Shortcut == "workshop");
        Assert.Empty(farm.Session.BuildWorkshop("workshop").Jobs);
    }

    [Fact]
    public void Snapshot_SaysWhyARecipeCannotStart()
    {
        var farm = new Farm();

        var rows = farm.Session.BuildWorkshop("workshop").Recipes;

        Assert.Equal("Needs Workshop Lv 2.", rows.Single(r => r.Id == "can2").Blocker);
        Assert.False(rows.Single(r => r.Id == "can2").CanStart);
        Assert.Equal("You need 8 more timber.", rows.Single(r => r.Id == "crates").Blocker);
        Assert.Equal("Made now", rows.Single(r => r.Id == "crates").TimeWords);
        Assert.Equal("Ready next morning", rows.Single(r => r.Id == "can2").TimeWords);
    }

    [Fact]
    public void CompostBay_TurnsScrapsIntoCompost_OverTwoNights()
    {
        var farm = Workshop();
        farm.Do(new Craft("compostbay"));
        InventoryService.Add(farm.State.Inventory, "crop_scrap", Quality.Standard, 10);

        Assert.True(farm.Do(new FeedCompostBay()).Ok);
        farm.Do(new Sleep());
        Assert.Equal(0, farm.State.Inventory.CountEverywhere("compost"));
        farm.Do(new Sleep());

        Assert.Equal(2, farm.State.Inventory.CountEverywhere("compost"));
        Assert.Contains(farm.Session.LastMorningSummary!.Rows, r => r.Text.Contains("Compost bay"));
    }

    // ---- the upgraded tools ----

    private static Farm Cleared(int hoe = 1, int can = 1, int basket = 1)
    {
        var farm = new Farm(pace: Pace.Classic);
        farm.State.Tools.HoeLevel = hoe;
        farm.State.Tools.CanLevel = can;
        farm.State.Tools.BasketLevel = basket;
        return farm;
    }

    [Fact]
    public void Hoe1_ClearsOnePlot_Hoe2_ClearsTheNextInTheRowToo()
    {
        var one = Cleared(hoe: 1);
        one.Do(new SelectTool(Tool.Hoe));
        one.Do(new UseTool("A1"));
        Assert.Equal(PlotState.Overgrown, one.Plot("B1").State);

        var two = Cleared(hoe: 2);
        two.Do(new SelectTool(Tool.Hoe));
        two.Do(new UseTool("A1"));
        Assert.Equal(PlotState.Empty, two.Plot("A1").State);
        Assert.Equal(PlotState.Empty, two.Plot("B1").State);
        Assert.Equal(PlotState.Overgrown, two.Plot("C1").State);
        Assert.Equal(PlotState.Overgrown, two.Plot("A2").State); // another row
    }

    [Fact]
    public void Can3_WatersARowOfThree_ForTwoStaminaInAll()
    {
        var farm = Cleared(can: 3);
        foreach (string id in new[] { "A1", "B1", "C1", "D1" }) farm.Do(new ClearPlot(id));
        int before = farm.State.Player.Stamina.Current;
        farm.Do(new SelectTool(Tool.WateringCan));

        Assert.True(farm.Do(new UseTool("A1")).Ok);

        Assert.All(new[] { "A1", "B1", "C1" }, id => Assert.Equal(100, farm.Plot(id).Water));
        Assert.True(farm.Plot("D1").Water < 100);
        Assert.Equal(2, before - farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void Can2_WatersOnePlot_ForOneStamina()
    {
        var farm = Cleared(can: 2);
        foreach (string id in new[] { "A1", "B1" }) farm.Do(new ClearPlot(id));
        int before = farm.State.Player.Stamina.Current;
        farm.Do(new SelectTool(Tool.WateringCan));

        farm.Do(new UseTool("A1"));

        Assert.Equal(1, before - farm.State.Player.Stamina.Current);
        Assert.True(farm.Plot("B1").Water < 100);
    }

    [Fact]
    public void Basket2_PicksEveryRipePlotInTheRow()
    {
        var farm = Cleared(basket: 2);
        foreach (string id in new[] { "A1", "B1", "C1", "A2" }) farm.PlantWatered(id, "lettuce");
        foreach (var (_, plot) in farm.State.AllPlots())
            if (plot.Crop is not null) plot.Crop.Progress = Farm.Content.Crop(plot.Crop.CropId).GrowthDays;
        farm.Session.Touch();
        farm.Do(new SelectTool(Tool.Basket));

        Assert.True(farm.Do(new UseTool("A1")).Ok);

        Assert.Equal(PlotState.Empty, farm.Plot("B1").State);
        Assert.Equal(PlotState.Empty, farm.Plot("C1").State);
        Assert.Equal(PlotState.Planted, farm.Plot("A2").State); // another row stays
    }

    [Fact]
    public void RowAndFollowing_AreByRowNumber()
    {
        var farm = new Farm();
        var field = farm.State.Fields["field"];
        var a1 = field.Plots.Single(p => p.Id == "A1");

        Assert.Equal(["A1", "B1", "C1", "D1"], GameSession.RowOf(field, a1).Select(p => p.Id));
        Assert.Equal(["B1", "C1"], GameSession.Following(field, a1, 2).Select(p => p.Id));
        Assert.Empty(GameSession.Following(field, field.Plots.Single(p => p.Id == "D1"), 2));
    }
}
