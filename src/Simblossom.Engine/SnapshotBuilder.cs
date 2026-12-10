using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>Turns the state into the immutable snapshot that views read. It only reads.</summary>
public static class SnapshotBuilder
{
    public static GameSnapshot Build(GameSession session, long version)
    {
        var state = session.State;
        var content = session.Content;

        var plots = new List<PlotSnapshot>();
        foreach (var (field, plot) in state.AllPlots()) plots.Add(BuildPlot(plot, field, state, content));

        return new GameSnapshot(
            version,
            BuildHud(session),
            plots,
            state.Fields.Values.Where(f => !f.Indoor).Select(f => BuildField(f, content)).ToList(),
            BuildInventory(state, content, session.Charm.MultiplierPerMille),
            state.Player.X,
            state.Player.Y,
            state.Player.Sitting);
    }

    public static string ToolVerb(ToolKind tool) => tool switch
    {
        ToolKind.Hoe => "Clear",
        ToolKind.Seeds => "Plant",
        ToolKind.WateringCan => "Water",
        _ => "Harvest",
    };

    public static string WeatherIcon(DayWeather weather) => weather.Kind switch
    {
        WeatherKind.Rain => "ui/icons/rain",
        WeatherKind.Cloudy => "ui/icons/cloudy",
        _ => "ui/icons/sunny",
    };

    private static HudSnapshot BuildHud(GameSession session)
    {
        var state = session.State;
        var content = session.Content;
        string? seed = state.Tools.SelectedSeed;
        var today = state.Forecast.Today;

        return new HudSnapshot(
            DateText: state.Date.ToLongText(),
            ShortDateText: state.Date.ToShortText(),
            Weekday: state.Date.Weekday.ToString(),
            WeatherWords: today.ToWords(),
            WeatherIcon: WeatherIcon(today),
            Coins: state.Wallet.Coins,
            Stamina: state.Player.Stamina.Current,
            StaminaMax: state.Player.Stamina.Max,
            RestedCharges: state.Player.Stamina.RestedCharges,
            SelectedTool: (Tool)state.Tools.Selected,
            ToolVerb: ToolVerb(state.Tools.Selected),
            SelectedSeed: seed,
            SelectedSeedName: seed is not null && content.Crops.TryGetValue(seed, out var crop) ? crop.Name : null,
            SelectedSeedCount: seed is null ? 0 : state.Inventory.SeedCount(seed),
            Pace: (PaceSetting)state.Pace,
            TaskText: session.CurrentTaskText(),
            Charm: CharmReader.ToSnapshot(session.Charm));
    }

    public static PlotSnapshot BuildPlot(Plot plot, FieldState field, GameState state, GameContent content)
    {
        CropDef? crop = plot.Crop is null ? null : content.Crop(plot.Crop.CropId);
        bool ready = plot.IsReady(content);
        bool resting = crop is not null && !ready && !plot.Indoor && !crop.InSeason(state.Date.Season);

        var status = plot.State switch
        {
            PlotState.Overgrown => PlotStatus.Overgrown,
            PlotState.Empty => PlotStatus.Empty,
            _ => ready ? PlotStatus.Ready : resting ? PlotStatus.Resting : PlotStatus.Growing,
        };

        string yieldWords = crop is null
            ? ""
            : YieldService.Words(crop, YieldService.ModifiersFor(plot, content, field.FenceLevel), content);

        return new PlotSnapshot(
            Sprinkler: SprinklerService.At(state, plot.Id),
            Id: plot.Id,
            FieldId: field.Id,
            Indoor: plot.Indoor,
            Status: status,
            CropId: crop?.Id,
            CropName: crop?.Name,
            Stage: crop is null ? 0 : crop.StageFor(plot.Crop!.Progress),
            StageWords: plot.State switch
            {
                PlotState.Overgrown => "Overgrown with weeds",
                PlotState.Empty => "Empty soil",
                _ => GrowthService.StageWords(plot, content, state.Date.Season),
            },
            Watered: plot.State != PlotState.Overgrown && WaterService.IsWatered(plot, content),
            WaterWords: plot.State == PlotState.Overgrown ? "" : WaterService.Words(plot, content),
            Water: plot.Water,
            Fertility: plot.Fertility,
            SoilWords: plot.State == PlotState.Overgrown ? "" : $"Soil · {SoilService.Label(plot.Fertility, content)}",
            Nibbled: plot.Crop?.Nibbled ?? false,
            RichBonus: plot.RichBonus,
            YieldWords: yieldWords,
            NightsLeft: GrowthService.NightsLeft(plot, content, field.FenceLevel),
            Progress: plot.Crop?.Progress ?? 0,
            GrowthDays: crop?.GrowthDays ?? 0,
            QualityWords: plot.Crop is null ? "" : QualityService.Words(QualityService.Evaluate(plot.Crop, content, state.Pace, field.FenceLevel, plot.Indoor)),
            Regrows: crop?.Regrows ?? false,
            RegrowDays: crop?.RegrowDays ?? 0);
    }

