using Simblossom.Contracts;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Calendar;

namespace Simblossom.Engine;

/// <summary>Clearing the meadow for materials, and its Monday refill (Appendix B11).</summary>
public sealed partial class GameSession
{
    private CommandResult DoClearDebris(string spotId)
    {
        var spot = World?.Layout.Debris.FirstOrDefault(d => d.Id == spotId);
        if (spot is null) return CommandResult.Refused("There is nothing there to clear.");
        if (State.ClearedDebris.Contains(spotId)) return CommandResult.Refused("That's already cleared. It grows back on Monday.");

        if (TryWalkFirst(new TargetId(TargetId.Debris, spotId), new ClearDebris(spotId), out var walking)) return walking;

        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        var gains = DebrisService.Clear(spot.Kind, State.Rng.Get(RngStreams.Events), Content);
        int room = State.Inventory.Satchel.Free + State.Inventory.Storage.Free;
        if (room < gains.Sum(g => g.Quantity)) return CommandResult.Refused(InventoryService.BothFull);

        foreach (var g in gains)
        {
            var added = InventoryService.Add(State.Inventory, g.Item, Quality.Standard, g.Quantity);
            if (!added.Result.Ok) InventoryService.AddToStorageFirst(State.Inventory, g.Item, Quality.Standard, g.Quantity);
        }
        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(DebrisService.Cost(spot.Kind), State.Pace, Content), Content);
        foreach (var g in gains) LearnFromGathering(g.Item);
        State.ClearedDebris.Add(spotId);
        World!.Rebuild(State);
        Raise(new DebrisCleared(spotId));
        RaiseStamina();
        RequestAutosave("debris");

        string words = string.Join(" and ", gains.Select(g => $"{g.Quantity} {Content.Item(g.Item).Name.ToLowerInvariant()}"));
        return new CommandResult(true, Note: $"+{words}");
    }

    /// <summary>A dish learned by picking its ingredient for the first time (B24: the mushroom fry).</summary>
    private void LearnFromGathering(string item)
    {
        foreach (var recipe in Content.Recipes.Values.Where(r => r.Learn == item))
            if (Domain.Kitchen.KitchenService.Learn(State, recipe.Id))
                Raise(new ToastEvent($"You learned the {recipe.Name.ToLowerInvariant()}."));
    }

    /// <summary>Night step 10: on Monday morning the meadow grows new rocks, stumps and mushrooms.</summary>
    internal void RunMorningJobs(NightReport report)
    {
        RunFarmhand(report);
        RunSprinklers(report);
        RunCoopSign(report);
        if (State.Date.Weekday == Weekday.Monday)
        {
            RefillSupplier();
            RunKitchenGarden(report);
        }
        if (State.Date.Weekday != Weekday.Monday || State.ClearedDebris.Count == 0) return;

        State.ClearedDebris.Clear();
        World?.Rebuild(State);
        report.ExtraRows.Add(new MorningRow("props/stump", "It's Monday: new rocks, stumps and mushrooms on the meadow.", "farm"));
    }
}
