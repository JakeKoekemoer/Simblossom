using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Engine.Tests;

/// <summary>Shared set-up for engine tests: real content, a new farm, and the events it raised.</summary>
public sealed class Farm
{
    public static readonly GameContent Content = ContentLoader.Load(DirectoryContentSource.ForRepo());

    public Farm(ulong seed = 2026, Pace pace = Pace.Relaxed)
    {
        State = NewGame.Create(Content, new NewGameOptions(seed, Pace: pace));
        // SB-34: a new farm starts with the Tree stump seat; the bench tests written for the full bench (and the rest of the
        // suite) use the top level unless they set their own. BenchLevelTests covers the lower levels.
        State.BuildingLevels[Buildings.Bench] = 3;
        Session = new GameSession(State, Content);
        Session.EventRaised += Events.Add;
    }

    /// <summary>A farm built from a state the test prepared (for example one made with a different StartChapter).</summary>
    public Farm(GameState state)
    {
        State = state;
        Session = new GameSession(state, Content);
        Session.EventRaised += Events.Add;
    }

    public GameState State { get; }

    public GameSession Session { get; }

    public List<IGameEvent> Events { get; } = [];

    public Plot Plot(string id) => State.FindPlot(id, out _)!;

    public CommandResult Do(ICommand command) => Session.Execute(command);

    public T Last<T>() where T : IGameEvent => Events.OfType<T>().Last();

    /// <summary>Clears, plants and waters a plot with the given seed.</summary>
    public void PlantWatered(string plotId, string cropId)
    {
        Assert.True(Do(new ClearPlot(plotId)).Ok);
        Assert.True(Do(new PlantSeed(plotId, cropId)).Ok);
        Assert.True(Do(new WaterPlot(plotId)).Ok);
    }
}

public class NewGameTests
{
    [Fact]
    public void StartingState_MatchesTheSpec()
    {
        var farm = new Farm();
        var s = farm.State;

        Assert.Equal(GameDate.Start, s.Date);
        Assert.Equal(150, s.Wallet.Coins);
        Assert.Equal(12, s.Inventory.SeedCount("lettuce"));
        Assert.Equal(6, s.Inventory.SeedCount("turnip"));
        Assert.Equal((1, 1, 1), (s.Tools.CanLevel, s.Tools.HoeLevel, s.Tools.BasketLevel));
        Assert.Equal((100, 100), (s.Player.Stamina.Current, s.Player.Stamina.Max));
        Assert.Equal(20, s.Inventory.Satchel.Capacity);
        Assert.Equal(24, s.Inventory.Storage.Capacity);
        Assert.Equal(Pace.Relaxed, s.Pace);
        // SB-34: the Farm helper sets the bench to its top level; a real new farm starts at 1 (BenchLevelTests).
        Assert.All(Buildings.All.Where(b => b != Buildings.Bench), b => Assert.Equal(1, s.Level(b)));
    }

    [Fact]
    public void HomeField_HasSixteenOvergrownPlots_BehindTheHedgerow()
    {
        var home = new Farm().State.Fields[NewGame.HomeFieldId];

        Assert.Equal(16, home.Plots.Count);
        Assert.Equal(1, home.FenceLevel);
        Assert.All(home.Plots, p => Assert.Equal(PlotState.Overgrown, p.State));
        Assert.Equal(["A1", "B1", "C1", "D1", "A2"], home.Plots.Take(5).Select(p => p.Id));
        Assert.Single(new Farm().State.Fields); // the other fields don't exist yet
    }

    [Fact]
    public void TheFirstDay_IsSunny_AndTheForecastIsReady()
    {
        var s = new Farm().State;

        Assert.Equal(WeatherKind.Sunny, s.Forecast.Today.Kind);
        Assert.Equal(8, s.Forecast.Days.Count);
    }

    [Fact]
    public void SameSeed_SameForecast_DifferentSeed_DifferentForecast()
    {
        Assert.Equal(new Farm(7).State.Forecast.Days, new Farm(7).State.Forecast.Days);
        Assert.NotEqual(new Farm(7).State.Forecast.Days, new Farm(8).State.Forecast.Days);
    }

