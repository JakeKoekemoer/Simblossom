using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Construction;

/// <summary>One thing an upgrade still needs: "3 more timber", "120 more coins".</summary>
public readonly record struct Shortfall(string Item, int Missing)
{
    public const string Coins = "coins";
}

/// <summary>
/// Upgrading buildings and village projects (Appendix B17). Paying books the work; the night counts it down and the
/// building changes when it reaches 0. Money and materials are whole numbers and are never taken unless all are there.
/// </summary>
public static class ConstructionService
{
    public const string AlreadyBuilding = "Work on this is already under way.";
    public const string BestLevel = "This is already the best it gets.";

    /// <summary>2 nights, or 1 with the Workshop's Builder's yard (level 5).</summary>
    public static int Nights(GameState state) => state.Level(Buildings.Workshop) >= 5 ? 1 : 2;

    /// <summary>The level a building is at now (the kitchen's Pantry comes with the Farmhouse).</summary>
    public static int CurrentLevel(GameState state, GameContent content, string buildingId) =>
        buildingId == Buildings.Kitchen ? Kitchen.KitchenService.Level(state, content) : state.Level(buildingId);

    /// <summary>The level an upgrade would build. The Pantry is never bought, so the kitchen goes from the hearth to the oven.</summary>
    public static int NextLevel(GameState state, GameContent content, string buildingId)
    {
        int level = CurrentLevel(state, content, buildingId);
        return buildingId == Buildings.Kitchen ? Math.Max(level, content.Kitchen.PantryLevel) + 1 : level + 1;
    }

    /// <summary>What is missing for the next level, in the order coins then materials. Empty when everything is there.</summary>
    public static IReadOnlyList<Shortfall> Missing(BuildingLevelDef next, Wallet wallet, PlayerInventory inventory)
    {
        var list = new List<Shortfall>();
        if (wallet.Coins < next.Coins) list.Add(new Shortfall(Shortfall.Coins, next.Coins - wallet.Coins));
        foreach (var (item, need) in next.Needs.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            int have = inventory.CountEverywhere(item);
            if (have < need) list.Add(new Shortfall(item, need - have));
        }
        return list;
    }

    /// <summary>The words for what is missing: "You need 120 more coins and 3 more timber."</summary>
    public static string MissingWords(IReadOnlyList<Shortfall> missing, GameContent content)
    {
        var parts = missing.Select(m => m.Item == Shortfall.Coins
            ? $"{m.Missing} more coins"
            : $"{m.Missing} more {(m.Item == Fishing.FishInventory.AnyFish ? "fish" : content.Item(m.Item).Name.ToLowerInvariant())}").ToList();
        return parts.Count switch
        {
            0 => "",
            1 => $"You need {parts[0]}.",
            _ => $"You need {string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]}.",
        };
    }

    /// <summary>What the next level still waits for (the story, a thing to find, or stars), or null.</summary>
    public static string? Locked(GameState state, BuildingLevelDef next, int chapter)
    {
        if (chapter < next.MinChapter) return $"Opens in Chapter {next.MinChapter}";
        if (next.RequiresFlag is not null && state.Flags.GetValueOrDefault(next.RequiresFlag) == 0) return $"Needs {next.Requires}";
        int stars = Village.InnService.Stars(state);
        return stars < next.MinStars ? $"Needs {next.MinStars} ★ · you have {stars}" : null;
    }

    /// <summary>Pays for the next level and books the work. The chapter says which projects are open yet.</summary>
    public static ActionResult Book(GameState state, GameContent content, string buildingId, int chapter)
    {
        if (!content.Buildings.TryGetValue(buildingId, out var def)) return ActionResult.Refused("That isn't something you can build.");
        if (state.Constructing.ContainsKey(buildingId)) return ActionResult.Refused(AlreadyBuilding);

        int level = state.Level(buildingId);
        var next = def.Next(NextLevel(state, content, buildingId) - 1);
        if (next is null) return ActionResult.Refused(BestLevel);
        if (Locked(state, next, chapter) is { } why) return ActionResult.Refused(RestorationService.Sentence(why));
        if (def.Restoration && level == 1)
        {
            string called = buildingId == Buildings.Inn ? "Old Inn" : "café";
            return ActionResult.Refused($"The {called} is restored piece by piece: use the {called} restoration screen.");
        }

        var missing = Missing(next, state.Wallet, state.Inventory);
        if (missing.Count > 0) return ActionResult.Refused(MissingWords(missing, content));

        state.Wallet.Spend(next.Coins, Records.CoinFlow.Build);
        foreach (var (item, need) in next.Needs) InventoryService.Take(state.Inventory, item, need);

        int nights = Nights(state);
        state.Constructing[buildingId] = nights;
        string ready = nights == 1 ? "ready tomorrow" : "ready in 2 days";
        return new ActionResult(true, Note: $"{next.Name}: building has begun, {ready}.");
    }

    /// <summary>The night counts every job down; finished buildings go up a level. Returns their ids in a fixed order.</summary>
    public static IReadOnlyList<string> Night(GameState state, GameContent content)
    {
        var finished = new List<string>();
        foreach (string id in state.Constructing.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
        {
            state.Constructing[id]--;
            if (state.Constructing[id] > 0) continue;
            state.Constructing.Remove(id);
            state.BuildingLevels[id] = NextLevel(state, content, id);
            ApplyLevel(state, content, id);
            finished.Add(id);
        }
        return finished;
    }

    /// <summary>Things a level changes in stored numbers (everything else reads the level when it is used).</summary>
    public static void ApplyLevel(GameState state, GameContent content, string buildingId)
    {
        switch (buildingId)
        {
            case Buildings.Farmhouse:
                StaminaService.SetFarmhouseLevel(state.Player.Stamina, state.Level(Buildings.Farmhouse), content);
                break;
            case Buildings.Inn:
                Village.InnService.ApplyLevel(state, content);
                break;
            case Buildings.Shed:
                state.Inventory.Storage.Capacity = InventoryService.StorageCapacity(state.Level(Buildings.Shed), state.StorageSheds, state.HarvestCrates, content);
                break;
        }
    }

    /// <summary>"Ready in 2 days" / "Ready tomorrow" for a building under construction, else null.</summary>
    public static string? StatusWords(GameState state, string buildingId) =>
        state.Constructing.TryGetValue(buildingId, out int nights)
            ? nights <= 1 ? "Ready tomorrow" : $"Ready in {nights} days"
            : null;
}
