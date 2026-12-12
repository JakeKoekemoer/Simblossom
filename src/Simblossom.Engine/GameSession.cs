using Simblossom.Domain.Story;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>
/// One running farm. Commands come in, Domain services do the work, events and a fresh snapshot go out
/// (SPEC §3.7, §4.3). Nothing outside the Engine changes <see cref="State"/>.
/// </summary>
public sealed partial class GameSession
{
    private GameSnapshot? _snapshot;
    private long _version;

    public GameSession(GameState state, GameContent content)
    {
        State = state;
        Content = content;
    }

    public GameState State { get; }

    public GameContent Content { get; private set; }

    /// <summary>Raised for everything that happens, in order.</summary>
    public event Action<IGameEvent>? EventRaised;

    /// <summary>Raised after a command or the night changed the state: time to save (SPEC §3.8).</summary>
    public event Action<string>? AutosaveRequested;

    /// <summary>The current published state. Rebuilt only after something changed.</summary>
    public GameSnapshot Snapshot => _snapshot ??= SnapshotBuilder.Build(this, _version);

    public long Version => _version;

    private readonly List<IGameEvent> _pendingEvents = [];
    private int _executing;

    public CommandResult Execute(ICommand command)
    {
        // Events raised while the command runs are held back until the state is marked as changed, so that
        // anything listening sees the new snapshot, never the one from before the command.
        _executing++;
        CommandResult result;
        try
        {
            result = KeepWaitingCatchBefore(command) ?? Dispatch(command);
        }
        finally
        {
            _executing--;
        }

        if (result.Ok)
        {
            RunStory();
            Touch();
            if (result.Note is not null) _pendingEvents.Add(new ToastEvent(result.Note));
        }
        else if (result.Reason is not null && !result.NeedsConfirmation)
        {
            _pendingEvents.Add(new ErrorEvent(result.Reason));
        }

        if (_executing == 0) FlushEvents();
        return result;
    }

    private void FlushEvents()
    {
        while (_pendingEvents.Count > 0)
        {
            var batch = _pendingEvents.ToArray();
            _pendingEvents.Clear();
            foreach (var e in batch) EventRaised?.Invoke(e);
        }
    }

    private CommandResult Dispatch(ICommand command) => command switch
    {
        SelectTool c => DoSelectTool(c.Tool),
        SelectSeed c => DoSelectSeed(c.CropId),
        NextSeed => DoNextSeed(),
        UseTool c => DoUseTool(c.PlotId),
        ClearPlot c => DoClear(c.PlotId),
        PlantSeed c => DoPlant(c.PlotId, c.CropId),
        WaterPlot c => DoWater(c.PlotId),
        HarvestPlot c => DoHarvest(c.PlotId),
        DigUp c => DoDigUp(c.PlotId, c.Confirmed),
        CompostPlot c => DoCompost(c.PlotId),
        PlaceSprinkler c => DoPlaceSprinkler(c.PlotId, c.Kind),
        PickUpSprinkler c => DoPickUpSprinkler(c.PlotId),
        MoveStack c => From(InventoryService.MoveStack(State.Inventory, c.FromSatchel, c.ItemId, (Quality)c.Quality)),
        StoreAllProduce => DoStoreAll(),
        BuyItems c => DoBuy(c.Basket),
        SellStack c => DoSell(c.ItemId, (Quality)c.Quality),
        SellItems c => DoSellItems(c),
        SetPace c => DoSetPace((Pace)c.Pace),
        _ => DispatchMore(command),
    };

    /// <summary>Commands added by the other parts of this class (movement, the night, later phases).</summary>
    private partial CommandResult DispatchMore(ICommand command);

    /// <summary>Marks the state as changed so the next <see cref="Snapshot"/> is rebuilt (used after loading and by debug set-up).</summary>
    public void Touch()
    {
        _version++;
        _snapshot = null;
        _charm = null;
        NoteCharmLabel();
    }

#if SB_HOOKS
    /// <summary>Debug builds only (the "charm &lt;n&gt;" command): shows this score instead of the real one.</summary>
    public int? DebugCharmScore { get; set; }
#endif

    private Domain.Charm.CharmResult? _charm;
    private int _charmLabelIndex = -1;

