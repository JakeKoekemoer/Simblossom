using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;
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
        if (e is FishCaught c) OnLanded(new FishInstance(c.SpeciesId, c.LengthCm, new FishColour(c.Hue, c.Saturation, c.Lightness), c.PatternSeed, 0));
        Raise(e);
    });

    private void OnLanded(FishInstance fish)
    {
        PendingCatch = fish;
        if (Content.Fish.Find(fish.SpeciesId) is { } landed) State.FishRecords.Landed(landed, State.Date);
    }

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
            State.Pace == Domain.Content.Pace.Relaxed, FishingReducedEffects, State.Rng.Get(RngStreams.Fishing), State.FishRecords.Luck(State.Date)));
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
        State.FishRecords.Kept(fish, Content.Fish);
        Raise(new FishKept(fish.SpeciesId, fish.LengthCm));
        RequestAutosave("fish");
        return CommandResult.Done;
    }

    /// <summary>
    /// 29.1: a landed fish is kept unless the player releases it, so whatever moves on keeps it first.
    /// Returns a refusal when the command would leave the fish behind, else null.
    /// </summary>
    private CommandResult? KeepWaitingCatchBefore(ICommand command)
    {
        // Keep and Release are the choice itself. The finger leaves the reel button after the Catch card has opened.
        if (PendingCatch is null || command is KeepCatch or ReleaseCatch or HoldReel or TapBite) return null;
        // Nowhere to put it: it goes on waiting, and a new cast is what would lose it.
        if (State.Inventory.Satchel.Free < 1) return command is CastLine ? CommandResult.Refused(FishInventory.SatchelFullWaiting) : null;
        DoKeepCatch();
        Touch();
        return null;
    }

    private static FishTierName TierName(FishTier tier) => (FishTierName)(int)tier;

    /// <summary>What the Catch card shows for the fish just landed (null when there is none).</summary>
    public CatchCardSnapshot? CatchCard
    {
        get
        {
            if (PendingCatch is not { } fish || Content.Fish.Find(fish.SpeciesId) is not { } def) return null;
            bool record = State.FishRecords.WouldBeRecord(def.Id, fish.LengthCm);
            var row = SnapshotBuilder.FishRow(0, new FishItem(fish, FishPlace.Satchel), State, Content, Charm.MultiplierPerMille);
            var w = Content.Fish.Words;
            var tier = TierName(def.Tier);
            return new CatchCardSnapshot(row, tier, CatchPresenter.TierWords(tier),
                CatchPresenter.LengthWords(fish.LengthCm, def.MinCm, def.MaxCm, record, w.TiddlerBelowPercent, w.GoodSizeFromPercent),
                CatchPresenter.PriceWords(row.StorePrice), record, def.Tier == FishTier.Legendary ? Content.Fish.Legendary.CatchLine : null);
        }
    }

    /// <summary>The Pond almanac: fourteen slots with the best catch of each, or a hint where it is not caught yet.</summary>
    public AlmanacSnapshot BuildAlmanac()
    {
        var slots = new List<AlmanacSlot>();
        foreach (var def in Content.Fish.Species)
        {
            var record = State.FishRecords.Find(def.Id);
            bool caught = record is { TimesCaught: > 0 };
            var colour = caught ? record!.BestColour : def.BaseColour;
            var seasons = def.Seasons.Select(s => s.ToString()).ToList();
            slots.Add(new AlmanacSlot(def.Id, def.Name, TierName(def.Tier), record is { Seen: true } || caught, caught, record?.TimesCaught ?? 0, record?.BestLengthCm ?? 0,
                colour.H, colour.S, colour.L, 0, def.FixedColours, def.Shape, Content.Fish.ArtKey(def), def.Note,
                CatchPresenter.Hint(seasons, def.Weather?.ToString()),
                def.Tier == FishTier.Legendary && State.FishRecords.LegendaryResting(State.Date)));
        }
        int count = slots.Count(s => s.Caught);
        return new AlmanacSnapshot(slots, count, slots.Count, $"{count} of {slots.Count} fish caught");
    }

    /// <summary>Night step: the news of a Legendary reaches the village, and a full almanac is framed (SB-13).</summary>
    internal void RunFishingNight(NightReport report)
    {
        var records = State.FishRecords;
        if (records.NewsPending)
        {
            records.NewsPending = false;
            var l = Content.Fish.Legendary;
            report.ExtraRows.Add(new MorningRow("ui/icons/friendship", l.NewsRow, "journal"));
            foreach (var (id, resident) in State.Residents)
                if (resident.Met && Content.Residents.ContainsKey(id)) FriendshipService.Add(resident, l.NewsFriendship, Content);
            StoryService.Enqueue(State, "golden_carp");
        }
        if (records.PrintPending && !records.PrintGiven)
        {
            records.PrintPending = false;
            records.PrintGiven = true;
            if (Content.Items.ContainsKey("framed_print"))
            {
                var added = InventoryService.AddToStorageFirst(State.Inventory, "framed_print", Quality.Standard, 1);
                if (!added.Result.Ok) InventoryService.Add(State.Inventory, "framed_print", Quality.Standard, 1);
            }
            report.ExtraRows.Add(new MorningRow("props/decor_framed_print", Content.Fish.Legendary.PrintRow, "farm"));
        }
    }

    /// <summary>Debug builds: a fish of this species lands now, with the Catch card to follow. Not a rule; it never touches the "fishing" stream.</summary>
    public bool DebugCatch(string speciesId)
    {
        if (Content.Fish.Find(speciesId) is not { } def) return false;
        var fish = FishRoller.RollSpecies(def, new Domain.Rng.Pcg32(Domain.Rng.Pcg32.Seeded((ulong)(State.FishRecords.CatchesSinceLegendary + 1) * 7919UL, 3).State));
        OnLanded(fish);
        Raise(new FishCaught(fish.SpeciesId, fish.LengthCm, fish.Colour.H, fish.Colour.S, fish.Colour.L, fish.PatternSeed));
        return true;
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
        Raise(new StallStocked(IsFish: true));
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
