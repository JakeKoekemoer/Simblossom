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
