using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Infrastructure.Saves;

/// <summary>Thrown when a save file's contents cannot be a real farm (unknown crop, missing part, wrong version).</summary>
public sealed class SaveFormatException(string message) : Exception(message);

/// <summary>Turns game state into save data and back, checking everything on the way in.</summary>
public static class SaveMapper
{
    private static Dictionary<string, int> Named(IReadOnlyDictionary<Domain.Records.CoinFlow, int> flows) =>
        flows.OrderBy(p => p.Key).ToDictionary(p => p.Key.ToString(), p => p.Value);

    private static Dictionary<Domain.Records.CoinFlow, int> Flows(Dictionary<string, int> named)
    {
        var flows = new Dictionary<Domain.Records.CoinFlow, int>();
        foreach (var (name, amount) in named)
            if (Enum.TryParse<Domain.Records.CoinFlow>(name, out var flow) && amount > 0) flows[flow] = amount;
        return flows;
    }

    private static RecordsData ToRecords(GameState s)
    {
        var ledger = s.Wallet.Ledger;
        return new RecordsData
        {
            Days = s.Records.Days.Select(d => new DayRecordData
            {
                Day = d.DayIndex, Coins = d.CoinsAtEnd, Earned = d.Earned, Spent = d.Spent,
                In = Named(d.EarnedBySource), Out = Named(d.SpentBySource),
                Harvested = Sorted(d.Harvested), Sold = Sorted(d.Sold),
                Growing = d.Growing, Ready = d.Ready, NeedWater = d.NeedWater, Empty = d.Empty,
            }).ToList(),
            Today = new LedgerData
            {
                In = Named(ledger.EarnedBySource), Out = Named(ledger.SpentBySource),
                Harvested = Sorted(ledger.HarvestedCrops), Sold = Sorted(ledger.SoldCrops),
            },
        };
    }

    private static void FromRecords(RecordsData? data, GameState state)
    {
        if (data is null) return;
        foreach (var d in data.Days)
        {
            state.Records.Add(new Domain.Records.DayRecord
            {
                DayIndex = d.Day, CoinsAtEnd = d.Coins, Earned = Math.Max(0, d.Earned), Spent = Math.Max(0, d.Spent),
                EarnedBySource = Flows(d.In), SpentBySource = Flows(d.Out),
                Harvested = new Dictionary<string, int>(d.Harvested, StringComparer.Ordinal),
                Sold = new Dictionary<string, int>(d.Sold, StringComparer.Ordinal),
                Growing = d.Growing, Ready = d.Ready, NeedWater = d.NeedWater, Empty = d.Empty,
            });
        }
        var ledger = state.Wallet.Ledger;
        ledger.Clear();
        foreach (var (flow, amount) in Flows(data.Today.In)) ledger.Earn(flow, amount);
        foreach (var (flow, amount) in Flows(data.Today.Out)) ledger.Spend(flow, amount);
        foreach (var (crop, qty) in data.Today.Harvested) ledger.Harvested(crop, qty);
        foreach (var (item, qty) in data.Today.Sold) ledger.Sold(item, qty);
    }

