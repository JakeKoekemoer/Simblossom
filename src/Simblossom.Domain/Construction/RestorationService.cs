using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Construction;

/// <summary>
/// A building the village gives back piece by piece (the café, B17; the Old Inn, B26): coins and materials are handed
/// over a little at a time, and when every bar is full it reopens at once.
/// </summary>
public static class RestorationService
{
    public const string CoinsItem = "coins";

    private static string Flag(string building, string item) => $"{building}.give.{item}";

    private static string Called(string building) => building == Buildings.Inn ? "Old Inn" : "café";

    public static bool IsOpen(GameState s, string building) => s.Level(building) >= 2;

    public static IReadOnlyList<CafeNeed> Needs(GameState s, GameContent content, string building)
    {
        var restoration = content.Building(building).Level(2);
        var list = new List<CafeNeed>();
        foreach (var (item, needed) in restoration.Needs.OrderBy(p => p.Key, StringComparer.Ordinal))
            list.Add(new CafeNeed(item, content.Item(item).Name, needed, s.Flags.GetValueOrDefault(Flag(building, item)), s.Inventory.CountEverywhere(item)));
        list.Add(new CafeNeed(CoinsItem, "Coins", restoration.Coins, s.Flags.GetValueOrDefault(Flag(building, CoinsItem)), s.Wallet.Coins));
        return list;
    }

    public static bool AllFull(GameState s, GameContent content, string building) => Needs(s, content, building).All(n => n.Full);

    /// <summary>Why it can't be restored yet, or null.</summary>
    public static string? Locked(GameState s, GameContent content, string building, int chapter) =>
        ConstructionService.Locked(s, content.Building(building).Level(2), chapter);

    /// <summary>Hands over as much of one thing as you hold and the building still needs.</summary>
    public static ActionResult Give(GameState s, GameContent content, string building, string item, int chapter)
    {
        if (IsOpen(s, building)) return ActionResult.Refused($"The {Called(building)} is already open.");
        if (Locked(s, content, building, chapter) is { } why) return ActionResult.Refused(Sentence(why));

        var need = Needs(s, content, building).FirstOrDefault(n => n.Item == item);
        if (need.Item is null) return ActionResult.Refused($"The {Called(building)} doesn't need that.");
        if (need.Full) return ActionResult.Refused($"The {Called(building)} has all the {need.Name.ToLowerInvariant()} it needs.");

        int give = Math.Min(need.Have, need.Needed - need.Given);
        if (give <= 0) return ActionResult.Refused(item == CoinsItem ? "You have no coins to give right now." : $"You have no {need.Name.ToLowerInvariant()} to give.");

        if (item == CoinsItem) s.Wallet.Spend(give, Records.CoinFlow.Build);
        else InventoryService.Take(s.Inventory, item, give);
        s.Flags[Flag(building, item)] = need.Given + give;

        string what = item == CoinsItem ? $"{give} coins" : $"{give} {need.Name.ToLowerInvariant()}";
        return ActionResult.DoneWithNote($"Gave {what}.");
    }

    /// <summary>When every bar is full, it reopens: the picture and the dialogue change.</summary>
    public static ActionResult Reopen(GameState s, GameContent content, string building, int chapter)
    {
        if (IsOpen(s, building)) return ActionResult.Refused($"The {Called(building)} is already open.");
        if (Locked(s, content, building, chapter) is { } why) return ActionResult.Refused(Sentence(why));

        var missing = Needs(s, content, building).Where(n => !n.Full).ToList();
        if (missing.Count > 0)
            return ActionResult.Refused("Still needed: " + string.Join(", ", missing.Select(n => $"{n.Needed - n.Given} {n.Name.ToLowerInvariant()}")) + ".");

        s.BuildingLevels[building] = 2;
        return ActionResult.DoneWithNote($"The {Called(building)} has reopened!");
    }

    /// <summary>A lock as a refusal: "Opens in Chapter 3" reads "This opens in Chapter 3."</summary>
    public static string Sentence(string why) => why.StartsWith("Opens ", StringComparison.Ordinal) ? $"This o{why[1..]}." : $"{why}.";
}
