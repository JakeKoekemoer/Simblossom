using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Rng;

namespace Simblossom.Engine.Tests;

public class NightRunnerTests
{
    /// <summary>Replaces the forecast so tomorrow's weather is known.</summary>
    private static void ForceTomorrow(Farm farm, WeatherKind kind, bool todayHot = false)
    {
        var days = farm.State.Forecast.Days.ToList();
        days[0] = new DayWeather(todayHot ? WeatherKind.Sunny : days[0].Kind, todayHot);
        days[1] = new DayWeather(kind, false);
        var restored = Forecast.Restore(farm.State.Forecast.FirstDate, days);
        typeof(Simblossom.Domain.State.GameState).GetProperty("Forecast")!.SetValue(farm.State, restored);
    }

    [Fact]
    public void TheSteps_RunInTheOrderOfTheSpec()
    {
        var farm = new Farm();

        farm.Do(new Sleep());

        Assert.Equal(
            ["1 growth", "2 water drain", "3 nibbling", "4 animals and trees", "5 jobs", "6 passive sales",
             "7 story and orders", "8 date", "9 weather", "10 morning jobs", "11 stamina", "12 save"],
            farm.Session.LastNight!.Steps);
    }

    [Fact]
    public void Hooks_RunAtTheirPlaceInThePipeline()
    {
        var farm = new Farm();
        var order = new List<string>();
        farm.Session.Night.AnimalsAndTrees = (s, _) => order.Add($"animals on {s.State.Date.Day}");
        farm.Session.Night.Jobs = (_, _) => order.Add("jobs");
        farm.Session.Night.PassiveSales = (_, _) => order.Add("sales");
        farm.Session.Night.StoryAndOrders = (_, _) => order.Add("story");
        farm.Session.Night.MorningJobs = (s, _) => order.Add($"morning on {s.State.Date.Day}");

        farm.Do(new Sleep());

        // Animals still see the old date; morning jobs see the new one.
        Assert.Equal(["animals on 1", "jobs", "sales", "story", "morning on 2"], order);
    }

    [Fact]
    public void Step1_Growth_HappensBeforeStep2_Drain()
    {
        // Water 50 is enough for lettuce (25). If the drain ran first it would be 0 and the crop would not grow.
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Plot("A1").Water = 50;
        ForceTomorrow(farm, WeatherKind.Sunny);

        farm.Do(new Sleep());

        Assert.Equal(1, farm.Plot("A1").Crop!.Progress);
        Assert.Equal(0, farm.Plot("A1").Water);
    }

    [Fact]
    public void Step1_Growth_CountsWhatHappened()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.PlantWatered("B1", "lettuce");
        farm.Plot("B1").Crop!.Progress = 3;
        farm.Do(new ClearPlot("C1"));
        farm.Do(new PlantSeed("C1", "turnip")); // not watered
        ForceTomorrow(farm, WeatherKind.Sunny);

        farm.Do(new Sleep());

