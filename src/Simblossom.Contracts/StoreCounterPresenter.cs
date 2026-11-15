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
}