    [Fact]
    public void Options_SetNamesPaceAndLook()
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(1, "Sam", "Bramble Farm", "he", Pace.Classic, new FarmerLook(Skin: 3, HairStyle: "curly")));

        Assert.Equal(("Sam", "Bramble Farm", "he"), (state.Player.Name, state.Player.FarmName, state.Player.Pronouns));
        Assert.Equal(Pace.Classic, state.Pace);
        Assert.Equal("curly", state.Player.Look.HairStyle);
    }
}

public class GameSessionPlotTests
{
    [Fact]
    public void Clear_CostsStamina_AndRaisesEvents()
    {
        var farm = new Farm();

        var result = farm.Do(new ClearPlot("A1"));

        Assert.True(result.Ok);
        Assert.Equal(PlotState.Empty, farm.Plot("A1").State);
        Assert.Equal(98, farm.State.Player.Stamina.Current); // Relaxed: 2
        Assert.Contains(new PlotCleared("A1"), farm.Events);
        Assert.Equal(new StaminaChanged(98, 100), farm.Last<StaminaChanged>());
    }

    [Fact]
    public void Clear_OnClassic_CostsFour()
    {
        var farm = new Farm(pace: Pace.Classic);

        farm.Do(new ClearPlot("A1"));

        Assert.Equal(96, farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void ARefusedCommand_ChangesNothing_AndRaisesAnError()
    {
        var farm = new Farm();
        long version = farm.Session.Version;

        var result = farm.Do(new PlantSeed("A1", "lettuce")); // still overgrown

        Assert.False(result.Ok);
        Assert.Equal("Clear the weeds first.", result.Reason);
        Assert.Equal(version, farm.Session.Version);
        Assert.Equal(12, farm.State.Inventory.SeedCount("lettuce"));
        Assert.Equal(100, farm.State.Player.Stamina.Current);
        Assert.Equal(new ErrorEvent("Clear the weeds first."), farm.Events.Single());
    }

    [Fact]
    public void Plant_UsesASeed_AndTheSelectedSeedByDefault()
    {
        var farm = new Farm();
        farm.Do(new ClearPlot("A1"));

        var result = farm.Do(new PlantSeed("A1"));

        Assert.True(result.Ok);
        Assert.Equal("lettuce", farm.Plot("A1").Crop!.CropId);
        Assert.Equal(11, farm.State.Inventory.SeedCount("lettuce"));
        Assert.Contains(new Planted("A1", "lettuce"), farm.Events);
    }

    [Fact]
    public void Plant_WithoutThatSeed_IsRefused()
    {
        var farm = new Farm();
        farm.Do(new ClearPlot("A1"));

        var result = farm.Do(new PlantSeed("A1", "pumpkin"));

        Assert.False(result.Ok);
        Assert.Equal("You have none of those seeds.", result.Reason);
    }

    [Fact]
    public void Plant_OutOfSeason_Works_AndToastsTheWarning()
    {
        var farm = new Farm();
        farm.State.Date = new GameDate(1, Season.Summer, 3);
        farm.Do(new ClearPlot("A1"));

        var result = farm.Do(new PlantSeed("A1", "lettuce"));

        Assert.True(result.Ok);
        Assert.Equal("Out of season: it will rest until Autumn.", result.Note);
        Assert.Equal(new ToastEvent("Out of season: it will rest until Autumn."), farm.Last<ToastEvent>());
    }

    [Fact]
    public void UsingTheLastSeed_MovesTheSeedChipToAnotherSeed()
    {
        var farm = new Farm();
        farm.State.Inventory.Seeds["lettuce"] = 1;
        farm.Do(new ClearPlot("A1"));

        farm.Do(new PlantSeed("A1"));

        Assert.Equal("turnip", farm.State.Tools.SelectedSeed);
    }

    [Fact]
    public void Water_FillsThePlot_AndASecondWaterIsRefused()
    {
        var farm = new Farm();
        farm.Do(new ClearPlot("A1"));

        Assert.True(farm.Do(new WaterPlot("A1")).Ok);
        Assert.Equal(100, farm.Plot("A1").Water);
        Assert.Equal(97, farm.State.Player.Stamina.Current); // 2 for clearing + 1 for watering on Relaxed

        var again = farm.Do(new WaterPlot("A1"));
        Assert.False(again.Ok);
        Assert.Equal(97, farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void Harvest_PutsTheCropInTheSatchel_WithAScrap_AndEmptiesThePlot()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Plot("A1").Crop!.Progress = 4;

        var result = farm.Do(new HarvestPlot("A1"));

        Assert.True(result.Ok);
        var harvested = farm.Last<Harvested>();
        Assert.Equal(("A1", "lettuce"), (harvested.PlotId, harvested.ItemId));
        Assert.InRange(harvested.Quantity, 2, 3);
        Assert.Equal(harvested.Quantity, farm.State.Inventory.Satchel.Count("lettuce"));
        Assert.Equal(1, farm.State.Inventory.Satchel.Count("crop_scrap"));
        Assert.Equal(PlotState.Empty, farm.Plot("A1").State);
    }

    [Fact]
    public void Harvest_BeforeReady_IsRefused()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");

        var result = farm.Do(new HarvestPlot("A1"));

        Assert.False(result.Ok);
        Assert.Equal("It isn't ready to pick yet.", result.Reason);
    }

    [Fact]
    public void Harvest_WithNoRoomAnywhere_IsRefused_AndTheCropStaysReady()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Plot("A1").Crop!.Progress = 4;
        farm.State.Inventory.Satchel.Capacity = 0;
        farm.State.Inventory.Storage.Capacity = 0;
        farm.State.Inventory.Crops.Capacity = 0;
        int staminaBefore = farm.State.Player.Stamina.Current;

        var result = farm.Do(new HarvestPlot("A1"));

        Assert.False(result.Ok);
        Assert.Equal("Your satchel and the shed are both full. Make some room first.", result.Reason);
        Assert.True(farm.Plot("A1").IsReady(Farm.Content));
        Assert.Equal(staminaBefore, farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void Harvest_WithAFullSatchel_GoesToTheShed_AndSaysSo()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Plot("A1").Crop!.Progress = 4;
        farm.State.Inventory.Satchel.Capacity = 0;

        var result = farm.Do(new HarvestPlot("A1"));

        Assert.True(result.Ok);
        Assert.StartsWith("Satchel full · ", result.Note);
        Assert.True(farm.State.Inventory.Crops.Count("lettuce") >= 2);
    }

    [Fact]
    public void DigUp_AsksFirst_ThenRemovesTheCrop()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");

        var asked = farm.Do(new DigUp("A1", Confirmed: false));
        Assert.False(asked.Ok);
        Assert.True(asked.NeedsConfirmation);
        Assert.DoesNotContain(farm.Events, e => e is ErrorEvent); // a question is not an error
        Assert.NotNull(farm.Plot("A1").Crop);

        var done = farm.Do(new DigUp("A1", Confirmed: true));
        Assert.True(done.Ok);
        Assert.Null(farm.Plot("A1").Crop);
        Assert.Equal(1, farm.State.Inventory.Satchel.Count("crop_scrap"));
    }

    [Fact]
    public void Compost_NeedsCompost_ThenMakesTheSoilRich()
    {
        var farm = new Farm();
        farm.Do(new ClearPlot("A1"));

        var none = farm.Do(new CompostPlot("A1"));
        Assert.False(none.Ok);
        Assert.Equal("You have no compost. The store sells it.", none.Reason);

        InventoryService.Add(farm.State.Inventory, "compost", Quality.Standard, 3);
        Assert.True(farm.Do(new CompostPlot("A1")).Ok);
        Assert.Equal(2, farm.State.Inventory.Satchel.Count("compost"));
        Assert.Equal(85, farm.Plot("A1").Fertility);
        Assert.True(farm.Plot("A1").RichBonus);

        Assert.False(farm.Do(new CompostPlot("A1")).Ok);
        Assert.Equal(2, farm.State.Inventory.Satchel.Count("compost")); // none wasted
    }

    [Fact]
    public void AtZeroStamina_ToolActionsAreRefused_ButSellingStillWorks()
    {
        var farm = new Farm();
        farm.State.Player.Stamina.Current = 0;
        farm.State.Date = new GameDate(1, Season.Spring, 2); // Monday
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 2);

        var clear = farm.Do(new ClearPlot("A1"));
        var sell = farm.Do(new SellStack("lettuce", QualityLevel.Standard));

        Assert.False(clear.Ok);
        Assert.Equal("You're worn out. Sit on the bench for a moment, or go to bed.", clear.Reason);
        Assert.True(sell.Ok);
        Assert.Equal(171, farm.State.Wallet.Coins);
    }

