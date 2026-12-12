using Simblossom.Domain.Story;
using Simblossom.Contracts;

namespace Simblossom.Engine;

public sealed partial class GameSession
{
    /// <summary>The task chip's text. The story runner takes this over in Phase 9.</summary>
    public Func<string>? TaskTextProvider { get; set; }

    /// <summary>Where later systems plug into the night pipeline.</summary>
    public NightHooks Night { get; } = new();

    /// <summary>The report of the last night, for the Morning summary screen.</summary>
    public NightReport? LastNight { get; private set; }

    public MorningSummary? LastMorningSummary { get; private set; }

    public string CurrentTaskText() => TaskTextProvider?.Invoke() ?? StoryTaskText();

    private partial CommandResult DispatchMore(ICommand command) => command switch
    {
        Sleep => _space is not null ? CommandResult.Refused("Head home to sleep.") : DoSleep(),
        WalkTo c => DoWalkTo(c.Target),
        WalkToPoint c => DoWalkToPoint(c.X, c.Y),
        Sit c => DoSit(c.Spot),
        StandUp => DoStandUp(),
        LeaveFarm => DoLeaveFarm(),
        EnterSpace c => DoEnterSpace(c.SpaceId),
        LeaveSpace => DoLeaveSpace(),
        GatherNode c => DoGatherNode(c.NodeId),
        TapChime c => DoTapChime(c.Index),
        TapVisitor => DoTapVisitor(),
        UpgradeFence c => DoUpgradeFence(c.FieldId),
        ChangeLook c => DoChangeLook(c.Look, c.Pronouns),
        _ => DispatchVillage(command),
    };

    /// <summary>Field upgrades (Appendix B6): one level at a time, price = plots x coins per plot, built at once.</summary>
    private CommandResult DoUpgradeFence(string fieldId)
    {
        if (!State.Fields.TryGetValue(fieldId, out var field) || field.Indoor) return CommandResult.Refused("That field isn't part of the farm.");
        if (field.FenceLevel >= Content.Fences.Count) return CommandResult.Refused("This field already has the best fence.");

        var next = Content.Fence(field.FenceLevel + 1);
        var paid = Simblossom.Domain.Economy.TransactionService.Pay(State.Wallet, next.CostPerPlot * field.Plots.Count);
        if (!paid.Ok) return From(paid);

        field.FenceLevel++;
        World?.Rebuild(State);
        Raise(new FenceUpgraded(fieldId, field.FenceLevel));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("upgrade");
        return new CommandResult(true, Note: $"{field.Name}: {next.Name} built. {next.Bonus}");
    }

    /// <summary>The day ends only when the player says so. Runs the night and publishes the Morning summary.</summary>
    private CommandResult DoSleep()
    {
        // Today's takings become "yesterday you earned N" on the Morning summary.
        Stats.Bump(State, Stats.Nights);
        State.Flags[EarnedYesterdayFlag] = EarnedToday;
        State.Flags.Remove(EarnedTodayFlag);
        if (State.Player.Sitting) StandNow(); // the bench scene ends (and a visitor leaves) before the night
#if SB_HOOKS
        DebugNightWatering();
#endif
        var report = NightRunner.Run(this);
#if SB_HOOKS
        DebugNightWatering();
#endif
        var summary = NightRunner.BuildSummary(this, report);
        LastNight = report;
        LastMorningSummary = summary;
        Raise(new StaminaChanged(State.Player.Stamina.Current, State.Player.Stamina.Max));
        Raise(new DayEnded(summary));
        return CommandResult.Done;
    }
}
