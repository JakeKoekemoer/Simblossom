using Simblossom.Contracts;
using Simblossom.Domain.Tips;

namespace Simblossom.Engine;

/// <summary>The guided walkthrough: what the player is being asked to do now, and what the game's own events count as doing it.</summary>
public sealed partial class GameSession
{
    private TutorialStepInfo? Info(TutorialStepDef? step) => step is null
        ? null
        : new TutorialStepInfo(TutorialService.Number(State.Flags), Content.Tutorial.Steps.Count, step.Id, Say(step.Title), Say(step.Text), step.Wait, step.Focus, step.Camera, step.Position, step.Button, step.Screen, step.Minimise, step.Speaker, step.Reply is null ? null : Say(step.Reply), State.Player.Name, step.LightAll);

    /// <summary>The step to show now, or null when the walkthrough is not running (finished, skipped, or a farm that never had it).</summary>
    public TutorialStepInfo? TutorialStep => Info(TutorialService.Current(Content.Tutorial.Steps, State.Flags));

    public bool TutorialActive => TutorialService.Number(State.Flags) != 0;

    /// <summary>True on the practice farm: no story, no order slips, nothing for sale; it is never saved.</summary>
    public bool IsPractice => PracticeFarm.IsPractice(State.Flags);

    /// <summary>The screen reports that the player did something. Returns true when that moved the walkthrough on.</summary>
    public bool Signal(string kind)
    {
        int from = TutorialService.Number(State.Flags);
        if (!TutorialService.Signal(Content.Tutorial.Steps, State.Flags, kind)) return false;
        AfterTutorialMove(from);
        return true;
    }

    /// <summary>Puts the walkthrough on a given step (1-based; 0 ends it). For set-up in the Debug build and for tests.</summary>
    public void TutorialJumpTo(int number)
    {
        int from = TutorialService.Number(State.Flags);
        if (number <= 0) State.Flags.Remove(TutorialService.StepFlag);
        else State.Flags[TutorialService.StepFlag] = Math.Min(number, Content.Tutorial.Steps.Count);
        AfterTutorialMove(from, give: number > 0 && number > from);
    }

    private CommandResult DoTutorialSignal(string kind)
    {
        Signal(kind);
        return CommandResult.Done;
    }

    private CommandResult DoTutorialNext()
    {
        Signal(TutorialService.Next);
        return CommandResult.Done;
    }

    private CommandResult DoTutorialSkipStep()
    {
        int from = TutorialService.Number(State.Flags);
        if (TutorialService.SkipStep(Content.Tutorial.Steps, State.Flags)) AfterTutorialMove(from);
        return CommandResult.Done;
    }

    private CommandResult DoTutorialSkip()
    {
        TutorialService.Skip(State.Flags);
        AfterTutorialMove(0, give: false);
        return CommandResult.Done;
    }

    private CommandResult DoTutorialStart()
    {
        if (Content.Tutorial.Steps.Count == 0) return CommandResult.Refused("There is no walkthrough to play.");
        TutorialService.Start(State.Flags);
        AfterTutorialMove(0);
        return CommandResult.Done;
    }

    /// <summary>The walkthrough moved from step <paramref name="from"/> (0 = not running): hand over what the steps entered or passed give, and tidy up when it ended.</summary>
    private void AfterTutorialMove(int from, bool give = true)
    {
        if (!TutorialActive)
        {
            // What the walkthrough taught need not be taught again by a tip card.
            foreach (string tip in Content.Tutorial.CompletesTips) State.Flags[TipService.FlagFor(tip)] = 1;
        }
        string? given = null;
        if (give)
        {
            int to = TutorialActive ? TutorialService.Number(State.Flags) : Content.Tutorial.Steps.Count;
            given = TutorialGrants.Apply(State, Content, Content.Tutorial.Steps, from, to);
            if (given is not null)
            {
                Raise(new CoinsChanged(State.Wallet.Coins));
                Raise(new StaminaChanged(State.Player.Stamina.Current, State.Player.Stamina.Max));
            }
        }
        Touch();
        Raise(new TutorialChanged(TutorialStep));
        if (given is not null) Raise(new ToastEvent(given)); // after the step change, so the screen's cheer does not cover it
    }

    /// <summary>The game's own events count as doing what the walkthrough asks (clearing, planting, watering, the night…).</summary>
    private void TutorialFrom(IGameEvent e)
    {
        if (!TutorialActive) return;
        string? kind = e switch
        {
            Arrived a when a.Target.Kind == TargetId.Building && a.Target.Key == "cottage" => "arrived.building.cottage",
            Arrived a when a.Target.Kind == TargetId.Plot => "arrived.plot",
            Arrived a when a.Target.Kind == TargetId.Decor => "arrived.decor",
            Arrived a when a.Target.Kind == TargetId.Pond => "arrived.pond",
            PlotCleared => "plot.cleared",
            Planted => "planted",
            Watered => "watered",
            Harvested => "harvested",
            DayEnded => "slept",
            SatDown => "sat",
            StoodUp => "stood",
            StaminaChanged c when State.Player.Sitting && c.Current >= c.Max => "rested",
            DecorationPlaced => "decor.placed",
            Cooked => "cooked",
            Sold => "sold",
            Bought => "bought",
            BuildingBooked => "upgrade.booked",
            CastStarted => "cast",
            BiteStarted => "bite",
            FishCaught => "caught",
            FishKept => "fish.kept",
            StallStocked { IsFish: true } => "stall.fish",
            MarketOpened => "market.opened",
            ToolSelected { Tool: Tool.Hoe } => "tool.hoe",
            ToolSelected { Tool: Tool.Seeds } => "tool.seeds",
            ToolSelected { Tool: Tool.WateringCan } => "tool.can",
            ToolSelected { Tool: Tool.Basket } => "tool.basket",
            _ => null,
        };
        if (kind is not null) Signal(kind);
    }
}
