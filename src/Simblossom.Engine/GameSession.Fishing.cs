using Simblossom.Contracts;
using Simblossom.Domain.Fishing;

namespace Simblossom.Engine;

/// <summary>Pond fishing (SB-9 onwards): the pond card's facts and the cast.</summary>
public sealed partial class GameSession
{
    /// <summary>How the pond looks today (still, raining, or something stirring), for the Pond card.</summary>
    public PondMood PondMood
    {
        get
        {
            var weather = State.Forecast.Today.Kind;
            return PondText.Mood(FishCatalog.RareStirring(Content.Fish, State.Date.Season, weather), weather);
        }
    }

    /// <summary>The rod's name in words ("Battered rod"), or null before it is found.</summary>
    public string? RodName => State.Tools.RodLevel > 0 ? Content.Fish.Rod(State.Tools.RodLevel)?.Name : null;

    private CommandResult DoCastLine()
    {
        if (State.Tools.RodLevel < 1) return CommandResult.Refused("You need a rod");
        if (World?.Layout.Pond is null) return CommandResult.Refused("There is no pond here.");

        if (TryWalkFirst(new TargetId(TargetId.Pond), new CastLine(), out var walking)) return walking;
        return CommandResult.Done; // the cast itself arrives with the mini-game (SB-10)
    }
}
