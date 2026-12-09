using System.Globalization;
using System.Text;
using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>What the night did, step by step. The Morning summary is built from this.</summary>
public sealed class NightReport
{
    public GameDate SleptOn { get; init; }
    public GameDate WokeOn { get; set; }
    public int Grew { get; set; }
    public List<string> BecameReady { get; } = [];
    public int Dry { get; set; }
    public int Resting { get; set; }
    public List<string> Nibbled { get; } = [];
    public bool WasHot { get; init; }
    public bool Rained { get; set; }
    public bool SeasonChanged { get; set; }
    public int ReadyInTheMorning { get; set; }
    public int NeedWaterInTheMorning { get; set; }

    /// <summary>Rows added by later systems (animals, jobs, sales, story, orders) in pipeline order.</summary>
    public List<MorningRow> ExtraRows { get; } = [];

    /// <summary>The order the steps ran in, for tests.</summary>
    public List<string> Steps { get; } = [];
}

/// <summary>
/// Systems that arrive in later phases plug into the night here, so the order of Appendix B2 lives in one place.
/// </summary>
public sealed class NightHooks
{
    /// <summary>Step 4: eggs, honey, apples.</summary>
    public Action<GameSession, NightReport>? AnimalsAndTrees { get; set; }
    /// <summary>Step 5: workshop jobs, compost bays, construction.</summary>
    public Action<GameSession, NightReport>? Jobs { get; set; }
    /// <summary>Step 6: farm stand, egg stand, produce annex.</summary>
    public Action<GameSession, NightReport>? PassiveSales { get; set; }
    /// <summary>Step 7: objectives, new order slips, morning notes.</summary>
    public Action<GameSession, NightReport>? StoryAndOrders { get; set; }
    /// <summary>Step 8, on day 1 of a season: store seed list, debris refill, harvest supper.</summary>
    public Action<GameSession, NightReport>? SeasonChange { get; set; }
    /// <summary>Step 10: farmhand, Monday debris, kitchen-garden compost.</summary>
    public Action<GameSession, NightReport>? MorningJobs { get; set; }
}

/// <summary>The night pipeline of Appendix B2, in that exact order, as one method (SPEC §3.7).</summary>
public static class NightRunner
{
    public static NightReport Run(GameSession session)
    {
        var state = session.State;
        var report = new NightReport { SleptOn = state.Date, WasHot = state.Forecast.Today.Hot };

        Step(report, "1 growth", () => Growth(session, report));
        Step(report, "2 water drain", () => WaterDrain(session, report));
        Step(report, "3 nibbling", () => Nibbling(session, report));
        Step(report, "4 animals and trees", () =>
        {
            session.RunAnimals(report);
            session.Night.AnimalsAndTrees?.Invoke(session, report);
        });
        Step(report, "5 jobs", () =>
        {
            session.RunConstruction(report);
            session.RunJobs(report);
            session.Night.Jobs?.Invoke(session, report);
        });
        Step(report, "6 passive sales", () =>
        {
            session.RunPassiveSales(report);
            session.Night.PassiveSales?.Invoke(session, report);
        });
        Step(report, "7 story and orders", () =>
        {
            session.RunStoryNight(report);
            session.Night.StoryAndOrders?.Invoke(session, report);
        });
        Step(report, "8 date", () => AdvanceDate(session, report));
        Step(report, "9 weather", () => Weather(session, report));
        Step(report, "10 morning jobs", () =>
        {
            session.RunMorningJobs(report);
            session.Night.MorningJobs?.Invoke(session, report);
            session.FixCrowdPreference(); // P22.3: a market day's crowd wish, from what the player can sell this morning
        });
        Step(report, "11 stamina", () => StaminaService.Sleep(state.Player.Stamina));
        Step(report, "12 save", () => Finish(session, report));

        return report;
    }

    private static void Step(NightReport report, string name, Action action)
    {
        report.Steps.Add(name);
        action();
    }

    /// <summary>Step 1: growth for every planted plot and bed (B5), before any water drains.</summary>
    internal static void Growth(GameSession session, NightReport report)
    {
        var state = session.State;
        foreach (var (field, plot) in state.AllPlots())
        {
            switch (GrowthService.Night(plot, session.Content, state.Date.Season, state.Pace, field.FenceLevel))
            {
                case GrowthOutcome.Grew: report.Grew++; break;
                case GrowthOutcome.BecameReady: report.Grew++; report.BecameReady.Add(plot.Id); break;
                case GrowthOutcome.Dry: report.Dry++; break;
                case GrowthOutcome.Resting: report.Resting++; break;
            }
        }
    }

