using Simblossom.Domain.Fishing;
using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Market;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;

namespace Simblossom.Engine;

/// <summary>The village: residents, friendship and the market stall (Appendix B10, B20).</summary>
public sealed partial class GameSession
{
    public const string ChapterFlag = "chapter";
    public const string MarketOpenedFlag = "market.opened";

    /// <summary>The story chapter (Prologue = 0 .. Chapter 5). Phase 9 keeps this up to date; until then everyday lines use Chapter 1.</summary>
    public int Chapter => State.Flags.GetValueOrDefault(ChapterFlag, 1);

    private CommandResult DispatchVillage(ICommand command) => command switch
    {
        SeeTip c => DoSeeTip(c.Id),
        TutorialNext => DoTutorialNext(),
        TutorialSkip => DoTutorialSkip(),
        TutorialSkipStep => DoTutorialSkipStep(),
        TutorialStart => DoTutorialStart(),
        TutorialSignal c => DoTutorialSignal(c.Kind),
        ChatWith c => DoChat(c.ResidentId),
        GiveGift c => DoGift(c.ResidentId, c.ItemId, (Quality)c.Quality),
        StallPut c => DoStallPut(c.ItemId, (Quality)c.Quality, c.Quantity),
        StallTake c => DoStallTake(c.ItemId, (Quality)c.Quality),
        SetStallPrice c => DoSetStallPrice(c.Price),
        OpenStall => DoOpenStall(),
        UpgradeBuilding c => DoUpgrade(c.BuildingId),
        Craft c => DoCraft(c.RecipeId, c.Choice, c.Count),
        FeedCompostBay => DoFeedBay(),
        ClearDebris c => DoClearDebris(c.SpotId),
        ClearClutter c => DoClearClutter(c.SpotId),
        CastLine => DoCastLine(),
        KeepCatch => DoKeepCatch(),
        ReleaseCatch => DoReleaseCatch(),
        SettleCatch => CommandResult.Done,
        SellFish c => DoSellFish(c.Index),
        MoveFish c => DoMoveFish(c.Index),
        StallPutFish c => DoStallPutFish(c.Index),
        StallTakeFish c => DoStallTakeFish(c.Index),
        TapBite => DoTapBite(),
        HoldReel c => DoHoldReel(c.Held),
        StopFishing => DoStopFishing(),
        PlaceDecoration c => DoPlaceDecoration(c.SpotId, c.DecorationId),
        MoveDecoration c => DoMoveDecoration(c.SpotId, c.ToSpotId),
        PutAwayDecoration c => DoPutAwayDecoration(c.SpotId),
        BuyLand c => DoBuyLand(c.LotKey),
        BuildOnLot c => DoBuildOnLot(c.LotKey, c.ItemKey),
        ClearLot c => DoClearLot(c.LotKey),
        CollectEggs => DoCollect(s => AnimalService.CollectEggs(s, Content)),
        CollectHoney => DoCollect(AnimalService.CollectHoney),
        CollectApples => DoCollect(AnimalService.CollectApples),
        StockStand c => DoStock(c.ItemId, (Quality)c.Quality, c.Quantity),
        TakeBackStand => DoTakeBackStand(),
        BuySupplier c => DoBuySupplier(c.ItemId, c.Quantity),
        OpenContract => DoOpenContract(),
        ChooseEnding c => DoChooseEnding(c.Ending),
        FinaleSeen => DoFinaleSeen(),
        EndingSeen => DoEndingSeen(),
        GiveToCafe c => DoGiveToCafe(c.Item),
        ReopenCafe => DoReopenCafe(),
        GiveToInn c => DoGiveToInn(c.Item),
        ReopenInn => DoReopenInn(),
        SendInnRequest c => DoSendInnRequest(c.Id),
        FinishScene c => DoFinishScene(c.SceneId),
        PickChoice c => DoPickChoice(c.SceneId, c.Line, c.Choice),
        OpenChat c => DoOpenChat(c.ResidentId),
        PayLease c => DoPayLease(c.Amount),
        VisitGreenhouse => DoVisitGreenhouse(),
        PackCrate c => DoPackCrate(c.SlipId, c.Address),
        SetOffCart c => DoSetOffCart(c.SlipId),
        SendRequest c => DoSendRequest(c.Id),
        _ => CommandResult.Refused($"The game doesn't know how to do that yet ({command.GetType().Name})."),
    };