    public static SaveData ToSave(GameState s)
    {
        var data = new SaveData
        {
            Seed = s.Seed,
            Calendar = new CalendarData
            {
                Year = s.Date.Year,
                Season = s.Date.Season.ToString(),
                Day = s.Date.Day,
                SeasonLength = SeasonLength(s.Date),
                Pace = s.Pace.ToString(),
                Forecast = s.Forecast.Days.Select(d => d.Hot ? $"{d.Kind}!" : d.Kind.ToString()).ToList(),
            },
            Player = new PlayerData
            {
                Name = s.Player.Name,
                FarmName = s.Player.FarmName,
                Pronouns = s.Player.Pronouns,
                Look = new LookData
                {
                    Skin = s.Player.Look.Skin, Face = s.Player.Look.Face, HairStyle = s.Player.Look.HairStyle,
                    HairColor = s.Player.Look.HairColor, Top = s.Player.Look.Top, Legs = s.Player.Look.Legs,
                    Shoes = s.Player.Look.Shoes, Hat = s.Player.Look.Hat, Item = s.Player.Look.Item,
                    TopColor = s.Player.Look.TopColor, LegsColor = s.Player.Look.LegsColor, ShoesColor = s.Player.Look.ShoesColor,
                    HatColor = s.Player.Look.HatColor, ItemColor = s.Player.Look.ItemColor,
                },
                Stamina = s.Player.Stamina.Current,
                StaminaMax = s.Player.Stamina.Max,
                RestedCharges = s.Player.Stamina.RestedCharges,
                X = MathF.Round(s.Player.X, 2),
                Y = MathF.Round(s.Player.Y, 2),
                Space = s.Player.Space,
                Places = s.Player.Places.Count == 0 ? null : s.Player.Places.ToDictionary(p => p.Key, p => new PlaceData { X = MathF.Round(p.Value.X, 2), Y = MathF.Round(p.Value.Y, 2) }, StringComparer.Ordinal),
            },
            Farm = new FarmData { StorageSheds = s.StorageSheds, HarvestCrates = s.HarvestCrates },
            Inventory = new InventoryData
            {
                Satchel = s.Inventory.Satchel.Stacks.Select(ToStack).ToList(),
                SatchelCapacity = s.Inventory.Satchel.Capacity,
                Storage = s.Inventory.Storage.Stacks.Select(ToStack).ToList(),
                StorageCapacity = s.Inventory.Storage.Capacity,
                Crops = s.Inventory.Crops.Stacks.Select(ToStack).ToList(),
                CropCapacity = s.Inventory.Crops.Capacity,
                Seeds = Sorted(s.Inventory.Seeds),
                Fish = s.Inventory.Fish.Select(f => new FishData
                {
                    Species = f.Fish.SpeciesId, LengthCm = f.Fish.LengthCm, H = f.Fish.Colour.H, S = f.Fish.Colour.S, L = f.Fish.Colour.L,
                    PatternSeed = f.Fish.PatternSeed, Place = f.Place.ToString(),
                }).ToList(),
                Tools = new ToolsData
                {
                    Can = s.Tools.CanLevel, Hoe = s.Tools.HoeLevel, Basket = s.Tools.BasketLevel, Satchel = s.Tools.SatchelLevel, Rod = s.Tools.RodLevel, Axe = s.Tools.AxeLevel, Pickaxe = s.Tools.PickaxeLevel,
                    Selected = s.Tools.Selected.ToString(), SelectedSeed = s.Tools.SelectedSeed,
                },
            },
            Economy = new EconomyData { Coins = s.Wallet.Coins },
            Village = new VillageData
            {
                BuildingLevels = Sorted(s.BuildingLevels),
                Stall = s.StallStacks.Select(x => new StackData { Item = x.ItemId, Quality = x.Quality.ToString(), Quantity = x.Quantity }).ToList(),
                StallPrice = s.StallPrice.ToString(),
                Constructing = Sorted(s.Constructing),
                ClearedDebris = s.ClearedDebris.Order(StringComparer.Ordinal).ToList(),
                ClearedClutter = s.ClearedClutter.Order(StringComparer.Ordinal).ToList(),
                PlacedDecor = new SortedDictionary<string, string>(s.PlacedDecor, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
                Jobs = s.Jobs.Select(j => new JobData { Recipe = j.Recipe, NightsLeft = j.NightsLeft, Quality = j.Quality.ToString() }).ToList(),
            },
            Story = new StoryData { Flags = Sorted(s.Flags), Notes = new SortedDictionary<string, string>(s.Notes, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value) },
            Residents = ToResidents(s),
            Records = ToRecords(s),
            Fishing = new FishingData
            {
                Species = s.FishRecords.Species.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => new SpeciesRecordData
                {
                    TimesCaught = p.Value.TimesCaught, Seen = p.Value.Seen, BestLengthCm = p.Value.BestLengthCm,
                    H = p.Value.BestColour.H, S = p.Value.BestColour.S, L = p.Value.BestColour.L,
                }),
                CatchesSinceLegendary = s.FishRecords.CatchesSinceLegendary, LegendarySeason = s.FishRecords.LegendarySeason,
                NewsPending = s.FishRecords.NewsPending, PrintPending = s.FishRecords.PrintPending, PrintGiven = s.FishRecords.PrintGiven,
                Waiting = s.WaitingCatch is not { } w ? null : new FishData
                {
                    Species = w.SpeciesId, LengthCm = w.LengthCm, H = w.Colour.H, S = w.Colour.S, L = w.Colour.L, PatternSeed = w.PatternSeed,
                },
            },
        };

        foreach (var (name, rng) in s.Rng.Export().OrderBy(p => p.Key, StringComparer.Ordinal))
            data.RngStates[name] = new RngStateData { State = rng.State, Increment = rng.Increment };

        foreach (var field in s.Fields.Values.OrderBy(f => f.Id, StringComparer.Ordinal))
        {
            data.Farm.Fields.Add(new FieldData
            {
                Id = field.Id, Name = field.Name, Indoor = field.Indoor, FenceLevel = field.FenceLevel,
                Plots = field.Plots.Select(p => new PlotData
                {
                    Id = p.Id, State = p.State.ToString(), Water = p.Water, Fertility = p.Fertility,
                    LastHarvestedCrop = p.LastHarvestedCrop, RichBonus = p.RichBonus,
                    Crop = p.Crop is null ? null : new CropData
                    {
                        CropId = p.Crop.CropId, Progress = p.Crop.Progress, CareDays = p.Crop.CareDays, CareSum = p.Crop.CareSum,
                        DrySpells = p.Crop.DrySpells, Nibbled = p.Crop.Nibbled, RolledYield = p.Crop.RolledYield,
                    },
                }).ToList(),
            });
        }
        return data;
    }

