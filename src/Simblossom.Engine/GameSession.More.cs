using Simblossom.Contracts;

namespace Simblossom.Engine;

public sealed partial class GameSession
{
    /// <summary>The task chip's text. The story runner takes this over in Phase 9.</summary>
    public Func<string>? TaskTextProvider { get; set; }

    public string CurrentTaskText() => TaskTextProvider?.Invoke() ?? "Clear the weeds and plant your first seeds";

    private partial CommandResult DispatchMore(ICommand command) => command switch
    {
        _ => CommandResult.Refused($"The game doesn't know how to do that yet ({command.GetType().Name})."),
    };
}