    // ---- residents ----

    private CommandResult DoChat(string residentId)
    {
        if (!Content.Residents.TryGetValue(residentId, out var resident)) return CommandResult.Refused("There's nobody by that name here.");

        var state = State.Resident(residentId);
        var outcome = FriendshipService.Chat(state, resident, State.Date, ChatChapter, Content, StoreChatBonus(resident),
            bunting: State.Flags.GetValueOrDefault(BuntingFlag) != 0);
        ApplyThankYou(outcome.ThankYou);
        if (outcome.PointsGained > 0) Raise(new FriendshipChanged(residentId, FriendshipService.Hearts(state, Content), outcome.PointsGained));
        RequestAutosave("chat");

        return new CommandResult(true, Note: outcome.PointsGained > 0 ? $"+{outcome.PointsGained} friendship" : null);
    }

    /// <summary>The line the last chat said, for the chat panel (the same line again if asked twice in a day).</summary>
    public string ChatLine(string residentId)
    {
        if (!Content.Residents.TryGetValue(residentId, out var resident)) return "";
        var state = State.Resident(residentId);
        if (FriendshipService.IsBirthday(resident, State.Date) && state.LastGiftWeek == FriendshipService.WeekIndex(State.Date) && state.LastChatDay == State.Date.DayIndex)
            return resident.BirthdayLine;
        var lines = FriendshipService.LinesFor(resident, ChatChapter, State.Flags.GetValueOrDefault(BuntingFlag) != 0);
        int index = Math.Clamp(state.LineIndex - 1, 0, lines.Count - 1);
        return lines[index];
    }

    private CommandResult DoGift(string residentId, string itemId, Quality quality)
    {
        if (!Content.Residents.TryGetValue(residentId, out var resident)) return CommandResult.Refused("There's nobody by that name here.");
        if (!Content.Items.ContainsKey(itemId)) return CommandResult.Refused("That isn't something to give.");
        var state = State.Resident(residentId);
        if (FriendshipService.GiftedThisWeek(state, State.Date)) return CommandResult.Refused(FriendshipService.AlreadyGifted);
        if (!TakeAnywhere(itemId, quality, 1)) return CommandResult.Refused("You don't have any of that to give.");

        var outcome = FriendshipService.Gift(state, resident, itemId, State.Date, Content, quality);
        ApplyThankYou(outcome.ThankYou);
        Raise(new FriendshipChanged(residentId, FriendshipService.Hearts(state, Content), outcome.PointsGained));
        RequestAutosave("gift");
        return new CommandResult(true, Note: $"{outcome.Line} +{outcome.PointsGained} friendship");
    }

    /// <summary>A delivery to a resident's address counts toward friendship (Phase 9 slips call this).</summary>
    internal void AddDeliveryFriendship(string residentId)
    {
        if (!Content.Residents.TryGetValue(residentId, out var resident)) return;
        var state = State.Resident(residentId);
        int gained = FriendshipService.Delivery(state, Content);
        ApplyThankYou(FriendshipService.PendingThankYou(state, resident, Content));
        Raise(new FriendshipChanged(residentId, FriendshipService.Hearts(state, Content), gained));
    }

    private void ApplyThankYou(ThankYou? thanks)
    {
        if (thanks is null) return;
        GiveThanks(thanks.Item, thanks.Quantity);
        if (thanks.AlsoItem is not null) GiveThanks(thanks.AlsoItem, thanks.AlsoQuantity);
        Raise(new ToastEvent(thanks.Line));
        if (thanks.Recipe is not null && Domain.Kitchen.KitchenService.Learn(State, thanks.Recipe))
            Raise(new ToastEvent($"You learned the {Content.Recipe(thanks.Recipe).Name.ToLowerInvariant()}."));
    }

