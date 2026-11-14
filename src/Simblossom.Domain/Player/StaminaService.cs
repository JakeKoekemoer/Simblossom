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
        if (cost <= 0) return ActionResult.Done;
        if (stamina.IsWornOut) return ActionResult.Refused(content.Stamina.WornOutMessage);

        stamina.Current = Math.Max(0, stamina.Current - cost);
        return ActionResult.Done;
    }

    /// <summary>Can the action be started at all?</summary>
    public static ActionResult Check(Stamina stamina, GameContent content) =>
        stamina.IsWornOut ? ActionResult.Refused(content.Stamina.WornOutMessage) : ActionResult.Done;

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
    }

    /// <summary>A farmhouse upgrade raises the maximum; the bar keeps what it had.</summary>
    public static void SetFarmhouseLevel(Stamina stamina, int farmhouseLevel, GameContent content)
    {
        stamina.Max = Max(farmhouseLevel, content);
        stamina.Current = Math.Min(stamina.Current, stamina.Max);
    }

    /// <summary>"Stamina 64 / 100": always numbers and words, never colour alone.</summary>
    public static string Words(Stamina stamina) => $"Stamina {stamina.Current} / {stamina.Max}";
}
