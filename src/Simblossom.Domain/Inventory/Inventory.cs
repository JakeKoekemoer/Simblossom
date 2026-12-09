using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;

namespace Simblossom.Domain.Inventory;

/// <summary>Some of one item at one quality. Stacks are per (item, quality) (Appendix B7).</summary>
public readonly record struct ItemStack(string ItemId, Quality Quality, int Quantity);

/// <summary>The satchel or the shed: stacks of items, with room for a fixed number of items in total.</summary>
public sealed class Container
{
    private readonly List<ItemStack> _stacks = [];

    public Container(int capacity, int stackSize = 1)
    {
        Capacity = capacity;
        StackSize = Math.Max(1, stackSize);
    }

    /// <summary>Spaces (Appendix B15). A space holds one stack of one item and quality, up to <see cref="StackSize"/> of them (P30.29).</summary>
    public int Capacity { get; set; }

    /// <summary>How many of one item and quality share a space. 1 for a plain container.</summary>
    public int StackSize { get; set; }

    public IReadOnlyList<ItemStack> Stacks => _stacks;

    /// <summary>Spaces taken by fish, which never stack (SB-11): one each. Kept by FishInventory.</summary>
    public int Reserved { get; set; }

    public int Used
    {
        get
        {
            int used = Reserved;
            foreach (var s in _stacks) used += SpacesFor(s.Quantity);
            return used;
        }
    }

    public int Free => Math.Max(0, Capacity - Used);

    private int SpacesFor(int quantity) => (quantity + StackSize - 1) / StackSize;

    /// <summary>How many more of this item and quality fit: what the partly full stack can still take, plus every free space.</summary>
    public int Room(string itemId, Quality quality)
    {
        int room = Free * StackSize;
        foreach (var s in _stacks)
            if (s.ItemId == itemId && s.Quality == quality)
                room += SpacesFor(s.Quantity) * StackSize - s.Quantity;
        return room;
    }

    public int Count(string itemId)
    {
        int n = 0;
        foreach (var s in _stacks) if (s.ItemId == itemId) n += s.Quantity;
        return n;
    }

    public int Count(string itemId, Quality quality)
    {
        foreach (var s in _stacks) if (s.ItemId == itemId && s.Quality == quality) return s.Quantity;
        return 0;
    }

    /// <summary>Adds as many as fit and returns how many went in.</summary>
    public int AddUpTo(string itemId, Quality quality, int quantity)
    {
        int n = Math.Min(quantity, Room(itemId, quality));
        if (n <= 0) return 0;
        for (int i = 0; i < _stacks.Count; i++)
        {
            if (_stacks[i].ItemId == itemId && _stacks[i].Quality == quality)
            {
                _stacks[i] = _stacks[i] with { Quantity = _stacks[i].Quantity + n };
                return n;
            }
        }
        _stacks.Add(new ItemStack(itemId, quality, n));
        return n;
    }

    /// <summary>Takes exactly <paramref name="quantity"/> of one quality, or nothing when there are not enough.</summary>
    public bool Remove(string itemId, Quality quality, int quantity)
    {
        for (int i = 0; i < _stacks.Count; i++)
        {
            if (_stacks[i].ItemId != itemId || _stacks[i].Quality != quality) continue;
            if (_stacks[i].Quantity < quantity) return false;
            if (_stacks[i].Quantity == quantity) _stacks.RemoveAt(i);
            else _stacks[i] = _stacks[i] with { Quantity = _stacks[i].Quantity - quantity };
            return true;
        }
        return quantity == 0;
    }

    /// <summary>Puts saved stacks back (loading a save).</summary>
    public void Restore(IEnumerable<ItemStack> stacks)
    {
        _stacks.Clear();
        foreach (var s in stacks) if (s.Quantity > 0) _stacks.Add(s);
    }
}

