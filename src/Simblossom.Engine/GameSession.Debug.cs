#if SB_HOOKS
using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Gathering;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;

namespace Simblossom.Engine;

/// <summary>One entry in a Debug menu pick list: the id the toolkit takes and the words the menu shows.</summary>
public sealed record DebugChoice(string Id, string Label);

/// <summary>Which container the Debug menu resizes.</summary>
public enum DebugContainer
{
    Satchel,
    Shed,
    CropStore,
}

/// <summary>
/// The Debug menu's pick lists (Debug builds only), read from the loaded content so they never fall out of step with it.
/// </summary>
public static class DebugCatalog
{
    /// <summary>The tools the Debug menu can set, as (id, name).</summary>
    public static readonly IReadOnlyList<DebugChoice> Tools =
    [
        new("can", "Watering can"), new("hoe", "Hoe"), new("basket", "Basket"), new("satchel", "Satchel"),
        new("rod", "Fishing rod"), new("axe", "Axe"), new("pickaxe", "Pickaxe"),
    ];

    /// <summary>The animal counts kept as flags that the Debug menu may set.</summary>
    public static readonly IReadOnlyList<DebugChoice> AnimalCounts =
    [
        new(AnimalService.Hutches, "Chicken hutches"), new(AnimalService.Hives, "Beehives"), new(AnimalService.Orchards, "Orchard trees"),
    ];

    public static IReadOnlyList<DebugChoice> Seeds(GameContent content) =>
        [.. content.Crops.Values.OrderBy(c => c.Name, StringComparer.Ordinal).Select(c => new DebugChoice(c.Id, c.SeedLabel))];

    public static IReadOnlyList<DebugChoice> Items(GameContent content, ItemKind kind) =>
        [.. content.Items.Values.Where(i => i.Kind == kind).OrderBy(i => i.Name, StringComparer.Ordinal).Select(i => new DebugChoice(i.Id, i.Name))];

    /// <summary>Whether items of this kind come in qualities (crops, gathered and made things); the rest are always Standard.</summary>
    public static bool HasQuality(ItemKind kind) => kind is ItemKind.Produce or ItemKind.Gathered or ItemKind.Crafted;

    public static IReadOnlyList<DebugChoice> Residents(GameContent content, GameState state)
    {
        int chapter = StoryService.Chapter(state);
        return
        [
            .. content.Residents.Values.OrderBy(r => r.Name, StringComparer.Ordinal).Select(r =>
            {
                var saved = state.Residents.GetValueOrDefault(r.Id);
                int points = saved?.Points ?? 0;
                int hearts = saved is null ? 0 : FriendshipService.Hearts(saved, content);
                string around = FriendshipService.IsAround(r, state, chapter) ? "" : " · not around yet";
                return new DebugChoice(r.Id, $"{r.Name} · {hearts}♥ ({points} pts){around}");
            }),
        ];
    }

    public static IReadOnlyList<DebugChoice> Buildings(GameContent content, GameState state) =>
    [
        .. content.Buildings.Values.OrderBy(b => b.Name, StringComparer.Ordinal).Select(b =>
        {
            int level = state.Level(b.Id);
            return new DebugChoice(b.Id, $"{b.Name} · Lv {level} of {b.MaxLevel} ({b.Level(level).Name})");
        }),
    ];

    public static IReadOnlyList<DebugChoice> Fields(GameState state) =>
        [.. state.Fields.Values.Select(f => new DebugChoice(f.Id, $"{f.Name} · fence {f.FenceLevel}"))];

    public static IReadOnlyList<DebugChoice> Scenes(GameContent content) =>
        [.. content.Story.Scenes.Values.OrderBy(s => s.Id, StringComparer.Ordinal).Select(s => new DebugChoice(s.Id, $"{s.Id} · {s.Location}"))];

    public static IReadOnlyList<DebugChoice> GatherPlaces(GameContent content, GameState state) =>
        [.. content.Rules.GatherPlaces.Select(p => new DebugChoice(p.Id, $"{p.Name} · {GatheringService.Left(state, p)} of {p.PerDay} left"))];

