using System.Globalization;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Village;

/// <summary>What a board request insists on, besides the dish.</summary>
public enum InnCondition
{
    None,
    Fresh,
    Exceptional,
    Foraged,
    Oven,
    Smokehouse,
}

/// <summary>What the occasional extra with a board request is.</summary>
public enum InnBonus
{
    Seeds,
    Recipe,
    Decoration,
}

public readonly record struct InnLine(string Dish, int Quantity);

/// <summary>One card on the board; the Tasting menu has one of each of several dishes.</summary>
public sealed record InnRequest(string Id, IReadOnlyList<InnLine> Lines, InnCondition Condition, bool Tasting = false);

/// <summary>What sending a card gave.</summary>
public readonly record struct InnSent(int Coins, int Stars, InnBonus? Bonus, string? BonusWords);

/// <summary>
/// The Inn board (Appendix B26): two to four requests that earn coins, stars and the Chef's friendship, and from the
/// Valley restaurant a Tasting menu. Unfinished cards stay; Monday fills the empty places.
/// </summary>
public static class InnBoardService
{
    public const string ListNote = "inn.board";
    private const string NextIdFlag = "inn.nextid";

    /// <summary>Wild things: a dish using one of these can be asked for as Foraged.</summary>
    private static readonly string[] Foraged = ["mushrooms", "honey", "apple"];

    // ---- storage ----

    private static string Encode(InnRequest r) => string.Join('\t', r.Id, r.Tasting ? "T" : "R", r.Condition.ToString(),
        string.Join(';', r.Lines.Select(l => $"{l.Dish}:{l.Quantity.ToString(CultureInfo.InvariantCulture)}")));