/// <summary>Everything the player carries and stores. Seeds use no space and are counted separately.</summary>
public sealed class PlayerInventory
{
    public PlayerInventory(int satchelCapacity, int storageCapacity, int cropCapacity = 0)
    {
        Satchel = new Container(satchelCapacity);
        Storage = new Container(storageCapacity);
        Crops = new Container(cropCapacity);
    }

    public Container Satchel { get; }

    public Container Storage { get; }

    /// <summary>The crop store (P30.30): crops, fruit and flowers. The shed keeps goods, materials and crafted items.</summary>
    public Container Crops { get; }

    /// <summary>Ids of the items that belong in the crop store. Filled by <see cref="InventoryService.Configure"/>.</summary>
    public HashSet<string> CropItems { get; } = new(StringComparer.Ordinal);

    public bool IsCrop(string itemId) => CropItems.Contains(itemId);

    /// <summary>Where an item is kept besides the satchel.</summary>
    public Container StoreFor(string itemId) => IsCrop(itemId) ? Crops : Storage;

    /// <summary>Seed packets by crop id.</summary>
    public Dictionary<string, int> Seeds { get; } = new(StringComparer.Ordinal);

    /// <summary>Every fish the player owns, wherever it is (satchel, shed or stall). Each takes one space.</summary>
    public List<Fishing.FishItem> Fish { get; } = [];

    public int SeedCount(string cropId) => Seeds.GetValueOrDefault(cropId);

    /// <summary>How many of an item there are in the satchel and the shed together, any quality.</summary>
    public int CountEverywhere(string itemId) => Satchel.Count(itemId) + Storage.Count(itemId) + Crops.Count(itemId);

    /// <summary>How many of an item at one quality there are in the satchel, the shed and the crop store together.</summary>
    public int CountAt(string itemId, Quality quality) => Satchel.Count(itemId, quality) + Storage.Count(itemId, quality) + Crops.Count(itemId, quality);

    /// <summary>Takes exactly this many of one quality from the satchel first, then the shed, then the crop store. False, and nothing taken, when there are not enough.</summary>
    public bool RemoveAnywhere(string itemId, Quality quality, int quantity)
    {
        if (CountAt(itemId, quality) < quantity) return false;
        foreach (var container in new[] { Satchel, Storage, Crops })
        {
            int n = Math.Min(quantity, container.Count(itemId, quality));
            if (n > 0 && container.Remove(itemId, quality, n)) quantity -= n;
        }
        return true;
    }
}

/// <summary>Where the items of an add ended up.</summary>
public readonly record struct AddOutcome(ActionResult Result, int ToSatchel, int ToStorage)
{
    public static AddOutcome Refused(string reason) => new(ActionResult.Refused(reason), 0, 0);
}

/// <summary>The rules of Appendix B15: sizes, overflow to the shed, never losing anything, moving stacks.</summary>
public static class InventoryService
{
    public const string BothFull = "Your satchel and the shed are both full. Make some room first.";
    public const string ShedFull = "The shed is full.";
    public const string CropStoreFull = "The crop store is full.";
    public const string SatchelFull = "Your satchel is full.";
    public const string NoSeeds = "You have none of those seeds.";

    /// <summary>How many more of one item and quality the satchel and the shed can take between them.</summary>
    public static int Room(PlayerInventory inventory, string itemId, Quality quality) =>
        inventory.Satchel.Room(itemId, quality) + inventory.StoreFor(itemId).Room(itemId, quality);

    /// <summary>
    /// A lower bound, in items, of what fits when the item is not known yet: every free space of each container, full stacks only.
    /// Used by the places that check before they know what they will add.
    /// </summary>
    public static int AnyRoom(PlayerInventory inventory) =>
        inventory.Satchel.Free * inventory.Satchel.StackSize
        + (inventory.CropItems.Count == 0
            ? inventory.Storage.Free * inventory.Storage.StackSize
            : Math.Min(inventory.Storage.Free * inventory.Storage.StackSize, inventory.Crops.Free * inventory.Crops.StackSize));

