using Simblossom.Contracts;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>The cottage kitchen's screen (Appendix B24).</summary>
public sealed partial class GameSession
{
    public const string HiddenDish = "? ? ?";

    /// <summary>True once the cottage card offers Cook.</summary>
    /// <summary>Open once the Prologue starts, and always for Grandpa's lesson on the practice farm.</summary>
    public bool KitchenOpen => IsPractice || KitchenService.IsOpen(State, Content);

    /// <summary>Every dish: the ones that can be cooked first, then those missing something, then the unknown ones.</summary>
    public CookbookSnapshot BuildCookbook()
    {
        var rows = KitchenService.Dishes(Content).Select(recipe =>
        {
            var item = Content.Item(recipe.Item!);
            int times = KitchenService.TimesCooked(State, item.Id);
            return times == 0
                ? new CookbookRow(item.Id, HiddenDish, false, "Not cooked yet")
                : new CookbookRow(item.Id, item.Name, true, $"Cooked {times} · {KitchenService.BestQuality(State, item.Id)}");
        }).ToList();
        return new CookbookSnapshot(rows.Count(r => r.Cooked), rows.Count, Content.Kitchen.CookbookReward, rows);
    }

    public KitchenSnapshot BuildKitchen()
    {
        int level = KitchenService.Level(State, Content);
        var rows = Content.Recipes.Values.Where(r => r.Place == KitchenService.Place)
            .Select(Dish)
            .OrderBy(d => d.State) // a stable sort: the table's order within each group
            .ToList();
        return new KitchenSnapshot(level, Content.Building(Buildings.Kitchen).Level(level).Name, State.Wallet.Coins,
            KitchenService.Batches(State, Content), rows);
    }

    private DishRow Dish(RecipeDef recipe)
    {
        var item = Content.Item(recipe.Item!);
        int have = State.Inventory.CountEverywhere(item.Id);
        if (!KitchenService.IsLearned(State, Content, recipe))
            return new DishRow(recipe.Id, item.Id, HiddenDish, DishState.Locked, "Not learned yet", LearnHint(recipe), item.Wholesale, item.Market, have, []);

        var options = recipe.NeedSets().Select(set => Option(recipe, set.Choice, set.Needs)).ToList();
        int best = options.Max(o => o.CanCook);
        var closest = options.OrderBy(o => o.Needs.Sum(n => Math.Max(0, n.Need - n.Have))).First();
        string status = best > 0 ? $"Can cook {best}"
            : recipe.MinLevel > KitchenService.Level(State, Content) ? closest.Blocker ?? ""
            : closest.Needs.Any(n => n.Have < n.Need)
                ? "Missing " + string.Join(", ", closest.Needs.Where(n => n.Have < n.Need).Select(n => $"{n.Need - n.Have} {n.Name.ToLowerInvariant()}"))
                : closest.Blocker ?? "";
        return new DishRow(recipe.Id, item.Id, recipe.Name, best > 0 ? DishState.Ready : DishState.Missing, status, "", item.Wholesale, item.Market, have, options);
    }

    private DishOption Option(RecipeDef recipe, string? choice, IReadOnlyDictionary<string, int> needs)
    {
        var rows = needs.Select(n => new MaterialNeed(n.Key, n.Key == FishInventory.AnyFish ? "Fish (Common to Rare)" : Content.Item(n.Key).Name,
            n.Value, CraftingService.Available(State, Content, recipe, n.Key))).ToList();
        string? blocker = CraftingService.Blocker(State, Content, recipe, Chapter, choice);
        int times = blocker is null ? rows.Min(n => n.Have / n.Need) : 0;
        string name = recipe.Choices?.FirstOrDefault(c => c.Id == choice)?.Name ?? "";
        return new DishOption(choice, name, rows, times, blocker);
    }

    private string LearnHint(RecipeDef recipe) => recipe.Learn switch
    {
        "level" => $"Comes with the {Content.Building(Buildings.Kitchen).Level(recipe.MinLevel).Name}.",
        "inn" => "Look out for it on the Inn board.",
        "chef3" => "The Chef might teach you this.",
        "mushrooms" => "Gather some wild mushrooms to learn this.",
        _ => "A neighbour might teach you this.",
    };
}