    public static IReadOnlyList<DebugChoice> Fish(GameContent content) =>
        [.. content.Fish.Species.OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new DebugChoice(f.Id, $"{f.Name} · {f.Tier}"))];

    /// <summary>The lowest and highest level a tool can have: upgrades come from the recipes, the axe and pickaxe are owned or not.</summary>
    public static (int Min, int Max) ToolRange(GameContent content, string tool)
    {
        if (tool is "axe" or "pickaxe") return (0, 1);
        int top = content.Recipes.Values
            .Select(CraftingService.ToolEffect)
            .Where(e => e is { } t && t.Tool == tool)
            .Select(e => e!.Value.Level)
            .DefaultIfEmpty(1)
            .Max();
        if (tool == "rod") return (0, Math.Max(top, content.Fish.Rods.Select(r => r.Level).DefaultIfEmpty(0).Max()));
        return (1, Math.Max(1, top));
    }
}

/// <summary>
/// The Debug menu's set-up calls (Debug builds only; the whole file is left out of Release). Each changes one thing,
/// marks the state as changed and returns a line saying what changed, for the menu's status line and toast.
/// </summary>
public sealed partial class GameSession
{
    private static string Signed(int n) => n >= 0 ? $"+{n:N0}" : $"−{-n:N0}";

    private string Changed(string what)
    {
        World?.Rebuild(State);
        Touch();
        return what;
    }

    private string Done(string what)
    {
        Touch();
        return what;
    }

    // Money

    public string DebugAddCoins(int delta)
    {
        int before = State.Wallet.Coins;
        State.Wallet.Coins = Math.Max(0, before + delta);
        return Done($"Gold {before:N0} → {State.Wallet.Coins:N0} ({Signed(State.Wallet.Coins - before)}).");
    }

    public string DebugSetCoins(int coins)
    {
        int before = State.Wallet.Coins;
        State.Wallet.Coins = Math.Max(0, coins);
        return Done($"Gold {before:N0} → {State.Wallet.Coins:N0}.");
    }

    // Seeds, items and space

    public string DebugSeeds(string cropId, int delta)
    {
        var crop = Content.Crop(cropId);
        int before = State.Inventory.SeedCount(cropId);
        int after = Math.Max(0, before + delta);
        if (after == 0) State.Inventory.Seeds.Remove(cropId);
        else State.Inventory.Seeds[cropId] = after;
        return Done($"{crop.SeedLabel} {before} → {after}.");
    }

    public string DebugItem(string itemId, Quality quality, int delta)
    {
        var item = Content.Item(itemId);
        if (!DebugCatalog.HasQuality(item.Kind)) quality = Quality.Standard;
        string label = DebugCatalog.HasQuality(item.Kind) ? $"{item.Name} ({quality.ToString().ToLowerInvariant()})" : item.Name;
        int before = State.Inventory.CountAt(itemId, quality);
        string extra = "";
        if (delta > 0)
        {
            int room = InventoryService.Room(State.Inventory, itemId, quality);
            int adding = Math.Min(delta, room);
            if (adding < delta) extra = $" Only room for {adding}.";
            if (adding > 0) InventoryService.Add(State.Inventory, itemId, quality, adding);
        }
        else if (delta < 0)
        {
            int taking = Math.Min(-delta, before);
            if (taking > 0) State.Inventory.RemoveAnywhere(itemId, quality, taking);
        }
        return Done($"{label} {before} → {State.Inventory.CountAt(itemId, quality)}.{extra}");
    }

    public string DebugCapacity(DebugContainer which, int spaces)
    {
        var (container, name) = which switch
        {
            DebugContainer.Satchel => (State.Inventory.Satchel, "Satchel"),
            DebugContainer.Shed => (State.Inventory.Storage, "Shed"),
            _ => (State.Inventory.Crops, "Crop store"),
        };
        int before = container.Capacity;
        container.Capacity = Math.Max(0, spaces);
        return Done($"{name} spaces {before} → {container.Capacity}.");
    }