    public static GameState FromSave(SaveData data, GameContent content)
    {
        if (data.SchemaVersion != SaveData.CurrentSchemaVersion)
            throw new SaveFormatException($"The save is schema version {data.SchemaVersion}; this game reads version {SaveData.CurrentSchemaVersion}.");

        var calendar = data.Calendar ?? throw Missing("calendar");
        var player = data.Player ?? throw Missing("player");
        var farm = data.Farm ?? throw Missing("farm");
        var inventory = data.Inventory ?? throw Missing("inventory");
        var economy = data.Economy ?? throw Missing("economy");

        var season = ParseEnum<Season>(calendar.Season, "calendar.season");
        GameDate date;
        try
        {
            date = GameDate.Saved(calendar.Year, season, calendar.Day, calendar.SeasonLength ?? GameDate.StandardDaysPerSeason);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new SaveFormatException($"The save's date (year {calendar.Year}, day {calendar.Day}) is not a real date.");
        }

        if (calendar.Forecast.Count != Forecast.Length)
            throw new SaveFormatException($"The save's forecast has {calendar.Forecast.Count} days, not {Forecast.Length}.");
        var forecast = Forecast.Restore(date, calendar.Forecast.Select(text =>
        {
            bool hot = text.EndsWith('!');
            return new DayWeather(ParseEnum<WeatherKind>(hot ? text[..^1] : text, "calendar.forecast"), hot);
        }));

        if (economy.Coins < 0) throw new SaveFormatException("The save has a negative number of coins.");
        if (inventory.SatchelCapacity <= 0 || inventory.StorageCapacity < 0) throw new SaveFormatException("The save's satchel or storage size is not valid.");
        if (player.StaminaMax <= 0) throw new SaveFormatException("The save's stamina maximum is not valid.");

        var state = new GameState
        {
            Seed = data.Seed,
            Rng = RngStreams.Import(data.Seed, data.RngStates.ToDictionary(p => p.Key, p => new RngState(p.Value.State, p.Value.Increment), StringComparer.Ordinal)),
            Date = date,
            Forecast = forecast,
            Pace = ParseEnum<Pace>(calendar.Pace, "calendar.pace"),
            Player = new PlayerState
            {
                Name = player.Name,
                FarmName = player.FarmName,
                Pronouns = player.Pronouns,
                Look = new FarmerLook(player.Look.Skin, player.Look.Face, player.Look.HairStyle, player.Look.HairColor,
                    player.Look.Top, player.Look.Legs, player.Look.Shoes, player.Look.Hat, player.Look.Item,
                    player.Look.TopColor, player.Look.LegsColor, player.Look.ShoesColor, player.Look.HatColor, player.Look.ItemColor),
                Stamina = new Stamina(player.Stamina, player.StaminaMax) { RestedCharges = Math.Clamp(player.RestedCharges, 0, 9) },
                X = player.X,
                Y = player.Y,
                Space = string.IsNullOrWhiteSpace(player.Space) ? null : player.Space,
            },
            Inventory = new PlayerInventory(inventory.SatchelCapacity, inventory.StorageCapacity),
            Wallet = new Wallet(economy.Coins),
        };
        InventoryService.Configure(state.Inventory, content);
        if (player.Places is { } places)
            foreach (var (place, at) in places) state.Player.Places[place] = new SavedPlace(at.X, at.Y);

        state.Inventory.Satchel.Restore(inventory.Satchel.Select(s => FromStack(s, content)));
        state.Inventory.Storage.Restore(inventory.Storage.Select(s => FromStack(s, content)));
        foreach (var (cropId, count) in inventory.Seeds)
        {
            if (!content.Crops.ContainsKey(cropId)) throw new SaveFormatException($"The save has seeds for an unknown crop '{cropId}'.");
            if (count > 0) state.Inventory.Seeds[cropId] = count;
        }

        foreach (var f in inventory.Fish)
        {
            if (FromFish(f, content) is not { } fish || !Enum.TryParse<Domain.Fishing.FishPlace>(f.Place, out var place)) continue;
            state.Inventory.Fish.Add(new Domain.Fishing.FishItem(fish, place));
        }
        Domain.Fishing.FishInventory.Recount(state.Inventory);

        state.Tools.CanLevel = inventory.Tools.Can;
        state.Tools.HoeLevel = inventory.Tools.Hoe;
        state.Tools.BasketLevel = inventory.Tools.Basket;
        state.Tools.SatchelLevel = inventory.Tools.Satchel;
        state.Tools.RodLevel = Math.Clamp(inventory.Tools.Rod, 0, 3);
        state.Tools.AxeLevel = Math.Clamp(inventory.Tools.Axe, 0, 1);
        state.Tools.PickaxeLevel = Math.Clamp(inventory.Tools.Pickaxe, 0, 1);
        state.Tools.Selected = ParseEnum<ToolKind>(inventory.Tools.Selected, "inventory.tools.selected");
        state.Tools.SelectedSeed = inventory.Tools.SelectedSeed is { } seed && content.Crops.ContainsKey(seed) ? seed : null;

        state.StorageSheds = farm.StorageSheds;
        state.HarvestCrates = farm.HarvestCrates;
        if (farm.Fields.Count == 0) throw new SaveFormatException("The save has no fields.");
        foreach (var f in farm.Fields)
        {
            if (string.IsNullOrEmpty(f.Id)) throw new SaveFormatException("The save has a field without an id.");
            var field = new FieldState { Id = f.Id, Name = f.Name, Indoor = f.Indoor, FenceLevel = Math.Clamp(f.FenceLevel, 1, 5) };
            foreach (var p in f.Plots)
            {
                var plotState = ParseEnum<PlotState>(p.State, $"plot {p.Id}");
                if (plotState == PlotState.Planted && p.Crop is null) throw new SaveFormatException($"Plot {p.Id} is planted but has no crop.");
                if (p.Crop is not null && !content.Crops.ContainsKey(p.Crop.CropId)) throw new SaveFormatException($"Plot {p.Id} grows an unknown crop '{p.Crop.CropId}'.");
                field.Plots.Add(new Plot
                {
                    Id = p.Id,
                    FieldId = f.Id,
                    Indoor = f.Indoor,
                    State = plotState,
                    Water = Math.Clamp(p.Water, 0, 100),
                    Fertility = Math.Clamp(p.Fertility, 0, 100),
                    LastHarvestedCrop = p.LastHarvestedCrop,
                    RichBonus = p.RichBonus,
                    Crop = plotState != PlotState.Planted || p.Crop is null ? null : new CropInstance
                    {
                        CropId = p.Crop.CropId, Progress = Math.Max(0, p.Crop.Progress), CareDays = p.Crop.CareDays, CareSum = p.Crop.CareSum,
                        DrySpells = p.Crop.DrySpells, Nibbled = p.Crop.Nibbled, RolledYield = p.Crop.RolledYield,
                    },
                });
            }
            state.Fields[f.Id] = field;
        }

        foreach (string building in Buildings.All) state.BuildingLevels[building] = 1;
        // SB-34: a save made before bench levels existed has no bench entry; its owner keeps the bench they had (the top level).
        if (data.Village is null || !data.Village.BuildingLevels.ContainsKey(Buildings.Bench)) state.BuildingLevels[Buildings.Bench] = content.Building(Buildings.Bench).MaxLevel;
        if (data.Village is not null)
        {
            foreach (var (key, level) in data.Village.BuildingLevels) state.BuildingLevels[key] = Math.Max(1, level);
            foreach (var (id, nights) in data.Village.Constructing)
                if (content.Buildings.ContainsKey(id) && nights > 0) state.Constructing[id] = nights;
            foreach (string spot in data.Village.ClearedDebris) state.ClearedDebris.Add(spot);
            foreach (string spot in data.Village.ClearedClutter) state.ClearedClutter.Add(spot);
            foreach (var (spot, id) in data.Village.PlacedDecor)
                if (content.Decor.Decorations.ContainsKey(id)) state.PlacedDecor[spot] = id;
            foreach (var job in data.Village.Jobs)
                if (content.Recipes.ContainsKey(job.Recipe) && job.NightsLeft > 0)
                    state.Jobs.Add(new Job { Recipe = job.Recipe, NightsLeft = job.NightsLeft, Quality = Enum.TryParse<Quality>(job.Quality, out var jq) ? jq : Quality.Standard });
            foreach (var stack in data.Village.Stall)
            {
                if (stack.Quantity <= 0) continue;
                var item = FromStack(stack, content);
                state.StallStacks.Add(new Domain.Market.StallStack(item.ItemId, item.Quality, item.Quantity));
            }
            state.StallPrice = Enum.TryParse<Domain.Economy.PriceSetting>(data.Village.StallPrice, out var price) ? price : Domain.Economy.PriceSetting.Fair;
        }
        if (data.Residents is not null) FromResidents(data.Residents, state, content);
        FromRecords(data.Records, state);
        if (data.Fishing is { } fishing)
        {
            foreach (var (id, r) in fishing.Species)
            {
                if (content.Fish.Find(id) is null) continue;
                var record = state.FishRecords.Of(id);
                record.TimesCaught = Math.Max(0, r.TimesCaught);
                record.Seen = r.Seen || r.TimesCaught > 0;
                record.BestLengthCm = Math.Max(0, r.BestLengthCm);
                record.BestColour = new Domain.Fishing.FishColour(Math.Clamp(r.H, 0, 359), Math.Clamp(r.S, 0, 100), Math.Clamp(r.L, 0, 100));
            }
            state.FishRecords.CatchesSinceLegendary = Math.Max(0, fishing.CatchesSinceLegendary);
            state.FishRecords.LegendarySeason = fishing.LegendarySeason;
            state.FishRecords.NewsPending = fishing.NewsPending;
            state.FishRecords.PrintPending = fishing.PrintPending;
            state.FishRecords.PrintGiven = fishing.PrintGiven;
            if (fishing.Waiting is { } waiting) state.WaitingCatch = FromFish(waiting, content);
        }
        if (data.Story is not null)
        {
            foreach (var (key, value) in data.Story.Flags) state.Flags[key] = value;
            foreach (var (key, value) in data.Story.Notes) state.Notes[key] = value;
        }

        // SB-9: a farm saved before the rod existed that has already left the cottage scene finds it now.
        if (state.Tools.RodLevel == 0 && Domain.Story.StoryService.Seen(state, "p1_cottage")) state.Tools.RodLevel = 1;
        RestoreCrops(state, data.Inventory, content);
        return state;
    }

