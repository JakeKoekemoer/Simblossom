using System.Globalization;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Kitchen;

/// <summary>One request of the starter chain (content/kitchen-requests.json).</summary>
/// <param name="Dish">The kitchen recipe asked for; null means any Exceptional dish.</param>
/// <param name="OpenLine">What the café owner says instead once the café has reopened.</param>
/// <param name="Flag">A story flag set when it is sent.</param>
/// <param name="Gift">What the reward line calls that flag's thing.</param>
public sealed record ChainRequestDef(string Id, string From, int Quantity, string Line, string? Dish = null, string? OpenLine = null, string? Flag = null, string? Gift = null);

/// <summary>The weekly requests that follow the chain.</summary>
/// <param name="Lines">What each neighbour might say; <paramref name="OtherLine"/> for one without lines.</param>
public sealed record WeeklyRequestRules(
    int Count,
    int CountWithInn,
    int InnLevel,
    int Cap,
    int MinQuantity,
    int MaxQuantity,
    int LikedWeight,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Lines,
    string OtherLine);

/// <summary>The numbers of kitchen requests (Appendix B25).</summary>
public sealed record RequestRules(int RewardPercent, int Friendship, IReadOnlyList<ChainRequestDef> Chain, WeeklyRequestRules? Weekly = null)
{
    public static RequestRules Empty { get; } = new(160, 40, []);
}

/// <summary>A request pinned on the board.</summary>
public sealed record RequestInstance(string Id, string From, string? Dish, int Quantity, string Line);

/// <summary>What sending a request gave.</summary>
public readonly record struct RequestSent(string From, int Coins, IReadOnlyList<string> Learned, string? Gift);

/// <summary>
/// Requests from the village (Appendix B25): optional, never expiring, never gating a chapter. The starter chain comes
/// one at a time. Everything is kept in the farm's notes and flags.
/// </summary>
public static class KitchenRequestService
{
    public const string ListNote = "requests.list";
    /// <summary>How many of the starter chain have been sent.</summary>
    public const string ChainFlag = "requests.chain";
    private const string NextIdFlag = "requests.nextid";

    private static string Encode(RequestInstance r) =>
        string.Join('\t', r.Id, r.From, r.Dish ?? "", r.Quantity.ToString(CultureInfo.InvariantCulture), r.Line);

    private static RequestInstance? Decode(string text)
    {
        var f = text.Split('\t');
        return f.Length >= 5 && int.TryParse(f[3], out int quantity)
            ? new RequestInstance(f[0], f[1], f[2].Length == 0 ? null : f[2], quantity, f[4])
            : null;
    }

    /// <summary>The requests pinned now, oldest first.</summary>
    public static IReadOnlyList<RequestInstance> Waiting(GameState s) =>
        (s.Notes.TryGetValue(ListNote, out string? text) ? text.Split('\n', StringSplitOptions.RemoveEmptyEntries) : [])
            .Select(Decode).OfType<RequestInstance>().ToList();

    private static void Save(GameState s, IReadOnlyList<RequestInstance> requests)
    {
        if (requests.Count == 0) s.Notes.Remove(ListNote);
        else s.Notes[ListNote] = string.Join('\n', requests.Select(Encode));
    }

    /// <summary>Night step 7: the next request of the chain, or Monday's weekly ones. Returns what is new on the board.</summary>
    /// <param name="morning">The day about to start.</param>
    public static IReadOnlyList<RequestInstance> Night(GameState s, GameContent content, int chapter, GameDate morning, Pcg32 rng)
    {
        if (chapter < 1) return [];

        int sent = s.Flags.GetValueOrDefault(ChainFlag);
        if (sent >= content.Requests.Chain.Count)
            return morning.Weekday == Weekday.Monday ? Weekly(s, content, rng) : [];

        var next = content.Requests.Chain[sent];
        var waiting = Waiting(s).ToList();
        if (waiting.Any(r => r.Id == next.Id) || !CanBeGrown(s, content, next.Dish, morning.Season)) return [];

        string line = next.OpenLine is not null && s.Level(Buildings.Cafe) >= 2 ? next.OpenLine : next.Line;
        var request = new RequestInstance(next.Id, next.From, next.Dish, next.Quantity, line);
        waiting.Add(request);
        Save(s, waiting);
        return [request];
    }

    /// <summary>A neighbour's weight for a dish: more when they like it, or something in it.</summary>
    public static int DishWeight(GameContent content, string resident, RecipeDef recipe)
    {
        var likes = content.Resident(resident).Likes;
        bool liked = likes.Contains(recipe.Item!) || recipe.IngredientIds().Any(likes.Contains);
        return liked ? content.Requests.Weekly?.LikedWeight ?? 1 : 1;
    }

