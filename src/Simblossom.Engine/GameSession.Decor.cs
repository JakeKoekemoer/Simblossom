using Simblossom.Contracts;
using Simblossom.Domain.Charm;

namespace Simblossom.Engine;

/// <summary>Placing, moving and putting away decorations (SB-19).</summary>
public sealed partial class GameSession
{
    public const string BuntingFlag = "bunting_placed";

    private DecorSpot? PresentDecorSpot(string spotId) =>
        World?.Layout.DecorSpots.FirstOrDefault(s => s.Id == spotId && DecorField.Exists(s, State));

    private CommandResult DoPlaceDecoration(string spotId, string decorationId)
    {
        var spot = PresentDecorSpot(spotId);
        if (spot is null) return CommandResult.Refused("There is no place to put that here.");
        if (State.PlacedDecor.ContainsKey(spotId)) return CommandResult.Refused("There is already something here.");
        if (!Content.Decor.Decorations.TryGetValue(decorationId, out var def)) return CommandResult.Refused("That isn't a decoration.");
        if (State.Inventory.CountEverywhere(decorationId) == 0) return CommandResult.Refused($"You don't have a {def.Name.ToLowerInvariant()}.");

        if (def.Wall != spot.Wall) return CommandResult.Refused(def.Wall ? "That hangs on the cottage wall." : "That doesn't hang on a wall.");

        if (TryWalkFirst(new TargetId(TargetId.Decor, spotId), new PlaceDecoration(spotId, decorationId), out var walking)) return walking;

        var placed = DecorationService.Place(State.Inventory, State.PlacedDecor, spotId, spot.Wall, decorationId, Content.Decor);
        if (!placed.Ok) return From(placed);
        AfterDecorChange();
        Raise(new DecorationPlaced(spotId, decorationId));
        return new CommandResult(true, Note: $"{def.Name} · +{def.Charm} charm");
    }

    private CommandResult DoMoveDecoration(string fromSpotId, string toSpotId)
    {
        var to = PresentDecorSpot(toSpotId);
        if (to is null) return CommandResult.Refused("There is no place to put that here.");
        var moved = DecorationService.Move(State.PlacedDecor, fromSpotId, toSpotId, to.Wall, Content.Decor);
        if (!moved.Ok) return From(moved);
        AfterDecorChange();
        Raise(new DecorationMoved(fromSpotId, toSpotId));
        return CommandResult.Done;
    }

    private CommandResult DoPutAwayDecoration(string spotId)
    {
        string? id = State.PlacedDecor.GetValueOrDefault(spotId);
        var away = DecorationService.PutAway(State.Inventory, State.PlacedDecor, spotId, Content.Decor);
        if (!away.Ok) return From(away);
        AfterDecorChange();
        Raise(new DecorationPutAway(spotId, id ?? ""));
        string name = id is not null && Content.Decor.Decorations.TryGetValue(id, out var def) ? def.Name : "It";
        return new CommandResult(true, Note: $"{name} put away.");
    }

    private void AfterDecorChange()
    {
        State.Flags[BuntingFlag] = State.PlacedDecor.Values.Contains("bunting") ? 1 : 0;
        World?.Rebuild(State);
        RequestAutosave("decor");
    }
}
