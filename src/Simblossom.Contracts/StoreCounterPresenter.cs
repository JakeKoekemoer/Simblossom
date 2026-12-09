namespace Simblossom.Contracts;

/// <summary>
/// SB-32: the words on the Store counter's Sell tab. The store buys produce and fish on weekdays only; at the weekend the market stall
/// takes them, so the screen says so instead of only refusing.
/// </summary>
public static class StoreCounterPresenter
{
    /// <summary>What the engine says when a sale is refused at the weekend (the same words as <c>TransactionService.WeekendSelling</c>).</summary>
    public const string WeekendRefusal = "The store buys produce and fish on weekdays. At the weekend, sell them at the market stall.";

    public static string SellHint(bool weekday) => weekday
        ? "The store pays the wholesale price. The market pays more on weekends."
        : "The store buys produce and fish on weekdays. Today the market stall will take them.";

    /// <summary>At the weekend the way forward is the stall, so its button is the green main action.</summary>
    public static bool StallIsMainAction(bool weekday) => !weekday;

    // ---- 31.3: selling from a list ----

    public const string ShedReason = "Bring it out of the shed into your satchel first.";

    /// <summary>The Sell list's rows: the satchel first, then the shed and the crop store, greyed out with the reason. Only what the store buys is listed.</summary>
    public static IReadOnlyList<SellRow> SellRows(InventorySnapshot inventory, bool weekday)
    {
        var rows = new List<SellRow>();
        Add(inventory.Satchel, SellSource.Satchel);
        Add(inventory.Storage, SellSource.Shed);
        Add(inventory.CropStacks, SellSource.CropStore);
        return rows;

        void Add(IReadOnlyList<StackSnapshot> stacks, SellSource where)
        {
            foreach (var stack in stacks.Where(s => s.SellValue > 0))
            {
                bool inSatchel = where == SellSource.Satchel;
                rows.Add(new SellRow(stack.ItemId, stack.Quality, stack.Name, stack.Quantity, stack.SellValue, where, inSatchel && weekday,
                    !inSatchel ? ShedReason : weekday ? null : WeekendRefusal, stack.Kind));
            }
        }
    }

    /// <summary>The fish the counter lists: the satchel's, and the shed's greyed out. The stall's are not the counter's business.</summary>
    public static IReadOnlyList<SellFishRow> SellFishRows(InventorySnapshot inventory, bool weekday) =>
        inventory.FishList.Where(f => f.Where != FishWhere.Stall)
            .Select(f => new SellFishRow(f, f.Where == FishWhere.Satchel && weekday,
                f.Where != FishWhere.Satchel ? ShedReason : weekday ? null : WeekendRefusal))
            .ToList();

    /// <summary>One more tap on a row: the basket never holds more than the satchel does.</summary>
    public static int NextQuantity(int held, int inBasket) => Math.Min(held, inBasket + 1);

    /// <summary>The "All" chip: the whole stack in the satchel.</summary>
    public static int AllQuantity(int held) => Math.Max(0, held);
}

public enum SellSource { Satchel, Shed, CropStore }

/// <summary>One row of the Sell list. <see cref="Id"/> tells the satchel's row from the shed's for the same item (automation ids and basket keys).</summary>
public sealed record SellRow(string ItemId, QualityLevel Quality, string Name, int Quantity, int SellValue, SellSource Where, bool Enabled, string? Reason, string Kind)
{
    public string Id => $"{Where.ToString().ToLowerInvariant()}.{ItemId}.{Quality}".ToLowerInvariant();
}

public sealed record SellFishRow(FishRow Fish, bool Enabled, string? Reason);
