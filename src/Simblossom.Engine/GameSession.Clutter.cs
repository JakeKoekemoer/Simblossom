using Simblossom.Contracts;
using Simblossom.Domain.Charm;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>Clearing the clutter the farm starts with (SB-18). It never grows back.</summary>
public sealed partial class GameSession
{
    private CommandResult DoClearClutter(string spotId)
    {
        var spot = World?.Layout.ClutterSpots.FirstOrDefault(s => s.Id == spotId);
        if (spot is null) return CommandResult.Refused("There is nothing there to clear.");
        if (State.ClearedClutter.Contains(spotId)) return CommandResult.Refused("That's already cleared.");
        if (!ClutterField.IsPresent(spot, State)) return CommandResult.Refused("You don't own this land yet.");
        if (!Content.Clutter.Kinds.TryGetValue(spot.Kind, out var kind)) return CommandResult.Refused("There is nothing there to clear.");

        if (TryWalkFirst(new TargetId(TargetId.Clutter, spotId), new ClearClutter(spotId), out var walking)) return walking;

        var tired = StaminaService.Check(State.Player.Stamina, Content);
        if (!tired.Ok) return From(tired);

        var gain = ClutterService.Clear(kind, State.Rng.Get(RngStreams.Events));
        int room = State.Inventory.Satchel.Free + State.Inventory.Storage.Free;
        if (room < gain.Items.Sum(g => g.Quantity)) return CommandResult.Refused(InventoryService.BothFull);

        foreach (var (item, quantity) in gain.Items)
        {
            var added = InventoryService.Add(State.Inventory, item, Quality.Standard, quantity);
            if (!added.Result.Ok) InventoryService.AddToStorageFirst(State.Inventory, item, Quality.Standard, quantity);
        }
        State.Wallet.Coins += gain.Coins;
        StaminaService.Spend(State.Player.Stamina, StaminaService.Cost(StaminaAction.ClearClutter, State.Pace, Content), Content);
        State.ClearedClutter.Add(spotId);
        Stats.Bump(State, Stats.Clutter);
        World!.Rebuild(State);
        Raise(new ClutterCleared(spotId, spot.Kind));
        if (gain.Coins > 0) Raise(new CoinsChanged(State.Wallet.Coins));
        RaiseStamina();
        RequestAutosave("clutter");

        string words = ClutterService.GainWords(gain, id => Content.Item(id).Name);
        return new CommandResult(true, Note: words.Length > 0 ? words : $"{kind.Name} cleared.");
    }
}
