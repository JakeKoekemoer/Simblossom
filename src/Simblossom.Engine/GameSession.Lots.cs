using Simblossom.Contracts;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.State;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Village;

namespace Simblossom.Engine;

/// <summary>Land, lots and what is built on them; the animals, bees and trees; the farm stand (B9, B13, B17).</summary>
public sealed partial class GameSession
{
    public const string LandOpensChapterMessage = "Not for sale yet. The land opens up after the café is on its feet.";

    public static string LotNote(string lotKey) => $"lot.{lotKey}";

    /// <summary>The build-menu key on a lot ("hutch", "stand"…), or null when nothing is built there.</summary>
    public string? BuiltOn(string lotKey) => State.Notes.GetValueOrDefault(LotNote(lotKey));

    private CommandResult DoBuyLand(string lotKey)
    {
        var lot = World?.Layout.Lot(lotKey);
        if (lot is null || !lot.IsParcel) return CommandResult.Refused("That isn't land for sale.");
        if (State.Flags.GetValueOrDefault($"lot.owned.{lotKey}") != 0) return CommandResult.Refused("You already own this.");
        if (LandBlocker(lotKey) is { } why) return CommandResult.Refused(why);
        if (State.Wallet.Coins < lot.Price) return CommandResult.Refused($"You need {lot.Price - State.Wallet.Coins} more coins.");

        State.Wallet.Spend(lot.Price, Domain.Records.CoinFlow.Land);
        State.Flags[$"lot.owned.{lotKey}"] = 1;
        World!.Rebuild(State); // the clutter that came with the land now blocks and counts
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("land");
        return new CommandResult(true, Note: $"{lot.Name} is yours. It's an empty lot you can build on.");
    }

    /// <summary>Why a parcel is not for sale yet (coins aside), or null when it is.</summary>
    public string? LandBlocker(string lotKey)
    {
        var lot = World?.Layout.Lot(lotKey);
        if (lot is null || !lot.IsParcel) return null;
        if (Chapter < 2) return LandOpensChapterMessage;
        if (World!.Layout.AcrossRiver(lot) && State.Level(Buildings.Footbridge) < 2) return "Mend the footbridge first.";
        return InnService.Stars(State) < lot.Stars ? lot.StarsText : null;
    }

    private CommandResult DoBuildOnLot(string lotKey, string itemKey)
    {
        var layout = World?.Layout;
        var lot = layout?.Lot(lotKey);
        var item = layout?.BuildMenu.FirstOrDefault(b => b.Key == itemKey);
        if (layout is null || lot is null || item is null) return CommandResult.Refused("That can't be built here.");
        if (lot.IsParcel && State.Flags.GetValueOrDefault($"lot.owned.{lotKey}") == 0) return CommandResult.Refused("You don't own this land yet.");
        if (State.Fields.ContainsKey(lotKey) || BuiltOn(lotKey) is not null) return CommandResult.Refused("There is already something here. One building per lot.");
        if (ClutterField.OnLot(layout, State, lotKey) > 0) return CommandResult.Refused("There is still clutter on this lot. Clear it first.");
        if (itemKey == "farmland" && !layout.Fields.ContainsKey(lotKey)) return CommandResult.Refused("There is no room for plots on this lot.");
        if (itemKey == "stand" && State.Flags.GetValueOrDefault(AnimalService.StandBuilt) != 0) return CommandResult.Refused("One farm stand is plenty.");
        if (State.Wallet.Coins < item.Cost) return CommandResult.Refused($"You need {item.Cost - State.Wallet.Coins} more coins.");

        State.Wallet.Spend(item.Cost, Domain.Records.CoinFlow.Build);
        if (itemKey == "farmland")
        {
            var fieldLayout = layout.Fields[lotKey];
            var field = new FieldState { Id = lotKey, Name = fieldLayout.Name, FenceLevel = 1 };
            foreach (var spot in fieldLayout.Plots) field.Plots.Add(new Plot { Id = spot.Id, FieldId = lotKey, State = PlotState.Empty });
            State.Fields[lotKey] = field;
        }
        else
        {
            State.Notes[LotNote(lotKey)] = itemKey;
            State.Flags[$"lot.built.{lotKey}"] = 1;
            ApplyBuilt(itemKey, +1);
        }

        World!.Rebuild(State);
        Raise(new LotBuilt(lotKey, itemKey));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("build");
        return new CommandResult(true, Note: $"{item.Name} built.");
    }

