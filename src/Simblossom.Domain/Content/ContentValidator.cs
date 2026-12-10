using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Content;

/// <summary>
/// Checks the content definitions and says exactly what is wrong and where (V2 §6.2: "report a useful error if a
/// definition is invalid"). An empty list means the content is good.
/// </summary>
public static class ContentValidator
{
    public static IReadOnlyList<string> Validate(GameContent content)
    {
        var errors = new List<string>();

        ValidateCrops(content, errors);
        ValidateFences(content, errors);
        ValidateItems(content, errors);
        ValidateWeather(content.Weather, errors);
        ValidateFarming(content.Farming, errors);
        ValidateStamina(content.Stamina, errors);
        ValidatePricing(content.Pricing, errors);
        ValidateInventory(content.Inventory, errors);
        ValidateGathering(content, errors);
        ValidateMarket(content.Market, errors);
        ValidateResidents(content, errors);
        ValidateBuildings(content, errors);
        ValidateRecipes(content, errors);
        ValidateRequests(content, errors);
        ValidateInn(content, errors);
        ValidateCharm(content, errors);
        ValidateFish(content, errors);
        ValidateClutter(content, errors);
        ValidateDecorations(content, errors);
        errors.AddRange(Bench.BenchValidator.Validate(content));
        errors.AddRange(Story.StoryValidator.Validate(content));

        return errors;
    }

    private static void ValidateFish(GameContent content, List<string> errors)
    {
        var f = content.Fish;
        const string file = "fish.json";
        foreach (var tier in Enum.GetValues<Fishing.FishTier>())
            if (!f.TierWeights.ContainsKey(tier)) errors.Add($"{file}: tierWeights has no entry for {tier}.");
        foreach (var (tier, w) in f.TierWeights)
            if (w < 0) errors.Add($"{file}: tierWeights {tier} must be zero or above.");
        if (f.TierWeights.Values.Sum() != 1000) errors.Add($"{file}: tierWeights must add up to 1000 (100 percent), not {f.TierWeights.Values.Sum()}.");
        foreach (string family in Fishing.FishRules.ShapeFamilies)
            if (!f.Shapes.TryGetValue(family, out string? asset) || string.IsNullOrWhiteSpace(asset)) errors.Add($"{file}: shapes has no art for '{family}'.");
        foreach (string family in f.Shapes.Keys)
            if (!Fishing.FishRules.ShapeFamilies.Contains(family)) errors.Add($"{file}: shapes names '{family}', which is not a shape family (slim, round, long, big).");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in f.Species)
        {
            string where = $"{file}: species '{s.Id}'";
            if (string.IsNullOrWhiteSpace(s.Id) || !seen.Add(s.Id)) errors.Add($"{where}: the id is empty or used twice.");
            if (string.IsNullOrWhiteSpace(s.Name) || string.IsNullOrWhiteSpace(s.Note)) errors.Add($"{where}: name and note must not be empty.");
            if (!Enum.IsDefined(s.Tier)) errors.Add($"{where}: unknown tier.");
            if (s.Seasons.Count == 0) errors.Add($"{where}: seasons must name at least one season.");
            if (s.MinCm <= 0 || s.MinCm >= s.MaxCm) errors.Add($"{where}: minCm must be above zero and below maxCm.");
            if (s.StorePrice <= 0 || s.MarketBase <= 0) errors.Add($"{where}: storePrice and marketBase must be above zero.");
            if (!Fishing.FishRules.ShapeFamilies.Contains(s.Shape)) errors.Add($"{where}: shape '{s.Shape}' is not a shape family (slim, round, long, big).");
            var c = s.BaseColour;
            if (c.H is < 0 or > 359 || c.S is < 0 or > 100 || c.L is < 0 or > 100) errors.Add($"{where}: baseColour needs h 0 to 359, s and l 0 to 100.");
            if (s.Jitter.Hue < 0 || s.Jitter.Saturation < 0 || s.Jitter.Lightness < 0) errors.Add($"{where}: jitter values must be zero or above.");
        }
        if (f.Species.Count(s => s.Tier == Fishing.FishTier.Legendary) > 1) errors.Add($"{file}: only one species may be Legendary.");

        int level = 0;
        foreach (var r in f.Rods.OrderBy(r => r.Level))
        {
            string where = $"{file}: rod {r.Level}";
            if (r.Level != ++level) errors.Add($"{where}: rod levels must run 1, 2, 3 with no gaps.");
            if (string.IsNullOrWhiteSpace(r.Name)) errors.Add($"{where}: name must not be empty.");
            if (r.BiteWindowBonusMs < 0 || r.BiteWaitReductionMs < 0) errors.Add($"{where}: bonuses must be zero or above.");
            if (r.LegendaryMultiplier < 1) errors.Add($"{where}: legendaryMultiplier must be at least 1.");
            foreach (var (tier, shift) in r.TierShifts)
                if (shift < 0 || tier == Fishing.FishTier.Common) errors.Add($"{where}: tierShifts {tier} must be zero or above and cannot name Common.");
        }
        if (f.Rods.Count == 0) errors.Add($"{file}: rods must not be empty.");