    [Fact]
    public void UnknownPlot_IsRefused()
    {
        Assert.False(new Farm().Do(new WaterPlot("Z9")).Ok);
    }
}

public class GameSessionToolTests
{
    [Fact]
    public void UseTool_DoesTheSelectedToolsJob()
    {
        var farm = new Farm();

        farm.Do(new SelectTool(Tool.Hoe));
        Assert.True(farm.Do(new UseTool("A1")).Ok);
        farm.Do(new SelectTool(Tool.Seeds));
        Assert.True(farm.Do(new UseTool("A1")).Ok);
        farm.Do(new SelectTool(Tool.WateringCan));
        Assert.True(farm.Do(new UseTool("A1")).Ok);
        farm.Plot("A1").Crop!.Progress = 4;
        farm.Do(new SelectTool(Tool.Basket));
        Assert.True(farm.Do(new UseTool("A1")).Ok);

        Assert.Equal(PlotState.Empty, farm.Plot("A1").State);
        Assert.True(farm.State.Inventory.Satchel.Count("lettuce") >= 2);
    }

    [Fact]
    public void TheHoe_OnAPlantedPlot_IsRefused_DiggingUpIsOnTheCard()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Do(new SelectTool(Tool.Hoe));

        Assert.False(farm.Do(new UseTool("A1")).Ok);
        Assert.NotNull(farm.Plot("A1").Crop);
    }

    [Fact]
    public void SelectTool_ChangesTheHudVerb()
    {
        var farm = new Farm();

        farm.Do(new SelectTool(Tool.WateringCan));

        Assert.Equal(Tool.WateringCan, farm.Session.Snapshot.Hud.SelectedTool);
        Assert.Equal("Water", farm.Session.Snapshot.Hud.ToolVerb);
        Assert.Contains(new ToolSelected(Tool.WateringCan), farm.Events);
    }

    [Fact]
    public void NextSeed_CyclesThroughOwnedSeeds()
    {
        var farm = new Farm();

        farm.Do(new NextSeed());
        Assert.Equal("turnip", farm.State.Tools.SelectedSeed);
        farm.Do(new NextSeed());
        Assert.Equal("lettuce", farm.State.Tools.SelectedSeed);
    }

    [Fact]
    public void SelectSeed_NeedsThatSeedInThePouch()
    {
        var farm = new Farm();

        Assert.True(farm.Do(new SelectSeed("turnip")).Ok);
        Assert.False(farm.Do(new SelectSeed("pumpkin")).Ok);
        Assert.Equal("turnip", farm.State.Tools.SelectedSeed);
    }
}