    /// <summary>
    /// Puts the crop store back. A save from before it existed has none: its crops leave the shed for the crop store, as far as it
    /// has room (P30.30); what does not fit stays in the shed, so nothing is lost.
    /// </summary>
    private static void RestoreCrops(GameState state, InventoryData inventory, GameContent content)
    {
        var inv = state.Inventory;
        inv.Crops.Capacity = inventory.Crops is null
            ? InventoryService.CropCapacity(state.Level(Domain.State.Buildings.Shed), content)
            : inventory.CropCapacity;
        if (inventory.Crops is not null)
        {
            inv.Crops.Restore(inventory.Crops.Select(s => FromStack(s, content)));
            return;
        }

        foreach (var stack in inv.Storage.Stacks.ToArray())
        {
            if (!inv.IsCrop(stack.ItemId)) continue;
            int n = inv.Crops.AddUpTo(stack.ItemId, stack.Quality, stack.Quantity);
            if (n > 0) inv.Storage.Remove(stack.ItemId, stack.Quality, n);
        }
    }

    private static ResidentsData ToResidents(GameState s)
    {
        var data = new ResidentsData();
        foreach (var (id, r) in s.Residents.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            data.Points[id] = r.Points;
            data.LastChat[id] = r.LastChatDay;
            data.LastGift[id] = r.LastGiftWeek;
            data.LineIndex[id] = r.LineIndex;
            data.LineChapter[id] = r.LineChapter;
            data.ThankedHearts[id] = r.ThankedHearts;
            if (r.Met) data.Met.Add(id);
        }
        return data;
    }

