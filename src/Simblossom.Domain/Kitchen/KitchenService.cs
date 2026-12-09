using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Kitchen;

/// <summary>The kitchen's numbers (content/kitchen.json, Appendix B24).</summary>
/// <param name="OpensAfter">The Prologue step that puts the Cook button on the cottage.</param>
/// <param name="PantryFarmhouseLevel">The Farmhouse level that gives the Pantry (kitchen level 2) for free.</param>
/// <param name="PantryLevel">From this kitchen level the shed can be cooked from and dishes cooked in batches.</param>
/// <param name="Batches">The batch buttons from the Pantry on; 0 means all.</param>
/// <param name="FineRangeLevel">From this level, ingredients that are all Fresh or better make an Exceptional dish.</param>
public sealed record KitchenRules(string OpensAfter, int PantryFarmhouseLevel, int PantryLevel, IReadOnlyList<int> Batches, int FineRangeLevel, int CookbookReward)
{
    public static KitchenRules Default { get; } = new("p1", 4, 2, [1, 5, 0], 5, 1000);
}

/// <summary>The cottage kitchen (Appendix B24): its level, what has been learned, and what cooking gives.</summary>
public static class KitchenService
{
    public const string Place = "kitchen";
    public const string LearnedPrefix = "dish.";
    private const string CookedPrefix = "cooked.", BestPrefix = "best.", CookbookFlag = "cookbook.reward";

    /// <summary>The level bought, or the Pantry that comes with the Farmhouse, whichever is higher.</summary>
    public static int Level(GameState state, GameContent content)
    {
        var rules = content.Kitchen;
        int given = state.Level(Buildings.Farmhouse) >= rules.PantryFarmhouseLevel ? rules.PantryLevel : 1;
        return Math.Max(state.Level(Buildings.Kitchen), given);
    }

    /// <summary>The Cook button: from the first Prologue step on.</summary>
    public static bool IsOpen(GameState state, GameContent content) =>
        state.Flags.GetValueOrDefault(StoryService.ChapterFlag) >= 1
        || StoryService.IsDone(state, content.Kitchen.OpensAfter)
        || state.Level(Buildings.Farmhouse) >= content.Kitchen.PantryFarmhouseLevel;

    public static bool UsesShed(GameState state, GameContent content) => Level(state, content) >= content.Kitchen.PantryLevel;

    /// <summary>The batch sizes offered; 0 means all.</summary>
    public static IReadOnlyList<int> Batches(GameState state, GameContent content) =>
        UsesShed(state, content) ? content.Kitchen.Batches : [1];

    /// <summary>"start" dishes are known from the beginning, "level" dishes with a good enough kitchen, the rest once taught.</summary>
    public static bool IsLearned(GameState state, GameContent content, RecipeDef recipe) =>
        state.Flags.GetValueOrDefault(LearnedPrefix + recipe.Id) != 0
        || recipe.Learn switch
        {
            null or "start" => true,
            "level" => Level(state, content) >= recipe.MinLevel,
            _ => false,
        };

    /// <summary>Teaches a dish. False when it was already taught.</summary>
    public static bool Learn(GameState state, string recipeId)
    {
        if (state.Flags.GetValueOrDefault(LearnedPrefix + recipeId) != 0) return false;
        state.Flags[LearnedPrefix + recipeId] = 1;
        return true;
    }

    public static int TimesCooked(GameState state, string itemId) => state.Flags.GetValueOrDefault(CookedPrefix + itemId);

    public static void RecordCooked(GameState state, string itemId, int quantity, Quality quality)
    {
        state.Flags[CookedPrefix + itemId] = TimesCooked(state, itemId) + quantity;
        state.Flags[BestPrefix + itemId] = Math.Max((int)BestQuality(state, itemId), (int)quality);
        Stats.Bump(state, Stats.Cooked, quantity);
    }

    public static Quality BestQuality(GameState state, string itemId) => (Quality)state.Flags.GetValueOrDefault(BestPrefix + itemId);

    /// <summary>Every dish there is, in the Cookbook's order.</summary>
    public static IEnumerable<RecipeDef> Dishes(GameContent content) => content.Recipes.Values.Where(r => r.Place == Place);

    public static bool CookbookClaimed(GameState state) => state.Flags.GetValueOrDefault(CookbookFlag) != 0;

    /// <summary>Pays the Cookbook's reward the first time every dish has been cooked.</summary>
    public static bool ClaimCookbook(GameState state, GameContent content)
    {
        if (state.Flags.GetValueOrDefault(CookbookFlag) != 0 || Dishes(content).Any(r => TimesCooked(state, r.Item!) == 0)) return false;
        state.Flags[CookbookFlag] = 1;
        state.Wallet.Earn(content.Kitchen.CookbookReward, Records.CoinFlow.Kitchen);
        return true;
    }

    /// <summary>
    /// All Exceptional makes Exceptional; all Fresh or better makes Fresh (Exceptional on the Chef's range); otherwise
    /// Standard. Ingredients without a quality (fish) leave the dish Standard.
    /// </summary>
    public static Quality DishQuality(IReadOnlyList<ItemStack> taken, int level, KitchenRules rules)
    {
        if (taken.Count == 0 || taken.Any(s => s.Quality == Quality.Standard)) return Quality.Standard;
        if (level >= rules.FineRangeLevel || taken.All(s => s.Quality == Quality.Exceptional)) return Quality.Exceptional;
        return Quality.Fresh;
    }
}
