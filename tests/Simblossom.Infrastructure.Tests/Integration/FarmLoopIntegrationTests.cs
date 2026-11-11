using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;
using Simblossom.Engine;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Saves;
using Simblossom.Infrastructure.Tests.Saves;

namespace Simblossom.Infrastructure.Tests.Integration;

/// <summary>
/// The integration tests of V2 §19 that the systems built so far allow: content, engine, night and saves
/// working together through commands only. Market day and building upgrades join in Phases 7 and 8.
/// </summary>
public class FarmLoopIntegrationTests
{
    private static readonly GameContent Content = TempSaves.Content;
    private static readonly FarmLayout Layout = FarmLayoutLoader.Load(DirectoryContentSource.ForRepo());

    private static GameSession NewSession(ulong seed = 11, Pace pace = Pace.Relaxed, bool withWorld = false)
    {
        var session = new GameSession(NewGame.Create(Content, new NewGameOptions(seed, Pace: pace)), Content);
        if (withWorld) session.AttachWorld(Layout);
        return session;
    }

    private static void SleepUntil(GameSession session, Func<bool> done, int maxNights = 60, Action? eachMorning = null)
    {
        for (int i = 0; i < maxNights && !done(); i++)
        {
            eachMorning?.Invoke();
            Assert.True(session.Execute(new Sleep()).Ok);
        }
    }

    [Fact]
    public void Plant_Nights_Harvest_Sell()
    {
        var session = NewSession();
        var plot = session.State.FindPlot("A1", out _)!;

        Assert.True(session.Execute(new ClearPlot("A1")).Ok);
        Assert.True(session.Execute(new PlantSeed("A1", "lettuce")).Ok);
        SleepUntil(session, () => plot.IsReady(Content), eachMorning: () => session.Execute(new WaterPlot("A1")));
        Assert.True(plot.IsReady(Content));

        Assert.True(session.Execute(new HarvestPlot("A1")).Ok);
        int lettuce = session.State.Inventory.Satchel.Count("lettuce");
        Assert.InRange(lettuce, 2, 3);

        // Sell on the next weekday.
        SleepUntil(session, () => session.State.Date.IsStoreBuyingDay);
        var stack = session.Snapshot.Inventory.Satchel.Single(s => s.ItemId == "lettuce");
        Assert.True(session.Execute(new SellStack("lettuce", stack.Quality)).Ok);

        Assert.Equal(150 + stack.SellValue, session.State.Wallet.Coins);
        Assert.Equal(0, session.State.Inventory.Satchel.Count("lettuce"));
        Assert.Equal(PlotState.Empty, plot.State);
    }