    private static void FromResidents(ResidentsData data, GameState state, GameContent content)
    {
        foreach (var (id, points) in data.Points)
        {
            if (!content.Residents.ContainsKey(id)) continue; // a resident this version doesn't know: ignore, never fail
            var r = state.Resident(id);
            r.Points = Math.Clamp(points, 0, content.Friendship.MaxPoints);
            r.LastChatDay = data.LastChat.GetValueOrDefault(id, -1);
            r.LastGiftWeek = data.LastGift.GetValueOrDefault(id, -1);
            r.LineIndex = Math.Max(0, data.LineIndex.GetValueOrDefault(id));
            r.LineChapter = data.LineChapter.GetValueOrDefault(id, "");
            r.ThankedHearts = data.ThankedHearts.GetValueOrDefault(id);
            r.Met = data.Met.Contains(id) || r.Points > 0;
        }
        foreach (string id in data.Met)
            if (content.Residents.ContainsKey(id)) state.Resident(id).Met = true;
    }

    /// <summary>A saved fish with its numbers kept in range; null for a species the game no longer has.</summary>
    private static Domain.Fishing.FishInstance? FromFish(FishData f, GameContent content) => content.Fish.Find(f.Species) is not { } species ? null
        : new Domain.Fishing.FishInstance(species.Id, Math.Clamp(f.LengthCm, species.MinCm, species.MaxCm),
            new Domain.Fishing.FishColour(Math.Clamp(f.H, 0, 359), Math.Clamp(f.S, 0, 100), Math.Clamp(f.L, 0, 100)), Math.Clamp(f.PatternSeed, 0, 255), 0);

