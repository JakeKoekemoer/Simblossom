using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Fishing;

/// <summary>Where a caught fish is. A fish takes one space in the satchel or the shed, or one space on the market stall.</summary>
public enum FishPlace
{
    Satchel,
    Storage,
    Stall,
}

/// <summary>One fish the player owns. Fish never stack: each is its own item with its own colour and length.</summary>
public sealed class FishItem(FishInstance fish, FishPlace place)
{
    public FishInstance Fish { get; } = fish;
    public FishPlace Place { get; set; } = place;
}

/// <summary>SB-11: keeping, moving, pricing and using fish. The container's reserved count keeps the space accounting in one place.</summary>
public static class FishInventory
{
    public const string SatchelFull = "Your satchel is full. The fish swims off.";

    /// <summary>Casting again with a fish still waiting and nowhere to put it.</summary>
    public const string SatchelFullWaiting = "Your satchel is full. Release this one, or make room first.";

    /// <summary>Recomputes how many spaces the fish take (after loading a save or any change of place).</summary>
    public static void Recount(PlayerInventory inventory)
    {
        inventory.Satchel.Reserved = inventory.Fish.Count(f => f.Place == FishPlace.Satchel);
        inventory.Storage.Reserved = inventory.Fish.Count(f => f.Place == FishPlace.Storage);
    }

    /// <summary>Keeps a catch in the satchel. Returns null when the satchel is full (the fish is released, nothing else is lost).</summary>
    public static FishItem? Keep(PlayerInventory inventory, FishInstance fish)
    {
        if (inventory.Satchel.Free < 1) return null;
        var item = new FishItem(fish, FishPlace.Satchel);
        inventory.Fish.Add(item);
        Recount(inventory);
        return item;
    }

    /// <summary>Satchel to shed or back. Refused with the reason when the other side is full.</summary>
    public static ActionResult Move(PlayerInventory inventory, FishItem fish)
    {
        if (fish.Place == FishPlace.Stall) return ActionResult.Refused("Take it off the stall first.");
        bool toStorage = fish.Place == FishPlace.Satchel;
        var target = toStorage ? inventory.Storage : inventory.Satchel;
        if (target.Free < 1) return ActionResult.Refused(toStorage ? InventoryService.ShedFull : InventoryService.SatchelFull);
        fish.Place = toStorage ? FishPlace.Storage : FishPlace.Satchel;
        Recount(inventory);
        return ActionResult.Done;
    }

    /// <summary>"Store all produce" takes the fish too: every fish in the satchel goes to the shed as far as there is room.</summary>
    public static (int Moved, int Left) StoreAll(PlayerInventory inventory)
    {
        int moved = 0, left = 0;
        foreach (var fish in inventory.Fish.Where(f => f.Place == FishPlace.Satchel).ToList())
        {
            if (inventory.Storage.Free < 1) { left++; continue; }
            fish.Place = FishPlace.Storage;
            Recount(inventory);
            moved++;
        }
        return (moved, left);
    }

    public static void Remove(PlayerInventory inventory, FishItem fish)
    {
        inventory.Fish.Remove(fish);
        Recount(inventory);
    }

    /// <summary>
    /// The length factor in thousandths: 0.8 at the shortest length of the species up to 1.4 at the longest.
    /// Kept as a numerator over (max - min) so prices never meet floating point.
    /// </summary>
    public static long LengthNumerator(FishDefinition species, int lengthCm)
    {
        int length = Math.Clamp(lengthCm, species.MinCm, species.MaxCm);
        return 800L * (species.MaxCm - species.MinCm) + 600L * (length - species.MinCm);
    }

    /// <summary>What the store pays: store price x length factor x charm, rounded once at the end.</summary>
    public static int StorePrice(FishDefinition species, int lengthCm, int charmPerMille = 1000) =>
        PricingService.RoundDivide(species.StorePrice * LengthNumerator(species, lengthCm) * charmPerMille, 1000L * 1000 * (species.MaxCm - species.MinCm));

    /// <summary>What a market visitor pays: market base x length factor x the stall's price setting x charm, rounded once at the end.</summary>
    public static int MarketPrice(FishDefinition species, int lengthCm, PriceSetting setting, GameContent content, int charmPerMille = 1000) =>
        PricingService.RoundDivide(species.MarketBase * LengthNumerator(species, lengthCm) * PricingService.SettingPercent(setting, content.Pricing) * charmPerMille,
            1000L * 100 * 1000 * (species.MaxCm - species.MinCm));

    /// <summary>"Perch · 31 cm · 19 coins": a fish in words.</summary>
    public static string Words(FishDefinition species, int lengthCm, int price) => $"{species.Name} · {lengthCm} cm · {price} coins";

    /// <summary>The Smoked fish recipe takes Common, Uncommon and Rare fish only; the finer ones are too fine to smoke.</summary>
    public static bool CanSmoke(FishDefinition species) => species.Tier <= FishTier.Rare;

    public const string TooFineToSmoke = "Too fine to smoke";

    /// <summary>The ingredient name a recipe uses for "any fish that can be smoked" ("needs": { "fish": 2 }).</summary>
    public const string AnyFish = "fish";

    /// <summary>The fish in the satchel and the shed that a recipe may take, cheapest first (so the best are kept for selling).</summary>
    public static List<FishItem> Smokable(PlayerInventory inventory, GameContent content) =>
        inventory.Fish.Where(f => f.Place != FishPlace.Stall && content.Fish.Find(f.Fish.SpeciesId) is { } d && CanSmoke(d))
            .OrderBy(f => StorePrice(content.Fish.Find(f.Fish.SpeciesId)!, f.Fish.LengthCm))
            .ThenBy(f => f.Fish.SpeciesId, StringComparer.Ordinal).ThenBy(f => f.Fish.LengthCm).ToList();

    /// <summary>How many fish of the satchel and shed are too fine to smoke.</summary>
    public static int TooFine(PlayerInventory inventory, GameContent content) =>
        inventory.Fish.Count(f => f.Place != FishPlace.Stall && content.Fish.Find(f.Fish.SpeciesId) is { } d && !CanSmoke(d));
}