    /// <summary>Step 2: water drain (B4). Hot days drain more.</summary>
    internal static void WaterDrain(GameSession session, NightReport report)
    {
        foreach (var (field, plot) in session.State.AllPlots())
            WaterService.Drain(plot, session.Content, field.FenceLevel, report.WasHot);
    }

    /// <summary>Step 3: rabbits (B6): Classic pace, hedgerow fields only.</summary>
    internal static void Nibbling(GameSession session, NightReport report)
    {
        var state = session.State;
        var rng = state.Rng.Get(RngStreams.Events);
        foreach (var (field, plot) in state.AllPlots())
            if (NibbleService.Night(plot, session.Content, state.Pace, field.FenceLevel, rng)) report.Nibbled.Add(plot.Id);
    }

    /// <summary>Step 8: the date moves; on day 1 of a season the season change runs. Nothing is ever removed.</summary>
    internal static void AdvanceDate(GameSession session, NightReport report)
    {
        var state = session.State;
        DayRecorder.Close(session);
        state.Date = state.Date.Next();
        Simblossom.Domain.Gathering.GatheringService.Refill(state);
        report.WokeOn = state.Date;
        if (state.Date.IsFirstDayOfSeason)
        {
            report.SeasonChanged = true;
            session.RunSeasonChange(report);
            session.Night.SeasonChange?.Invoke(session, report);
        }
    }

    /// <summary>Step 9: the new day's weather comes from the forecast; rain fills every outdoor plot.</summary>
    internal static void Weather(GameSession session, NightReport report)
    {
        var state = session.State;
        state.Forecast.Advance(session.Content.Weather, state.Rng.Get(RngStreams.Weather));
        if (state.Forecast.Today.Kind != WeatherKind.Rain) return;

        report.Rained = true;
        foreach (var (_, plot) in state.AllPlots()) WaterService.Rain(plot, session.Content);
    }

    /// <summary>Step 12: count what the morning looks like, ask for a save, and publish the summary.</summary>
    private static void Finish(GameSession session, NightReport report)
    {
        var state = session.State;
        foreach (var (_, plot) in state.AllPlots())
        {
            if (plot.State != PlotState.Planted) continue;
            if (plot.IsReady(session.Content)) report.ReadyInTheMorning++;
            else if (!WaterService.IsWatered(plot, session.Content)
                     && (plot.Indoor || session.Content.Crop(plot.Crop!.CropId).InSeason(state.Date.Season)))
                report.NeedWaterInTheMorning++;
        }
        state.Player.Sitting = false;
        session.RequestAutosave("sleep");
    }

    /// <summary>The Morning summary's rows, each with the screen its shortcut opens.</summary>
    public static MorningSummary BuildSummary(GameSession session, NightReport report)
    {
        var state = session.State;
        var rows = new List<MorningRow>();

        if (report.SeasonChanged) rows.Add(new MorningRow("ui/icons/calendar", $"{state.Date.Season} begins.", "calendar"));
        if (report.Rained) rows.Add(new MorningRow("ui/icons/rain", "It's raining: the fields are watered.", "farm"));
        if (report.BecameReady.Count > 0)
            rows.Add(new MorningRow("ui/icons/basket", Plural(report.BecameReady.Count, "crop is", "crops are") + " newly ready to pick.", "farm"));
        else if (report.ReadyInTheMorning > 0)
            rows.Add(new MorningRow("ui/icons/basket", Plural(report.ReadyInTheMorning, "crop is", "crops are") + " waiting to be picked.", "farm"));
        if (report.Grew - report.BecameReady.Count > 0)
            rows.Add(new MorningRow("ui/icons/seeds", Plural(report.Grew - report.BecameReady.Count, "crop", "crops") + " grew in the night.", "farm"));
        if (report.NeedWaterInTheMorning > 0)
            rows.Add(new MorningRow("ui/icons/watering_can", Plural(report.NeedWaterInTheMorning, "plot needs", "plots need") + " water.", "farm"));
        if (report.Nibbled.Count > 0)
            rows.Add(new MorningRow("props/hedge_bush", $"Rabbits nibbled {Plural(report.Nibbled.Count, "crop", "crops")}. A rail fence keeps them out.", "field"));
        rows.AddRange(report.ExtraRows);
        if (state.Date.IsMarketDay) rows.Add(new MorningRow("ui/icons/market", "It's market day in the village.", "market"));
        if (rows.Count == 0) rows.Add(new MorningRow("ui/icons/sunny", "A quiet night. The farm is as you left it.", ""));

        return new MorningSummary(state.Date.ToLongText(), state.Forecast.Today.ToWords(), rows);
    }

