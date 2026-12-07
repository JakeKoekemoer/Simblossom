using Simblossom.Contracts;
using Simblossom.Domain.Construction;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>Buildings and upgrades (Appendix B17).</summary>
public sealed partial class GameSession
{
    private CommandResult DoUpgrade(string buildingId)
    {
        int next = Content.Buildings.ContainsKey(buildingId) ? ConstructionService.NextLevel(State, Content, buildingId) : 0;
        var result = ConstructionService.Book(State, Content, buildingId, Chapter);
        if (!result.Ok) return From(result);

        Raise(new CoinsChanged(State.Wallet.Coins));
        Raise(new BuildingBooked(buildingId, next));
        RequestAutosave("upgrade");
        return From(result);
    }

    /// <summary>The night's construction step: counters go down and finished buildings go up a level.</summary>
    internal void RunConstruction(NightReport report)
    {
        foreach (string id in ConstructionService.Night(State, Content))
        {
            var def = Content.Building(id);
            int level = State.Level(id);
            Raise(new BuildingFinished(id, def.Level(level).Name, level));
            if (id == Buildings.Greenhouse && State.Fields.ContainsKey(GreenhouseField)) SyncGreenhouse();
            if (id == Buildings.Footbridge) World?.Rebuild(State); // the way over the river opens
            report.ExtraRows.Add(new MorningRow("ui/icons/storage", $"{def.Name}: {def.Level(level).Name} is finished.", id == Buildings.Footbridge ? "farm" : "upgrades"));
        }
    }

    /// <summary>Every building with its level, what the next level gives and costs, and what is still missing.</summary>
    public UpgradesSnapshot BuildUpgrades()
    {
        var rows = new List<UpgradeRow>();
        foreach (var def in Content.Buildings.Values.OrderBy(b => b.Kind, StringComparer.Ordinal).ThenBy(b => Array.IndexOf(Buildings.All.ToArray(), b.Id)))
        {
            int level = ConstructionService.CurrentLevel(State, Content, def.Id);
            int nextNumber = ConstructionService.NextLevel(State, Content, def.Id);
            var current = def.Level(level);
            var next = def.Next(nextNumber - 1);
            string status = ConstructionService.StatusWords(State, def.Id) is { } building ? $"Building · {building.ToLowerInvariant()}" : next is null ? "Fully upgraded" : "";

            var materials = next is null
                ? []
                : next.Needs.OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => new MaterialNeed(p.Key, Content.Item(p.Key).Name, p.Value, State.Inventory.CountEverywhere(p.Key))).ToList();
            var missing = next is null ? [] : ConstructionService.Missing(next, State.Wallet, State.Inventory);
            string? locked = next is null ? null : ConstructionService.Locked(State, next, Chapter);

            rows.Add(new UpgradeRow(
                def.Id, def.Name, def.Kind, level, def.MaxLevel, current.Name, current.Effect,
                next?.Name, next?.Effect, next?.Coins ?? 0, materials, status,
                next is not null && missing.Count == 0 && locked is null && !State.Constructing.ContainsKey(def.Id),
                locked,
                missing.Count == 0 ? null : ConstructionService.MissingWords(missing, Content),
                next is null ? 0 : nextNumber));
        }
        return new UpgradesSnapshot(rows, State.Wallet.Coins);
    }
}
