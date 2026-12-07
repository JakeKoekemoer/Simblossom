using Simblossom.Domain.Content;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Village;

/// <summary>The Inn board's numbers.</summary>
/// <param name="Places">Cards at inn level 2, 3, 4 and 5.</param>
public sealed record InnBoardRules(
    IReadOnlyList<int> Places,
    int RewardPercent,
    int BonusPayLevel,
    int BonusPayPercent,
    int Friendship,
    int Stars,
    int ExceptionalStars,
    int MinQuantity,
    int MaxQuantity,
    int ConditionPerMille,
    int TastingLevel,
    int TastingDishes,
    int TastingStars,
    int BonusPerMille,
    int SeedWeight,
    int RecipeWeight,
    int DecorationWeight,
    int SeedCount,
    IReadOnlyList<string> Seeds,
    IReadOnlyList<string> Decorations)
{
    public static InnBoardRules Empty { get; } = new([], 200, 4, 125, 40, 1, 2, 1, 4, 333, 5, 3, 3, 150, 60, 25, 15, 3, [], []);
}

/// <summary>The Old Inn's numbers (content/inn.json, Appendix B26).</summary>
/// <param name="CafeBonusLevel">From this inn level the café draws more market visitors.</param>
/// <param name="HeartsLevel">Reaching this level warms every neighbour by <paramref name="HeartsGift"/> hearts.</param>
public sealed record InnRules(int CafeBonusLevel, int CafeVisitorBonus, int HeartsLevel, int HeartsGift, InnBoardRules Board)
{
    public static InnRules Default { get; } = new(3, 6, 5, 1, InnBoardRules.Empty);
}

/// <summary>The Old Inn (Appendix B26): its stars and what its levels give.</summary>
public static class InnService
{
    public const string StarsFlag = "inn.stars";
    public const string ChefId = "chef";
    private const string HeartsFlag = "inn.hearts";

    /// <summary>A running total that never goes down.</summary>
    public static int Stars(GameState s) => s.Flags.GetValueOrDefault(StarsFlag);

    public static bool IsOpen(GameState s) => s.Level(Buildings.Inn) >= 2;

    /// <summary>The café's market visitors with the dining room open, or null for the usual number.</summary>
    public static int? CafeVisitorBonus(GameState s, GameContent content) =>
        s.Level(Buildings.Inn) >= content.Inn.CafeBonusLevel ? content.Inn.CafeVisitorBonus : null;

    /// <summary>The Valley restaurant's one-time heart with everyone.</summary>
    public static void ApplyLevel(GameState s, GameContent content)
    {
        if (s.Level(Buildings.Inn) < content.Inn.HeartsLevel || s.Flags.GetValueOrDefault(HeartsFlag) != 0) return;
        s.Flags[HeartsFlag] = 1;
        foreach (string id in content.Residents.Keys.Order(StringComparer.Ordinal))
            FriendshipService.Add(s.Resident(id), content.Friendship.PointsPerHeart * content.Inn.HeartsGift, content);
    }
}
