using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Charm;

/// <summary>One decoration (content/decorations.json). Each is also an item with the same id.</summary>
/// <param name="Special">Counts on the Special line of the Charm sheet (the Framed fish print).</param>
/// <param name="Wall">Hangs on the cottage wall spot only.</param>
public sealed record DecorationDef(string Id, string Name, int Charm, string Asset, float Scale, string Text, bool Special = false, bool Wall = false);

public sealed record DecorationsFile(IReadOnlyList<DecorationDef>? Decorations);

/// <summary>The decorations by id.</summary>
public sealed record DecorRules(IReadOnlyDictionary<string, DecorationDef> Decorations)
{
    public static readonly DecorRules Empty = new(new Dictionary<string, DecorationDef>());
}

/// <summary>SB-19: placing a decoration on a spot, moving it and putting it away. One decoration per spot.</summary>
public static class DecorationService
{
    public static ActionResult Place(PlayerInventory inventory, IDictionary<string, string> placed, string spotId, bool wallSpot, string decorationId, DecorRules rules)
    {
        if (!rules.Decorations.TryGetValue(decorationId, out var def)) return ActionResult.Refused("That isn't a decoration.");
        if (placed.ContainsKey(spotId)) return ActionResult.Refused("There is already something here.");
        if (def.Wall != wallSpot) return ActionResult.Refused(def.Wall ? "That hangs on the cottage wall." : "That doesn't hang on a wall.");
        if (InventoryService.Take(inventory, decorationId, 1) is null) return ActionResult.Refused($"You don't have a {def.Name.ToLowerInvariant()}.");
        placed[spotId] = decorationId;
        return ActionResult.Done;
    }

    public static ActionResult Move(IDictionary<string, string> placed, string fromSpot, string toSpot, bool toWall, DecorRules rules)
    {
        if (!placed.TryGetValue(fromSpot, out string? id)) return ActionResult.Refused("There is nothing there to move.");
        if (placed.ContainsKey(toSpot)) return ActionResult.Refused("That spot is taken.");
        if (rules.Decorations.TryGetValue(id, out var def) && def.Wall != toWall) return ActionResult.Refused(def.Wall ? "That hangs on the cottage wall." : "That doesn't hang on a wall.");
        placed.Remove(fromSpot);
        placed[toSpot] = id;
        return ActionResult.Done;
    }

    /// <summary>Back to storage (a stored decoration takes one space); to the satchel if the shed is full.</summary>
    public static ActionResult PutAway(PlayerInventory inventory, IDictionary<string, string> placed, string spotId, DecorRules rules)
    {
        if (!placed.TryGetValue(spotId, out string? id)) return ActionResult.Refused("There is nothing there to put away.");
        var added = InventoryService.AddToStorageFirst(inventory, id, Quality.Standard, 1);
        if (!added.Result.Ok) return ActionResult.Refused(InventoryService.BothFull);
        placed.Remove(spotId);
        return ActionResult.Done;
    }

    /// <summary>The charm of what stands: ordinary decorations and special ones, separately.</summary>
    public static (int Decorations, int Special) Values(IReadOnlyDictionary<string, string> placed, DecorRules rules)
    {
        int decor = 0, special = 0;
        foreach (string id in placed.Values)
        {
            if (!rules.Decorations.TryGetValue(id, out var def)) continue;
            if (def.Special) special += def.Charm; else decor += def.Charm;
        }
        return (decor, special);
    }
}