    private static IReadOnlyList<RequestInstance> Weekly(GameState s, GameContent content, Pcg32 rng)
    {
        var rules = content.Requests.Weekly;
        if (rules is null) return [];

        var waiting = Waiting(s).ToList();
        var met = content.Residents.Keys.Where(id => s.Residents.TryGetValue(id, out var r) && r.Met).Order(StringComparer.Ordinal).ToList();
        int level = KitchenService.Level(s, content);
        var dishes = content.Recipes.Values
            .Where(r => r.Place == KitchenService.Place && r.MinLevel <= level && KitchenService.IsLearned(s, content, r))
            .OrderBy(r => r.Id, StringComparer.Ordinal)
            .ToList();
        if (met.Count == 0 || dishes.Count == 0) return [];

        int count = Math.Min(s.Level(Buildings.Inn) >= rules.InnLevel ? rules.CountWithInn : rules.Count, rules.Cap - waiting.Count);
        var arrived = new List<RequestInstance>();
        for (int i = 0; i < count; i++)
        {
            // Somebody who isn't on the board already, while there is one.
            var free = met.Where(id => waiting.All(r => r.From != id)).ToList();
            var from = free.Count > 0 ? free : met;
            string resident = from[rng.NextInt(from.Count)];

            int roll = rng.NextInt(dishes.Sum(d => DishWeight(content, resident, d)));
            var dish = dishes[0];
            foreach (var candidate in dishes)
            {
                dish = candidate;
                roll -= DishWeight(content, resident, candidate);
                if (roll < 0) break;
            }

            int quantity = rules.MinQuantity + rng.NextInt(rules.MaxQuantity - rules.MinQuantity + 1);
            string line = rules.Lines.TryGetValue(resident, out var lines) && lines.Count > 0 ? lines[rng.NextInt(lines.Count)] : rules.OtherLine;
            int id = s.Flags.GetValueOrDefault(NextIdFlag, 1);
            s.Flags[NextIdFlag] = id + 1;

            var request = new RequestInstance($"w{id}", resident, dish.Id, quantity, line);
            waiting.Add(request);
            arrived.Add(request);
        }
        Save(s, waiting);
        return arrived;
    }

    /// <summary>Every crop the dish uses has been harvested before, or its seeds are on the store's shelf (any one way, for a dish with two).</summary>
    private static bool CanBeGrown(GameState s, GameContent content, string? dish, Season season)
    {
        if (dish is null) return true;
        var sold = StoreCatalog.Seeds(season, s.Level(Buildings.Store), content).Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        return content.Recipe(dish).NeedSets().Any(set => set.Needs.Keys.All(need =>
            !content.Crops.ContainsKey(need) || sold.Contains(need) || s.Flags.GetValueOrDefault(Story.Stats.HarvestOf(need)) > 0));
    }

    /// <summary>Σ wholesale × quantity × 1.6, whole coins (B25).</summary>
    public static int Reward(GameContent content, string item, int quantity) =>
        PricingService.RoundDivide((long)content.Item(item).Wholesale * quantity * content.Requests.RewardPercent, 100);

    /// <summary>The cheapest Exceptional dish held anywhere, or null.</summary>
    public static string? ExceptionalDish(GameState s, GameContent content) =>
        s.Inventory.Satchel.Stacks.Concat(s.Inventory.Storage.Stacks)
            .Where(stack => stack.Quality == Quality.Exceptional
                            && content.Recipes.TryGetValue(stack.ItemId, out var r) && r.Place == KitchenService.Place)
            .Select(stack => stack.ItemId)
            .OrderBy(id => content.Item(id).Wholesale).ThenBy(id => id, StringComparer.Ordinal)
            .FirstOrDefault();

    /// <summary>Instant, with no cart trip: the dishes leave the satchel or shed and the reward comes back.</summary>
    public static ActionResult Send(GameState s, GameContent content, string id, out RequestSent sent)
    {
        sent = default;
        var request = Waiting(s).FirstOrDefault(r => r.Id == id);
        if (request is null) return ActionResult.Refused("That request isn't on the board any more.");

        string item;
        if (request.Dish is null)
        {
            string? best = ExceptionalDish(s, content);
            if (best is null) return ActionResult.Refused("You need an Exceptional dish for this one.");
            item = best;
            if (!s.Inventory.Satchel.Remove(item, Quality.Exceptional, request.Quantity))
                s.Inventory.Storage.Remove(item, Quality.Exceptional, request.Quantity);
        }
        else
        {
            item = content.Recipe(request.Dish).Item!;
            int have = s.Inventory.CountEverywhere(item);
            if (have < request.Quantity)
                return ActionResult.Refused($"You need {request.Quantity - have} more {content.Item(item).Name.ToLowerInvariant()} first.");
            InventoryService.Take(s.Inventory, item, request.Quantity);
        }

        int coins = Reward(content, item, request.Quantity);
        s.Wallet.Earn(coins, Records.CoinFlow.Kitchen);
        Story.Stats.Bump(s, Story.Stats.KitchenRequests);
        var resident = s.Resident(request.From);
        resident.Met = true;
        FriendshipService.Add(resident, content.Requests.Friendship, content);

        var learned = new List<string>();
        var def = content.Requests.Chain.FirstOrDefault(c => c.Id == request.Id);
        if (def is not null)
        {
            s.Flags[ChainFlag] = s.Flags.GetValueOrDefault(ChainFlag) + 1;
            foreach (var recipe in content.Recipes.Values.Where(r => r.Learn == def.Id))
                if (KitchenService.Learn(s, recipe.Id)) learned.Add(recipe.Name);
            if (def.Flag is not null) s.Flags[def.Flag] = 1;
        }

        Save(s, Waiting(s).Where(r => r.Id != id).ToList());
        sent = new RequestSent(request.From, coins, learned, def?.Gift);
        return ActionResult.Done;
    }
}