    private void GiveThanks(string item, int quantity)
    {
        if (item == "coins")
        {
            State.Wallet.Earn(quantity, Domain.Records.CoinFlow.Story);
            Raise(new CoinsChanged(State.Wallet.Coins));
        }
        else if (item.StartsWith("seed:", StringComparison.Ordinal))
        {
            InventoryService.AddSeeds(State.Inventory, item["seed:".Length..], quantity);
        }
        else
        {
            InventoryService.Add(State.Inventory, item, Quality.Standard, quantity);
        }
    }

    /// <summary>Takes items from the satchel first, then the shed. All or nothing.</summary>
    private bool TakeAnywhere(string itemId, Quality quality, int quantity)
    {
        var inv = State.Inventory;
        int have = inv.Satchel.Count(itemId, quality) + inv.Storage.Count(itemId, quality);
        if (have < quantity) return false;
        int fromSatchel = Math.Min(quantity, inv.Satchel.Count(itemId, quality));
        if (fromSatchel > 0) inv.Satchel.Remove(itemId, quality, fromSatchel);
        if (quantity - fromSatchel > 0) inv.Storage.Remove(itemId, quality, quantity - fromSatchel);
        return true;
    }

    // ---- the stall ----

    private int StallSpaces => MarketSimulator.StallSpaces(State.Level(Buildings.Stall), Content);

    private CommandResult DoStallPut(string itemId, Quality quality, int quantity)
    {
        if (quantity <= 0) return CommandResult.Refused("Choose how many to put out.");
        if (!Content.Items.TryGetValue(itemId, out var item) || item.Market <= 0) return CommandResult.Refused("That can't be sold at the market.");

        int existing = State.StallStacks.FindIndex(s => s.ItemId == itemId && s.Quality == quality);
        if (existing < 0 && StallSpacesUsed >= StallSpaces) return CommandResult.Refused("The stall is full. Take something off first.");
        if (!TakeAnywhere(itemId, quality, quantity)) return CommandResult.Refused("You don't have that many.");

        if (existing >= 0) State.StallStacks[existing] = State.StallStacks[existing] with { Quantity = State.StallStacks[existing].Quantity + quantity };
        else State.StallStacks.Add(new StallStack(itemId, quality, quantity));
        RequestAutosave("stall");
        Raise(new StallStocked(IsFish: false));
        return CommandResult.Done;
    }

    private CommandResult DoStallTake(string itemId, Quality quality)
    {
        int index = State.StallStacks.FindIndex(s => s.ItemId == itemId && s.Quality == quality);
        if (index < 0) return CommandResult.Refused("That isn't on the stall.");

        var stack = State.StallStacks[index];
        if (InventoryService.Room(State.Inventory, stack.ItemId, stack.Quality) < stack.Quantity)
            return CommandResult.Refused("No room in the shed or the satchel for that.");

        State.StallStacks.RemoveAt(index);
        ReturnToStore(stack);
        RequestAutosave("stall");
        return CommandResult.Done;
    }

    /// <summary>Unsold goods go back to the shed, overflowing to the satchel. Never lost.</summary>
    private void ReturnToStore(StallStack stack)
    {
        int left = stack.Quantity - State.Inventory.Storage.AddUpTo(stack.ItemId, stack.Quality, stack.Quantity);
        if (left > 0) left -= State.Inventory.Satchel.AddUpTo(stack.ItemId, stack.Quality, left);
        if (left > 0)
        {
            // Both are full (only possible if capacities shrank): keep the rest on the stall rather than lose it.
            State.StallStacks.Add(stack with { Quantity = left });
        }
    }