    // Friendship

    private string Friendship(string residentId, Func<int, int> points)
    {
        var resident = Content.Resident(residentId);
        var saved = State.Resident(residentId);
        int before = saved.Points;
        saved.Points = Math.Clamp(points(before), 0, Content.Friendship.MaxPoints);
        saved.Met = true;
        return Done($"{resident.Name}: {before} → {saved.Points} points, {FriendshipService.HeartWords(saved, Content)}.");
    }

    public string DebugFriendship(string residentId, int delta) => Friendship(residentId, p => p + delta);

    public string DebugSetPoints(string residentId, int points) => Friendship(residentId, _ => points);

    public string DebugSetHearts(string residentId, int hearts) => Friendship(residentId, _ => hearts * Content.Friendship.PointsPerHeart);

    public string DebugSetEveryoneHearts(int hearts)
    {
        foreach (var id in Content.Residents.Keys) Friendship(id, _ => hearts * Content.Friendship.PointsPerHeart);
        return Done($"Everyone is at {Math.Clamp(hearts, 0, 5)} of 5 hearts.");
    }

    public string DebugFreshDay(string residentId)
    {
        var saved = State.Resident(residentId);
        saved.LastChatDay = -1;
        saved.LastGiftWeek = -1;
        return Done($"{Content.Resident(residentId).Name} can be chatted to and given a gift again.");
    }

    // Time and story

    public string DebugSleep(int nights)
    {
        var before = State.Date;
        for (int i = 0; i < Math.Clamp(nights, 0, 400); i++) Execute(new Sleep());
        return Done($"Slept {Math.Max(0, nights)} night{(nights == 1 ? "" : "s")}: {before.ToShortText()} → {State.Date.ToShortText()}, Year {State.Date.Year}.");
    }

    public string DebugSetDate(int dayIndex)
    {
        var before = State.Date;
        State.Date = GameDate.Start.AddDays(Math.Max(0, dayIndex));
        return Done($"Date {before.ToShortText()} → {State.Date.ToLongText()}.");
    }

    public string DebugSetChapter(int chapter)
    {
        int before = StoryService.Chapter(State);
        State.Flags[ChapterFlag] = Math.Clamp(chapter, 1, Math.Max(1, Content.Story.LastChapter));
        return Done($"Chapter {before} → {State.Flags[ChapterFlag]}.");
    }

    public string DebugSetFlag(string name, int value)
    {
        int before = State.Flags.GetValueOrDefault(name);
        State.Flags[name] = value;
        return Done($"Flag {name} {before} → {value}.");
    }

    public string DebugReadFlag(string name) => State.Flags.TryGetValue(name, out int value) ? $"Flag {name} is {value}." : $"Flag {name} is not set (0).";

    public string DebugMarkSceneSeen(string sceneId)
    {
        StoryService.MarkSeen(State, sceneId);
        return Done($"Scene {sceneId} marked as seen.");
    }

    // Buildings and fields

    public string DebugBuildingLevel(string buildingId, int level)
    {
        var building = Content.Building(buildingId);
        int before = State.Level(buildingId);
        int after = Math.Clamp(level, 1, building.MaxLevel);
        State.BuildingLevels[buildingId] = after;
        return Changed($"{building.Name} Lv {before} → Lv {after} ({building.Level(after).Name}).");
    }

    public string DebugFence(string fieldId, int level)
    {
        if (!State.Fields.TryGetValue(fieldId, out var field)) return $"There is no field called {fieldId}.";
        int before = field.FenceLevel;
        field.FenceLevel = Math.Clamp(level, 1, Content.Fences.Count);
        return Changed($"{field.Name} fence {before} → {field.FenceLevel} ({Content.Fence(field.FenceLevel).Name}).");
    }