    /// <summary>Sets how many items share a space in each container (P30.29). Called when an inventory is made, loaded or re-tuned.</summary>
    public static void Configure(PlayerInventory inventory, GameContent content)
    {
        inventory.Satchel.StackSize = Math.Max(1, content.Inventory.SatchelStack);
        inventory.Storage.StackSize = Math.Max(1, content.Inventory.StorageStack);
        inventory.Crops.StackSize = Math.Max(1, content.Inventory.CropStack);
        inventory.CropItems.Clear();
        foreach (var item in content.Items.Values) if (item.Kind == ItemKind.Produce) inventory.CropItems.Add(item.Id);
    }

    public static int SatchelCapacity(int satchelLevel, GameContent content)
    {
        var sizes = content.Inventory.SatchelSpaces;
        return sizes[Math.Clamp(satchelLevel, 1, sizes.Count) - 1];
    }

    public static int CropCapacity(int shedLevel, GameContent content)
    {
        var sizes = content.Inventory.CropSpaces ?? content.Inventory.StorageSpaces;
        return sizes[Math.Clamp(shedLevel, 1, sizes.Count) - 1];
    }

    /// <summary>Sets the shed and the crop store sizes from the shed level, storage sheds and harvest crates.</summary>
    public static void Resize(PlayerInventory inventory, int shedLevel, int storageSheds, int harvestCrates, GameContent content)
    {
        inventory.Storage.Capacity = StorageCapacity(shedLevel, storageSheds, harvestCrates, content);
        inventory.Crops.Capacity = CropCapacity(shedLevel, content);
    }

    public static int StorageCapacity(int shedLevel, int storageSheds, int harvestCrates, GameContent content)
    {
        var sizes = content.Inventory.StorageSpaces;
        return sizes[Math.Clamp(shedLevel, 1, sizes.Count) - 1]
               + Math.Max(0, storageSheds) * content.Inventory.StorageShedBonus
               + Math.Max(0, harvestCrates) * content.Inventory.HarvestCratesBonus;
    }

    /// <summary>
    /// Adds items to the satchel; what does not fit goes to the shed ("Satchel full · 3 sent to the shed").
    /// If both together have no room for all of them, nothing is added and the caller keeps the items
    /// (a crop stays ready on its plot).
    /// </summary>
    public static AddOutcome Add(PlayerInventory inventory, string itemId, Quality quality, int quantity)
    {
        if (quantity <= 0) return new AddOutcome(ActionResult.Done, 0, 0);
        if (Room(inventory, itemId, quality) < quantity) return AddOutcome.Refused(BothFull);

        int toSatchel = inventory.Satchel.AddUpTo(itemId, quality, quantity);
        var store = inventory.StoreFor(itemId);
        int toStorage = store.AddUpTo(itemId, quality, quantity - toSatchel);
        string where = store == inventory.Crops ? "the crop store" : "the shed";

        return toStorage > 0
            ? new AddOutcome(ActionResult.DoneWithNote($"Satchel full · {toStorage} sent to {where}"), toSatchel, toStorage)
            : new AddOutcome(ActionResult.Done, toSatchel, 0);
    }

    /// <summary>Adds straight to the shed, spilling into the satchel if the shed is full (unsold market goods). Never loses anything unless both are full.</summary>
    public static AddOutcome AddToStorageFirst(PlayerInventory inventory, string itemId, Quality quality, int quantity)
    {
        if (quantity <= 0) return new AddOutcome(ActionResult.Done, 0, 0);
        if (Room(inventory, itemId, quality) < quantity) return AddOutcome.Refused(BothFull);

        int toStorage = inventory.StoreFor(itemId).AddUpTo(itemId, quality, quantity);
        int toSatchel = inventory.Satchel.AddUpTo(itemId, quality, quantity - toStorage);
        return new AddOutcome(ActionResult.Done, toSatchel, toStorage);
    }

