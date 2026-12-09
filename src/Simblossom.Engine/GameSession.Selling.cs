using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>31.3: selling from a list at the store counter. The player chooses lines and fish, sees the total, then confirms.</summary>
public sealed partial class GameSession
{
    private static List<SellLine> SellLines(IReadOnlyList<SellEntry> basket) =>
        basket.Where(b => b.Quantity > 0)
            .GroupBy(b => (b.ItemId, b.Quality))
            .Select(g => new SellLine(g.Key.ItemId, (Quality)g.Key.Quality, g.Sum(b => b.Quantity)))
            .ToList();

    /// <summary>What "Sell for N" pays for this list: the goods priced per line plus each fish at its store price.</summary>
    public int SellTotal(SellItems command)
    {
        int total = TransactionService.SaleTotal(SellLines(command.Basket), State.Level(Buildings.Store), Content, Charm.MultiplierPerMille);
        foreach (int index in (command.FishIndexes ?? []).Distinct())
        {
            if (FishAt(index) is not { } fish || Content.Fish.Find(fish.Fish.SpeciesId) is not { } species) continue;
            total += FishInventory.StorePrice(species, fish.Fish.LengthCm, Charm.MultiplierPerMille);
        }
        return total;
    }

    private CommandResult DoSellItems(SellItems command)
    {
        var lines = SellLines(command.Basket);
        var fish = new List<FishItem>();
        foreach (int index in (command.FishIndexes ?? []).Distinct())
        {
            if (FishAt(index) is not { } item) return CommandResult.Refused("There is no such fish.");
            if (item.Place != FishPlace.Satchel) return CommandResult.Refused("Bring the fish out of the shed first.");
            if (Content.Fish.Find(item.Fish.SpeciesId) is null) return CommandResult.Refused(TransactionService.NotForSale);
            fish.Add(item);
        }
        if (lines.Count == 0 && fish.Count == 0) return CommandResult.Refused("Choose something to sell first.");
        if (!State.Date.IsStoreBuyingDay) return CommandResult.Refused(TransactionService.WeekendSelling);

        int level = State.Level(Buildings.Store);
        int charm = Charm.MultiplierPerMille;
        int coins = 0, count = 0;

        if (lines.Count > 0)
        {
            var sale = TransactionService.SellItems(State.Wallet, State.Inventory, lines, State.Date, level, Content, charm);
            if (!sale.Result.Ok) return From(sale.Result);   // nothing was sold: the fish were only checked above
            coins += sale.Coins;
            count += sale.Quantity;
            foreach (var line in lines)
            {
                int lineCoins = TransactionService.SaleValue(new ItemStack(line.ItemId, line.Quality, line.Quantity), level, Content, charm);
                Raise(new Sold(line.ItemId, line.Quantity, lineCoins));
                Stats.Bump(State, Stats.Sold, line.Quantity);
                Stats.Bump(State, Stats.SoldOf(line.ItemId), line.Quantity);
            }
        }

        foreach (var item in fish)
        {
            var sale = TransactionService.SellFish(State.Wallet, State.Inventory, item, State.Date, Content, charm);
            if (!sale.Result.Ok) continue;   // checked above: the place, the species and the day
            coins += sale.Coins;
            count++;
            Raise(new Sold(item.Fish.SpeciesId, 1, sale.Coins));
        }

        AddEarnings(coins);
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("sell");
        return new CommandResult(true, Note: $"Sold {count} · +{coins} coins");
    }
}
