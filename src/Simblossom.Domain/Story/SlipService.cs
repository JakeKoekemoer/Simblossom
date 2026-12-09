using System.Globalization;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Story;

/// <summary>An order slip in the box: a story slip or a weekly one rolled from a buyer's likes (Appendix B19).</summary>
public sealed record SlipInstance(
    int Id,
    bool Recurring,
    IReadOnlyList<SlipLineDef> Lines,
    string Note,
    string? Clue,
    int RewardCoins,
    IReadOnlyDictionary<string, int> Friendship)
{
    public IReadOnlyList<string> Addresses => Lines.Select(l => l.Address).Distinct().ToList();
}

/// <summary>What delivering a slip gave.</summary>
public readonly record struct SlipDelivery(int Coins, IReadOnlyList<string> Residents, string? Clue);

/// <summary>
/// Order slips (Appendix B19): they arrive in the order box overnight, say "no deadline", and are delivered by packing
/// a crate per address and setting off with the cart. Everything is kept in the farm's notes and flags.
/// </summary>
public static class SlipService
{
    public const string ListNote = "slips.list", ArrivingNote = "slips.arriving", PackedNote = "slips.packed";
    public const string NextRecurringId = "slips.nextid", MaxWaiting = "slips.maxwaiting";
    public const string NoDeadline = "No deadline.";

    // ---- storage ----

    private static string Encode(SlipInstance s) => string.Join('\t',
        s.Id.ToString(CultureInfo.InvariantCulture), s.Recurring ? "R" : "S", s.RewardCoins.ToString(CultureInfo.InvariantCulture), s.Note, s.Clue ?? "",
        string.Join(';', s.Friendship.Select(p => $"{p.Key}:{p.Value}")),
        string.Join(';', s.Lines.Select(l => $"{l.Item}:{l.Quantity}:{l.Address}")));