public class GameSessionStoreTests
{
    [Fact]
    public void Buy_TakesCoins_RaisesEvents_AndAsksForASave()
    {
        var farm = new Farm();
        var saves = new List<string>();
        farm.Session.AutosaveRequested += saves.Add;

        var result = farm.Do(new BuyItems([new BasketEntry("potato", true, 2), new BasketEntry("compost", false, 1)]));

        Assert.True(result.Ok);
        Assert.Equal(150 - 24 - 15, farm.State.Wallet.Coins);
        Assert.Equal(2, farm.State.Inventory.SeedCount("potato"));
        Assert.Contains(new Bought(39), farm.Events);
        Assert.Contains(new CoinsChanged(111), farm.Events);
        Assert.Equal(["purchase"], saves);
    }

    [Fact]
    public void Buy_TooCostly_IsRefused()
    {
        var farm = new Farm();

        var result = farm.Do(new BuyItems([new BasketEntry("paint", false, 10)]));

        Assert.False(result.Ok);
        Assert.Equal("You need 100 more coins.", result.Reason);
        Assert.Equal(150, farm.State.Wallet.Coins);
    }

    [Fact]
    public void Sell_OnTheWeekend_IsRefused_OnMondayItPays()
    {
        var farm = new Farm();
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Fresh, 3);

