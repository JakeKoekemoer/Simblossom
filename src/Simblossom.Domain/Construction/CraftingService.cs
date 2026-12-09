using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Construction;

/// <summary>What a recipe says when finished, for the morning summary.</summary>
public readonly record struct JobDone(string RecipeId, string Text);

/// <summary>
/// The workshop, kitchen, mill and compost bay (Appendix B16). Starting a recipe pays for it at once; overnight jobs
/// finish in the night. A recipe never loses anything: ingredients are only taken when the whole recipe can start.
/// </summary>
public static class CraftingService
{
    public const string BayFlag = "compostbay";

    public static string PlaceWords(string place) => place switch
    {
        "workshop" => "Workshop",
        "kitchen" => "Kitchen",
        "mill" => "Mill",
        _ => "Compost bay",
    };

    /// <summary>The level of the place a recipe is made at.</summary>
    public static int PlaceLevel(GameState state, GameContent content, string place) => place switch
    {
        "workshop" => state.Level(Buildings.Workshop),
        "kitchen" => KitchenService.Level(state, content),
        "mill" => state.Level(Buildings.Mill),
        _ => 1,
    };

    /// <summary>The nights a recipe takes now: some become instant with a better place (flour with millstones).</summary>
    public static int Nights(GameState state, GameContent content, RecipeDef recipe) =>
        recipe.InstantFromLevel > 0 && PlaceLevel(state, content, recipe.Place) >= recipe.InstantFromLevel ? 0 : recipe.Nights;

    /// <summary>How many overnight jobs a place can run at once.</summary>
    public static int Capacity(GameState state, string place) => place switch
    {
        "workshop" => 3,
        "mill" => state.Level(Buildings.Mill) >= 3 ? 2 : 1,
        "bay" => 4,
        _ => 0,
    };

    public static IReadOnlyList<RecipeDef> For(GameContent content, string place) =>
        content.Recipes.Values.Where(r => r.Place == place).OrderBy(r => r.MinLevel).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();