    private CommandResult DoSetStallPrice(StallPrice price)
    {
        State.StallPrice = (PriceSetting)price;
        RequestAutosave("stall");
        return CommandResult.Done;
    }

    public bool MarketOpenedToday => State.Flags.GetValueOrDefault(MarketOpenedFlag, -1) == State.Date.DayIndex;

    /// <summary>P22.3: the day the crowd's wish was fixed for, and the wish (a MarketCategory number). Flags are saved.</summary>
    public const string CrowdDayFlag = "market.crowd.day", CrowdFlag = "market.crowd";

    /// <summary>The kinds of goods the player could sell today (MarketAvailability): what the crowd may ask for.</summary>
    public IReadOnlySet<MarketCategory> SellableCategories() =>
        MarketAvailability.Categories(State, Content, Chapter, SupplierOpen ? SupplierGoods : []);

    private bool CrowdFixedToday => State.Flags.GetValueOrDefault(CrowdDayFlag, -1) == State.Date.DayIndex;

    /// <summary>
    /// What the crowd wants today. Fixed in the night for market days, so it never changes while the player shops; a
    /// farm without one yet (an older save) is shown a look at the next roll, from a copy of the stream.
    /// </summary>
    public MarketCategory CrowdPreference() => CrowdFixedToday
        ? (MarketCategory)State.Flags[CrowdFlag]
        : MarketSimulator.RollPreference(new Pcg32(State.Rng.Get(RngStreams.Market).State), Content.Market, SellableCategories());

    /// <summary>Rolls and stores today's crowd wish on a market day (night step 10, and opening the stall on a farm without one).</summary>
    internal void FixCrowdPreference()
    {
        if (!State.Date.IsMarketDay || CrowdFixedToday) return;
        State.Flags[CrowdFlag] = (int)MarketSimulator.RollPreference(State.Rng.Get(RngStreams.Market), Content.Market, SellableCategories());
        State.Flags[CrowdDayFlag] = State.Date.DayIndex;
    }