    private static string Plural(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";

    /// <summary>
    /// Every saved fact of a state as text, in a fixed order. Two runs with the same seed and the same commands
    /// must give the same digest (the determinism test).
    /// </summary>
    public static string Digest(GameState s)
    {
        var sb = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;
        sb.Append(inv, $"seed={s.Seed};date={s.Date.DayIndex};pace={s.Pace};coins={s.Wallet.Coins};");
        sb.Append(inv, $"stamina={s.Player.Stamina.Current}/{s.Player.Stamina.Max};pos={s.Player.X:0.##},{s.Player.Y:0.##};");
        sb.Append(inv, $"tools={s.Tools.CanLevel},{s.Tools.HoeLevel},{s.Tools.BasketLevel},{s.Tools.SatchelLevel},{s.Tools.Selected},{s.Tools.SelectedSeed};");
        foreach (var (name, rng) in s.Rng.Export().OrderBy(p => p.Key, StringComparer.Ordinal)) sb.Append(inv, $"rng.{name}={rng.State:x}:{rng.Increment:x};");
        sb.Append("forecast=").AppendJoin(',', s.Forecast.Days.Select(d => $"{d.Kind}{(d.Hot ? "!" : "")}")).Append(';');
        foreach (var (key, level) in s.BuildingLevels.OrderBy(p => p.Key, StringComparer.Ordinal)) sb.Append(inv, $"b.{key}={level};");
        foreach (var (key, value) in s.Flags.OrderBy(p => p.Key, StringComparer.Ordinal)) sb.Append(inv, $"f.{key}={value};");
        foreach (var (key, count) in s.Inventory.Seeds.OrderBy(p => p.Key, StringComparer.Ordinal)) sb.Append(inv, $"seed.{key}={count};");
        foreach (var st in s.Inventory.Satchel.Stacks) sb.Append(inv, $"sat.{st.ItemId}.{st.Quality}={st.Quantity};");
        foreach (var st in s.Inventory.Storage.Stacks) sb.Append(inv, $"sto.{st.ItemId}.{st.Quality}={st.Quantity};");
        foreach (var st in s.Inventory.Crops.Stacks) sb.Append(inv, $"crp.{st.ItemId}.{st.Quality}={st.Quantity};");
        foreach (var (id, r) in s.Residents.OrderBy(p => p.Key, StringComparer.Ordinal))
            sb.Append(inv, $"res.{id}={r.Points},{r.LastChatDay},{r.LastGiftWeek},{r.LineIndex},{r.LineChapter},{r.ThankedHearts},{r.Met};");
        foreach (var st in s.StallStacks) sb.Append(inv, $"stall.{st.ItemId}.{st.Quality}={st.Quantity};");
        foreach (var (id, nights) in s.Constructing.OrderBy(p => p.Key, StringComparer.Ordinal)) sb.Append(inv, $"build.{id}={nights};");
        foreach (var job in s.Jobs) sb.Append(inv, $"job.{job.Recipe}={job.NightsLeft},{job.Quality};");
        foreach (var (key, value) in s.Notes.OrderBy(p => p.Key, StringComparer.Ordinal)) sb.Append(inv, $"n.{key}={value};");
        sb.Append("debris=").AppendJoin(",", s.ClearedDebris.Order(StringComparer.Ordinal)).Append(";");
        sb.Append(inv, $"stallprice={s.StallPrice};");
        foreach (var field in s.Fields.Values.OrderBy(f => f.Id, StringComparer.Ordinal))
        {
            sb.Append(inv, $"field.{field.Id}.fence={field.FenceLevel};");
            foreach (var p in field.Plots)
            {
                sb.Append(inv, $"p.{p.Id}={p.State},{p.Water},{p.Fertility},{p.LastHarvestedCrop},{p.RichBonus}");
                if (p.Crop is { } c) sb.Append(inv, $",{c.CropId},{c.Progress},{c.CareDays},{c.CareSum},{c.DrySpells},{c.Nibbled},{c.RolledYield}");
                sb.Append(';');
            }
        }
        return sb.ToString();
    }
}
