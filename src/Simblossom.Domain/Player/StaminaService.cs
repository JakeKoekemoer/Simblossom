using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;

namespace Simblossom.Domain.Player;

/// <summary>The things that cost stamina. Walking, talking, buying, selling, menus, the market, deliveries and crafting are free.</summary>
public enum StaminaAction
{
    Water,
    /// <summary>The Lv3 can watering a row of three: one cost for the whole row.</summary>
    WaterRow,
    ClearWeeds,
    /// <summary>A rock, a stump or a hedge bush.</summary>
    ClearDebris,
    /// <summary>A piece of starting clutter (SB-18).</summary>
    ClearClutter,
    Plant,
    Harvest,
    DigUp,
    /// <summary>Eggs, honey or apples.</summary>
    Collect,
}

public sealed class Stamina
{
    public Stamina(int current, int max)
    {
        Max = max;
        Current = Math.Clamp(current, 0, max);
    }

    public int Current { get; set; }

    public int Max { get; set; }

    /// <summary>Thousandths of a point carried over between bench ticks, so slow frames lose nothing.</summary>
    public int RefillRemainderMs { get; set; }

    /// <summary>SB-29: how many of the next tool actions that would cost stamina cost nothing (0 to 3). Earned by sitting on after the bar is full; cleared by sleep.</summary>
    public int RestedCharges { get; set; }

    /// <summary>Was the last <see cref="StaminaService.Spend"/> free (a free action, or paid for with a rested charge)? Lets a two-part action (the row of three) charge once.</summary>
    public bool LastSpendWasFree { get; private set; }

    internal void NoteSpend(bool free) => LastSpendWasFree = free;

    public bool IsFull => Current >= Max;

    public bool IsWornOut => Current <= 0;
}

/// <summary>Stamina (Appendix B12, owner decision D16): not a punishment, a pause to think.</summary>
public static class StaminaService
{
    /// <summary>100, plus 10 for every farmhouse level above the first.</summary>
    public static int Max(int farmhouseLevel, GameContent content) =>
        content.Stamina.BaseMax + content.Stamina.MaxPerFarmhouseLevel * (Math.Max(1, farmhouseLevel) - 1);

    /// <summary>The cost of an action. Relaxed pace pays half, rounded up.</summary>
    public static int Cost(StaminaAction action, Pace pace, GameContent content, int wateringCanLevel = 1)
    {
        var s = content.Stamina;
        int classic = action switch
        {
            StaminaAction.Water => wateringCanLevel >= 2 ? s.WaterCanLevel2 : s.Water,
            StaminaAction.WaterRow => s.WaterRowCanLevel3,
            StaminaAction.ClearWeeds => s.ClearWeeds,
            StaminaAction.ClearDebris => s.ClearDebris,
            StaminaAction.ClearClutter => s.ClearClutter,
            StaminaAction.Plant => s.Plant,
            StaminaAction.Harvest => s.Harvest,
            StaminaAction.DigUp => s.DigUp,
            StaminaAction.Collect => s.Collect,
            _ => 0,
        };
        return pace == Pace.Relaxed ? (classic + 1) / 2 : classic;
    }

    /// <summary>
    /// Pays for an action. Refused only at zero, with the worn-out message; with a little left the action still
    /// goes ahead and takes what remains, so the last bit of energy is never wasted.
    /// </summary>
    public static ActionResult Spend(Stamina stamina, int cost, GameContent content)
    {
        if (cost <= 0)
        {
            stamina.NoteSpend(true);
            return ActionResult.Done;
        }
        if (stamina.RestedCharges > 0)
        {
            // Rested: the action is free, and uses up one charge instead.
            stamina.RestedCharges--;
            stamina.NoteSpend(true);
            return ActionResult.Done;
        }
        stamina.NoteSpend(false);
        if (stamina.IsWornOut) return ActionResult.Refused(content.Stamina.WornOutMessage);

        stamina.Current = Math.Max(0, stamina.Current - cost);
        return ActionResult.Done;
    }

    /// <summary>Can the action be started at all?</summary>
    public static ActionResult Check(Stamina stamina, GameContent content) =>
        stamina.IsWornOut && stamina.RestedCharges <= 0 ? ActionResult.Refused(content.Stamina.WornOutMessage) : ActionResult.Done;

    /// <summary>The second part of an action that already paid its first part (watering a row): free when the first part was.</summary>
    public static ActionResult SpendRest(Stamina stamina, int extra, GameContent content) =>
        stamina.LastSpendWasFree ? ActionResult.Done : Spend(stamina, extra, content);

    /// <summary>SB-29: sets the buff. Refused while one is active, so it can never stack or be refreshed.</summary>
    public static bool GrantRested(Stamina stamina, int charges)
    {
        if (stamina.RestedCharges > 0 || charges <= 0) return false;
        stamina.RestedCharges = charges;
        return true;
    }

    /// <summary>
    /// Sitting on the bench: 15 points a second. The elapsed time comes from the App's animation clock; the game
    /// date never moves. Returns true once the bar is full (the farmer stands up).
    /// </summary>
    public static bool BenchRefill(Stamina stamina, int elapsedMilliseconds, GameContent content)
    {
        if (stamina.IsFull)
        {
            stamina.RefillRemainderMs = 0;
            return true;
        }

        int total = stamina.RefillRemainderMs + Math.Max(0, elapsedMilliseconds) * content.Stamina.BenchRefillPerSecond;
        stamina.Current = Math.Min(stamina.Max, stamina.Current + total / 1000);
        stamina.RefillRemainderMs = total % 1000;

        if (!stamina.IsFull) return false;
        stamina.RefillRemainderMs = 0;
        return true;
    }

    /// <summary>A night's sleep fills the bar.</summary>
    public static void Sleep(Stamina stamina)
    {
        stamina.Current = stamina.Max;
        stamina.RefillRemainderMs = 0;
        stamina.RestedCharges = 0;
    }

    /// <summary>A farmhouse upgrade raises the maximum; the bar keeps what it had.</summary>
    public static void SetFarmhouseLevel(Stamina stamina, int farmhouseLevel, GameContent content)
    {
        stamina.Max = Max(farmhouseLevel, content);
        stamina.Current = Math.Min(stamina.Current, stamina.Max);
    }

    /// <summary>"Stamina 64 / 100": always numbers and words, never colour alone.</summary>
    public static string Words(Stamina stamina) => $"Stamina {stamina.Current} / {stamina.Max}" + (stamina.RestedCharges > 0 ? $" · Rested ×{stamina.RestedCharges}" : "");
}
