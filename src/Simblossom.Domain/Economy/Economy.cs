using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Economy;

public enum PriceSetting
{
    Low,
    Fair,
    High,
}

/// <summary>The player's coins. Whole numbers only.</summary>
public sealed class Wallet(int coins)
{
    private int _coins = coins;

    /// <summary>
    /// The balance. Changing it directly still lands in the day ledger, under Other; <see cref="Earn"/> and <see cref="Spend"/> say where it came from.
    /// </summary>
    public int Coins
    {
        get => _coins;
        set
        {
            int change = value - _coins;
            _coins = value;
            if (change > 0) Ledger.Earn(Records.CoinFlow.Other, change);
            else if (change < 0) Ledger.Spend(Records.CoinFlow.Other, -change);
        }
    }

    /// <summary>Today so far (P30.26). The night moves it into the journal and clears it.</summary>
    public Records.DayLedger Ledger { get; } = new();

    public void Earn(int amount, Records.CoinFlow source)
    {
        if (amount <= 0) return;
        _coins += amount;
        Ledger.Earn(source, amount);
    }

    public void Spend(int amount, Records.CoinFlow source)
    {
        if (amount <= 0) return;
        _coins -= amount;
        Ledger.Spend(source, amount);
    }
}

/// <summary>
/// Prices (Appendix B7, B9, B10). Percentages are applied in one go and rounded half away from zero at the very
/// end, never in the middle of a calculation.
/// </summary>
public static class PricingService
{
    /// <summary>What the store pays for one item: wholesale × quality, +10% once the store has its produce annex.</summary>
    public static int Wholesale(ItemDef item, Quality quality, int storeLevel, GameContent content)
    {
        var p = content.Pricing;
        int annex = storeLevel >= p.AnnexStoreLevel ? 100 + p.AnnexBonusPercent : 100;
        return RoundDivide((long)item.Wholesale * p.QualityPercent(quality) * annex, 100 * 100);
    }

    /// <summary>
    /// What the store pays for a whole stack (SB-20): wholesale × quality × annex × the farm's charm (in thousandths, 1000 = no change) × the
    /// quantity, rounded once at the end for the line, never item by item (7 lettuce at 11 × 0.92 = 70.84, so 71).
    /// </summary>
    public static int WholesaleTotal(ItemDef item, Quality quality, int storeLevel, int quantity, int charmPerMille, GameContent content)
    {
        var p = content.Pricing;
        int annex = storeLevel >= p.AnnexStoreLevel ? 100 + p.AnnexBonusPercent : 100;
        return RoundDivide((long)item.Wholesale * p.QualityPercent(quality) * annex * charmPerMille * quantity, 100L * 100 * 1000);
    }

    /// <summary>What a market visitor pays for one item: market base × quality × the stall's price setting × the farm's charm (thousandths).</summary>
    public static int Market(ItemDef item, Quality quality, PriceSetting setting, GameContent content, int charmPerMille = 1000)
    {
        var p = content.Pricing;
        return RoundDivide((long)item.Market * p.QualityPercent(quality) * SettingPercent(setting, p) * charmPerMille, 100L * 100 * 1000);
    }

    public static int SettingPercent(PriceSetting setting, PricingRules p) => setting switch
    {
        PriceSetting.Low => p.LowPricePercent,
        PriceSetting.High => p.HighPricePercent,
        _ => p.FairPricePercent,
    };

    /// <summary>Whole-number division, rounding halves away from zero.</summary>
    public static int RoundDivide(long numerator, long denominator)
    {
        long half = denominator / 2;
        return (int)(numerator >= 0 ? (numerator + half) / denominator : (numerator - half) / denominator);
    }
}

/// <summary>One line of the store basket: seeds of a crop, or a store item.</summary>
public readonly record struct BasketLine(string Id, bool IsSeed, int Quantity);