    public string DebugGrowAll()
    {
        int grown = 0;
        foreach (var (_, plot) in State.AllPlots())
        {
            if (plot.Crop is null) continue;
            plot.Crop.Progress = Content.Crop(plot.Crop.CropId).GrowthDays;
            grown++;
        }
        return Done(grown == 0 ? "Nothing is planted." : $"{grown} crop{(grown == 1 ? " is" : "s are")} ready to pick.");
    }

    // Every plot on the farm (fields, polytunnels and greenhouse beds)

    private List<Domain.Farming.Plot> EveryPlot() => [.. State.AllPlots().Select(p => p.Plot)];

    private static string Plots(int n) => n == 1 ? "1 plot" : $"{n} plots";

    /// <summary>Debug builds only: while on, every plot is watered before each night runs and again in the morning. Not saved.</summary>
    public bool DebugKeepWatered { get; set; }

    /// <summary>Test builds only: while on, a walk puts the farmer at the destination at once and the job it was for runs straight away. Not saved.</summary>
    public bool DebugInstantMove { get; set; }

    /// <summary>Test builds only: while on, the fishing line skips the cast and the wait, so the bite comes two ticks after a cast. Not saved.</summary>
    public bool DebugNoWaits
    {
        get => Fishing.NoWaits;
        set => Fishing.NoWaits = value;
    }

    private void WaterEveryPlot(int water)
    {
        foreach (var plot in EveryPlot()) plot.Water = water;
    }

    /// <summary>Called by the night: waters every plot when <see cref="DebugKeepWatered"/> is on.</summary>
    private void DebugNightWatering()
    {
        if (DebugKeepWatered) WaterEveryPlot(Content.Farming.Water.Full);
    }

    public string DebugWaterAll(bool water)
    {
        WaterEveryPlot(water ? Content.Farming.Water.Full : 0);
        return Done(water ? $"Watered all {Plots(EveryPlot().Count)}." : $"Dried all {Plots(EveryPlot().Count)}.");
    }

    public string DebugClearWeeds()
    {
        int n = 0;
        foreach (var plot in EveryPlot().Where(p => p.State == Domain.Farming.PlotState.Overgrown))
        {
            plot.State = Domain.Farming.PlotState.Empty;
            n++;
        }
        return Done(n == 0 ? "No plot is overgrown." : $"Cleared the weeds off {Plots(n)}.");
    }

    public string DebugOvergrowAll()
    {
        int n = 0;
        foreach (var plot in EveryPlot().Where(p => p.State == Domain.Farming.PlotState.Empty && !p.Indoor))
        {
            plot.State = Domain.Farming.PlotState.Overgrown;
            n++;
        }
        return Done(n == 0 ? "No empty outdoor plot to overgrow." : $"Weeds came back on {Plots(n)}.");
    }

    public string DebugPlantAll(string cropId)
    {
        var crop = Content.Crop(cropId);
        int n = 0;
        foreach (var plot in EveryPlot().Where(p => p.State == Domain.Farming.PlotState.Empty))
        {
            plot.Crop = new Domain.Farming.CropInstance { CropId = crop.Id };
            plot.State = Domain.Farming.PlotState.Planted;
            n++;
        }
        return Done(n == 0 ? "No empty plot to plant: clear weeds or dig up crops first." : $"Planted {crop.Name.ToLowerInvariant()} on {Plots(n)}.");
    }

    public string DebugGrowNights(int nights)
    {
        int n = 0;
        foreach (var plot in EveryPlot().Where(p => p.Crop is not null))
        {
            int days = Content.Crop(plot.Crop!.CropId).GrowthDays;
            plot.Crop.Progress = Math.Clamp(plot.Crop.Progress + Math.Max(0, nights), 0, days);
            n++;
        }
        return Done(n == 0 ? "Nothing is planted." : $"{Plots(n)} grew {Math.Max(0, nights)} night{(nights == 1 ? "" : "s")}.");
    }

    public string DebugSeedlingsAll()
    {
        int n = 0;
        foreach (var plot in EveryPlot().Where(p => p.Crop is not null))
        {
            plot.Crop!.Progress = 0;
            plot.Crop.RolledYield = null;
            n++;
        }
        return Done(n == 0 ? "Nothing is planted." : $"{Plots(n)} are seedlings again.");
    }

