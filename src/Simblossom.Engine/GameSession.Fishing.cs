using Simblossom.Contracts;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;
using Simblossom.Engine.Fishing;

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

    private FishingSession? _fishing;

    /// <summary>The cast, wait, bite and reel (SB-10). The farm screen reads its snapshot every frame while it is active.</summary>
    public FishingSession Fishing => _fishing ??= new FishingSession(Content.Fish, Raise);

    /// <summary>Is a line out (casting, waiting, a bite or a reel)?</summary>
    public bool FishingActive => _fishing is { Active: true };

    /// <summary>Set by the App from Settings: a taller catch zone and a slower fish (Reduced effects).</summary>
    public bool FishingReducedEffects { get; set; }

    private CommandResult DoCastLine()
    {
        if (State.Tools.RodLevel < 1) return CommandResult.Refused("You need a rod");
        if (World?.Layout.Pond is null) return CommandResult.Refused("There is no pond here.");

        if (TryWalkFirst(new TargetId(TargetId.Pond), new CastLine(), out var walking)) return walking;
        if (Fishing.Active) return CommandResult.Refused("Your line is already out.");

        _holdingRod = true;
        Fishing.Cast(new FishingContext(State.Date.Season, State.Forecast.Today.Kind, State.Tools.RodLevel,
            State.Pace == Domain.Content.Pace.Relaxed, FishingReducedEffects, State.Rng.Get(RngStreams.Fishing)));
        return CommandResult.Done;
    }

    private CommandResult DoTapBite() =>
        Fishing.TapBite() ? CommandResult.Done : CommandResult.Refused("Nothing is biting.");

    private CommandResult DoHoldReel(bool held)
    {
        Fishing.HoldReel(held);
        return CommandResult.Done;
    }

    private CommandResult DoStopFishing() => Fishing.Interrupt() ? CommandResult.Done : CommandResult.Refused("There is nothing to reel in.");
}
