namespace Simblossom.Contracts;

// The cottage kitchen (0.2.0, Appendix B24 and D "Kitchen").

/// <summary>Where a dish stands on the Recipes list, in the order the list shows them.</summary>
public enum DishState
{
    Ready,
    Missing,
    Locked,
}

/// <summary>One way to cook a dish (Pickles has two).</summary>
/// <param name="CanCook">How many could be cooked now with this way.</param>
public sealed record DishOption(string? Choice, string Name, IReadOnlyList<MaterialNeed> Needs, int CanCook, string? Blocker);

/// <summary>One dish. A dish not learned yet keeps its name hidden and shows <see cref="Hint"/> instead.</summary>
public sealed record DishRow(
    string Id,
    string ItemId,
    string Name,
    DishState State,
    string Status,
    string Hint,
    int Wholesale,
    int Market,
    int Have,
    IReadOnlyList<DishOption> Options);

/// <param name="Batches">The batch buttons; 0 means all.</param>
public sealed record KitchenSnapshot(
    int Level,
    string LevelName,
    int Coins,
    IReadOnlyList<int> Batches,
    IReadOnlyList<DishRow> Dishes);

/// <summary>One pinned request (Appendix B25).</summary>
/// <param name="DishId">The recipe asked for, or null for any Exceptional dish.</param>
/// <param name="ItemId">The dish to picture; null when none fits yet.</param>
/// <param name="State">What is missing, or that it is ready.</param>
public sealed record RequestRow(
    string Id,
    string Who,
    string Portrait,
    string Line,
    string? DishId,
    string? ItemId,
    string Ask,
    string Reward,
    string State,
    bool CanSend);

public sealed record RequestsSnapshot(IReadOnlyList<RequestRow> Waiting);

/// <summary>"Send it over": instant, with no cart trip.</summary>
public sealed record SendRequest(string Id) : ICommand;

/// <summary>One dish in the Cookbook. Until it has been cooked the name is hidden and the picture is a silhouette.</summary>
public sealed record CookbookRow(string ItemId, string Name, bool Cooked, string Meta);

public sealed record CookbookSnapshot(int Cooked, int Total, int Reward, IReadOnlyList<CookbookRow> Rows);

/// <summary>A dish came off the stove.</summary>
public sealed record Cooked(string RecipeId, int Count) : IGameEvent;

/// <summary>A neighbour's request was sent over.</summary>
public sealed record RequestDelivered(string RequestId) : IGameEvent;

/// <summary>An Inn order earned stars.</summary>
public sealed record StarsGained(int Stars) : IGameEvent;

/// <summary>The sprinklers watered overnight.</summary>
public sealed record SprinklersRan(int Plots) : IGameEvent;
