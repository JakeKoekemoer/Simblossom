using Simblossom.Domain.Economy;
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
    public FishingSession Fishing => _fishing ??= new FishingSession(Content.Fish, e =>
    {
        // The fish just landed waits to be kept or released (the Catch card, SB-13).
        if (e is FishCaught c) PendingCatch = new FishInstance(c.SpeciesId, c.LengthCm, new FishColour(c.Hue, c.Saturation, c.Lightness), c.PatternSeed, 0);
        Raise(e);
    });

    /// <summary>The fish just landed, until it is kept or released. Null when there is none.</summary>
    public FishInstance? PendingCatch { get; private set; }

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

    private CommandResult DoKeepCatch()
    {
        if (PendingCatch is not { } fish) return CommandResult.Refused("There is no fish to keep.");
        PendingCatch = null;
        var item = FishInventory.Keep(State.Inventory, fish);
        if (item is null)
        {
            Raise(new FishReleased(fish.SpeciesId, SatchelWasFull: true));
            return CommandResult.Refused(FishInventory.SatchelFull);
        }
        Raise(new FishKept(fish.SpeciesId, fish.LengthCm));
        RequestAutosave("fish");
        return CommandResult.Done;
    }

    private CommandResult DoReleaseCatch()
    {
        if (PendingCatch is not { } fish) return CommandResult.Refused("There is no fish to release.");
        PendingCatch = null;
        Raise(new FishReleased(fish.SpeciesId, SatchelWasFull: false));
        return CommandResult.Done;
    }

    private FishItem? FishAt(int index) => index >= 0 && index < State.Inventory.Fish.Count ? State.Inventory.Fish[index] : null;

    private CommandResult DoSellFish(int index)
    {
        if (FishAt(index) is not { } fish) return CommandResult.Refused("There is no such fish.");
        var sale = TransactionService.SellFish(State.Wallet, State.Inventory, fish, State.Date, Content, Charm.MultiplierPerMille);
        if (!sale.Result.Ok) return From(sale.Result);

        AddEarnings(sale.Coins);
        Raise(new Sold(fish.Fish.SpeciesId, 1, sale.Coins));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("sell");
        return new CommandResult(true, Note: $"Sold · +{sale.Coins} coins");
    }

    private CommandResult DoMoveFish(int index)
    {
        if (FishAt(index) is not { } fish) return CommandResult.Refused("There is no such fish.");
        return From(FishInventory.Move(State.Inventory, fish));
    }

    /// <summary>Spaces on the stall in use: stacks of goods plus one for each fish.</summary>
    private int StallSpacesUsed => State.StallStacks.Count + State.Inventory.Fish.Count(f => f.Place == FishPlace.Stall);

    private CommandResult DoStallPutFish(int index)
    {
        if (FishAt(index) is not { } fish) return CommandResult.Refused("There is no such fish.");
        if (fish.Place == FishPlace.Stall) return CommandResult.Refused("That fish is already on the stall.");
        if (StallSpacesUsed >= StallSpaces) return CommandResult.Refused("The stall is full. Take something off first.");
        fish.Place = FishPlace.Stall;
        FishInventory.Recount(State.Inventory);
        RequestAutosave("stall");
        return CommandResult.Done;
    }

    private CommandResult DoStallTakeFish(int index)
    {
        if (FishAt(index) is not { } fish || fish.Place != FishPlace.Stall) return CommandResult.Refused("That isn't on the stall.");
        var home = State.Inventory.Storage.Free > 0 ? FishPlace.Storage : State.Inventory.Satchel.Free > 0 ? FishPlace.Satchel : (FishPlace?)null;
        if (home is null) return CommandResult.Refused("No room in the shed or the satchel for that.");
        fish.Place = home.Value;
        FishInventory.Recount(State.Inventory);
        RequestAutosave("stall");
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