    /// <summary>The tool upgrade a recipe gives ("tool:can:2" is ("can", 2)), or null.</summary>
    public static (string Tool, int Level)? ToolEffect(RecipeDef recipe)
    {
        if (recipe.Effect is null || !recipe.Effect.StartsWith("tool:", StringComparison.Ordinal)) return null;
        var parts = recipe.Effect.Split(':');
        return (parts[1], int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static int ToolLevel(ToolState tools, string tool) => tool switch
    {
        "can" => tools.CanLevel,
        "hoe" => tools.HoeLevel,
        "basket" => tools.BasketLevel,
        "rod" => tools.RodLevel,
        _ => tools.SatchelLevel,
    };

    private static int JobsAt(GameState state, GameContent content, string place) =>
        state.Jobs.Count(j => content.Recipe(j.Recipe).Place == place);

    /// <summary>Why the recipe can't start right now, in words, or null when it can. A greyed button says this.</summary>
    public static string? Blocker(GameState state, GameContent content, RecipeDef recipe, int chapter, string? choice = null)
    {
        if (choice is not null && recipe.NeedSets().All(s => s.Choice != choice)) return "There is no such choice.";
        int level = PlaceLevel(state, content, recipe.Place);
        bool cooking = recipe.Place == KitchenService.Place;
        if (cooking && !KitchenService.IsOpen(state, content)) return "Open up the cottage first.";
        if (cooking && !KitchenService.IsLearned(state, content, recipe)) return "A neighbour might teach you this.";
        if (recipe.Place == "bay" && state.Flags.GetValueOrDefault(BayFlag) == 0) return "Build a compost bay at the workshop first.";
        if (level < recipe.MinLevel) return $"Needs {PlaceWords(recipe.Place)} Lv {recipe.MinLevel}.";
        if (chapter < recipe.MinChapter) return $"This opens in Chapter {recipe.MinChapter}.";

        if (ToolEffect(recipe) is { } tool)
        {
            int have = ToolLevel(state.Tools, tool.Tool);
            if (tool.Tool == "rod" && have < 1) return "Find the battered rod first.";
            if (have >= tool.Level) return "You already have this.";
            if (have < tool.Level - 1) return $"Make the Lv {tool.Level - 1} first.";
            if (state.Jobs.Any(j => j.Recipe == recipe.Id)) return "It's already being made.";
        }

        if (recipe.Effect == "compostbay" && state.Flags.GetValueOrDefault(BayFlag) != 0) return "You already have a compost bay.";
        int nights = Nights(state, content, recipe);
        if (nights > 0 && JobsAt(state, content, recipe.Place) >= Capacity(state, recipe.Place))
            return "That's all the work there's room for at once. Try again tomorrow.";

        var missing = Missing(state, recipe, content, choice);
        if (missing.Any(m => m.Item == FishInventory.AnyFish) && FishInventory.TooFine(state.Inventory, content) > 0 && FishInventory.Smokable(state.Inventory, content).Count == 0)
            return FishInventory.TooFineToSmoke;
        if (missing.Count > 0)
        {
            bool inTheShed = cooking && !KitchenService.UsesShed(state, content) && missing.Any(m => state.Inventory.Storage.Count(m.Item) > 0);
            return ConstructionService.MissingWords(missing, content) + (inTheShed ? " The hearth cooks from your satchel only." : "");
        }

        if (recipe.Item is not null && nights == 0 && state.Inventory.Satchel.Free + state.Inventory.Storage.Free < recipe.Quantity)
            return InventoryService.BothFull;
        return null;
    }

    /// <summary>The ingredient set a recipe would use: the choice asked for, else the first that nothing is missing from, else the first.</summary>
    public static (string? Choice, IReadOnlyDictionary<string, int> Needs) NeedsFor(GameState state, GameContent content, RecipeDef recipe, string? choice = null)
    {
        var sets = recipe.NeedSets().ToList();
        if (choice is not null) return sets.First(s => s.Choice == choice);
        foreach (var set in sets) if (Shortfalls(state, content, recipe, set.Needs).Count == 0) return set;
        return sets[0];
    }

    public static IReadOnlyList<Shortfall> Missing(GameState state, RecipeDef recipe, GameContent content, string? choice = null) =>
        Shortfalls(state, content, recipe, NeedsFor(state, content, recipe, choice).Needs);

    /// <summary>How many of an item a recipe can reach: the kitchen's hearth only has the satchel.</summary>
    public static int Available(GameState state, GameContent content, RecipeDef recipe, string item)
    {
        if (item == FishInventory.AnyFish) return FishInventory.Smokable(state.Inventory, content).Count;
        return recipe.Place == KitchenService.Place && !KitchenService.UsesShed(state, content)
            ? state.Inventory.Satchel.Count(item)
            : state.Inventory.CountEverywhere(item);
    }

    private static List<Shortfall> Shortfalls(GameState state, GameContent content, RecipeDef recipe, IReadOnlyDictionary<string, int> needs)
    {
        var list = new List<Shortfall>();
        int coins = recipe.Coins;
        if (state.Wallet.Coins < coins) list.Add(new Shortfall(Shortfall.Coins, coins - state.Wallet.Coins));
        foreach (var (item, need) in needs.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            int have = Available(state, content, recipe, item);
            if (have < need) list.Add(new Shortfall(item, need - have));
        }
        return list;
    }

    /// <summary>
    /// Starts a recipe. <paramref name="count"/> is the kitchen's batch (0 = all); other places and the first hearth make
    /// one. A batch that runs out part way keeps what it made.
    /// </summary>
    public static ActionResult Start(GameState state, GameContent content, string recipeId, int chapter, string? choice = null, int count = 1)
    {
        if (!content.Recipes.TryGetValue(recipeId, out var recipe)) return ActionResult.Refused("There is no such recipe.");
        if (Blocker(state, content, recipe, chapter, choice) is { } why) return ActionResult.Refused(why);

        if (recipe.Place != KitchenService.Place) return StartOne(state, content, recipe, choice);

        int wanted = KitchenService.UsesShed(state, content) ? count <= 0 ? int.MaxValue : count : 1;
        int made = 0;
        do
        {
            StartOne(state, content, recipe, choice);
            made += recipe.Quantity;
        }
        while (made / recipe.Quantity < wanted && Blocker(state, content, recipe, chapter, choice) is null);

        string note = $"Made {made} {content.Item(recipe.Item!).Name.ToLowerInvariant()}.";
        if (KitchenService.ClaimCookbook(state, content))
            note += $" Every dish cooked: +{content.Kitchen.CookbookReward:N0} coins. The Chef wants to borrow it. You say no.";
        return ActionResult.DoneWithNote(note);
    }

    private static ActionResult StartOne(GameState state, GameContent content, RecipeDef recipe, string? choice)
    {

        var needs = NeedsFor(state, content, recipe, choice).Needs;
        state.Wallet.Spend(recipe.Coins, Records.CoinFlow.Build);
        var taken = new List<ItemStack>();
        foreach (var (item, need) in needs)
        {
            if (item == FishInventory.AnyFish)
            {
                foreach (var fish in FishInventory.Smokable(state.Inventory, content).Take(need)) FishInventory.Remove(state.Inventory, fish);
                continue;
            }
            bool satchelOnly = recipe.Place == KitchenService.Place && !KitchenService.UsesShed(state, content);
            taken.AddRange(InventoryService.Take(state.Inventory, item, need, satchelOnly)!);
        }

        // The kitchen has its own rule (B24). Elsewhere: Standard, unless every single ingredient was Exceptional.
        var quality = recipe.Place == KitchenService.Place
            ? KitchenService.DishQuality(taken, KitchenService.Level(state, content), content.Kitchen)
            : taken.Count > 0 && taken.All(s => s.Quality == Quality.Exceptional) ? Quality.Exceptional : Quality.Standard;

        int nights = Nights(state, content, recipe);
        if (nights == 0) return ActionResult.DoneWithNote(Finish(state, content, recipe, quality));

        state.Jobs.Add(new Job { Recipe = recipe.Id, NightsLeft = nights, Quality = quality });
        return ActionResult.DoneWithNote($"{recipe.Name}: ready {(nights == 1 ? "tomorrow" : $"in {nights} days")}.");
    }

    /// <summary>Hands over the product of a finished recipe and says what happened.</summary>
    private static string Finish(GameState state, GameContent content, RecipeDef recipe, Quality quality)
    {
        switch (recipe.Effect)
        {
            case "crates":
                state.HarvestCrates++;
                state.Inventory.Storage.Capacity = InventoryService.StorageCapacity(state.Level(Buildings.Shed), state.StorageSheds, state.HarvestCrates, content);
                return "Harvest crates built: +20 storage.";
            case "compostbay":
                state.Flags[BayFlag] = 1;
                return "The compost bay is up by the tool shed.";
        }

        if (recipe.Effect?.StartsWith("sprinkler:", StringComparison.Ordinal) == true)
        {
            Farming.SprinklerService.AddSpare(state, recipe.Effect["sprinkler:".Length..]);
            return $"{recipe.Name} is ready. Place it on empty soil.";
        }

        if (ToolEffect(recipe) is { } tool)
        {
            switch (tool.Tool)
            {
                case "can": state.Tools.CanLevel = tool.Level; break;
                case "hoe": state.Tools.HoeLevel = tool.Level; break;
                case "basket": state.Tools.BasketLevel = tool.Level; break;
                case "rod": state.Tools.RodLevel = tool.Level; break;
                default:
                    state.Tools.SatchelLevel = tool.Level;
                    state.Inventory.Satchel.Capacity = InventoryService.SatchelCapacity(tool.Level, content);
                    break;
            }
            return $"{recipe.Name} is ready.";
        }

        var item = content.Item(recipe.Item!);
        if (recipe.Place == KitchenService.Place)
        {
            InventoryService.Add(state.Inventory, item.Id, quality, recipe.Quantity); // the satchel first
            KitchenService.RecordCooked(state, item.Id, recipe.Quantity, quality);
        }
        else if (!InventoryService.AddToStorageFirst(state.Inventory, item.Id, quality, recipe.Quantity).Result.Ok)
            InventoryService.Add(state.Inventory, item.Id, quality, recipe.Quantity);
        return $"Made {recipe.Quantity} {item.Name.ToLowerInvariant()}.";
    }

    /// <summary>The night counts every job down and finishes the ones that reach 0, in the order they were started.</summary>
    public static IReadOnlyList<JobDone> Night(GameState state, GameContent content)
    {
        var done = new List<JobDone>();
        foreach (var job in state.Jobs.ToList())
        {
            job.NightsLeft--;
            if (job.NightsLeft > 0) continue;
            state.Jobs.Remove(job);
            var recipe = content.Recipe(job.Recipe);
            done.Add(new JobDone(recipe.Id, Finish(state, content, recipe, job.Quality)));
        }
        return done;
    }

    /// <summary>The compost bay takes crop scraps in fives: each batch is a job.</summary>
    public static ActionResult FeedBay(GameState state, GameContent content)
    {
        var compost = content.Recipe("compost");
        if (state.Flags.GetValueOrDefault(BayFlag) == 0) return ActionResult.Refused("Build a compost bay at the workshop first.");

        int batches = state.Inventory.CountEverywhere("crop_scrap") / 5;
        if (batches == 0) return ActionResult.Refused("The bay needs 5 crop scraps for a batch. Harvests and dug-up crops leave scraps.");

        batches = Math.Min(batches, Capacity(state, "bay") - JobsAt(state, content, "bay"));
        if (batches <= 0) return ActionResult.Refused("The bay is full. It will take more once some compost is ready.");

        for (int i = 0; i < batches; i++)
        {
            InventoryService.Take(state.Inventory, "crop_scrap", 5);
            state.Jobs.Add(new Job { Recipe = compost.Id, NightsLeft = compost.Nights });
        }
        return ActionResult.DoneWithNote(batches == 1 ? "1 batch is rotting down: compost in 2 nights." : $"{batches} batches are rotting down: compost in 2 nights.");
    }
}