    /// <summary>The farm's charm (SB-17), worked out from the state each time it changes, never kept as a running total.</summary>
    public Domain.Charm.CharmResult Charm
    {
        get
        {
            if (_charm is not null) return _charm;
            var input = CharmReader.Read(State, Content, World?.Layout);
            _charm = Domain.Charm.CharmService.Compute(input, Content.Charm);
#if SB_HOOKS
            // Debug only: "charm <n>" forces a score for screenshots by adding the difference to the Special line.
            if (DebugCharmScore is { } forced && forced != _charm.Score)
                _charm = Domain.Charm.CharmService.Compute(input with { SpecialValue = input.SpecialValue + forced - _charm.Score }, Content.Charm);
#endif
            if (_charmLabelIndex < 0) _charmLabelIndex = _charm.LabelIndex;
            return _charm;
        }
    }

    /// <summary>Raises <see cref="CharmChanged"/> when the label is not the one last seen. The first look only remembers it.</summary>
    private void NoteCharmLabel()
    {
        int before = _charmLabelIndex;
        var now = Charm;
        _charmLabelIndex = now.LabelIndex;
        if (before < 0 || before == now.LabelIndex) return;
        string oldLabel = Content.Charm.Labels[Math.Clamp(before, 0, Content.Charm.Labels.Count - 1)].Label;
        Raise(new CharmChanged(oldLabel, now.Label, now.LabelIndex > before));
    }

    internal void Raise(IGameEvent e)
    {
        TutorialFrom(e);
        if (_executing > 0) _pendingEvents.Add(e);
        else EventRaised?.Invoke(e);
    }

    internal void RequestAutosave(string why) => AutosaveRequested?.Invoke(why);

    internal static CommandResult From(ActionResult r) => new(r.Ok, r.Reason, r.NeedsConfirmation, r.Note);

    private void RaiseStamina() => Raise(new StaminaChanged(State.Player.Stamina.Current, State.Player.Stamina.Max));

    private Plot? Find(string plotId, out FieldState field, out CommandResult notFound)
    {
        var plot = State.FindPlot(plotId, out var f);
        field = f!;
        notFound = plot is null ? CommandResult.Refused("That plot isn't part of the farm.") : default;
        return plot;
    }

    // ---- tools and seeds ----

    private CommandResult DoSelectTool(Tool tool)
    {
        State.Tools.Selected = (ToolKind)tool;
        Raise(new ToolSelected(tool));
        return CommandResult.Done;
    }

    private CommandResult DoSelectSeed(string cropId)
    {
        if (!Content.Crops.ContainsKey(cropId)) return CommandResult.Refused("That isn't a seed.");
        if (State.Inventory.SeedCount(cropId) <= 0) return CommandResult.Refused(InventoryService.NoSeeds);
        State.Tools.SelectedSeed = cropId;
        return CommandResult.Done;
    }

    private CommandResult DoNextSeed()
    {
        var owned = State.Inventory.Seeds.Where(s => s.Value > 0).Select(s => s.Key).Order(StringComparer.Ordinal).ToList();
        if (owned.Count == 0) return CommandResult.Refused("You have no seeds. Buy them at the store counter.");
        int index = State.Tools.SelectedSeed is null ? -1 : owned.IndexOf(State.Tools.SelectedSeed);
        State.Tools.SelectedSeed = owned[(index + 1) % owned.Count];
        return CommandResult.Done;
    }

    /// <summary>The green button: the selected tool's job on this plot.</summary>
    private CommandResult DoUseTool(string plotId)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;

        // Not next to the plot yet: walk there first, then do the job on arrival (SPEC §3.5).
        if (TryWalkFirst(TargetId.ForPlot(plotId), new UseTool(plotId), out var walking)) return walking;

