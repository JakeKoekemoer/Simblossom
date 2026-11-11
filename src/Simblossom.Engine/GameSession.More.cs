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

    public string CurrentTaskText() => TaskTextProvider?.Invoke() ?? "Clear the weeds and plant your first seeds";

    private partial CommandResult DispatchMore(ICommand command) => command switch
    {
        Sleep => DoSleep(),
        WalkTo c => DoWalkTo(c.Target),
        WalkToPoint c => DoWalkToPoint(c.X, c.Y),
        Sit => DoSit(),
        StandUp => DoStandUp(),
        _ => CommandResult.Refused($"The game doesn't know how to do that yet ({command.GetType().Name})."),
    };

    /// <summary>The day ends only when the player says so. Runs the night and publishes the Morning summary.</summary>
    private CommandResult DoSleep()
    {
        var report = NightRunner.Run(this);
        var summary = NightRunner.BuildSummary(this, report);
        LastNight = report;
        LastMorningSummary = summary;
        Raise(new StaminaChanged(State.Player.Stamina.Current, State.Player.Stamina.Max));
        Raise(new DayEnded(summary));
        return CommandResult.Done;
    }
}