        var night = farm.Session.LastNight!;
        Assert.Equal(2, night.Grew);
        Assert.Equal(["B1"], night.BecameReady);
        Assert.Equal(1, night.Dry);
    }

    [Fact]
    public void Step2_WaterDrain_IsFifty_AndMoreAfterAHotDay()
    {
        var normal = new Farm();
        normal.PlantWatered("A1", "lettuce");
        ForceTomorrow(normal, WeatherKind.Sunny);
        normal.Do(new Sleep());

        var hot = new Farm();
        hot.PlantWatered("A1", "lettuce");
        ForceTomorrow(hot, WeatherKind.Sunny, todayHot: true);
        hot.Do(new Sleep());

        Assert.Equal(50, normal.Plot("A1").Water);
        Assert.Equal(35, hot.Plot("A1").Water);
    }

    [Fact]
    public void Step2_Drain_IsHalved_BehindAPicketFence()
    {
        var farm = new Farm();
        farm.State.Fields[NewGame.HomeFieldId].FenceLevel = 3;
        farm.PlantWatered("A1", "lettuce");
        ForceTomorrow(farm, WeatherKind.Sunny);

        farm.Do(new Sleep());

        Assert.Equal(75, farm.Plot("A1").Water);
    }

    [Fact]
    public void Step3_Nibbling_OnlyOnClassic()
    {
        int Nibbles(Pace pace)
        {
            var farm = new Farm(seed: 99, pace: pace);
            foreach (var plot in farm.State.Fields[NewGame.HomeFieldId].Plots)
            {
                PlotService.Clear(plot, Farm.Content);
                PlotService.Plant(plot, Farm.Content.Crop("corn"), Season.Summer, Farm.Content);
            }
            int total = 0;
            for (int i = 0; i < 40; i++)
            {
                farm.Do(new Sleep());
                total += farm.Session.LastNight!.Nibbled.Count;
            }
            return total;
        }

        Assert.Equal(0, Nibbles(Pace.Relaxed));
        Assert.InRange(Nibbles(Pace.Classic), 1, 16); // at most once per crop
    }

    [Fact]
    public void Step8_TheDateMovesForwardOneDay()
    {
        var farm = new Farm();

        farm.Do(new Sleep());

        Assert.Equal(new GameDate(1, Season.Spring, 2), farm.State.Date);
        Assert.Equal(GameDate.Start, farm.Session.LastNight!.SleptOn);
        Assert.Equal(farm.State.Date, farm.Session.LastNight.WokeOn);
    }

    [Fact]
    public void Step8_OnTheFirstDayOfASeason_TheSeasonChangeRuns_AndNothingIsRemoved()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.State.Date = new GameDate(1, Season.Spring, 28);
        bool hookRan = false;
        farm.Session.Night.SeasonChange = (_, _) => hookRan = true;

        farm.Do(new Sleep());

        Assert.Equal(new GameDate(1, Season.Summer, 1), farm.State.Date);
        Assert.True(farm.Session.LastNight!.SeasonChanged);
        Assert.True(hookRan);
        Assert.Equal("lettuce", farm.Plot("A1").Crop!.CropId); // out of season now, but still there
        Assert.Equal(PlotStatus.Resting, farm.Session.Snapshot.Plot("A1")!.Status);
    }

    [Fact]
    public void Step9_TheNewDaysWeather_IsWhatWasForecast()
    {
        var farm = new Farm();
        var forecastForTomorrow = farm.State.Forecast.Days[1];

        farm.Do(new Sleep());

        Assert.Equal(forecastForTomorrow, farm.State.Forecast.Today);
        Assert.Equal(farm.State.Date, farm.State.Forecast.FirstDate);
        Assert.Equal(8, farm.State.Forecast.Days.Count);
    }

    [Fact]
    public void Step9_Rain_FillsEveryOutdoorPlot_AfterTheDrain()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Do(new ClearPlot("B1"));
        ForceTomorrow(farm, WeatherKind.Rain);

        farm.Do(new Sleep());

        Assert.True(farm.Session.LastNight!.Rained);
        Assert.Equal(100, farm.Plot("A1").Water);
        Assert.Equal(100, farm.Plot("B1").Water);
    }

    [Fact]
    public void Step11_Stamina_IsFullInTheMorning()
    {
        var farm = new Farm();
        farm.State.Player.Stamina.Current = 3;

        farm.Do(new Sleep());

        Assert.Equal(100, farm.State.Player.Stamina.Current);
        Assert.Equal(new StaminaChanged(100, 100), farm.Last<StaminaChanged>());
    }

    [Fact]
    public void Step12_AsksForASave_AndPublishesTheMorningSummary()
    {
        var farm = new Farm();
        var saves = new List<string>();
        farm.Session.AutosaveRequested += saves.Add;

        farm.Do(new Sleep());

        Assert.Equal(["sleep"], saves);
        var ended = farm.Last<DayEnded>();
        Assert.Equal("Monday, Spring 2, Year 1", ended.Summary.DateText);
        Assert.NotEmpty(ended.Summary.Rows);
        Assert.Same(ended.Summary, farm.Session.LastMorningSummary);
    }

    [Fact]
    public void MorningSummary_SaysWhatHappened_InWords()
    {
        var farm = new Farm();
        farm.PlantWatered("A1", "lettuce");
        farm.Plot("A1").Crop!.Progress = 3;
        farm.PlantWatered("B1", "lettuce");
        farm.Do(new ClearPlot("C1"));
        farm.Do(new PlantSeed("C1", "turnip"));
        ForceTomorrow(farm, WeatherKind.Sunny);

        farm.Do(new Sleep());

        var rows = farm.Session.LastMorningSummary!.Rows.Select(r => r.Text).ToList();
        Assert.Contains("1 crop is newly ready to pick.", rows);
        Assert.Contains("1 crop grew in the night.", rows);
        Assert.Contains("1 plot needs water.", rows); // the dry turnip; B1 still has 50
    }

    [Fact]
    public void MorningSummary_OnAQuietNight_StillHasARow()
    {
        var farm = new Farm();
        // 0.2.0: a farm in Chapter 1 gets its first kitchen request overnight (B25), so say the chain is behind it.
        farm.State.Flags[Simblossom.Domain.Kitchen.KitchenRequestService.ChainFlag] = 8;
        ForceTomorrow(farm, WeatherKind.Sunny);

        farm.Do(new Sleep());

        Assert.Equal(["A quiet night. The farm is as you left it."], farm.Session.LastMorningSummary!.Rows.Select(r => r.Text));
    }

    [Fact]
    public void MorningSummary_MentionsRain_MarketDay_AndANewSeason()
    {
        var farm = new Farm();
        farm.State.Date = new GameDate(1, Season.Spring, 28); // Saturday → Summer 1, a Sunday
        ForceTomorrow(farm, WeatherKind.Rain);

        farm.Do(new Sleep());

        var rows = farm.Session.LastMorningSummary!.Rows.Select(r => r.Text).ToList();
        Assert.Contains("Summer begins.", rows);
        Assert.Contains("It's raining: the fields are watered.", rows);
        Assert.Contains("It's market day in the village.", rows);
    }

    [Fact]
    public void ALettuce_WateredEveryDay_IsReadyAfterFourNights()
    {
        var farm = new Farm();
        farm.Do(new ClearPlot("A1"));
        farm.Do(new PlantSeed("A1", "lettuce"));

        for (int night = 0; night < 4; night++)
        {
            if (farm.Plot("A1").Water < 100) farm.Do(new WaterPlot("A1"));
            farm.Do(new Sleep());
        }

        Assert.True(farm.Plot("A1").IsReady(Farm.Content));
        Assert.Equal(new GameDate(1, Season.Spring, 5), farm.State.Date);
    }

    // ---- determinism ----

    /// <summary>A fixed script: clear and plant the home field, then live 40 days watering every other day and harvesting.</summary>
    private static string RunScript(ulong seed, Pace pace)
    {
        var farm = new Farm(seed, pace);
        string[] ids = farm.State.Fields[NewGame.HomeFieldId].Plots.Select(p => p.Id).ToArray();

        for (int i = 0; i < ids.Length; i++)
        {
            farm.Do(new ClearPlot(ids[i]));
            farm.Do(new PlantSeed(ids[i], i < 10 ? "lettuce" : "turnip"));
        }

        for (int day = 0; day < 40; day++)
        {
            foreach (string id in ids)
            {
                if (day % 2 == 0) farm.Do(new WaterPlot(id));
                if (farm.Plot(id).IsReady(Farm.Content))
                {
                    farm.Do(new HarvestPlot(id));
                    farm.Do(new PlantSeed(id, farm.State.Inventory.SeedCount("lettuce") > 0 ? "lettuce" : "turnip"));
                }
            }
            if (farm.State.Date.IsStoreBuyingDay)
            {
                foreach (var stack in farm.Session.Snapshot.Inventory.Satchel.Where(s => s.SellValue > 0).ToList())
                    farm.Do(new SellStack(stack.ItemId, stack.Quality));
                if (farm.State.Wallet.Coins >= 60) farm.Do(new BuyItems([new BasketEntry("turnip", true, 4)]));
            }
            farm.Do(new Sleep());
        }
        return NightRunner.Digest(farm.State);
    }

    [Theory]
    [InlineData(Pace.Relaxed)]
    [InlineData(Pace.Classic)]
    public void SameSeed_SameCommands_GiveExactlyTheSameState(Pace pace)
    {
        Assert.Equal(RunScript(2026, pace), RunScript(2026, pace));
    }

    [Fact]
    public void ADifferentSeed_GivesADifferentState()
    {
        Assert.NotEqual(RunScript(2026, Pace.Classic), RunScript(2027, Pace.Classic));
    }

    [Fact]
    public void TheScript_ActuallyPlaysTheGame()
    {
        // Guards the determinism test against comparing two runs where nothing happened.
        var digest = RunScript(2026, Pace.Classic);

        Assert.Contains("date=40;", digest);
        Assert.DoesNotContain("coins=150;", digest);
    }

    [Fact]
    public void Digest_CoversTheRandomStreams()
    {
        var farm = new Farm();
        string before = NightRunner.Digest(farm.State);

        farm.State.Rng.Get(RngStreams.Market).NextUInt();

        Assert.NotEqual(before, NightRunner.Digest(farm.State));
    }
}