    /// <summary>
    /// A tap on a stack moves the whole stack to the other side. When only part fits, that part moves and the
    /// note says how many stayed behind; when nothing fits, it is refused.
    /// </summary>
    public static ActionResult MoveStack(PlayerInventory inventory, bool fromSatchel, string itemId, Quality quality)
    {
        var store = inventory.StoreFor(itemId);
        // From the storage side the stack may sit in either store (an older save, or a crop that spilled over).
        var other = store == inventory.Crops ? inventory.Storage : inventory.Crops;
        var side = store.Count(itemId, quality) > 0 || other.Count(itemId, quality) == 0 ? store : other;
        var from = fromSatchel ? inventory.Satchel : side;
        var to = fromSatchel ? store : inventory.Satchel;

        int have = from.Count(itemId, quality);
        if (have == 0) return ActionResult.Refused("That stack isn't there any more.");

        int moved = to.AddUpTo(itemId, quality, have);
        if (moved == 0) return ActionResult.Refused(fromSatchel ? (store == inventory.Crops ? CropStoreFull : ShedFull) : SatchelFull);

        from.Remove(itemId, quality, moved);
        return moved < have
            ? ActionResult.DoneWithNote($"{moved} moved · {have - moved} stayed: no more room")
            : ActionResult.Done;
    }

    /// <summary>"Store all produce": every crop goes to the crop store and every gathered item to the shed, as far as there is room.</summary>
    public static (int Moved, int Left) StoreAllProduce(PlayerInventory inventory, GameContent content)
    {
        int moved = 0, left = 0;
        foreach (var stack in inventory.Satchel.Stacks.ToArray())
        {
            if (!content.Items.TryGetValue(stack.ItemId, out var item) || item.Kind is not (ItemKind.Produce or ItemKind.Gathered)) continue;
            int n = inventory.StoreFor(stack.ItemId).AddUpTo(stack.ItemId, stack.Quality, stack.Quantity);
            if (n > 0) inventory.Satchel.Remove(stack.ItemId, stack.Quality, n);
            moved += n;
            left += stack.Quantity - n;
        }
        var fish = Fishing.FishInventory.StoreAll(inventory);
        return (moved + fish.Moved, left + fish.Left);
    }

    /// <summary>
    /// Takes <paramref name="quantity"/> of an item from the satchel first and then the shed, lowest quality first
    /// (recipes and deliveries don't care about quality, so the best is kept for selling). All or nothing.
    /// Returns the stacks that were taken.
    /// </summary>
    public static IReadOnlyList<ItemStack>? Take(PlayerInventory inventory, string itemId, int quantity, bool satchelOnly = false)
    {
        if (quantity <= 0) return [];
        if ((satchelOnly ? inventory.Satchel.Count(itemId) : inventory.CountEverywhere(itemId)) < quantity) return null;

        var taken = new List<ItemStack>();
        int need = quantity;
        foreach (var container in new[] { inventory.Satchel, inventory.Storage, inventory.Crops })
        {
            foreach (Quality quality in Enum.GetValues<Quality>())
            {
                if (need == 0) break;
                int n = Math.Min(need, container.Count(itemId, quality));
                if (n == 0) continue;
                container.Remove(itemId, quality, n);
                taken.Add(new ItemStack(itemId, quality, n));
                need -= n;
            }
        }
        return taken;
    }

    public static void AddSeeds(PlayerInventory inventory, string cropId, int quantity)
    {
        if (quantity > 0) inventory.Seeds[cropId] = inventory.SeedCount(cropId) + quantity;
    }

    public static ActionResult UseSeed(PlayerInventory inventory, string cropId)
    {
        int have = inventory.SeedCount(cropId);
        if (have <= 0) return ActionResult.Refused(NoSeeds);
        if (have == 1) inventory.Seeds.Remove(cropId);
        else inventory.Seeds[cropId] = have - 1;
        return ActionResult.Done;
    }
}