    private static StackData ToStack(ItemStack s) => new() { Item = s.ItemId, Quality = s.Quality.ToString(), Quantity = s.Quantity };

    private static ItemStack FromStack(StackData s, GameContent content)
    {
        if (!content.Items.ContainsKey(s.Item)) throw new SaveFormatException($"The save holds an unknown item '{s.Item}'.");
        if (s.Quantity < 0) throw new SaveFormatException($"The save holds a negative number of '{s.Item}'.");
        return new ItemStack(s.Item, ParseEnum<Quality>(s.Quality, $"item {s.Item}"), s.Quantity);
    }

    private static Dictionary<string, int> Sorted(Dictionary<string, int> source) =>
        source.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);

    private static T ParseEnum<T>(string text, string where) where T : struct, Enum =>
        Enum.TryParse<T>(text, ignoreCase: false, out var value) && Enum.IsDefined(value)
            ? value
            : throw new SaveFormatException($"The save has an unknown value '{text}' for {where}.");

    private static int? SeasonLength(GameDate date)
    {
        int length = Math.Max(GameDate.DaysPerSeason, date.Day);
        return length == GameDate.StandardDaysPerSeason ? null : length;
    }

    private static SaveFormatException Missing(string part) => new($"The save has no \"{part}\" part.");
}