    private static SlipInstance? Decode(string text)
    {
        var f = text.Split('\t');
        if (f.Length < 7 || !int.TryParse(f[0], out int id) || !int.TryParse(f[2], out int reward)) return null;

        var lines = new List<SlipLineDef>();
        foreach (string part in f[6].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length == 3 && int.TryParse(bits[1], out int qty)) lines.Add(new SlipLineDef(bits[0], qty, bits[2]));
        }
        var friends = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string part in f[5].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length == 2 && int.TryParse(bits[1], out int pts)) friends[bits[0]] = pts;
        }
        return new SlipInstance(id, f[1] == "R", lines, f[3], f[4].Length == 0 ? null : f[4], reward, friends);
    }

    /// <summary>The slips waiting in the box, newest first.</summary>
    public static IReadOnlyList<SlipInstance> Waiting(GameState s) =>
        (s.Notes.TryGetValue(ListNote, out string? text) ? text.Split('\n', StringSplitOptions.RemoveEmptyEntries) : [])
            .Select(Decode).OfType<SlipInstance>().OrderByDescending(x => x.Id).ToList();

    private static void Save(GameState s, IEnumerable<SlipInstance> slips)
    {
        var list = slips.OrderBy(x => x.Id).Select(Encode).ToList();
        if (list.Count == 0) s.Notes.Remove(ListNote);
        else s.Notes[ListNote] = string.Join('\n', list);
    }

    public static SlipInstance? Find(GameState s, int id) => Waiting(s).FirstOrDefault(x => x.Id == id);

    public static int DeliveredCount(GameState s) => s.Flags.Keys.Count(k => k.StartsWith("slip.delivered.", StringComparison.Ordinal));

    // ---- arrival ----

    private static HashSet<int> Arriving(GameState s) =>
        s.Notes.TryGetValue(ArrivingNote, out string? text) && text.Length > 0 ? [.. text.Split(',').Select(int.Parse)] : [];

    private static void SetArriving(GameState s, IEnumerable<int> ids)
    {
        var list = ids.Distinct().Order().ToList();
        if (list.Count == 0) s.Notes.Remove(ArrivingNote);
        else s.Notes[ArrivingNote] = string.Join(',', list);
    }

    /// <summary>The story finished something: slips that arrive because of it are put in line for tonight.</summary>
    public static void QueueStorySlips(GameState s, GameContent content, StoryUpdate update)
    {
        var arriving = Arriving(s);
        foreach (var slip in content.Story.Slips)
        {
            var t = slip.Arrives;
            if (t is null) continue;
            bool match = t.On switch
            {
                "afterObjective" => update.Completed.Any(o => o.Id == t.Id),
                "afterChapter" => update.ChaptersCompleted.Any(c => c.Id == t.Id),
                "chapterStart" => update.ChaptersCompleted.Any(c => content.Story.Chapter(c.Number + 1)?.Id == t.Id),
                _ => false,
            };
            if (match && s.Flags.GetValueOrDefault(Stats.SlipDelivered(slip.Id)) == 0 && Find(s, slip.Id) is null) arriving.Add(slip.Id);
        }
        SetArriving(s, arriving);
    }

    /// <summary>Night step 7: story slips in line arrive, and on Sunday night each open buyer sends a weekly one.</summary>
    public static IReadOnlyList<SlipInstance> Night(GameState s, GameContent content, int chapter, Pcg32 orders)
    {
        var waiting = Waiting(s).ToList();
        var arrived = new List<SlipInstance>();

        foreach (int id in Arriving(s).Order())
        {
            var def = content.Story.Slip(id);
            if (def is null || waiting.Any(w => w.Id == id)) continue;
            var slip = new SlipInstance(def.Id, false, def.Lines, def.Note, def.Clue, def.RewardCoins, def.Friendship ?? new Dictionary<string, int>());
            waiting.Add(slip);
            arrived.Add(slip);
        }
        SetArriving(s, []);

        if (s.Date.Weekday == Weekday.Sunday)
        {
            if (chapter >= 3)
            {
                // From Chapter 3 the village pools its orders: one larger slip a week with 2 to 4 addresses.
                // After the commercial ending the village orders every other week and the distributor sends a collection;
                // after the cooperative ending the weekly co-op order is twice the size.
                int ending = s.Flags.GetValueOrDefault("ending");
                int week = s.Date.DayIndex / 7;
                bool villageWeek = ending != 1 || week % 2 == 0;
                var pooled = villageWeek && waiting.Count < content.Rules.SlipWaitingCap ? RollPooled(s, content, OpenBuyers(s, chapter), orders, ending == 2 ? 2 : 1) : null;
                if (pooled is not null)
                {
                    waiting.Add(pooled);
                    arrived.Add(pooled);
                }
                if (ending == 1 && waiting.Count < content.Rules.SlipWaitingCap && RollCollection(s, content, orders) is { } collection)
                {
                    waiting.Add(collection);
                    arrived.Add(collection);
                }
            }
            else
            {
                foreach (var buyer in OpenBuyers(s, chapter))
                {
                    if (waiting.Count >= content.Rules.SlipWaitingCap) break; // unfilled ones wait; new weekly ones skip
                    var slip = Roll(s, content, buyer, orders);
                    if (slip is null) continue;
                    waiting.Add(slip);
                    arrived.Add(slip);
                }
            }
            if (s.Level(Buildings.Store) >= 4 && waiting.Count < content.Rules.SlipWaitingCap)
            {
                var extra = Roll(s, content, "school_cook", orders);
                if (extra is not null)
                {
                    waiting.Add(extra);
                    arrived.Add(extra);
                }
            }
            // The café's own weekly orders. Each waits alone, so unfilled ones never fill the box; after the commercial
            // ending they come every other week, like the rest of the village's.
            bool cafeWeek = s.Flags.GetValueOrDefault("ending") != 1 || (s.Date.DayIndex / 7) % 2 == 0;
            if (cafeWeek && s.Level(Buildings.Cafe) >= 4 && waiting.Count < content.Rules.SlipWaitingCap && waiting.All(w => w.Note != TeaRoomNote))
            {
                var flowers = CafeSlip(s, content, "sunflower", content.Rules.Perks.TeaRoomSunflowers, TeaRoomNote, WeeklyPercent);
                waiting.Add(flowers);
                arrived.Add(flowers);
            }
            if (cafeWeek && s.Level(Buildings.Cafe) >= 5 && waiting.Count < content.Rules.SlipWaitingCap && waiting.All(w => w.Note != ConservatoryNote))
            {
                var jam = CafeSlip(s, content, Jams[orders.NextInt(Jams.Length)], content.Rules.Perks.ConservatoryJars, ConservatoryNote,
                    content.Rules.Perks.ConservatoryPayPercent);
                waiting.Add(jam);
                arrived.Add(jam);
            }
        }

        Save(s, waiting);
        return arrived;
    }

    /// <summary>The buyers who send a weekly slip, from Chapter 2: the café when open, the school kitchen, the care centre; the shop from Chapter 3.</summary>
    public static IReadOnlyList<string> OpenBuyers(GameState s, int chapter)
    {
        var list = new List<string>();
        if (s.Level(Buildings.Cafe) >= 2) list.Add("cafe_owner");
        if (chapter >= 2) list.Add("school_cook");
        if (chapter >= 2) list.Add("care_worker");
        if (chapter >= 3) list.Add("shopkeeper");
        return list;
    }

    private static readonly string[] Fallback = ["lettuce", "potato", "carrot"];

    private static readonly string[] Jams = ["jam_strawberry", "jam_blueberry"];

    public const string TeaRoomNote = "The tea room's weekly sunflowers.", ConservatoryNote = "The conservatory café's weekly jam.";

    /// <summary>The Garden terrace (café Lv3): what the café asks for is bigger, rounded up. Others are unchanged.</summary>
    private static int OrderSize(GameState s, GameContent content, string buyer, int quantity) =>
        buyer == "cafe_owner" && s.Level(Buildings.Cafe) >= 3 ? (quantity * content.Rules.Perks.CafeTerracePercent + 99) / 100 : quantity;

    /// <summary>A café order for one thing: the tea room's flowers or the conservatory's jam.</summary>
    private static SlipInstance CafeSlip(GameState s, GameContent content, string item, int quantity, string note, int payPercent)
    {
        var lines = new List<SlipLineDef> { new(item, quantity, "cafe_owner") };
        int id = Math.Max(30, s.Flags.GetValueOrDefault(NextRecurringId, 30));
        id = Math.Max(id, Waiting(s).Select(w => w.Id).DefaultIfEmpty(0).Max() + 1);
        s.Flags[NextRecurringId] = id + 1;
        return new SlipInstance(id, true, lines, note, null, Reward(s, content, lines, payPercent),
            new Dictionary<string, int> { ["cafe_owner"] = content.Friendship.Delivery });
    }

    /// <summary>The notes a pooled slip carries, in turn: the clues that all the orders come from many hands but one plan.</summary>
    public static readonly IReadOnlyList<string> PooledNotes =
    [
        "Same paper again. Someone's ruled the columns by hand.",
        "One line is crossed out and rewritten in a different pen: '12 carrots' became '14 carrots (growing boys)'.",
        "Some of these quantities are tiny. Two potatoes? For a business?",
        "The delivery note says 'consolidated order, thank you for your patience'.",
    ];

    /// <summary>One slip with 2 to 4 addresses (the open buyers), a line or two each, on identical paper.</summary>
    public static SlipInstance? RollPooled(GameState s, GameContent content, IReadOnlyList<string> buyers, Pcg32 rng, int scale = 1)
    {
        if (buyers.Count == 0) return null;
        int count = Math.Min(buyers.Count, 2 + rng.NextInt(3));
        var chosen = buyers.OrderBy(_ => rng.NextInt(1000)).Take(count).ToList();

        var lines = new List<SlipLineDef>();
        foreach (string buyer in chosen)
        {
            var pool = content.Residents[buyer].Likes.Where(i => content.Items.TryGetValue(i, out var d) && d.Kind is ItemKind.Produce or ItemKind.Gathered).ToList();
            if (pool.Count == 0) pool = [.. Fallback];
            lines.Add(new SlipLineDef(pool[rng.NextInt(pool.Count)], OrderSize(s, content, buyer, (2 + rng.NextInt(7)) * scale), buyer));
        }

        int id = Math.Max(30, s.Flags.GetValueOrDefault(NextRecurringId, 30));
        id = Math.Max(id, Waiting(s).Select(w => w.Id).DefaultIfEmpty(0).Max() + 1);
        s.Flags[NextRecurringId] = id + 1;

        string note = PooledNotes[(s.Date.DayIndex / 7) % PooledNotes.Count];
        var friendship = chosen.ToDictionary(b => b, _ => content.Friendship.Delivery);
        return new SlipInstance(id, true, lines, note, null, Reward(s, content, lines), friendship);
    }

    /// <summary>A weekly slip rolled from the buyer's likes: 4 to 10 items on one or two lines.</summary>
    public static SlipInstance? Roll(GameState s, GameContent content, string buyer, Pcg32 rng)
    {
        if (!content.Residents.TryGetValue(buyer, out var resident)) return null;

        var pool = resident.Likes.Where(i => content.Items.TryGetValue(i, out var d) && d.Kind is ItemKind.Produce or ItemKind.Gathered).ToList();
        if (pool.Count == 0) pool = [.. Fallback];

        int total = 4 + rng.NextInt(7);
        int lines = pool.Count > 1 && total >= 6 ? 2 : 1;
        var picks = new List<string>();
        while (picks.Count < lines) { string pick = pool[rng.NextInt(pool.Count)]; if (!picks.Contains(pick)) picks.Add(pick); }

        var defs = new List<SlipLineDef>();
        int left = total;
        for (int i = 0; i < picks.Count; i++)
        {
            int qty = i == picks.Count - 1 ? left : Math.Max(1, left / 2);
            defs.Add(new SlipLineDef(picks[i], OrderSize(s, content, buyer, qty), buyer));
            left -= qty;
        }

        int id = Math.Max(30, s.Flags.GetValueOrDefault(NextRecurringId, 30));
        id = Math.Max(id, Waiting(s).Select(w => w.Id).DefaultIfEmpty(0).Max() + 1);
        s.Flags[NextRecurringId] = id + 1;

        int reward = Reward(s, content, defs);
        return new SlipInstance(id, true, defs, $"A weekly order for {resident.Name.ToLowerInvariant()}.", null, reward,
            new Dictionary<string, int> { [buyer] = content.Friendship.Delivery });
    }

    /// <summary>The distributor's weekly collection after the commercial ending: 20 to 40 of what you grow most, wholesale +20%, no penalty if unfilled.</summary>
    public static SlipInstance? RollCollection(GameState s, GameContent content, Pcg32 rng)
    {
        var crops = content.Crops.Keys
            .Select(id => (Id: id, Harvested: s.Flags.GetValueOrDefault(Stats.HarvestOf(id))))
            .OrderByDescending(x => x.Harvested).ThenBy(x => x.Id, StringComparer.Ordinal).Take(3).ToList();
        if (crops.Count == 0) return null;

        int total = 20 + rng.NextInt(21);
        var lines = new List<SlipLineDef>();
        int left = total;
        for (int i = 0; i < crops.Count; i++)
        {
            int qty = i == crops.Count - 1 ? left : Math.Max(1, left / (crops.Count - i + 1));
            lines.Add(new SlipLineDef(crops[i].Id, qty, Distributor));
            left -= qty;
        }

        int id = Math.Max(30, s.Flags.GetValueOrDefault(NextRecurringId, 30));
        id = Math.Max(id, Waiting(s).Select(w => w.Id).DefaultIfEmpty(0).Max() + 1);
        s.Flags[NextRecurringId] = id + 1;

        long sum = 0;
        foreach (var l in lines) sum += (long)content.Item(l.Item).Wholesale * l.Quantity;
        return new SlipInstance(id, true, lines, "The distributor's weekly collection. No penalty if it goes unfilled.", null,
            PricingService.RoundDivide(sum * 120, 100), new Dictionary<string, int>());
    }

    public const string Distributor = "distributor";

    private const int WeeklyPercent = 140;

    /// <summary>Σ(wholesale × quantity) × 1.4, and ×1.2 more with the Co-op depot at level 3 (B19). Whole coins.</summary>
    public static int Reward(GameState s, GameContent content, IReadOnlyList<SlipLineDef> lines, int percent = WeeklyPercent)
    {
        long sum = 0;
        foreach (var l in lines) sum += (long)content.Item(l.Item).Wholesale * l.Quantity;
        long depot = s.Level(Buildings.Depot) >= 3 ? 120 : 100;
        return PricingService.RoundDivide(sum * percent * depot, 100 * 100);
    }

    // ---- packing and delivering ----

    private static HashSet<string> Packed(GameState s) =>
        s.Notes.TryGetValue(PackedNote, out string? text) && text.Length > 0 ? [.. text.Split(',')] : [];

    private static void SetPacked(GameState s, IEnumerable<string> keys)
    {
        var list = keys.Distinct().Order(StringComparer.Ordinal).ToList();
        if (list.Count == 0) s.Notes.Remove(PackedNote);
        else s.Notes[PackedNote] = string.Join(',', list);
    }

    public static bool IsPacked(GameState s, int slip, string address) => Packed(s).Contains($"{slip}.{address}");

    /// <summary>How many of an item are set aside in crates already packed (for any slip).</summary>
    private static int Reserved(GameState s, string item, int exceptSlip, string exceptAddress)
    {
        int n = 0;
        foreach (string key in Packed(s))
        {
            var bits = key.Split('.', 2);
            if (bits.Length != 2 || !int.TryParse(bits[0], out int id)) continue;
            if (id == exceptSlip && bits[1] == exceptAddress) continue;
            var slip = Find(s, id);
            if (slip is null) continue;
            n += slip.Lines.Where(l => l.Address == bits[1] && l.Item == item).Sum(l => l.Quantity);
        }
        return n;
    }

    /// <summary>Packs (or unpacks) the crate for one address. A crate needs all of its lines, not already set aside.</summary>
    public static ActionResult TogglePack(GameState s, GameContent content, int slipId, string address)
    {
        var slip = Find(s, slipId);
        if (slip is null) return ActionResult.Refused("That slip isn't in the box any more.");
        if (!slip.Addresses.Contains(address)) return ActionResult.Refused("That address isn't on the slip.");

        var packed = Packed(s);
        string key = $"{slipId}.{address}";
        if (packed.Remove(key))
        {
            SetPacked(s, packed);
            return ActionResult.DoneWithNote("Crate unpacked.");
        }

        var missing = new List<string>();
        foreach (var line in slip.Lines.Where(l => l.Address == address))
        {
            int have = s.Inventory.CountEverywhere(line.Item) - Reserved(s, line.Item, slipId, address);
            if (have < line.Quantity) missing.Add($"{line.Quantity - Math.Max(0, have)} more {content.Item(line.Item).Name.ToLowerInvariant()}");
        }
        if (missing.Count > 0) return ActionResult.Refused($"This crate still needs {string.Join(" and ", missing)}.");

        packed.Add(key);
        SetPacked(s, packed);
        return ActionResult.DoneWithNote("Crate packed.");
    }

    public static int PackedCount(GameState s, SlipInstance slip) => slip.Addresses.Count(a => IsPacked(s, slip.Id, a));

    /// <summary>The mill estate's flour wagon (mill Lv5) takes a slip straight from the satchel and shed.</summary>
    public static bool ByWagon(GameState s) => s.Level(Buildings.Mill) >= 5;

    /// <summary>What the wagon is short of, leaving alone whatever is packed in crates for other slips.</summary>
    private static List<string> WagonShort(GameState s, GameContent content, SlipInstance slip)
    {
        var missing = new List<string>();
        foreach (var item in slip.Lines.GroupBy(l => l.Item))
        {
            int need = item.Sum(l => l.Quantity);
            int have = Math.Max(0, s.Inventory.CountEverywhere(item.Key) - ReservedByOthers(s, item.Key, slip.Id));
            if (have < need) missing.Add($"{need - have} more {content.Item(item.Key).Name.ToLowerInvariant()}");
        }
        return missing;
    }

    private static int ReservedByOthers(GameState s, string item, int slipId) =>
        Waiting(s).Where(other => other.Id != slipId)
            .Sum(other => other.Lines.Where(l => l.Item == item && IsPacked(s, other.Id, l.Address)).Sum(l => l.Quantity));

    /// <summary>Whether the slip can go now: every crate packed, or the wagon has all it needs.</summary>
    public static bool CanSend(GameState s, GameContent content, SlipInstance slip) =>
        ByWagon(s) ? WagonShort(s, content, slip).Count == 0 : PackedCount(s, slip) == slip.Addresses.Count;

    /// <summary>"Set off with the cart" (every crate packed) or "Send the flour wagon". Takes the items, pays, adds friendship.</summary>
    public static ActionResult Deliver(GameState s, GameContent content, int slipId, out SlipDelivery delivery)
    {
        delivery = default;
        var slip = Find(s, slipId);
        if (slip is null) return ActionResult.Refused("That slip isn't in the box any more.");

        if (ByWagon(s))
        {
            var missing = WagonShort(s, content, slip);
            if (missing.Count > 0) return ActionResult.Refused($"The wagon still needs {string.Join(" and ", missing)}.");
        }
        else
        {
            int packed = PackedCount(s, slip), total = slip.Addresses.Count;
            if (packed < total) return ActionResult.Refused($"Pack every crate first: {packed} of {total} are ready.");
        }

        foreach (var line in slip.Lines)
        {
            if (s.Inventory.CountEverywhere(line.Item) < line.Quantity)
                return ActionResult.Refused($"You no longer have enough {content.Item(line.Item).Name.ToLowerInvariant()}.");
        }

        foreach (var line in slip.Lines) InventoryService.Take(s.Inventory, line.Item, line.Quantity);
        s.Wallet.Earn(slip.RewardCoins, Records.CoinFlow.Orders);

        var residents = new List<string>();
        foreach (string address in slip.Addresses)
        {
            if (!content.Residents.TryGetValue(address, out var r)) continue;
            int pts = slip.Friendship.TryGetValue(address, out int p) ? p : content.Friendship.Delivery;
            var state = s.Resident(address);
            state.Met = true;
            FriendshipService.Add(state, pts, content);
            residents.Add(r.Name);
        }

        var packedKeys = Packed(s);
        packedKeys.RemoveWhere(k => k.StartsWith($"{slipId}.", StringComparison.Ordinal));
        SetPacked(s, packedKeys);
        Save(s, Waiting(s).Where(x => x.Id != slipId));

        s.Flags[Stats.SlipDelivered(slipId)] = 1;
        if (slip.Recurring) Stats.Bump(s, Stats.Recurring);
        delivery = new SlipDelivery(slip.RewardCoins, residents, slip.Clue);
        return ActionResult.DoneWithNote($"Delivered! +{slip.RewardCoins} coins.");
    }
}
