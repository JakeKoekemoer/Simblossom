using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Construction;

/// <summary>One bar on the café restoration screen: how much is needed, how much has been given, how much you hold.</summary>
public readonly record struct CafeNeed(string Item, string Name, int Needed, int Given, int Have)
{
    public bool Full => Given >= Needed;
}

/// <summary>
/// The café restoration (Appendix B17 "Restoration", C story): the village gives the café back piece by piece. Coins
/// and materials are handed over a little at a time; when every bar is full the café reopens at once.
/// </summary>
public static class CafeService
{
    public const string CoinsItem = "coins";
    public const int MinChapter = 2;

    private static string Flag(string item) => $"cafe.give.{item}";

    public static bool IsOpen(GameState s) => s.Level(Buildings.Cafe) >= 2;

    public static IReadOnlyList<CafeNeed> Needs(GameState s, GameContent content)
    {
        var restoration = content.Building(Buildings.Cafe).Level(2);
        var list = new List<CafeNeed>();
        foreach (var (item, needed) in restoration.Needs.OrderBy(p => p.Key, StringComparer.Ordinal))
            list.Add(new CafeNeed(item, content.Item(item).Name, needed, s.Flags.GetValueOrDefault(Flag(item)), s.Inventory.CountEverywhere(item)));
        list.Add(new CafeNeed(CoinsItem, "Coins", restoration.Coins, s.Flags.GetValueOrDefault(Flag(CoinsItem)), s.Wallet.Coins));
        return list;
    }

    public static bool AllFull(GameState s, GameContent content) => Needs(s, content).All(n => n.Full);

    /// <summary>Hands over as much of one thing as you hold and the café still needs.</summary>
    public static ActionResult Give(GameState s, GameContent content, string item, int chapter)
    {
        if (IsOpen(s)) return ActionResult.Refused("The café is already open.");
        if (chapter < MinChapter) return ActionResult.Refused($"This opens in Chapter {MinChapter}.");

        var need = Needs(s, content).FirstOrDefault(n => n.Item == item);
        if (need.Item is null) return ActionResult.Refused("The café doesn't need that.");
        if (need.Full) return ActionResult.Refused($"The café has all the {need.Name.ToLowerInvariant()} it needs.");

        int give = Math.Min(need.Have, need.Needed - need.Given);
        if (give <= 0) return ActionResult.Refused(item == CoinsItem ? "You have no coins to give right now." : $"You have no {need.Name.ToLowerInvariant()} to give.");

        if (item == CoinsItem) s.Wallet.Coins -= give;
        else InventoryService.Take(s.Inventory, item, give);
        s.Flags[Flag(item)] = need.Given + give;

        string what = item == CoinsItem ? $"{give} coins" : $"{give} {need.Name.ToLowerInvariant()}";
        return ActionResult.DoneWithNote($"Gave {what}.");
    }

    /// <summary>When every bar is full, the café reopens: the picture and the dialogue change.</summary>
    public static ActionResult Reopen(GameState s, GameContent content, int chapter)
    {
        if (IsOpen(s)) return ActionResult.Refused("The café is already open.");
        if (chapter < MinChapter) return ActionResult.Refused($"This opens in Chapter {MinChapter}.");

        var missing = Needs(s, content).Where(n => !n.Full).ToList();
        if (missing.Count > 0)
            return ActionResult.Refused("Still needed: " + string.Join(", ", missing.Select(n => $"{n.Needed - n.Given} {n.Name.ToLowerInvariant()}")) + ".");

        s.BuildingLevels[Buildings.Cafe] = 2;
        return ActionResult.DoneWithNote("The café has reopened!");
    }
}
