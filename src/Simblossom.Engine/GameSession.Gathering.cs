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
}