    public static FieldSnapshot BuildField(FieldState field, GameContent content)
    {
        var levels = content.Fences.Select(f => new FenceLevelSnapshot(f.Level, f.Name, f.Bonus, f.CostPerPlot * field.Plots.Count, f.Level <= field.FenceLevel, f.Level == field.FenceLevel + 1)).ToList();
        bool canUpgrade = field.FenceLevel < content.Fences.Count;
        return new FieldSnapshot(field.Id, field.Name, field.Plots.Count, field.FenceLevel, content.Fence(field.FenceLevel).Name, canUpgrade,
            canUpgrade ? content.Fence(field.FenceLevel + 1).CostPerPlot * field.Plots.Count : 0, levels);
    }

    private static InventorySnapshot BuildInventory(GameState state, GameContent content, int charmPerMille)
    {
        int storeLevel = state.Level(Buildings.Store);

        List<StackSnapshot> Stacks(Container c) => c.Stacks
            .Select(s =>
            {
                var item = content.Item(s.ItemId);
                return new StackSnapshot(s.ItemId, item.Name, (QualityLevel)s.Quality, s.Quantity,
                    item.CanBeSold ? TransactionService.SaleValue(s, storeLevel, content, charmPerMille) : 0, item.Kind.ToString());
            })
            .ToList();

        var seeds = state.Inventory.Seeds
            .Where(s => s.Value > 0)
            .OrderBy(s => s.Key, StringComparer.Ordinal)
            .Select(s => new SeedSnapshot(s.Key, content.Crop(s.Key).SeedLabel, s.Value))
            .ToList();

        return new InventorySnapshot(
            Stacks(state.Inventory.Satchel), state.Inventory.Satchel.Used, state.Inventory.Satchel.Capacity,
            Stacks(state.Inventory.Storage), state.Inventory.Storage.Used, state.Inventory.Storage.Capacity,
            seeds,
            new ToolLevelsSnapshot(state.Tools.CanLevel, state.Tools.HoeLevel, state.Tools.BasketLevel, state.Tools.SatchelLevel, state.Tools.RodLevel, state.Tools.AxeLevel, state.Tools.PickaxeLevel),
            state.Inventory.CountEverywhere("compost"),
            FishRows(state, content, charmPerMille),
            Stacks(state.Inventory.Crops), state.Inventory.Crops.Used, state.Inventory.Crops.Capacity);
    }

    /// <summary>The player's fish in the order they were kept, each with what the store and the stall would pay.</summary>
    public static List<FishRow> FishRows(GameState state, GameContent content, int charmPerMille)
    {
        var rows = new List<FishRow>();
        for (int i = 0; i < state.Inventory.Fish.Count; i++) rows.Add(FishRow(i, state.Inventory.Fish[i], state, content, charmPerMille));
        return rows;
    }

    public static FishRow FishRow(int index, FishItem item, GameState state, GameContent content, int charmPerMille)
    {
        var def = content.Fish.Find(item.Fish.SpeciesId)!;
        int store = FishInventory.StorePrice(def, item.Fish.LengthCm, charmPerMille);
        int market = FishInventory.MarketPrice(def, item.Fish.LengthCm, state.StallPrice, content, charmPerMille);
        return new FishRow(index, def.Id, def.Name, item.Fish.LengthCm, item.Fish.Colour.H, item.Fish.Colour.S, item.Fish.Colour.L, item.Fish.PatternSeed,
            (FishWhere)(int)item.Place, store, market, FishInventory.Words(def, item.Fish.LengthCm, store), def.FixedColours, def.Shape, content.Fish.ArtKey(def));
    }
}