        var result = State.Tools.Selected switch
        {
            ToolKind.Hoe => plot.State == PlotState.Overgrown ? DoClear(plotId) : CommandResult.Refused("There is nothing here for the hoe. Use the plot card to dig a crop up."),
            ToolKind.Seeds => DoPlant(plotId, null),
            ToolKind.WateringCan => DoWater(plotId),
            _ => DoHarvest(plotId),
        };
        if (result.Ok) ApplyToolReach(plotId);
        return result;
    }

    // ---- plots ----

    private CommandResult DoClear(string plotId)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;
        if (plot.State != PlotState.Overgrown) return CommandResult.Refused(PlotService.NoWeeds);

        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        PlotService.Clear(plot, Content);
        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.ClearWeeds, State.Pace, Content), Content);
        Raise(new PlotCleared(plotId));
        Stats.Bump(State, Stats.Cleared);
        RaiseStamina();
        return CommandResult.Done;
    }

    private CommandResult DoPlant(string plotId, string? cropId)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;

        cropId ??= State.Tools.SelectedSeed;
        if (cropId is null || !Content.Crops.TryGetValue(cropId, out var crop)) return CommandResult.Refused("Pick a seed first.");
        if (plot.State == PlotState.Overgrown) return CommandResult.Refused(PlotService.ClearFirst);
        if (plot.State == PlotState.Planted) return CommandResult.Refused(PlotService.AlreadyPlanted);
        if (SprinklerService.At(State, plotId) is not null) return CommandResult.Refused(SprinklerService.InTheWay);
        if (State.Inventory.SeedCount(cropId) <= 0) return CommandResult.Refused(InventoryService.NoSeeds);

        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        // Greenhouse Lv4 "Potting yard": seedlings in its beds start two days ahead.
        int headStart = plot.Indoor && State.Level(Buildings.Greenhouse) >= 4 ? 2 : 0;
        var planted = PlotService.Plant(plot, crop, State.Date.Season, Content, headStart);
        if (!planted.Ok) return From(planted);

        InventoryService.UseSeed(State.Inventory, cropId);
        if (State.Inventory.SeedCount(cropId) == 0 && State.Tools.SelectedSeed == cropId)
        {
            // Out of this seed: move the chip to another owned seed, if any.
            State.Tools.SelectedSeed = State.Inventory.Seeds.Keys.Order(StringComparer.Ordinal).FirstOrDefault();
        }
        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.Plant, State.Pace, Content), Content);
        Raise(new Planted(plotId, cropId));
        Stats.Bump(State, Stats.Planted);
        RaiseStamina();
        return From(planted);
    }

    private CommandResult DoWater(string plotId)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;
        if (plot.State == PlotState.Overgrown) return CommandResult.Refused(WaterService.WeedsInTheWay);
        if (plot.Water >= Content.Farming.Water.Full) return CommandResult.Refused(WaterService.AlreadyFull);

        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        WaterService.Water(plot, Content);
        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.Water, State.Pace, Content, State.Tools.CanLevel), Content);
        Raise(new Watered(plotId));
        Stats.Bump(State, Stats.Watered);
        RaiseStamina();
        return CommandResult.Done;
    }

    private CommandResult DoHarvest(string plotId)
    {
        var plot = Find(plotId, out var field, out var notFound);
        if (plot is null) return notFound;
        if (plot.State != PlotState.Planted) return CommandResult.Refused(PlotService.NothingPlanted);
        if (!plot.IsReady(Content)) return CommandResult.Refused(PlotService.NotReady);

        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        bool greenhouseBonus = plot.Indoor && State.Level(Buildings.Greenhouse) >= 5 && plot.Crop!.CropId is "tomato" or "corn" or "pumpkin";
        var offer = HarvestService.Prepare(plot, Content, State.Pace, field.FenceLevel, State.Rng.Get(RngStreams.Yield),
            nearBeehive: IsNearBeehive(plot), greenhouseBonus: greenhouseBonus);
        if (!offer.Result.Ok) return From(offer.Result);

        // No room anywhere: refused, and the crop stays ready (never lost).
        var added = InventoryService.Add(State.Inventory, offer.ItemId, offer.Quality, offer.Quantity);
        if (!added.Result.Ok) return From(added.Result);

        var done = PlotService.CompleteHarvest(plot, Content);
        if (done.CropScraps > 0) InventoryService.Add(State.Inventory, "crop_scrap", Quality.Standard, done.CropScraps);

        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.Harvest, State.Pace, Content), Content);
        Raise(new Harvested(plotId, offer.ItemId, (QualityLevel)offer.Quality, offer.Quantity));
        State.Wallet.Ledger.Harvested(offer.ItemId, offer.Quantity);
        Stats.Bump(State, Stats.Harvest);
        Stats.Bump(State, Stats.HarvestOf(offer.ItemId), offer.Quantity);
        RaiseStamina();
        return From(added.Result);
    }

    private CommandResult DoDigUp(string plotId, bool confirmed)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;

        if (confirmed)
        {
            var tired = StaminaService.Check(State.Player.Stamina, Content);
            if (!tired.Ok && plot.State == PlotState.Planted) return From(tired);
        }

        var dug = PlotService.DigUp(plot, Content, confirmed);
        if (!dug.Result.Ok) return From(dug.Result);

        if (dug.CropScraps > 0) InventoryService.Add(State.Inventory, "crop_scrap", Quality.Standard, dug.CropScraps);
        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.DigUp, State.Pace, Content), Content);
        Raise(new DugUp(plotId));
        RaiseStamina();
        return CommandResult.Done;
    }

    private CommandResult DoCompost(string plotId)
    {
        var plot = Find(plotId, out _, out var notFound);
        if (plot is null) return notFound;
        if (plot.State == PlotState.Overgrown) return CommandResult.Refused(SoilService.WeedsInTheWay);
        if (plot.RichBonus && SoilService.IsRich(plot, Content)) return CommandResult.Refused(SoilService.AlreadyRich);
        if (State.Inventory.CountEverywhere("compost") <= 0) return CommandResult.Refused("You have no compost. The store sells it.");

        InventoryService.Take(State.Inventory, "compost", 1);
        SoilService.Compost(plot, Content);
        Stats.Bump(State, Stats.Compost);
        Raise(new Composted(plotId));
        return new CommandResult(true, Note: "The soil is rich now: one more at the next harvest.");
    }

    /// <summary>Beehives arrive with the build menu (Phase 8); until then nothing is near one.</summary>
    internal Func<Plot, bool>? BeehiveCheck { get; set; }

    private bool IsNearBeehive(Plot plot) => BeehiveCheck?.Invoke(plot) ?? NearAHive(plot);

    // ---- inventory and store ----

    private CommandResult DoStoreAll()
    {
        var (moved, left) = InventoryService.StoreAllProduce(State.Inventory, Content);
        if (moved == 0 && left == 0) return CommandResult.Refused("There is no produce in your satchel.");
        if (moved == 0) return CommandResult.Refused(InventoryService.ShedFull);
        return new CommandResult(true, Note: left > 0 ? $"{moved} stored · {left} stayed: the shed is full" : $"{moved} stored in the shed");
    }

    private CommandResult DoBuy(IReadOnlyList<BasketEntry> basket)
    {
        var lines = basket.Select(b => new BasketLine(b.Id, b.IsSeed, b.Quantity)).ToList();
        int total = TransactionService.BasketTotal(lines, State.Date.Season, State.Level(Buildings.Store), Content, StorePriceOverrides());
        var result = TransactionService.Buy(State.Wallet, State.Inventory, lines, State.Date.Season, State.Level(Buildings.Store), Content, StorePriceOverrides());
        if (!result.Ok) return From(result);

        State.Tools.SelectedSeed ??= State.Inventory.Seeds.Keys.Order(StringComparer.Ordinal).FirstOrDefault();
        Raise(new Bought(total));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("purchase");
        return From(result);
    }

    /// <summary>Workshop Lv3 "Timber yard": timber costs 4.</summary>
    private Dictionary<string, int>? StorePriceOverrides() =>
        State.Level(Buildings.Workshop) >= 3 ? new Dictionary<string, int> { ["timber"] = 4 } : null;

    private CommandResult DoSell(string itemId, Quality quality)
    {
        var sale = TransactionService.SellStack(State.Wallet, State.Inventory, itemId, quality, State.Date, State.Level(Buildings.Store), Content, Charm.MultiplierPerMille);
        if (!sale.Result.Ok) return From(sale.Result);

        AddEarnings(sale.Coins);
        Raise(new Sold(itemId, sale.Quantity, sale.Coins));
        Stats.Bump(State, Stats.Sold, sale.Quantity);
        Stats.Bump(State, Stats.SoldOf(itemId), sale.Quantity);
        Raise(new CoinsChanged(State.Wallet.Coins));
        return new CommandResult(true, Note: $"Sold {sale.Quantity} · +{sale.Coins} coins");
    }

    private CommandResult DoSetPace(Pace pace)
    {
        State.Pace = pace;
        return new CommandResult(true, Note: pace == Pace.Relaxed ? "Relaxed pace: crops never wilt." : "Classic pace: dry crops lose freshness.");
    }
}