    public string DebugClearCrops()
    {
        int n = 0;
        foreach (var plot in EveryPlot().Where(p => p.Crop is not null || p.State == Domain.Farming.PlotState.Planted))
        {
            plot.Crop = null;
            plot.State = Domain.Farming.PlotState.Empty;
            n++;
        }
        return Done(n == 0 ? "Nothing is planted." : $"Dug up the crops on {Plots(n)}.");
    }

    public string DebugFertilityAll(int fertility)
    {
        int value = Math.Clamp(fertility, 0, 100);
        foreach (var plot in EveryPlot()) plot.Fertility = value;
        return Done($"Soil fertility is {value} on all {Plots(EveryPlot().Count)}.");
    }

    // Animals and gathering

    public string DebugHensArrived(bool arrived)
    {
        State.Flags["hens.arrived"] = arrived ? 1 : 0;
        return Changed(arrived ? $"The hens have arrived: {AnimalService.HensPresent(State)} in the coop." : "The coop is empty again.");
    }

    public string DebugAnimalCount(string key, int count)
    {
        var known = DebugCatalog.AnimalCounts.FirstOrDefault(a => a.Id == key) ?? throw new ArgumentException($"'{key}' is not an animal count.", nameof(key));
        int before = State.Flags.GetValueOrDefault(key);
        State.Flags[key] = Math.Max(0, count);
        return Changed($"{known.Label} {before} → {State.Flags[key]}.");
    }

    public string DebugRefillGathering()
    {
        GatheringService.Refill(State);
        return Done("Every gathering place is full again.");
    }

    public string DebugGatherLeft(string placeId, int left)
    {
        var place = GatheringService.Find(Content, placeId) ?? throw new ArgumentException($"Unknown gathering place '{placeId}'.", nameof(placeId));
        int before = GatheringService.Left(State, place);
        State.Flags[GatheringService.FlagPrefix + place.Id] = place.PerDay - Math.Clamp(left, 0, place.PerDay);
        return Done($"{place.Name}: {before} → {GatheringService.Left(State, place)} left today.");
    }

    // The farmer and the tools

    public string DebugStamina(int stamina)
    {
        int before = State.Player.Stamina.Current;
        State.Player.Stamina.Current = Math.Max(0, stamina);
        return Done($"Stamina {before} → {State.Player.Stamina.Current}.");
    }

    public string DebugRested(int charges)
    {
        int before = State.Player.Stamina.RestedCharges;
        State.Player.Stamina.RestedCharges = Math.Clamp(charges, 0, 9);
        return Done($"Rested charges {before} → {State.Player.Stamina.RestedCharges}.");
    }

    public string DebugToolLevel(string tool, int level)
    {
        var (min, max) = DebugCatalog.ToolRange(Content, tool);
        int after = Math.Clamp(level, min, max);
        var tools = State.Tools;
        int before;
        switch (tool)
        {
            case "can": before = tools.CanLevel; tools.CanLevel = after; break;
            case "hoe": before = tools.HoeLevel; tools.HoeLevel = after; break;
            case "basket": before = tools.BasketLevel; tools.BasketLevel = after; break;
            case "rod": before = tools.RodLevel; tools.RodLevel = after; break;
            case "axe": before = tools.AxeLevel; tools.AxeLevel = after; break;
            case "pickaxe": before = tools.PickaxeLevel; tools.PickaxeLevel = after; break;
            case "satchel":
                before = tools.SatchelLevel;
                tools.SatchelLevel = after;
                State.Inventory.Satchel.Capacity = InventoryService.SatchelCapacity(after, Content);
                break;
            default: throw new ArgumentException($"Unknown tool '{tool}'.", nameof(tool));
        }
        string name = DebugCatalog.Tools.First(t => t.Id == tool).Label;
        return Done($"{name} Lv {before} → Lv {after}.");
    }
}
#endif