    private CommandResult DoOpenStall()
    {
        if (!State.Date.IsMarketDay) return CommandResult.Refused("The market only opens on Saturday and Sunday.");
        if (MarketOpenedToday) return CommandResult.Refused("You've already opened the stall today.");
        var stallFish = State.Inventory.Fish.Where(f => f.Place == FishPlace.Stall).ToList();
        if (State.StallStacks.Count == 0 && stallFish.Count == 0) return CommandResult.Refused("Put something on the stall first.");

        bool big = BigMarketToday;
        var input = new MarketInput(
            State.StallStacks.ToList(),
            State.StallPrice,
            State.Forecast.Today,
            State.Date.Weekday,
            StallLevel: State.Level(Buildings.Stall),
            BusLevel: State.Level(Buildings.Bus),
            RegularHearts: State.Residents.TryGetValue("market_regular", out var regular) ? FriendshipService.Hearts(regular, Content) : 0,
            FarmhouseLevel: State.Level(Buildings.Farmhouse),
            CafeOpen: State.Level(Buildings.Cafe) >= 2,
            CafeVisitors: InnService.CafeVisitorBonus(State, Content),
            VisitorPercent: big ? 150 : 100,
            CharmPerMille: Charm.MultiplierPerMille,
            Fish: stallFish.Select(f => f.Fish).ToList());

        FixCrowdPreference();
        var outcome = MarketSimulator.Run(input, Content, State.Rng.Get(RngStreams.Market), CrowdPreference());
        // The neighbours sell after the player's own day is settled, so theirs can never change it.
        var neighbours = NeighbourStall.Comes(State, Chapter)
            ? NeighbourStall.Run(Content, SupplierGoods, State.Rng.Get(RngStreams.Market))
            : default;
        int takings = outcome.Takings + neighbours.Commission;
        foreach (var line in outcome.Lines) State.Wallet.Ledger.Sold(line.ItemId, line.Sold);

        State.Flags[MarketOpenedFlag] = State.Date.DayIndex;
        State.Wallet.Earn(takings, Domain.Records.CoinFlow.Market);
        AddEarnings(takings);

        // Unsold goods go back; sold ones are gone.
        var stacks = State.StallStacks.ToList();
        State.StallStacks.Clear();
        int wentBack = 0;
        for (int i = 0; i < stacks.Count; i++)
        {
            int unsold = outcome.Lines[i].Unsold;
            if (unsold <= 0) continue;
            wentBack += unsold;
            ReturnToStore(stacks[i] with { Quantity = unsold });
        }
        // Fish: the sold ones are gone, the rest go back to the shed (or the satchel). Never lost.
        for (int j = 0; j < stallFish.Count; j++)
        {
            if (outcome.Lines[stacks.Count + j].Sold > 0)
            {
                FishInventory.Remove(State.Inventory, stallFish[j]);
                continue;
            }
            wentBack++;
            stallFish[j].Place = State.Inventory.Storage.Free > 0 ? FishPlace.Storage : State.Inventory.Satchel.Free > 0 ? FishPlace.Satchel : FishPlace.Stall;
            FishInventory.Recount(State.Inventory);
        }

        string Name(string id) => MarketSimulator.IsFishId(id) ? Content.Fish.Find(id["fish:".Length..])!.Name : Content.Item(id).Name;
        var report = new MarketReport(
            MarketSimulator.PreferenceWords(outcome.Preference),
            MarketSimulator.PriceNote(State.StallPrice),
            outcome.Visitors,
            outcome.Lines.Select(l => new MarketRow(l.ItemId, Name(l.ItemId), (QualityLevel)l.Quality, l.Offered, l.Sold, l.Coins)).ToList(),
            outcome.Sales.Select(s => new MarketSaleRow(s.Visitor, s.ItemId, Name(s.ItemId), (QualityLevel)s.Quality, s.Price)).ToList(),
            takings,
            outcome.BestSellerItemId is null ? "" : Name(outcome.BestSellerItemId),
            MarketSimulator.Feedback(outcome),
            wentBack,
            CharmPricing.MarketFeedback(CharmReader.ToSnapshot(Charm)),
            neighbours.Offered > 0 ? $"Neighbours' produce: sold {neighbours.Sold} of {neighbours.Offered}" : "",
            neighbours.Commission);

        Stats.Bump(State, Stats.MarketRuns);
        Stats.Bump(State, Stats.MarketRunsChapter);
        int distinct = stacks.Where((x, i) => outcome.Lines[i].Offered > 0).Select(x => x.ItemId).Distinct().Count();
        distinct += stallFish.Select(f => f.Fish.SpeciesId).Distinct().Count();
        Stats.Max(State, Stats.MarketDistinct, distinct);
        Stats.Max(State, Stats.MarketDistinctChapter, distinct);
        Stats.Max(State, Stats.StallDistinct, distinct);
        Raise(new MarketOpened(report));
        if (outcome.Lines.Any(l => l.Sold > 0 && l.ItemId.StartsWith("neighbour_", StringComparison.Ordinal))) Stats.Bump(State, Stats.Supplier);
        if (big) AfterBigMarket();
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("market");
        return CommandResult.Done;
    }

    // ---- what the village screens read ----

    public VillageSnapshot BuildVillage()
    {
        var date = State.Date;
        var residents = new List<ResidentSnapshot>();
        foreach (var r in Content.Residents.Values.OrderBy(r => r.Id, StringComparer.Ordinal))
        {
            if (!FriendshipService.IsAround(r, State, Chapter)) continue;
            var state = State.Residents.GetValueOrDefault(r.Id) ?? new ResidentState();
            string? place = FriendshipService.LocationOn(r, date, State, Content);
            residents.Add(new ResidentSnapshot(
                r.Id, r.Name, r.About, r.Portrait,
                FriendshipService.Hearts(state, Content), FriendshipService.HeartWords(state, Content), state.Met,
                place is not null, place ?? "", place is null ? "Not out today" : PlaceName(place),
                FriendshipService.ChattedToday(state, date), FriendshipService.GiftedThisWeek(state, date),
                FriendshipService.IsBirthday(r, date), r.Likes));
        }

        return new VillageSnapshot(date.Weekday.ToString(), residents, BuildStall(), true, State.Wallet.Coins);
    }