    private static InnRequest? Decode(string text)
    {
        var f = text.Split('\t');
        if (f.Length < 4 || !Enum.TryParse(f[2], out InnCondition condition)) return null;
        var lines = new List<InnLine>();
        foreach (string part in f[3].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length == 2 && int.TryParse(bits[1], out int quantity)) lines.Add(new InnLine(bits[0], quantity));
        }
        return lines.Count == 0 ? null : new InnRequest(f[0], lines, condition, f[1] == "T");
    }

    public static IReadOnlyList<InnRequest> Waiting(GameState s) =>
        (s.Notes.TryGetValue(ListNote, out string? text) ? text.Split('\n', StringSplitOptions.RemoveEmptyEntries) : [])
            .Select(Decode).OfType<InnRequest>().ToList();

    public static void Save(GameState s, IReadOnlyList<InnRequest> requests)
    {
        if (requests.Count == 0) s.Notes.Remove(ListNote);
        else s.Notes[ListNote] = string.Join('\n', requests.Select(Encode));
    }

    // ---- new cards ----

    /// <summary>The conditions a dish can carry. Fish has no quality, so a fish dish cannot be asked for fine.</summary>
    public static IReadOnlyList<InnCondition> Fitting(RecipeDef recipe)
    {
        var list = new List<InnCondition>();
        var ingredients = recipe.IngredientIds().ToList();
        if (!ingredients.Contains(FishInventory.AnyFish)) list.AddRange([InnCondition.Fresh, InnCondition.Exceptional]);
        if (ingredients.Any(i => Foraged.Contains(i))) list.Add(InnCondition.Foraged);
        if (recipe.MinLevel == 3) list.Add(InnCondition.Oven);
        if (recipe.MinLevel == 4) list.Add(InnCondition.Smokehouse);
        return list;
    }

    private static int Places(GameState s, GameContent content)
    {
        var places = content.Inn.Board.Places;
        int level = s.Level(Buildings.Inn);
        return level < 2 || places.Count == 0 ? 0 : places[Math.Min(level - 2, places.Count - 1)];
    }

    /// <summary>Dishes this kitchen can cook now or at its next level.</summary>
    private static List<RecipeDef> Askable(GameState s, GameContent content)
    {
        int level = KitchenService.Level(s, content) + 1;
        return content.Recipes.Values.Where(r => r.Place == KitchenService.Place && r.MinLevel <= level)
            .OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
    }

    private static string NextId(GameState s)
    {
        int id = s.Flags.GetValueOrDefault(NextIdFlag, 1);
        s.Flags[NextIdFlag] = id + 1;
        return $"i{id}";
    }

    /// <summary>Fills the empty places (on reopening, and every Monday). A dish asked for is learned there and then.</summary>
    public static IReadOnlyList<InnRequest> Fill(GameState s, GameContent content, Pcg32 rng)
    {
        var rules = content.Inn.Board;
        var waiting = Waiting(s).ToList();
        var dishes = Askable(s, content);
        var arrived = new List<InnRequest>();
        if (dishes.Count == 0) return arrived;

        for (int open = Places(s, content) - waiting.Count(r => !r.Tasting); open > 0; open--)
        {
            // A dish not already on the board, while there is one.
            var free = dishes.Where(d => waiting.All(r => r.Lines.All(l => l.Dish != d.Id))).ToList();
            var from = free.Count > 0 ? free : dishes;
            var dish = from[rng.NextInt(from.Count)];
            int quantity = rules.MinQuantity + rng.NextInt(rules.MaxQuantity - rules.MinQuantity + 1);
            var condition = InnCondition.None;
            var fitting = Fitting(dish);
            if (rng.ChancePerMille(rules.ConditionPerMille) && fitting.Count > 0) condition = fitting[rng.NextInt(fitting.Count)];

            var request = new InnRequest(NextId(s), [new InnLine(dish.Id, quantity)], condition);
            waiting.Add(request);
            arrived.Add(request);
        }

        if (s.Level(Buildings.Inn) >= rules.TastingLevel && waiting.All(r => !r.Tasting) && dishes.Count >= rules.TastingDishes)
        {
            var left = dishes.ToList();
            var lines = new List<InnLine>();
            while (lines.Count < rules.TastingDishes)
            {
                int pick = rng.NextInt(left.Count);
                lines.Add(new InnLine(left[pick].Id, 1));
                left.RemoveAt(pick);
            }
            var tasting = new InnRequest(NextId(s), lines, InnCondition.None, Tasting: true);
            waiting.Add(tasting);
            arrived.Add(tasting);
        }

        foreach (var line in arrived.SelectMany(r => r.Lines))
            if (!KitchenService.IsLearned(s, content, content.Recipe(line.Dish))) KitchenService.Learn(s, line.Dish);
        Save(s, waiting);
        return arrived;
    }

    // ---- sending ----

    private static IReadOnlyList<Quality> Allowed(InnCondition condition) => condition switch
    {
        InnCondition.Fresh => [Quality.Fresh, Quality.Exceptional],
        InnCondition.Exceptional => [Quality.Exceptional],
        _ => [Quality.Standard, Quality.Fresh, Quality.Exceptional],
    };

    /// <summary>How many of a card's dish are held at a quality it accepts.</summary>
    public static int Have(GameState s, GameContent content, string dish, InnCondition condition)
    {
        string item = content.Recipe(dish).Item!;
        return Allowed(condition).Sum(q => s.Inventory.Satchel.Count(item, q) + s.Inventory.Storage.Count(item, q));
    }

    public static int Reward(GameState s, GameContent content, InnRequest request)
    {
        var rules = content.Inn.Board;
        long sum = request.Lines.Sum(l => (long)content.Item(content.Recipe(l.Dish).Item!).Wholesale * l.Quantity);
        long extra = s.Level(Buildings.Inn) >= rules.BonusPayLevel ? rules.BonusPayPercent : 100;
        return PricingService.RoundDivide(sum * rules.RewardPercent * extra, 100 * 100);
    }

    public static int StarsFor(GameContent content, InnRequest request) =>
        request.Tasting ? content.Inn.Board.TastingStars
        : request.Condition == InnCondition.Exceptional ? content.Inn.Board.ExceptionalStars
        : content.Inn.Board.Stars;

    public static ActionResult Send(GameState s, GameContent content, string id, Pcg32 rng, out InnSent sent)
    {
        sent = default;
        var waiting = Waiting(s).ToList();
        var request = waiting.FirstOrDefault(r => r.Id == id);
        if (request is null) return ActionResult.Refused("That request isn't on the board any more.");

        var missing = new List<string>();
        foreach (var line in request.Lines)
        {
            int have = Have(s, content, line.Dish, request.Condition);
            if (have < line.Quantity) missing.Add($"{line.Quantity - have} more {content.Item(content.Recipe(line.Dish).Item!).Name.ToLowerInvariant()}");
        }
        if (missing.Count > 0)
        {
            string fine = request.Condition switch { InnCondition.Fresh => ", Fresh or better", InnCondition.Exceptional => ", Exceptional", _ => "" };
            return ActionResult.Refused($"You need {string.Join(" and ", missing)}{fine}.");
        }

        int coins = Reward(s, content, request);
        foreach (var line in request.Lines) Take(s, content.Recipe(line.Dish).Item!, line.Quantity, Allowed(request.Condition));

        s.Wallet.Earn(coins, Records.CoinFlow.Inn);
        int stars = StarsFor(content, request);
        s.Flags[InnService.StarsFlag] = InnService.Stars(s) + stars;
        var chef = s.Resident(InnService.ChefId);
        chef.Met = true;
        FriendshipService.Add(chef, content.Inn.Board.Friendship, content);

        waiting.Remove(request);
        Save(s, waiting);

        var (bonus, words) = RollBonus(s, content, rng);
        sent = new InnSent(coins, stars, bonus, words);
        return ActionResult.Done;
    }

    /// <summary>Takes the plainest accepted ones first, satchel before shed.</summary>
    private static void Take(GameState s, string item, int quantity, IReadOnlyList<Quality> allowed)
    {
        foreach (var quality in allowed)
        {
            foreach (var store in new[] { s.Inventory.Satchel, s.Inventory.Storage })
            {
                int n = Math.Min(quantity, store.Count(item, quality));
                if (n > 0 && store.Remove(item, quality, n)) quantity -= n;
            }
        }
    }

    private static (InnBonus?, string?) RollBonus(GameState s, GameContent content, Pcg32 rng)
    {
        var rules = content.Inn.Board;
        if (!rng.ChancePerMille(rules.BonusPerMille)) return (null, null);

        var unlearned = content.Recipes.Values.Where(r => r.Place == KitchenService.Place && !KitchenService.IsLearned(s, content, r))
            .OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
        // With every recipe learned, the recipe's share goes to decorations.
        int recipe = unlearned.Count > 0 ? rules.RecipeWeight : 0;
        int decoration = rules.DecorationWeight + (rules.RecipeWeight - recipe);
        int roll = rng.NextInt(rules.SeedWeight + recipe + decoration);

        if (roll >= rules.SeedWeight && roll < rules.SeedWeight + recipe)
        {
            var dish = unlearned[rng.NextInt(unlearned.Count)];
            KitchenService.Learn(s, dish.Id);
            return (InnBonus.Recipe, $"a recipe card: {dish.Name.ToLowerInvariant()}");
        }

        if (roll >= rules.SeedWeight + recipe && rules.Decorations.Count > 0)
        {
            var fresh = rules.Decorations.Where(d => !s.PlacedDecor.Values.Contains(d) && s.Inventory.CountEverywhere(d) == 0).ToList();
            var from = fresh.Count > 0 ? fresh : rules.Decorations.ToList();
            string decor = from[rng.NextInt(from.Count)];
            if (InventoryService.AddToStorageFirst(s.Inventory, decor, Quality.Standard, 1).Result.Ok)
                return (InnBonus.Decoration, $"a {content.Item(decor).Name.ToLowerInvariant()}");
        }

        // Seeds take no room, so they are also what comes when a decoration has nowhere to go.
        string crop = rules.Seeds[rng.NextInt(rules.Seeds.Count)];
        InventoryService.AddSeeds(s.Inventory, crop, rules.SeedCount);
        return (InnBonus.Seeds, $"{rules.SeedCount} {content.Crop(crop).Name.ToLowerInvariant()} seeds");
    }
}
