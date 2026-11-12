using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>The supplier board, the contract, the big market, the finale choice and the endings (Appendix B18, C7-C9).</summary>
public sealed partial class GameSession
{
    public const int SupplierWeeklyLimit = 6;
    public static readonly IReadOnlyList<string> SupplierGoods = ["neighbour_honey", "neighbour_eggs", "neighbour_flowers"];
    public const string EndingFlag = "ending", FinaleReadyFlag = "finale.ready", FinalePromptedFlag = "finale.prompted", EndingShownFlag = "ending.shown";

    /// <summary>0 until the finale choice is made, then 1 (commercial farm) or 2 (cooperative).</summary>
    public int Ending => State.Flags.GetValueOrDefault(EndingFlag);

    /// <summary>The chapter whose everyday lines residents say: after an ending they have post-game lines (chapter 6).</summary>
    public int ChatChapter => Ending != 0 ? 6 : Chapter;

    public bool FinaleReady => State.Flags.GetValueOrDefault(FinaleReadyFlag) != 0 && Ending == 0;

    /// <summary>The finale screen opens by itself once, right after the first coordinated delivery.</summary>
    public bool FinalePromptDue => FinaleReady && State.Flags.GetValueOrDefault(FinalePromptedFlag) == 0;

    public bool EndingScreenDue => Ending != 0 && State.Flags.GetValueOrDefault(EndingShownFlag) == 0 && PendingScene is null;

    public bool SupplierOpen => State.Flags.GetValueOrDefault("supplier.open") != 0;

    private static string SupplierBought(string item) => $"supplier.week.{item}";

    private CommandResult DoBuySupplier(string itemId, int quantity)
    {
        if (!SupplierOpen) return CommandResult.Refused("The neighbouring grower hasn't put anything on the board yet.");
        if (!SupplierGoods.Contains(itemId) || quantity <= 0) return CommandResult.Refused("That isn't on the board.");

        int left = SupplierWeeklyLimit - State.Flags.GetValueOrDefault(SupplierBought(itemId));
        if (left <= 0) return CommandResult.Refused("That's all the neighbour has brought this week. More on Monday.");
        quantity = Math.Min(quantity, left);

        var item = Content.Item(itemId);
        int cost = item.Wholesale * quantity;
        if (State.Wallet.Coins < cost) return CommandResult.Refused($"You need {cost - State.Wallet.Coins} more coins.");
        if (State.Inventory.Satchel.Free + State.Inventory.Storage.Free < quantity) return CommandResult.Refused(InventoryService.BothFull);

        State.Wallet.Coins -= cost;
        var added = InventoryService.Add(State.Inventory, itemId, Quality.Standard, quantity);
        if (!added.Result.Ok) InventoryService.AddToStorageFirst(State.Inventory, itemId, Quality.Standard, quantity);
        State.Flags[SupplierBought(itemId)] = State.Flags.GetValueOrDefault(SupplierBought(itemId)) + quantity;
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("supplier");
        return new CommandResult(true, Note: $"Bought {quantity} {item.Name.ToLowerInvariant()} · -{cost} coins");
    }

    public SupplierSnapshot BuildSupplier() => new(SupplierOpen, SupplierWeeklyLimit,
        SupplierGoods.Select(id =>
        {
            var item = Content.Item(id);
            return new SupplierRow(id, item.Name, item.Wholesale, item.Market, SupplierWeeklyLimit - State.Flags.GetValueOrDefault(SupplierBought(id)));
        }).ToList());

    /// <summary>The neighbours bring fresh stock every Monday.</summary>
    private void RefillSupplier()
    {
        foreach (string id in SupplierGoods) State.Flags.Remove(SupplierBought(id));
    }

    private CommandResult DoOpenContract()
    {
        if (StoryService.Chapter(State) < 4) return CommandResult.Refused("There is no offer in the box yet.");
        State.Flags["contract.seen"] = 1;
        return CommandResult.Done;
    }

    private CommandResult DoChooseEnding(string ending)
    {
        if (!FinaleReady) return CommandResult.Refused("The choice isn't ready yet. There's no rush.");
        string scene = ending switch { "commercial" => "ending_commercial", "coop" => "ending_coop", _ => "" };
        if (scene.Length == 0) return CommandResult.Refused("Choose the exclusive contract or the cooperative.");

        StoryService.Enqueue(State, scene);
        Raise(new ScenePending(scene));
        RequestAutosave("ending");
        return CommandResult.Done;
    }

    private CommandResult DoFinaleSeen()
    {
        State.Flags[FinalePromptedFlag] = 1;
        return CommandResult.Done;
    }

    private CommandResult DoEndingSeen()
    {
        State.Flags[EndingShownFlag] = 1;
        return CommandResult.Done;
    }

    /// <summary>Big market (C8): the next market day after Chapter 5 is the finale's market; visitors x1.5. After it, the first coordinated delivery.</summary>
    internal bool BigMarketToday => State.Flags.GetValueOrDefault("finale.bigmarket") != 0 && State.Date.IsMarketDay;

    private void AfterBigMarket()
    {
        State.Flags["finale.bigmarket"] = 0;
        State.Flags["finale.marketdone"] = 1;
        StoryService.Enqueue(State, "finale_delivery");
        Raise(new ScenePending("finale_delivery"));
    }
}