    /// <summary>What a building changes while it stands (+1 on building, -1 on clearing).</summary>
    private void ApplyBuilt(string itemKey, int direction)
    {
        void Count(string flag) => State.Flags[flag] = Math.Max(0, State.Flags.GetValueOrDefault(flag) + direction);
        switch (itemKey)
        {
            case "hutch": Count(AnimalService.Hutches); break;
            case "hives": Count(AnimalService.Hives); break;
            case "orchard": Count(AnimalService.Orchards); break;
            case "stand": State.Flags[AnimalService.StandBuilt] = direction > 0 ? 1 : 0; break;
            case "shed":
                State.StorageSheds = Math.Max(0, State.StorageSheds + direction);
                State.Inventory.Storage.Capacity = InventoryService.StorageCapacity(State.Level(Buildings.Shed), State.StorageSheds, State.HarvestCrates, Content);
                break;
            case "polytunnel":
                Count("count.polytunnel");
                SyncGreenhouse();
                break;
        }
    }

    private CommandResult DoClearLot(string lotKey)
    {
        string? built = BuiltOn(lotKey);
        var item = World?.Layout.BuildMenu.FirstOrDefault(b => b.Key == built);
        if (built is null || item is null) return CommandResult.Refused("There is nothing built here to clear.");

        // The contents come back to you first; if there is no room, nothing is lost and nothing is cleared.
        if (built == "stand" && AnimalService.StandCount(State) > 0 && !AnimalService.TakeBack(State).Ok) return CommandResult.Refused(InventoryService.BothFull);
        if (built == "shed" && State.Inventory.Storage.Used > InventoryService.StorageCapacity(State.Level(Buildings.Shed), State.StorageSheds - 1, State.HarvestCrates, Content))
            return CommandResult.Refused("The shed holds too much to take down. Make some room in storage first.");

        int refund = item.Cost / 2;
        State.Wallet.Earn(refund, Domain.Records.CoinFlow.Build);
        ApplyBuilt(built, -1);
        State.Notes.Remove(LotNote(lotKey));
        State.Flags.Remove($"lot.built.{lotKey}");
        World!.Rebuild(State);
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("clearlot");
        return new CommandResult(true, Note: $"Lot cleared · +{refund} coins back.");
    }

    /// <summary>The greenhouse's beds: the building's level (3, 6, 10…) plus three per polytunnel on a lot. Never removed.</summary>
    public void SyncGreenhouse()
    {
        int[] byLevel = [3, 6, 10, 10, 10];
        int wanted = byLevel[Math.Clamp(State.Level(Buildings.Greenhouse), 1, 5) - 1] + 3 * State.Flags.GetValueOrDefault("count.polytunnel");
        if (!State.Fields.TryGetValue(GreenhouseField, out var field))
        {
            field = new FieldState { Id = GreenhouseField, Name = "Greenhouse", Indoor = true, FenceLevel = 1 };
            State.Fields[GreenhouseField] = field;
        }
        int before = field.Plots.Count;
        for (int i = before + 1; i <= wanted; i++)
            field.Plots.Add(new Plot { Id = $"G{i}", FieldId = GreenhouseField, Indoor = true, State = PlotState.Empty });
        if (field.Plots.Count != before) Touch();
    }

    public const string GreenhouseField = "greenhouse";

    /// <summary>"Build here": every build-menu item with its price and why it can't be built right now.</summary>
    public LotSnapshot BuildLot(string lotKey)
    {
        var layout = World!.Layout;
        var lot = layout.Lot(lotKey)!;
        string? built = BuiltOn(lotKey);
        var options = layout.BuildMenu.Select(b =>
        {
            string? reason = null;
            if (b.Key == "farmland" && !layout.Fields.ContainsKey(lotKey)) reason = "No room for plots here";
            else if (b.Key == "stand" && State.Flags.GetValueOrDefault(AnimalService.StandBuilt) != 0) reason = "You already have a stand";
            else if (State.Wallet.Coins < b.Cost) reason = $"Need {b.Cost - State.Wallet.Coins} more";
            return new BuildOption(b.Key, b.Name, b.Effect, b.Cost, reason);
        }).ToList();
        string? builtName = layout.BuildMenu.FirstOrDefault(b => b.Key == built)?.Name;
        int refund = layout.BuildMenu.FirstOrDefault(b => b.Key == built)?.Cost / 2 ?? 0;
        int plots = layout.Fields.TryGetValue(lotKey, out var f) ? f.Plots.Count : 0;
        return new LotSnapshot(lotKey, lot.Name, built, builtName, refund, options, plots);
    }