/// <summary>What the store has on its shelves today (Appendix B9).</summary>
public static class StoreCatalog
{
    /// <summary>Seeds for crops that are in season and that this store level stocks.</summary>
    public static IReadOnlyList<CropDef> Seeds(Season season, int storeLevel, GameContent content) =>
        content.Crops.Values
            .Where(c => c.InSeason(season) && c.StoreLevel <= storeLevel)
            .OrderBy(c => c.SeedCost).ThenBy(c => c.Id, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// P22.2: why the seed shelf is empty or short. The store has no stock to run out of: it sells what is in season
    /// at its level. When the next store level would sell more seeds this season the note says so; otherwise null.
    /// </summary>
    public static string? SeedNote(Season season, int storeLevel, GameContent content)
    {
        if (!content.Buildings.TryGetValue(State.Buildings.Store, out var store)) return null;
        var now = Seeds(season, storeLevel, content);
        for (int level = storeLevel + 1; level <= store.MaxLevel; level++)
        {
            var more = Seeds(season, level, content).Where(c => now.All(n => n.Id != c.Id)).ToList();
            if (more.Count == 0) continue;
            string names = ListWords(more.Select(c => c.Name.ToLowerInvariant()).ToList());
            string upgrade = $"Upgrade the {store.Name} to {store.Level(level).Name}";
            return now.Count == 0
                ? $"No {season.ToString().ToLowerInvariant()} seeds at this store yet. {upgrade} to sell {names}."
                : $"{upgrade} to add {names}.";
        }
        return null;
    }

    /// <summary>"a", "a and b", "a, b and c".</summary>
    public static string ListWords(IReadOnlyList<string> words) => words.Count switch
    {
        0 => "",
        1 => words[0],
        _ => string.Join(", ", words.Take(words.Count - 1)) + " and " + words[^1],
    };

    /// <summary>Picked produce of the crops this store level usually stocks that are out of season (B9). It never runs out.</summary>
    public static IReadOnlyList<CropDef> Produce(Season season, int storeLevel, GameContent content) =>
        content.Crops.Values
            .Where(c => !c.InSeason(season) && c.StoreLevel <= storeLevel)
            .OrderBy(c => c.Wholesale).ThenBy(c => c.Id, StringComparer.Ordinal)
            .ToList();

    public static IReadOnlyList<ItemDef> Goods(int storeLevel, GameContent content) =>
        content.Items.Values
            .Where(i => i.SoldByStore && i.StoreLevel <= storeLevel)
            .OrderBy(i => i.Kind).ThenBy(i => i.BuyPrice).ThenBy(i => i.Id, StringComparer.Ordinal)
            .ToList();

    /// <summary>The price of one unit of a basket line, or null when the store does not sell it today.</summary>
    public static int? UnitPrice(BasketLine line, Season season, int storeLevel, GameContent content, IReadOnlyDictionary<string, int>? priceOverrides = null)
    {
        if (line.IsSeed)
        {
            return content.Crops.TryGetValue(line.Id, out var crop) && crop.InSeason(season) && crop.StoreLevel <= storeLevel
                ? crop.SeedCost
                : null;
        }

        if (content.Crops.TryGetValue(line.Id, out var picked))
            return !picked.InSeason(season) && picked.StoreLevel <= storeLevel ? picked.Wholesale * content.Pricing.OffSeasonProduceTimes : null;

        if (!content.Items.TryGetValue(line.Id, out var item) || !item.SoldByStore || item.StoreLevel > storeLevel) return null;
        return priceOverrides is not null && priceOverrides.TryGetValue(item.Id, out int price) ? price : item.BuyPrice;
    }
}

/// <summary>One line of a sale: how many of a stack the player chose to sell (31.3).</summary>
public readonly record struct SellLine(string ItemId, Quality Quality, int Quantity);

public readonly record struct SaleOutcome(ActionResult Result, int Coins, int Quantity);

/// <summary>Buying and selling at the store counter. Money is whole numbers; a refusal always says why.</summary>
public static class TransactionService
{
    public const string WeekendSelling = "The store buys produce and fish on weekdays. At the weekend, sell them at the market stall.";
    public const string EmptyBasket = "Your basket is empty.";
    public const string NotForSale = "The store doesn't buy that.";

