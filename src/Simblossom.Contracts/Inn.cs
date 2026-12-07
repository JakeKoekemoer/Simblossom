namespace Simblossom.Contracts;

// The Inn board (0.2.0, Appendix B26).

/// <summary>One dish a card asks for, with how many of an acceptable quality are held.</summary>
public sealed record InnDish(string DishId, string ItemId, string Name, int Quantity, int Have);

/// <summary>One card. <see cref="CookDishId"/> is the dish "Cook it" opens the Kitchen on.</summary>
public sealed record InnCard(
    string Id,
    string Title,
    bool Tasting,
    string? Condition,
    IReadOnlyList<InnDish> Dishes,
    string Reward,
    string State,
    bool CanSend,
    string CookDishId);

public sealed record InnBoardSnapshot(bool Open, int Level, string LevelName, int Stars, IReadOnlyList<InnCard> Cards);

public sealed record SendInnRequest(string Id) : ICommand;