        if (f.Words.TiddlerBelowPercent < 0 || f.Words.GoodSizeFromPercent <= f.Words.TiddlerBelowPercent || f.Words.GoodSizeFromPercent > 100) errors.Add($"{file}: words tiddlerBelowPercent must be below goodSizeFromPercent, which is at most 100.");
        var lg = f.Legendary;
        if (lg.PityAfter < 1 || lg.PityStep < 1 || lg.PityPerMille < 0 || lg.NewsFriendship < 0) errors.Add($"{file}: legendary pityAfter and pityStep must be at least 1, pityPerMille and newsFriendship zero or above.");
        if (string.IsNullOrWhiteSpace(lg.CatchLine) || string.IsNullOrWhiteSpace(lg.NewsRow) || string.IsNullOrWhiteSpace(lg.PrintRow)) errors.Add($"{file}: legendary catchLine, newsRow and printRow must not be empty.");

        var m = f.Minigame;
        if (m.CastMs <= 0 || m.BiteWindowClassicMs <= 0 || m.BiteWindowRelaxedMs <= 0 || m.SlipMs <= 0 || m.ZoneEaseMs <= 0) errors.Add($"{file}: minigame times (castMs, biteWindowClassicMs, biteWindowRelaxedMs, slipMs, zoneEaseMs) must be above zero.");
        if (m.WaitMinMs <= 0 || m.WaitMaxMs < m.WaitMinMs) errors.Add($"{file}: minigame waitMinMs must be above zero and not above waitMaxMs.");
        if (m.WaitFloorMs <= 0 || m.RainWaitReductionMs < 0) errors.Add($"{file}: minigame waitFloorMs must be above zero and rainWaitReductionMs zero or above.");
        if (m.FillPercentPerSecond <= 0 || m.DrainPercentPerSecondClassic < 0 || m.DrainPercentPerSecondRelaxed < 0) errors.Add($"{file}: minigame fillPercentPerSecond must be above zero and the drains zero or above.");
        if (m.StartProgressPercent is < 0 or > 99) errors.Add($"{file}: minigame startProgressPercent must be 0 to 99.");
        if (m.ZoneHeightPerMille is <= 0 or > 900 || m.ZoneRisePerMillePerSecond <= 0 || m.ZoneFallPerMillePerSecond <= 0) errors.Add($"{file}: minigame zoneHeightPerMille must be 1 to 900 and the zone speeds above zero.");
        if (m.ReducedZoneScalePercent < 100 || m.ReducedMarkerSpeedPercent is <= 0 or > 100) errors.Add($"{file}: minigame reducedZoneScalePercent must be 100 or more and reducedMarkerSpeedPercent 1 to 100.");
        foreach (var tier in Enum.GetValues<Fishing.FishTier>())
        {
            if (!m.Markers.TryGetValue(tier, out var marker)) { errors.Add($"{file}: minigame markers has no entry for {tier}."); continue; }
            if (marker.SpeedPerMillePerSecond <= 0 || marker.HoldMinMs < 0 || marker.HoldMaxMs < marker.HoldMinMs) errors.Add($"{file}: minigame markers {tier} needs a speed above zero and holdMinMs not above holdMaxMs.");
        }
    }

    private static void ValidateDecorations(GameContent content, List<string> errors)
    {
        foreach (var (id, d) in content.Decor.Decorations)
        {
            string where = $"decorations.json: decoration '{id}'";
            if (string.IsNullOrWhiteSpace(d.Name) || string.IsNullOrWhiteSpace(d.Text)) errors.Add($"{where}: name and text must not be empty.");
            if (d.Charm < 0) errors.Add($"{where}: charm must be zero or above.");
            if (string.IsNullOrWhiteSpace(d.Asset)) errors.Add($"{where}: asset must name a prop.");
            if (d.Scale <= 0) errors.Add($"{where}: scale must be above zero.");
            if (!content.Items.TryGetValue(id, out var item)) errors.Add($"{where}: there is no item with this id in items.json.");
            else if (item.Kind != ItemKind.Decoration) errors.Add($"{where}: its item in items.json must be kind Decoration.");
        }
        foreach (var item in content.Items.Values.Where(i => i.Kind == ItemKind.Decoration))
            if (!content.Decor.Decorations.ContainsKey(item.Id)) errors.Add($"items.json: decoration item '{item.Id}' is not in decorations.json.");
    }

    private static void ValidateClutter(GameContent content, List<string> errors)
    {
        foreach (var (id, k) in content.Clutter.Kinds)
        {
            string where = $"farm-clutter.json: kind '{id}'";
            if (string.IsNullOrWhiteSpace(k.Name) || string.IsNullOrWhiteSpace(k.Text)) errors.Add($"{where}: name and text must not be empty.");
            if (k.Penalty >= 0) errors.Add($"{where}: penalty must be below zero.");
            if (k.Tool is not ("hand" or "hoe")) errors.Add($"{where}: tool '{k.Tool}' must be hand or hoe.");
            if (k.Coins < 0) errors.Add($"{where}: coins must be zero or above.");
            if (string.IsNullOrWhiteSpace(k.Asset)) errors.Add($"{where}: asset must name a prop.");
            foreach (var r in k.Items)
            {
                if (!content.Items.ContainsKey(r.Item)) errors.Add($"{where}: reward item '{r.Item}' is not in items.json.");
                if (r.Min < 1 || r.Max < r.Min) errors.Add($"{where}: reward '{r.Item}' needs 1 <= min <= max.");
            }
        }
    }

    private static void ValidateCharm(GameContent content, List<string> errors)
    {
        var c = content.Charm;
        const string file = "charm.json";
        if (c.OvergrownPlot > 0) errors.Add($"{file}: overgrownPlot must be zero or below.");
        if (c.Debris > 0) errors.Add($"{file}: debris must be zero or below.");
        if (c.BuildingPerLevel < 0 || c.FencePerLevel < 0 || c.FlowerPerPlot < 0 || c.FlowerCap < 0 || c.OrchardBlossom < 0)
            errors.Add($"{file}: bonuses (buildingPerLevel, fencePerLevel, flowerPerPlot, flowerCap, orchardBlossom) must be zero or above.");
        foreach (var (lot, value) in c.LotBuildings)
            if (value < 0) errors.Add($"{file}: lotBuildings '{lot}' must be zero or above.");
        foreach (string id in c.Buildings)
            if (!content.Buildings.ContainsKey(id)) errors.Add($"{file}: buildings names '{id}', which is not in buildings.json.");
        if (c.FlowerCrop.Length > 0 && !content.Crops.ContainsKey(c.FlowerCrop)) errors.Add($"{file}: flowerCrop '{c.FlowerCrop}' is not in crops.json.");
        if (c.MultiplierClamp <= 0 || c.MultiplierPerMillePerPoint <= 0) errors.Add($"{file}: multiplierClamp and multiplierPerMillePerPoint must be above zero.");
        if (c.Labels.Count == 0) errors.Add($"{file}: labels must not be empty.");
        for (int i = 1; i < c.Labels.Count; i++)
            if (c.Labels[i].Min <= c.Labels[i - 1].Min) errors.Add($"{file}: label '{c.Labels[i].Label}' must start above '{c.Labels[i - 1].Label}'.");
    }

    private static void ValidateInn(GameContent content, List<string> errors)
    {
        const string file = "inn.json";
        var b = content.Inn.Board;
        if (b.MinQuantity < 1 || b.MaxQuantity < b.MinQuantity) errors.Add($"{file}: board quantities must run from at least 1 upwards.");
        if (b.RewardPercent <= 0 || b.TastingDishes < 1 || b.SeedCount < 1) errors.Add($"{file}: rewardPercent, tastingDishes and seedCount must be above 0.");
        if (b.BonusPerMille > 0 && b.Seeds.Count == 0) errors.Add($"{file}: the bonus needs at least one seed.");
        foreach (string seed in b.Seeds)
            if (!content.Crops.ContainsKey(seed)) errors.Add($"{file}: seed '{seed}' is not a crop.");
        foreach (string decor in b.Decorations)
            if (!content.Decor.Decorations.ContainsKey(decor)) errors.Add($"{file}: '{decor}' is not a decoration.");
    }

    private static void ValidateRequests(GameContent content, List<string> errors)
    {
        const string file = "kitchen-requests.json";
        var r = content.Requests;
        if (r.RewardPercent <= 0 || r.Friendship < 0) errors.Add($"{file}: rewardPercent must be above 0 and friendship at least 0.");
        if (r.Weekly is { } w)
        {
            if (w.Count <= 0 || w.CountWithInn < 0 || w.Cap <= 0 || w.LikedWeight < 1) errors.Add($"{file}: weekly counts, cap and likedWeight must be positive.");
            if (w.MinQuantity < 1 || w.MaxQuantity < w.MinQuantity) errors.Add($"{file}: weekly quantities must run from at least 1 upwards.");
            if (string.IsNullOrWhiteSpace(w.OtherLine)) errors.Add($"{file}: weekly needs an otherLine.");
            foreach (string id in w.Lines.Keys)
                if (!content.Residents.ContainsKey(id)) errors.Add($"{file}: weekly lines name '{id}', who is not a resident.");
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in r.Chain)
        {
            string where = $"{file}: request '{c.Id}'";
            if (string.IsNullOrWhiteSpace(c.Id) || !seen.Add(c.Id)) errors.Add($"{where}: the id is empty or used twice.");
            if (!content.Residents.ContainsKey(c.From)) errors.Add($"{where}: '{c.From}' is not a resident.");
            if (c.Dish is not null && !(content.Recipes.TryGetValue(c.Dish, out var recipe) && recipe.Place == "kitchen"))
                errors.Add($"{where}: '{c.Dish}' is not a kitchen recipe.");
            if (c.Quantity <= 0 || string.IsNullOrWhiteSpace(c.Line)) errors.Add($"{where}: it needs a quantity above 0 and a line.");
        }
    }

    private static void ValidateRecipes(GameContent content, List<string> errors)
    {
        string[] places = ["workshop", "kitchen", "mill", "bay"];
        foreach (var (key, r) in content.Recipes)
        {
            string where = $"recipes.json: recipe '{key}'";
            if (r.Id != key) errors.Add($"{where}: its id does not match its key.");
            if (!places.Contains(r.Place)) errors.Add($"{where}: place '{r.Place}' must be workshop, kitchen, mill or bay.");
            if (string.IsNullOrWhiteSpace(r.Name) || string.IsNullOrWhiteSpace(r.Text)) errors.Add($"{where}: name and text must not be empty.");
            if (r.Needs.Count == 0 && r.Coins <= 0 && (r.Choices is null || r.Choices.Count == 0)) errors.Add($"{where}: it must need something.");
            if (r.Nights < 0 || r.Coins < 0) errors.Add($"{where}: nights and coins cannot be negative.");
            if (r.Choices is not null)
            {
                if (r.Choices.Count == 1) errors.Add($"{where}: a choice needs at least two options.");
                if (r.Choices.Select(c => c.Id).Distinct(StringComparer.Ordinal).Count() != r.Choices.Count) errors.Add($"{where}: two choices share an id.");
                if (r.Choices.Any(c => string.IsNullOrWhiteSpace(c.Name) || c.Needs.Count == 0)) errors.Add($"{where}: every choice needs a name and an ingredient.");
            }
            foreach (var (item, n) in r.NeedSets().SelectMany(s => s.Needs))
            {
                if (item != Fishing.FishInventory.AnyFish && !content.Items.ContainsKey(item)) errors.Add($"{where}: ingredient '{item}' is not an item.");
                if (n <= 0) errors.Add($"{where}: ingredient '{item}' needs a quantity above 0.");
            }
            if (r.Learn is not null && !(r.Learn is "start" or "level" or "mushrooms" or "inn" or "chef3" or "k1" or "k2" or "k3" or "k4" or "k5" or "k6" or "k7"))
                errors.Add($"{where}: learn '{r.Learn}' is not a way a dish can be learned.");
            if ((r.Item is null) == (r.Effect is null)) errors.Add($"{where}: it needs exactly one of item or effect.");
            if (r.Item is not null && !content.Items.ContainsKey(r.Item)) errors.Add($"{where}: result '{r.Item}' is not an item.");
            if (r.Effect is not null && !(r.Effect is "crates" or "compostbay" || r.Effect.StartsWith("tool:", StringComparison.Ordinal) || r.Effect is "sprinkler:sprinkler" or "sprinkler:sprinkler_quality"))
                errors.Add($"{where}: effect '{r.Effect}' is not one of crates, compostbay, sprinkler:<kind> or tool:<tool>:<level>.");
        }
    }

    private static void ValidateBuildings(GameContent content, List<string> errors)
    {
        foreach (var (key, b) in content.Buildings)
        {
            string where = $"buildings.json: building '{key}'";
            if (b.Id != key) errors.Add($"{where}: its id does not match its key.");
            if (string.IsNullOrWhiteSpace(b.Name)) errors.Add($"{where}: name is empty.");
            if (b.Levels.Count < 2) errors.Add($"{where}: it needs at least two levels.");
            for (int i = 0; i < b.Levels.Count; i++)
            {
                var level = b.Levels[i];
                if (level.Level != i + 1) errors.Add($"{where}: level {i + 1} is numbered {level.Level}.");
                if (string.IsNullOrWhiteSpace(level.Name) || string.IsNullOrWhiteSpace(level.Effect)) errors.Add($"{where} level {i + 1}: name and effect must not be empty.");
                if (i > 0 && level.Coins <= 0 && level.Needs.Count == 0 && !(key == "kitchen" && i == 1)) // the Pantry comes with the Farmhouse
                    errors.Add($"{where} level {i + 1}: an upgrade must cost something.");
                foreach (var (item, n) in level.Needs)
                {
                    if (!content.Items.ContainsKey(item)) errors.Add($"{where} level {i + 1}: material '{item}' is not an item.");
                    if (n <= 0) errors.Add($"{where} level {i + 1}: material '{item}' needs a quantity above 0.");
                }
            }
        }
        foreach (string id in new[] { "cottage", "shed", "greenhouse", "stall", "coop", "store", "cafe", "workshop", "mill", "depot", "bus", "bench", "kitchen", "inn" })
            if (!content.Buildings.ContainsKey(id)) errors.Add($"buildings.json: building '{id}' is missing.");
    }

    private static void ValidateCrops(GameContent content, List<string> errors)
    {
        if (content.Crops.Count == 0) errors.Add("crops.json: no crops are defined.");

        foreach (var (key, crop) in content.Crops)
        {
            string where = $"crops.json: crop '{key}'";
            CheckId(crop.Id, where, errors);
            if (crop.Id != key) errors.Add($"{where}: its id is '{crop.Id}', which does not match its key.");
            if (string.IsNullOrWhiteSpace(crop.Name)) errors.Add($"{where}: name is empty.");
            if (crop.Seasons.Count == 0) errors.Add($"{where}: it has no seasons, so it could never grow outdoors.");
            if (crop.Seasons.Distinct().Count() != crop.Seasons.Count) errors.Add($"{where}: a season is listed twice.");
            if (crop.SeedCost <= 0) errors.Add($"{where}: seedCost must be above 0 (is {crop.SeedCost}).");
            if (crop.GrowthDays <= 0) errors.Add($"{where}: growthDays must be above 0 (is {crop.GrowthDays}).");
            if (crop.WaterPerDay is <= 0 or > 100) errors.Add($"{where}: waterPerDay must be 1 to 100 (is {crop.WaterPerDay}).");
            if (crop.YieldMin < 1) errors.Add($"{where}: yieldMin must be at least 1 (is {crop.YieldMin}).");
            if (crop.YieldMax < crop.YieldMin) errors.Add($"{where}: yieldMax ({crop.YieldMax}) is below yieldMin ({crop.YieldMin}).");
            if (crop.BasePrice <= 0 || crop.Wholesale <= 0 || crop.MarketBase <= 0) errors.Add($"{where}: basePrice, wholesale and marketBase must all be above 0.");
            if (crop.Wholesale > crop.MarketBase) errors.Add($"{where}: wholesale ({crop.Wholesale}) is above marketBase ({crop.MarketBase}); the market should never pay less than the store.");
            if (crop.RegrowDays < 0) errors.Add($"{where}: regrowDays cannot be negative.");
            if (crop.RegrowDays >= crop.GrowthDays && crop.GrowthDays > 0) errors.Add($"{where}: regrowDays ({crop.RegrowDays}) must be below growthDays ({crop.GrowthDays}).");
            if (crop.Category == MarketCategory.None) errors.Add($"{where}: category is missing (Vegetables, Fruit, Flowers or Preserves).");
            if (crop.StoreLevel is < 1 or > 5) errors.Add($"{where}: storeLevel must be 1 to 5 (is {crop.StoreLevel}).");
        }
    }

    private static void ValidateFences(GameContent content, List<string> errors)
    {
        if (content.Fences.Count != 5) errors.Add($"fences.json: there must be exactly 5 fence levels (found {content.Fences.Count}).");
        for (int i = 0; i < content.Fences.Count; i++)
        {
            var fence = content.Fences[i];
            if (fence.Level != i + 1) errors.Add($"fences.json: entry {i + 1} has level {fence.Level}; levels must run 1, 2, 3… in order.");
            if (string.IsNullOrWhiteSpace(fence.Name)) errors.Add($"fences.json: level {fence.Level}: name is empty.");
            if (fence.CostPerPlot < 0) errors.Add($"fences.json: level {fence.Level}: costPerPlot cannot be negative.");
            if (i > 0 && fence.CostPerPlot < content.Fences[i - 1].CostPerPlot) errors.Add($"fences.json: level {fence.Level} costs less per plot than level {fence.Level - 1}.");
        }
        if (content.Fences.Count > 0 && content.Fences[0].CostPerPlot != 0) errors.Add("fences.json: level 1 (the starting hedgerow) must cost 0.");
    }

    private static void ValidateItems(GameContent content, List<string> errors)
    {
        foreach (var (key, item) in content.Items)
        {
            string where = $"items.json: item '{key}'";
            CheckId(item.Id, where, errors);
            if (item.Id != key) errors.Add($"{where}: its id is '{item.Id}', which does not match its key.");
            if (string.IsNullOrWhiteSpace(item.Name)) errors.Add($"{where}: name is empty.");
            if (item.Wholesale < 0 || item.Market < 0 || item.BuyPrice < 0) errors.Add($"{where}: prices cannot be negative.");
            if (item.Wholesale > item.Market) errors.Add($"{where}: wholesale ({item.Wholesale}) is above market ({item.Market}).");
            if (item.SoldByStore && item.Wholesale >= item.BuyPrice) errors.Add($"{where}: the store would buy it back for {item.Wholesale}, which is not below its price of {item.BuyPrice}.");
            if (item.StoreLevel is < 1 or > 5) errors.Add($"{where}: storeLevel must be 1 to 5 (is {item.StoreLevel}).");
        }

        foreach (var crop in content.Crops.Values)
        {
            if (!content.Items.TryGetValue(crop.Id, out var produce))
                errors.Add($"items: crop '{crop.Id}' has no produce item.");
            else if (produce.Kind != ItemKind.Produce)
                errors.Add($"items.json: item '{crop.Id}' has the same id as a crop but is not produce; rename one of them.");
        }
    }

    private static void ValidateWeather(WeatherTable weather, List<string> errors)
    {
        foreach (Season season in Enum.GetValues<Season>())
        {
            if (!weather.Seasons.TryGetValue(season, out var s))
            {
                errors.Add($"weather.json: season '{season}' is missing.");
                continue;
            }
            if (s.Sunny < 0 || s.Cloudy < 0 || s.Rain < 0) errors.Add($"weather.json: {season}: chances cannot be negative.");
            int sum = s.Sunny + s.Cloudy + s.Rain;
            if (sum != 100) errors.Add($"weather.json: {season}: sunny + cloudy + rain must add up to 100 (is {sum}).");
            if (s.HotShare is < 0 or > 100) errors.Add($"weather.json: {season}: hotShare must be 0 to 100 (is {s.HotShare}).");
        }
        if (weather.FirstRainNotBeforeDay is < 1 or > GameDate.MaxDaysPerSeason)
            errors.Add($"weather.json: firstRainNotBeforeDay must be 1 to {GameDate.MaxDaysPerSeason} (is {weather.FirstRainNotBeforeDay}).");
    }

    private static void ValidateFarming(FarmingRules f, List<string> errors)
    {
        const string file = "farming.json";
        if (f.Water.Full is <= 0 or > 100) errors.Add($"{file}: water.full must be 1 to 100.");
        if (f.Water.Drain <= 0 || f.Water.DrainBehindFence <= 0) errors.Add($"{file}: water drains must be above 0.");
        if (f.Water.DrainBehindFence > f.Water.Drain) errors.Add($"{file}: water.drainBehindFence ({f.Water.DrainBehindFence}) should not be more than water.drain ({f.Water.Drain}).");
        if (f.Water.HotExtraDrain < 0) errors.Add($"{file}: water.hotExtraDrain cannot be negative.");
        if (f.Water.FenceDrainLevel is < 1 or > 5 || f.Growth.FenceBonusLevel is < 1 or > 5 || f.Quality.WalledGardenLevel is < 1 or > 5 || f.Yield.WalledGardenLevel is < 1 or > 5)
            errors.Add($"{file}: fence levels must be 1 to 5.");
        if (f.Growth.FenceBonus < 0) errors.Add($"{file}: growth.fenceBonus cannot be negative.");
        if (f.Quality.FreshThreshold >= f.Quality.ExceptionalThreshold) errors.Add($"{file}: quality.freshThreshold ({f.Quality.FreshThreshold}) must be below quality.exceptionalThreshold ({f.Quality.ExceptionalThreshold}).");
        if (f.Quality.CareBase + f.Quality.CareFertility + f.Quality.CareInSeason != 1000) errors.Add($"{file}: quality.careBase + careFertility + careInSeason must add up to 1000 (a perfect night scores 1.0).");
        if (f.Soil.Minimum < 0 || f.Soil.NewPlot is < 0 or > 100) errors.Add($"{file}: soil values must be 0 to 100.");
        if (!(f.Soil.PoorBelow < f.Soil.FairBelow && f.Soil.FairBelow < f.Soil.GoodBelow)) errors.Add($"{file}: soil labels must rise: poorBelow < fairBelow < goodBelow.");
        if (f.Soil.CompostFloor < f.Soil.GoodBelow) errors.Add($"{file}: soil.compostFloor ({f.Soil.CompostFloor}) must reach Rich (at least {f.Soil.GoodBelow}).");
        if (f.Nibbling.ChancePercent is < 0 or > 100) errors.Add($"{file}: nibbling.chancePercent must be 0 to 100.");
    }

    private static void ValidateStamina(StaminaRules s, List<string> errors)
    {
        const string file = "stamina.json";
        if (s.BaseMax <= 0) errors.Add($"{file}: baseMax must be above 0.");
        if (s.MaxPerFarmhouseLevel < 0) errors.Add($"{file}: maxPerFarmhouseLevel cannot be negative.");
        int[] costs = [s.Water, s.WaterCanLevel2, s.WaterRowCanLevel3, s.ClearWeeds, s.ClearDebris, s.Plant, s.Harvest, s.DigUp, s.Collect];
        if (costs.Any(c => c < 0)) errors.Add($"{file}: costs cannot be negative.");
        if (costs.Any(c => c > s.BaseMax)) errors.Add($"{file}: a cost is larger than baseMax ({s.BaseMax}), so the action could never be done.");
        if (string.IsNullOrWhiteSpace(s.WornOutMessage)) errors.Add($"{file}: wornOutMessage is empty.");
    }

    private static void ValidatePricing(PricingRules p, List<string> errors)
    {
        const string file = "market.json";
        if (!(p.StandardPercent <= p.FreshPercent && p.FreshPercent <= p.ExceptionalPercent)) errors.Add($"{file}: pricing quality percents must rise from standard to exceptional.");
        if (!(p.LowPricePercent < p.FairPricePercent && p.FairPricePercent < p.HighPricePercent)) errors.Add($"{file}: pricing price settings must rise: low < fair < high.");
        if (p.StandardPercent <= 0 || p.LowPricePercent <= 0) errors.Add($"{file}: pricing percents must be above 0.");
        if (p.AnnexBonusPercent < 0) errors.Add($"{file}: pricing.annexBonusPercent cannot be negative.");
    }

    private static void ValidateGathering(GameContent content, List<string> errors)
    {
        foreach (var tool in content.Rules.ToolShopItems)
            if (tool.Price < 1 || string.IsNullOrWhiteSpace(tool.Name)) errors.Add($"game-rules.json: tool '{tool.Id}' needs a name and a price of at least 1.");
        foreach (var place in content.Rules.GatherPlaces)
        {
            if (!content.Items.ContainsKey(place.Item)) errors.Add($"game-rules.json: gathering place '{place.Id}' gives an unknown item '{place.Item}'.");
            if (place.PerDay < 1 || place.Stamina < 0 || place.Yield < 1 || place.OpensChapter < 1)
                errors.Add($"game-rules.json: gathering place '{place.Id}' needs at least 1 a day, 1 per gather and a chapter from 1.");
            if (place.Tool is not null && content.Rules.ToolShopItems.All(t => t.Id != place.Tool))
                errors.Add($"game-rules.json: gathering place '{place.Id}' needs tool '{place.Tool}', which the tool shop does not sell.");
        }
    }

    private static void ValidateInventory(InventoryRules inv, List<string> errors)
    {
        const string file = "items.json";
        if (inv.SatchelSpaces.Count == 0 || inv.StorageSpaces.Count == 0) errors.Add($"{file}: inventory needs at least one satchel size and one storage size.");
        if (!IsRising(inv.SatchelSpaces)) errors.Add($"{file}: inventory.satchelSpaces must rise with each level.");
        if (!IsRising(inv.StorageSpaces)) errors.Add($"{file}: inventory.storageSpaces must rise with each level.");
        if (inv.StorageShedBonus < 0 || inv.HarvestCratesBonus < 0) errors.Add($"{file}: inventory bonuses cannot be negative.");
    }

    private static void ValidateMarket(MarketRules m, List<string> errors)
    {
        const string file = "market.json";
        if (m.BaseVisitors < 0 || m.AttemptsPerVisitor < 1) errors.Add($"{file}: market.baseVisitors cannot be negative and attemptsPerVisitor must be at least 1.");
        if (m.PurchaseChancePerMille is < 0 or > 1000) errors.Add($"{file}: market.purchaseChancePerMille must be 0 to 1000 (is {m.PurchaseChancePerMille}).");
        if (!(m.LowPriceFactor > m.FairPriceFactor && m.FairPriceFactor > m.HighPriceFactor)) errors.Add($"{file}: market price factors must fall: low > fair > high (cheaper sells better).");
        if (m.StallSpaces.Count != 5) errors.Add($"{file}: market.stallSpaces needs one entry for each of the 5 stall levels (found {m.StallSpaces.Count}).");
        var weights = m.PreferenceWeights;
        foreach (var category in new[] { MarketCategory.Vegetables, MarketCategory.Fruit, MarketCategory.Flowers, MarketCategory.Preserves, MarketCategory.Fish })
            if (!weights.ContainsKey(category)) errors.Add($"{file}: market.preferenceWeights has no entry for {category}.");
        if (weights.Values.Any(w => w < 0) || weights.Values.Sum() != 100) errors.Add($"{file}: market.preferenceWeights must be zero or more and add up to 100.");
        for (int i = 0; i < m.StallSpaces.Count; i++)
        {
            if (m.StallSpaces[i] < 1 || (i > 0 && m.StallSpaces[i] < m.StallSpaces[i - 1])) errors.Add($"{file}: market.stallSpaces must be positive and never shrink with a higher level.");
        }
    }

    private static readonly string[] Places = ["store", "cafe", "market", "bus", "mill", "depot", "workshop", "farm", "inn", "forest", "quarry", "iron_mine"];

    private static void ValidateResidents(GameContent content, List<string> errors)
    {
        const string file = "residents.json";
        var f = content.Friendship;
        if (f.PointsPerHeart <= 0 || f.MaxPoints < f.PointsPerHeart) errors.Add($"{file}: friendship.pointsPerHeart must be above 0 and maxPoints at least one heart.");
        if (f.Chat < 0 || f.LikedGift < f.OtherGift || f.OtherGift < 0 || f.Delivery < 0) errors.Add($"{file}: friendship gains cannot be negative, and a liked gift must be worth at least as much as any other.");
        if (content.Residents.Count == 0) errors.Add($"{file}: no residents are defined.");

        foreach (var (key, r) in content.Residents)
        {
            string where = $"{file}: resident '{key}'";
            CheckId(r.Id, where, errors);
            if (string.IsNullOrWhiteSpace(r.Name)) errors.Add($"{where}: name is empty.");
            if (r.BirthdayDay is < 1 or > GameDate.MaxDaysPerSeason) errors.Add($"{where}: birthdayDay must be 1 to {GameDate.MaxDaysPerSeason} (is {r.BirthdayDay}).");
            foreach (string like in r.Likes)
                if (!content.Items.ContainsKey(like)) errors.Add($"{where}: likes an unknown item '{like}'.");
            foreach (var (day, place) in r.Schedule)
                if (!Places.Contains(place)) errors.Add($"{where}: is at an unknown place '{place}' on {day}.");
            if (r.Lines.Count == 0 || r.Lines.Values.Any(l => l.Count == 0)) errors.Add($"{where}: needs at least one everyday line in every chapter listed.");
            if (string.IsNullOrWhiteSpace(r.BirthdayLine)) errors.Add($"{where}: birthdayLine is empty.");
            foreach (var thanks in r.ThankYous)
            {
                if (thanks.Hearts is not (3 or 5)) errors.Add($"{where}: a thank-you is at {thanks.Hearts} hearts; only 3 and 5 are used.");
                if (thanks.Quantity <= 0) errors.Add($"{where}: a thank-you gives nothing.");
                bool known = thanks.Item == "coins"
                             || (thanks.Item.StartsWith("seed:", StringComparison.Ordinal) && content.Crops.ContainsKey(thanks.Item[5..]))
                             || content.Items.ContainsKey(thanks.Item);
                if (!known) errors.Add($"{where}: a thank-you gives an unknown item '{thanks.Item}'.");
                if (thanks.Recipe is not null && !content.Recipes.ContainsKey(thanks.Recipe)) errors.Add($"{where}: a thank-you teaches an unknown recipe '{thanks.Recipe}'.");
                if (thanks.AlsoItem is not null && thanks.AlsoItem != "coins" && !content.Items.ContainsKey(thanks.AlsoItem))
                    errors.Add($"{where}: a thank-you also gives an unknown item '{thanks.AlsoItem}'.");
            }
        }
    }

    private static bool IsRising(IReadOnlyList<int> values)
    {
        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] <= 0) return false;
            if (i > 0 && values[i] <= values[i - 1]) return false;
        }
        return true;
    }

    private static void CheckId(string id, string where, List<string> errors)
    {
        if (string.IsNullOrEmpty(id))
        {
            errors.Add($"{where}: id is empty.");
            return;
        }
        foreach (char c in id)
        {
            if (!(c is >= 'a' and <= 'z' || c is >= '0' and <= '9' || c == '_'))
            {
                errors.Add($"{where}: id '{id}' may only use lower-case letters, digits and '_'.");
                return;
            }
        }
    }
}