    public static int BasketTotal(IReadOnlyList<BasketLine> basket, Season season, int storeLevel, GameContent content, IReadOnlyDictionary<string, int>? priceOverrides = null)
    {
        int total = 0;
        foreach (var line in basket)
            total += (StoreCatalog.UnitPrice(line, season, storeLevel, content, priceOverrides) ?? 0) * line.Quantity;
        return total;
    }

    /// <summary>"Buy for N": all or nothing. Seeds go to the seed pouch; goods to the satchel, overflowing to the shed.</summary>
    public static ActionResult Buy(Wallet wallet, PlayerInventory inventory, IReadOnlyList<BasketLine> basket, Season season,
        int storeLevel, GameContent content, IReadOnlyDictionary<string, int>? priceOverrides = null)
    {
        if (basket.Count == 0 || basket.All(l => l.Quantity <= 0)) return ActionResult.Refused(EmptyBasket);

        int total = 0, spaces = 0, seedCost = 0;
        foreach (var line in basket)
        {
            if (line.Quantity <= 0) continue;
            int? price = StoreCatalog.UnitPrice(line, season, storeLevel, content, priceOverrides);
            if (price is null) return ActionResult.Refused("The store doesn't have that today.");
            total += price.Value * line.Quantity;
            if (line.IsSeed) seedCost += price.Value * line.Quantity;
            if (!line.IsSeed) spaces += line.Quantity;
        }

        if (total > wallet.Coins) return ActionResult.Refused($"You need {total - wallet.Coins} more coins.");
        if (spaces > InventoryService.AnyRoom(inventory)) return ActionResult.Refused(InventoryService.BothFull);

        string? note = null;
        foreach (var line in basket)
        {
            if (line.Quantity <= 0) continue;
            if (line.IsSeed) InventoryService.AddSeeds(inventory, line.Id, line.Quantity);
            else note = InventoryService.Add(inventory, line.Id, Quality.Standard, line.Quantity).Result.Note ?? note;
        }
        wallet.Spend(seedCost, Records.CoinFlow.Seeds);
        wallet.Spend(total - seedCost, Records.CoinFlow.Store);
        return note is null ? ActionResult.Done : ActionResult.DoneWithNote(note);
    }

    /// <summary>What "Sell all · +N" would pay for a stack.</summary>
    public static int SaleValue(ItemStack stack, int storeLevel, GameContent content, int charmPerMille = 1000) =>
        PricingService.WholesaleTotal(content.Item(stack.ItemId), stack.Quality, storeLevel, stack.Quantity, charmPerMille, content);

    /// <summary>"Sell all" for one stack in the satchel. Weekdays only; no daily limit.</summary>
    public static SaleOutcome SellStack(Wallet wallet, PlayerInventory inventory, string itemId, Quality quality, GameDate date,
        int storeLevel, GameContent content, int charmPerMille = 1000)
    {
        if (!date.IsStoreBuyingDay) return new SaleOutcome(ActionResult.Refused(WeekendSelling), 0, 0);
        if (!content.Items.TryGetValue(itemId, out var item) || !item.CanBeSold) return new SaleOutcome(ActionResult.Refused(NotForSale), 0, 0);

        int quantity = inventory.Satchel.Count(itemId, quality);
        if (quantity == 0) return new SaleOutcome(ActionResult.Refused("You have none of that in your satchel."), 0, 0);

        int coins = SaleValue(new ItemStack(itemId, quality, quantity), storeLevel, content, charmPerMille);
        inventory.Satchel.Remove(itemId, quality, quantity);
        wallet.Earn(coins, Records.CoinFlow.Store);
        wallet.Ledger.Sold(itemId, quantity);
        return new SaleOutcome(ActionResult.Done, coins, quantity);
    }

    /// <summary>What "Sell for N" would pay for a list of lines: each line priced as a whole and rounded once (31.3).</summary>
    public static int SaleTotal(IReadOnlyList<SellLine> lines, int storeLevel, GameContent content, int charmPerMille = 1000)
    {
        int total = 0;
        foreach (var line in Merge(lines))
            if (line.Quantity > 0 && content.Items.ContainsKey(line.ItemId))
                total += SaleValue(new ItemStack(line.ItemId, line.Quality, line.Quantity), storeLevel, content, charmPerMille);
        return total;
    }

