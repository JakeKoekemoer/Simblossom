using Simblossom.Contracts;
using Simblossom.Domain.Gathering;

namespace Simblossom.Engine;

/// <summary>P30.32: the forest, the old quarry and the iron mine. Not on the practice farm, where nothing is real yet.</summary>
public sealed partial class GameSession
{
    public const string PracticeGatherRefusal = "Grandpa says: not yet. Finish the lesson first.";

    /// <summary>The places for the gather panel, with what is left today. Built on request, not part of the cached snapshot.</summary>
    public IReadOnlyList<GatherRow> GatherPlaces()
    {
        var rows = new List<GatherRow>();
        foreach (var place in Content.Rules.GatherPlaces)
        {
            bool open = GatheringService.IsOpen(State, place) && !IsPractice;
            string? closed = IsPractice ? PracticeGatherRefusal
                : open ? null : $"Opens in chapter {place.OpensChapter}.";
            rows.Add(new GatherRow(place.Id, place.Name, place.Item, Content.Item(place.Item).Name,
                GatheringService.Left(State, place), place.PerDay, GatheringService.Cost(State, place), open, closed));
        }
        return rows;
    }

    /// <summary>What a place still needs the farmer to have (the axe, the pickaxe), or null when they have it or it needs nothing. For the village map's card (32.6).</summary>
    public string? GatherToolHint(string placeId)
    {
        if (GatheringService.Find(Content, placeId) is not { Tool: { } toolId }) return null;
        if (ToolService.Has(State, toolId)) return null;
        string tool = (ToolService.Find(Content, toolId)?.Name ?? toolId).ToLowerInvariant();
        return $"You need {("aeiou".Contains(tool[0]) ? "an" : "a")} {tool}. The Foreman at the old quarry sells them.";
    }

    private CommandResult DoGather(string placeId)
    {
        var place = GatheringService.Find(Content, placeId);
        if (place is null) return CommandResult.Refused("There is nowhere like that to gather.");
        if (IsPractice) return CommandResult.Refused(PracticeGatherRefusal);

        var result = GatheringService.Gather(State, Content, place);
        if (!result.Ok) return From(result);

        LearnFromGathering(place.Item);
        RaiseStamina();
        RequestAutosave("gather");
        return new CommandResult(true, Note: result.Note);
    }

    /// <summary>The Foreman's board (32.1).</summary>
    public IReadOnlyList<ToolShopRow> ToolShopRows() =>
        Content.Rules.ToolShopItems.Select(t =>
        {
            bool owned = ToolService.Has(State, t.Id);
            string? why = IsPractice ? PracticeGatherRefusal : ToolService.Refusal(State, Content, t.Id);
            return new ToolShopRow(t.Id, t.Name, t.Text, t.Price, owned, why is null, owned ? null : why);
        }).ToList();

    private CommandResult DoBuyTool(string toolId)
    {
        if (IsPractice) return CommandResult.Refused(PracticeGatherRefusal);
        var result = ToolService.Buy(State, Content, toolId);
        if (!result.Ok) return From(result);
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("tool");
        Touch();
        return new CommandResult(true, Note: result.Note);
    }
}