    /// <summary>Night step 7: once land is for sale, a note comes from across the river (C13).</summary>
    internal void RunRiverNight()
    {
        if (!IsPractice && Chapter >= 2 && State.Level(Buildings.Footbridge) < 2)
            Domain.Story.StoryService.Enqueue(State, "footbridge_note"); // read once: a seen scene is not queued again
    }

    // ---- animals, bees, trees, the stand ----

    private CommandResult DoCollect(Func<GameState, ActionResult> collect)
    {
        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        var result = collect(State);
        if (!result.Ok) return From(result);

        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.Collect, State.Pace, Content), Content);
        RaiseStamina();
        RequestAutosave("collect");
        return From(result);
    }

    private CommandResult DoStock(string itemId, Quality quality, int quantity)
    {
        var result = AnimalService.Stock(State, Content, itemId, quality, quantity);
        if (result.Ok) RequestAutosave("stand");
        return From(result);
    }

    private CommandResult DoTakeBackStand()
    {
        var result = AnimalService.TakeBack(State);
        if (result.Ok) RequestAutosave("stand");
        return From(result);
    }

    /// <summary>Night step 4: eggs, honey and apples appear.</summary>
    internal void RunAnimals(NightReport report)
    {
        var made = AnimalService.Night(State, Content, State.Date.Season);
        if (made.Eggs > 0) report.ExtraRows.Add(new MorningRow("props/chicken_hutch", $"{made.Eggs} {(made.Eggs == 1 ? "egg is" : "eggs are")} waiting in the coop.", "collecteggs"));
        if (made.Honey > 0) report.ExtraRows.Add(new MorningRow("props/bee_skep", $"{made.Honey} {(made.Honey == 1 ? "jar" : "jars")} of honey {(made.Honey == 1 ? "is" : "are")} ready.", "farm"));
        if (made.Apples > 0) report.ExtraRows.Add(new MorningRow("props/apple_tree", $"{made.Apples} apples have ripened.", "farm"));
    }

    /// <summary>Night step 6: the egg stand and the farm stand sell while you sleep.</summary>
    internal void RunPassiveSales(NightReport report)
    {
        int coins = AnimalService.PassiveSales(State, Content, out var lines, Charm.MultiplierPerMille);
        if (coins <= 0) return;
        State.Flags[EarnedYesterdayFlag] = EarnedYesterday + coins; // sold overnight: part of the day that just ended
        foreach (string line in lines) report.ExtraRows.Add(new MorningRow("ui/icons/coins", line, "farm"));
    }

    /// <summary>Night step 10: a farmhand (Farmhouse Lv7) waters the Home field.</summary>
    private void RunFarmhand(NightReport report)
    {
        int watered = AnimalService.Farmhand(State, Content);
        if (watered > 0) report.ExtraRows.Add(new MorningRow("ui/icons/watering_can", $"The farmhand watered {watered} {(watered == 1 ? "plot" : "plots")} in the Home field.", "farm"));
    }

    /// <summary>Plots within 140 world units of a beehive get +1 yield (B13).</summary>
    public bool NearAHive(Plot plot)
    {
        if (World is null || State.Flags.GetValueOrDefault(AnimalService.Hives) == 0) return false;
        var spot = World.Layout.FindPlot(plot.Id);
        if (spot is null) return false;
        foreach (var lot in World.Layout.Lots)
        {
            if (BuiltOn(lot.Key) != "hives") continue;
            float dx = lot.Centre.X - spot.X, dy = lot.Centre.Y - spot.Y;
            if (dx * dx + dy * dy <= 140f * 140f) return true;
        }
        return false;
    }
}