    /// <summary>
    /// 31.3: "Sell for N": the lines the player chose from the list, all or nothing, like <see cref="Buy"/>. Only what is in the satchel can be sold
    /// (the shed's stock has to come out first), weekdays only, and no line may ask for more than the satchel holds.
    /// </summary>
    public static SaleOutcome SellItems(Wallet wallet, PlayerInventory inventory, IReadOnlyList<SellLine> lines, GameDate date,
        int storeLevel, GameContent content, int charmPerMille = 1000)
    {
        var merged = Merge(lines).Where(l => l.Quantity > 0).ToList();
        if (merged.Count == 0) return new SaleOutcome(ActionResult.Refused("Choose something to sell first."), 0, 0);
        if (!date.IsStoreBuyingDay) return new SaleOutcome(ActionResult.Refused(WeekendSelling), 0, 0);

        foreach (var line in merged)
        {
            if (!content.Items.TryGetValue(line.ItemId, out var item) || !item.CanBeSold) return new SaleOutcome(ActionResult.Refused(NotForSale), 0, 0);
            if (inventory.Satchel.Count(line.ItemId, line.Quality) < line.Quantity)
                return new SaleOutcome(ActionResult.Refused(inventory.Storage.Count(line.ItemId, line.Quality) + inventory.Crops.Count(line.ItemId, line.Quality) > 0
                    ? "Bring that out of the shed into your satchel first." : "You don't have that many in your satchel."), 0, 0);
        }

        int coins = 0, quantity = 0;
        foreach (var line in merged)
        {
            coins += SaleValue(new ItemStack(line.ItemId, line.Quality, line.Quantity), storeLevel, content, charmPerMille);
            quantity += line.Quantity;
            inventory.Satchel.Remove(line.ItemId, line.Quality, line.Quantity);
            wallet.Ledger.Sold(line.ItemId, line.Quantity);
        }
        wallet.Earn(coins, Records.CoinFlow.Store);
        return new SaleOutcome(ActionResult.Done, coins, quantity);
    }

    /// <summary>Two lines for the same stack count as one, so the satchel check cannot be passed twice.</summary>
    private static IEnumerable<SellLine> Merge(IReadOnlyList<SellLine> lines) =>
        lines.GroupBy(l => (l.ItemId, l.Quality)).Select(g => new SellLine(g.Key.ItemId, g.Key.Quality, g.Sum(l => l.Quantity)));

    /// <summary>Sells one fish from the satchel at the store counter (SB-11). Weekdays only, like produce.</summary>
    public static SaleOutcome SellFish(Wallet wallet, PlayerInventory inventory, Fishing.FishItem fish, GameDate date, GameContent content, int charmPerMille = 1000)
    {
        if (!date.IsStoreBuyingDay) return new SaleOutcome(ActionResult.Refused(WeekendSelling), 0, 0);
        if (fish.Place != Fishing.FishPlace.Satchel) return new SaleOutcome(ActionResult.Refused("Bring the fish out of the shed first."), 0, 0);
        var species = content.Fish.Find(fish.Fish.SpeciesId);
        if (species is null) return new SaleOutcome(ActionResult.Refused(NotForSale), 0, 0);

        int coins = Fishing.FishInventory.StorePrice(species, fish.Fish.LengthCm, charmPerMille);
        Fishing.FishInventory.Remove(inventory, fish);
        wallet.Earn(coins, Records.CoinFlow.Store);
        return new SaleOutcome(ActionResult.Done, coins, 1);
    }

    /// <summary>Pays a fixed cost (an upgrade, land, a build). Refused with the missing amount when short.</summary>
    public static ActionResult Pay(Wallet wallet, int cost)
    {
        if (cost > wallet.Coins) return ActionResult.Refused($"You need {cost - wallet.Coins} more coins.");
        wallet.Spend(Math.Max(0, cost), Records.CoinFlow.Build);
        return ActionResult.Done;
    }
}