    [Fact]
    public void Save_NewSession_Load_SameState()
    {
        using var saves = new TempSaves();
        var session = NewSession(seed: 5, pace: Pace.Classic);
        foreach (string id in new[] { "A1", "B1", "C1" })
        {
            session.Execute(new ClearPlot(id));
            session.Execute(new PlantSeed(id, "turnip"));
            session.Execute(new WaterPlot(id));
        }
        session.Execute(new Sleep());
        session.Execute(new Sleep());

        saves.Repository.Save(1, session.State);
        var reloaded = new GameSession(saves.Repository.Load(1).State!, Content);

        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(reloaded.State));
        Assert.Equal(session.Snapshot.Hud, reloaded.Snapshot.Hud);
        Assert.Equal(session.Snapshot.Plots, reloaded.Snapshot.Plots);
    }

    [Fact]
    public void BuyThings_Save_Reload_ThePurchaseAndTheCoinsAreKept()
    {
        using var saves = new TempSaves();
        var session = NewSession();
        string? savedBecause = null;
        session.AutosaveRequested += why =>
        {
            savedBecause = why;
            saves.Repository.Save(1, session.State);
        };

        Assert.True(session.Execute(new BuyItems([new BasketEntry("potato", true, 4), new BasketEntry("timber", false, 5)])).Ok);

        Assert.Equal("purchase", savedBecause); // a purchase autosaves at once
        var reloaded = saves.Repository.Load(1).State!;
        Assert.Equal(150 - 48 - 30, reloaded.Wallet.Coins);
        Assert.Equal(4, reloaded.Inventory.SeedCount("potato"));
        Assert.Equal(5, reloaded.Inventory.Satchel.Count("timber"));
    }

    [Fact]
    public void SleepingAutosaves_AndAReloadWakesOnTheSameMorning()
    {
        using var saves = new TempSaves();
        var session = NewSession();
        session.AutosaveRequested += _ => saves.Repository.Save(2, session.State);

        session.Execute(new Sleep());
        session.Execute(new Sleep());

        var reloaded = saves.Repository.Load(2).State!;
        Assert.Equal(new GameDate(1, Season.Spring, 3), reloaded.Date);
        Assert.Equal(session.State.Forecast.Days, reloaded.Forecast.Days);
        Assert.Equal(100, reloaded.Player.Stamina.Current);
    }

    [Theory]
    [InlineData(Pace.Relaxed)]
    [InlineData(Pace.Classic)]
    public void MissedDays_DoNotDestroyAnything(Pace pace)
    {
        var session = NewSession(seed: 3, pace: pace);
        string[] planted = ["A1", "B1", "C1", "D1"];
        foreach (string id in planted)
        {
            session.Execute(new ClearPlot(id));
            session.Execute(new PlantSeed(id, id is "A1" or "B1" ? "lettuce" : "turnip"));
        }
        session.Execute(new WaterPlot("A1"));
        int coins = session.State.Wallet.Coins;

        // Two whole seasons of sleeping without touching the farm.
        for (int i = 0; i < 56; i++) Assert.True(session.Execute(new Sleep()).Ok);

        Assert.Equal(new GameDate(1, Season.Autumn, 1), session.State.Date);
        foreach (string id in planted)
        {
            var plot = session.State.FindPlot(id, out _)!;
            Assert.Equal(PlotState.Planted, plot.State);
            Assert.NotNull(plot.Crop);
        }
        Assert.Equal(coins, session.State.Wallet.Coins);
        Assert.Equal(12 - 2, session.State.Inventory.SeedCount("lettuce"));

        // And the crops can still be brought to harvest.
        var a1 = session.State.FindPlot("A1", out _)!;
        SleepUntil(session, () => a1.IsReady(Content), eachMorning: () => session.Execute(new WaterPlot("A1")));
        Assert.True(a1.IsReady(Content));
        Assert.True(session.Execute(new HarvestPlot("A1")).Ok);
    }

    [Fact]
    public void AReadyCrop_LeftForAYear_IsStillThere_AndStillSells()
    {
        var session = NewSession();
        session.Execute(new ClearPlot("A1"));
        session.Execute(new PlantSeed("A1", "turnip"));
        var plot = session.State.FindPlot("A1", out _)!;
        SleepUntil(session, () => plot.IsReady(Content), eachMorning: () => session.Execute(new WaterPlot("A1")));

        for (int i = 0; i < GameDate.DaysPerYear; i++) session.Execute(new Sleep());

        Assert.True(plot.IsReady(Content));
        Assert.True(session.Execute(new HarvestPlot("A1")).Ok);
        Assert.True(session.State.Inventory.Satchel.Count("turnip") >= 2);
    }

    [Fact]
    public void TheWholeLoop_ByWalking_TapToolWalkArriveAct()
    {
        var session = NewSession(withWorld: true);
        session.PlaceFarmer(Layout.Spawn.X, Layout.Spawn.Y);

        void Use(Tool tool, string plotId)
        {
            session.Execute(new SelectTool(tool));
            Assert.True(session.Execute(new UseTool(plotId)).Ok);
            for (int i = 0; i < 60 * 30 && session.IsWalking; i++) session.Tick(TimeSpan.FromSeconds(1 / 60.0));
            Assert.False(session.IsWalking);
        }

        Use(Tool.Hoe, "C3");
        Use(Tool.Seeds, "C3");
        Use(Tool.WateringCan, "C3");
        var plot = session.State.FindPlot("C3", out _)!;
        Assert.Equal("lettuce", plot.Crop!.CropId);
        Assert.Equal(100, plot.Water);

        SleepUntil(session, () => plot.IsReady(Content), eachMorning: () =>
        {
            if (plot.Water < 100) Use(Tool.WateringCan, "C3"); // on a rainy morning the soil is already soaked
        });
        Use(Tool.Basket, "C3");

        Assert.Equal(PlotState.Empty, plot.State);
        Assert.True(session.State.Inventory.Satchel.Count("lettuce") >= 2);
    }

    [Fact]
    public void AFullSeason_OnTheHomeField_EarnsMoreThanItCosts()
    {
        // A sanity check on the balance: 28 days of lettuce and turnips, selling on weekdays, buying seeds back.
        var session = NewSession(seed: 2026);
        string[] ids = session.State.Fields[NewGame.HomeFieldId].Plots.Select(p => p.Id).ToArray();
        foreach (string id in ids) session.Execute(new ClearPlot(id));

        for (int day = 0; day < 28; day++)
        {
            if (session.State.Date.IsStoreBuyingDay)
            {
                foreach (var stack in session.Snapshot.Inventory.Satchel.Where(s => s.SellValue > 0).ToList())
                    session.Execute(new SellStack(stack.ItemId, stack.Quality));
                int empty = ids.Count(id => session.State.FindPlot(id, out _)!.State == PlotState.Empty);
                int have = session.State.Inventory.SeedCount("lettuce") + session.State.Inventory.SeedCount("turnip");
                if (empty > have && session.State.Wallet.Coins >= 10 * (empty - have))
                    session.Execute(new BuyItems([new BasketEntry("lettuce", true, empty - have)]));
            }
            foreach (string id in ids)
            {
                var plot = session.State.FindPlot(id, out _)!;
                if (plot.IsReady(Content)) session.Execute(new HarvestPlot(id));
                if (plot.State == PlotState.Empty)
                {
                    if (session.State.Inventory.SeedCount("lettuce") > 0) session.Execute(new PlantSeed(id, "lettuce"));
                    else if (session.State.Inventory.SeedCount("turnip") > 0) session.Execute(new PlantSeed(id, "turnip"));
                }
                if (plot.State == PlotState.Planted && plot.Water < 50) session.Execute(new WaterPlot(id));
            }
            session.Execute(new Sleep());
        }

        Assert.True(session.State.Wallet.Coins > 600, $"Only {session.State.Wallet.Coins} coins after a season.");
        Assert.Equal(new GameDate(1, Season.Summer, 1), session.State.Date);
    }
}