        var sunday = farm.Do(new SellStack("lettuce", QualityLevel.Fresh)); // Day 1 is a Sunday
        farm.State.Date = farm.State.Date.Next();
        var monday = farm.Do(new SellStack("lettuce", QualityLevel.Fresh));

        Assert.False(sunday.Ok);
        Assert.Equal("The store buys produce and fish on weekdays. At the weekend, sell them at the market stall.", sunday.Reason);
        Assert.True(monday.Ok);
        Assert.Equal("Sold 3 · +40 coins", monday.Note);
        Assert.Equal(new Sold("lettuce", 3, 40), farm.Last<Sold>());
        Assert.Equal(190, farm.State.Wallet.Coins);
    }

    [Fact]
    public void MoveStack_AndStoreAllProduce_GoThroughCommands()
    {
        var farm = new Farm();
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Fresh, 3);
        InventoryService.Add(farm.State.Inventory, "egg", Quality.Standard, 2);
        InventoryService.Add(farm.State.Inventory, "timber", Quality.Standard, 4);

        Assert.True(farm.Do(new MoveStack(true, "timber", QualityLevel.Standard)).Ok);
        var stored = farm.Do(new StoreAllProduce());

        Assert.True(stored.Ok);
        Assert.Equal("5 stored in the shed", stored.Note);
        Assert.Equal(0, farm.State.Inventory.Satchel.Used);
        Assert.Equal((2, 1), (farm.State.Inventory.Storage.Used, farm.State.Inventory.Crops.Used));
        Assert.False(farm.Do(new StoreAllProduce()).Ok); // nothing left to store
    }

    [Fact]
    public void SetPace_ChangesTheRules()
    {
        var farm = new Farm();

        farm.Do(new SetPace(PaceSetting.Classic));

        Assert.Equal(Pace.Classic, farm.State.Pace);
        Assert.Equal(PaceSetting.Classic, farm.Session.Snapshot.Hud.Pace);
    }
}

public class SnapshotTests
{
    [Fact]
    public void Listeners_SeeTheNewSnapshot_WhenAnEventArrives()
    {
        // The HUD refreshes on events: it must never read the snapshot from before the command.
        var farm = new Farm();
        var seen = new List<(string Event, string Date, int Coins, PlotStatus A1)>();
        farm.Session.EventRaised += e =>
        {
            var s = farm.Session.Snapshot;
            seen.Add((e.GetType().Name, s.Hud.ShortDateText, s.Hud.Coins, s.Plot("A1")!.Status));
        };

        farm.Do(new ClearPlot("A1"));
        farm.Do(new BuyItems([new BasketEntry("potato", true, 1)]));
        farm.Do(new Sleep());

        Assert.Contains(seen, x => x.Event == nameof(PlotCleared) && x.A1 == PlotStatus.Empty);
        Assert.Contains(seen, x => x.Event == nameof(Bought) && x.Coins == 138);
        Assert.Contains(seen, x => x.Event == nameof(DayEnded) && x.Date == "Spring 2");
    }

    [Fact]
    public void ACommandSentFromAnEventHandler_StillRaisesItsEventsInOrder()
    {
        var farm = new Farm();
        var names = new List<string>();
        farm.Session.EventRaised += e =>
        {
            names.Add(e.GetType().Name);
            if (e is PlotCleared) farm.Session.Execute(new WaterPlot("A1"));
        };

        farm.Do(new ClearPlot("A1"));

        Assert.Equal([nameof(PlotCleared), nameof(Watered), nameof(StaminaChanged), nameof(StaminaChanged)], names);
        Assert.Equal(100, farm.Plot("A1").Water);
    }