    public StallSnapshot BuildStall()
    {
        var stacks = State.StallStacks.Select(s =>
        {
            var item = Content.Item(s.ItemId);
            return new StackSnapshot(s.ItemId, item.Name, (QualityLevel)s.Quality, s.Quantity,
                PricingService.Market(item, s.Quality, State.StallPrice, Content, Charm.MultiplierPerMille), item.Kind.ToString());
        }).ToList();
        // Today's crowd wish (P22.3): fixed in the night; looking never uses up a roll.
        var preference = CrowdPreference();
        int level = State.Level(Buildings.Stall);
        string upgrade = level >= 5
            ? $"Market hall · Lv {level}. The best stall there is."
            : $"Stall · Lv {level}. Next level: {MarketSimulator.StallSpaces(level + 1, Content) - StallSpaces} more space(s) or a bigger crowd";
        return new StallSnapshot(stacks, StallSpaces, (StallPrice)State.StallPrice, State.Date.IsMarketDay, MarketOpenedToday,
            State.Date.Weekday.ToString(), State.Forecast.Today.ToWords(),
            MarketSimulator.PreferenceWords(preference), MarketSimulator.PriceNote(State.StallPrice), upgrade,
            SnapshotBuilder.FishRows(State, Content, Charm.MultiplierPerMille).Where(r => r.Where == FishWhere.Stall).ToList());
    }

    /// <summary>The store's shelves today: seeds in season, then goods.</summary>
    public IReadOnlyList<ShelfItem> BuildShelf()
    {
        int storeLevel = State.Level(Buildings.Store);
        var shelf = new List<ShelfItem>();
        foreach (var crop in StoreCatalog.Seeds(State.Date.Season, storeLevel, Content))
            shelf.Add(new ShelfItem(crop.Id, crop.SeedLabel, true, crop.SeedCost, "Goes straight into your satchel."));
        foreach (var item in StoreCatalog.Goods(storeLevel, Content))
        {
            int? price = StoreCatalog.UnitPrice(new BasketLine(item.Id, false, 1), State.Date.Season, storeLevel, Content, StorePriceOverrides());
            if (price is not null) shelf.Add(new ShelfItem(item.Id, item.Name, false, price.Value, ""));
        }
        return shelf;
    }

    /// <summary>P22.2: why the seed shelf is empty or short today (the store has no stock; it sells by season and level), or null.</summary>
    public string? ShelfNote() => StoreCatalog.SeedNote(State.Date.Season, State.Level(Buildings.Store), Content);

    /// <summary>The Produce side of the Buy tab: what is out of season, picked and Standard.</summary>
    public IReadOnlyList<ShelfItem> BuildProduceShelf() =>
        StoreCatalog.Produce(State.Date.Season, State.Level(Buildings.Store), Content)
            .Select(c => new ShelfItem(c.Id, c.Name, false, c.Wholesale * Content.Pricing.OffSeasonProduceTimes, "Standard quality, picked out of season."))
            .ToList();

    public int BasketTotal(IReadOnlyList<BasketEntry> basket) =>
        TransactionService.BasketTotal(basket.Select(b => new BasketLine(b.Id, b.IsSeed, b.Quantity)).ToList(),
            State.Date.Season, State.Level(Buildings.Store), Content, StorePriceOverrides());

    public static string PlaceName(string place) => place switch
    {
        "store" => "General store",
        "cafe" => "Outside the café",
        "market" => "Market square",
        "bus" => "Bus stop",
        "mill" => "The mill",
        "depot" => "The depot",
        "workshop" => "The workshop",
        "inn" => "Old Inn",
        _ => "On the farm",
    };
}
