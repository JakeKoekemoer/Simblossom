using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Market;

/// <summary>
/// P22.3 (owner): the crowd only asks for a kind of goods the player could put on the stall at this point in the
/// story. A category counts when the player holds something of it, can grow it (seeds held, a crop planted, or seeds
/// the store sells today), can buy it (the store, or other sources such as the supplier board), can gather it
/// (beehives, apple trees, a rod for fish) or can make it with a recipe they have unlocked whose ingredients they can
/// get the same ways. Vegetables are always there: every farm can grow them from the first day.
/// </summary>
public static class MarketAvailability
{
    public static IReadOnlySet<MarketCategory> Categories(GameState state, GameContent content, int chapter, IReadOnlyCollection<string> otherSources)
    {
        var reachable = new HashSet<string>(StringComparer.Ordinal);
        bool fish = state.Tools.RodLevel >= 1 || state.Inventory.Fish.Count > 0;

        foreach (var stack in state.Inventory.Satchel.Stacks) reachable.Add(stack.ItemId);
        foreach (var stack in state.Inventory.Storage.Stacks) reachable.Add(stack.ItemId);
        foreach (var stack in state.Inventory.Crops.Stacks) reachable.Add(stack.ItemId);
        foreach (var stack in state.StallStacks) reachable.Add(stack.ItemId);
        foreach (var (crop, count) in state.Inventory.Seeds)
            if (count > 0) reachable.Add(crop);
        foreach (var (_, plot) in state.AllPlots())
            if (plot.Crop is not null) reachable.Add(plot.Crop.CropId);

        int storeLevel = state.Level(Buildings.Store);
        foreach (var crop in StoreCatalog.Seeds(state.Date.Season, storeLevel, content)) reachable.Add(crop.Id);
        foreach (var item in StoreCatalog.Goods(storeLevel, content)) reachable.Add(item.Id);
        foreach (string id in otherSources) reachable.Add(id);

        if (state.Flags.GetValueOrDefault(AnimalService.Hives) > 0) reachable.Add("honey");
        if (state.Flags.GetValueOrDefault(AnimalService.Orchards) > 0 || state.Flags.GetValueOrDefault(AnimalService.AppleTray) > 0
            || state.Flags.GetValueOrDefault(AnimalService.HouseAppleTray) > 0) reachable.Add("apple");

        // Recipes the player has unlocked, whose ingredients can all be had, until nothing new turns up.
        var recipes = content.Recipes.Values
            .Where(r => r.Item is not null && Unlocked(state, content, r, chapter))
            .OrderBy(r => r.Id, StringComparer.Ordinal)
            .ToList();
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var recipe in recipes)
            {
                if (reachable.Contains(recipe.Item!)) continue;
                if (recipe.NeedSets().Any(set => set.Needs.Keys.All(need => need == FishInventory.AnyFish ? fish : reachable.Contains(need))))
                    grew |= reachable.Add(recipe.Item!);
            }
        }

        var categories = new HashSet<MarketCategory> { MarketCategory.Vegetables };
        if (fish) categories.Add(MarketCategory.Fish);
        foreach (string id in reachable)
        {
            var category = CategoryOf(id, content);
            if (category != MarketCategory.None) categories.Add(category);
        }
        return categories;
    }

    private static bool Unlocked(GameState state, GameContent content, RecipeDef recipe, int chapter)
    {
        if (recipe.Place == Kitchen.KitchenService.Place && !(Kitchen.KitchenService.IsOpen(state, content) && Kitchen.KitchenService.IsLearned(state, content, recipe))) return false;
        if (recipe.Place == "bay" && state.Flags.GetValueOrDefault(CraftingService.BayFlag) == 0) return false;
        return CraftingService.PlaceLevel(state, content, recipe.Place) >= recipe.MinLevel && chapter >= recipe.MinChapter;
    }

    private static MarketCategory CategoryOf(string id, GameContent content)
    {
        if (content.Items.TryGetValue(id, out var item)) return item.Category;
        return content.Crops.TryGetValue(id, out var crop) ? crop.Category : MarketCategory.None;
    }
}