    [Fact]
    public void Snapshot_IsCachedUntilSomethingChanges()
    {
        var farm = new Farm();

        var a = farm.Session.Snapshot;
        var b = farm.Session.Snapshot;
        farm.Do(new ClearPlot("A1"));
        var c = farm.Session.Snapshot;

        Assert.Same(a, b);
        Assert.NotSame(a, c);
        Assert.True(c.Version > a.Version);
    }

    [Fact]
    public void Hud_ShowsTheStartingFacts_InWords()
    {
        var hud = new Farm().Session.Snapshot.Hud;

        Assert.Equal("Sunday, Spring 1, Year 1", hud.DateText);
        Assert.Equal("Sunny", hud.WeatherWords);
        Assert.Equal(150, hud.Coins);
        Assert.Equal((100, 100), (hud.Stamina, hud.StaminaMax));
        Assert.Equal(("lettuce", "Lettuce", 12), (hud.SelectedSeed, hud.SelectedSeedName, hud.SelectedSeedCount));
        Assert.Equal("Clear", hud.ToolVerb);
    }

    [Fact]
    public void Plots_AreDescribedInWords()
    {
        var farm = new Farm();
        Assert.Equal(PlotStatus.Overgrown, farm.Session.Snapshot.Plot("A1")!.Status);
        Assert.Equal("Overgrown with weeds", farm.Session.Snapshot.Plot("A1")!.StageWords);

        farm.Do(new ClearPlot("A1"));
        var empty = farm.Session.Snapshot.Plot("A1")!;
        Assert.Equal((PlotStatus.Empty, "Empty soil", "Needs water", "Soil · Good"), (empty.Status, empty.StageWords, empty.WaterWords, empty.SoilWords));

        farm.Do(new PlantSeed("A1"));
        farm.Do(new WaterPlot("A1"));
        var growing = farm.Session.Snapshot.Plot("A1")!;
        Assert.Equal((PlotStatus.Growing, "lettuce", "Lettuce", 0, "Just planted", true, "Watered"),
            (growing.Status, growing.CropId, growing.CropName, growing.Stage, growing.StageWords, growing.Watered, growing.WaterWords));
        Assert.Equal("Yields 2–3 · about 12 coins each", growing.YieldWords);
        Assert.Equal(4, growing.NightsLeft);

        farm.Plot("A1").Crop!.Progress = 4;
        farm.Session.Touch();
        Assert.Equal((PlotStatus.Ready, 4, "Ready to pick"), (farm.Session.Snapshot.Plot("A1")!.Status, farm.Session.Snapshot.Plot("A1")!.Stage, farm.Session.Snapshot.Plot("A1")!.StageWords));
    }

    [Fact]
    public void ARestingCrop_SaysSo()
    {
        var farm = new Farm();
        farm.State.Date = new GameDate(1, Season.Summer, 1);
        farm.Do(new ClearPlot("A1"));
        farm.Do(new PlantSeed("A1", "lettuce"));

        var plot = farm.Session.Snapshot.Plot("A1")!;

        Assert.Equal(PlotStatus.Resting, plot.Status);
        Assert.Equal("Resting until Autumn", plot.StageWords);
    }

    [Fact]
    public void Inventory_ListsStacksWithNamesAndSellValues()
    {
        var farm = new Farm();
        InventoryService.Add(farm.State.Inventory, "strawberry", Quality.Fresh, 4);
        InventoryService.Add(farm.State.Inventory, "timber", Quality.Standard, 2);
        farm.Session.Touch();

        var inv = farm.Session.Snapshot.Inventory;

        Assert.Equal((2, 20, 0, 24), (inv.SatchelUsed, inv.SatchelCapacity, inv.StorageUsed, inv.StorageCapacity));
        // A new farm has 16 overgrown plots: charm -16, so produce sells at 0.968 of its list price (SB-20).
        Assert.Equal(new StackSnapshot("strawberry", "Strawberry", QualityLevel.Fresh, 4, 116, "Produce"), inv.Satchel[0]);
        Assert.Equal(0, inv.Satchel[1].SellValue);
        Assert.Equal([new SeedSnapshot("lettuce", "Lettuce seeds", 12), new SeedSnapshot("turnip", "Turnip seeds", 6)], inv.Seeds);
    }
}
