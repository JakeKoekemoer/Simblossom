using Simblossom.Contracts;
using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>The bench scene (SB-24): thoughts, and later the chimes, visitors and the rested buff.</summary>
public sealed partial class GameSession
{
    /// <summary>The last thoughts shown, newest last, comma separated, kept in the save's notes.</summary>
    public const string RecentThoughtsNote = "bench.recent";

    private BenchSession NewBenchSession(string benchId, string set) =>
        new(benchId, Content.Bench, () => PickThought(set), Raise) { HasChimes = benchId == "cottage" };

    /// <summary>The decoration spot with a Wind chime standing on it, or null. Its tubes can be played from any bench (SB-26).</summary>
    public DecorSpot? WindChimeSpot =>
        World?.Layout.DecorSpots.FirstOrDefault(s => State.PlacedDecor.TryGetValue(s.Id, out string? id) && id == "wind_chime" && DecorField.Exists(s, State));

    private CommandResult DoTapChime(int index)
    {
        var chimes = Content.Bench.Chimes;
        if (_bench is null) return CommandResult.Refused("Sit down first.");
        bool flower = index >= 0 && index < chimes.Flowers;
        bool tube = index >= chimes.Flowers && index < chimes.Flowers + chimes.Tubes;
        if (flower && !_bench.HasChimes) return CommandResult.Refused("There are no bell-flowers here.");
        if (tube && WindChimeSpot is null) return CommandResult.Refused("There is no wind chime to play.");
        if (!flower && !tube) return CommandResult.Refused("That isn't a chime.");
        _bench.Tap(index);
        return CommandResult.Done;
    }

    /// <summary>What a thought may ask about (see <see cref="ThoughtFacts"/>). Worked out from the state each time; nothing is stored.</summary>
    public IReadOnlyDictionary<string, int> ThoughtFactsNow()
    {
        var fish = State.FishRecords;
        bool legendary = Content.Fish.Species.Any(s => s.Tier == Domain.Fishing.FishTier.Legendary && fish.Find(s.Id) is { TimesCaught: > 0 });
        return new Dictionary<string, int>
        {
            [ThoughtFacts.HasHen] = Domain.Construction.AnimalService.HensPresent(State) > 0 ? 1 : 0,
            [ThoughtFacts.HasRod] = State.Tools.RodLevel > 0 ? 1 : 0,
            [ThoughtFacts.CafeOpen] = State.Level(Buildings.Cafe) >= 2 ? 1 : 0,
            [ThoughtFacts.LegendaryCaught] = legendary ? 1 : 0,
            [ThoughtFacts.PondFished] = fish.Species.Values.Any(s => s.Seen) ? 1 : 0,
            [ThoughtFacts.ClutterRemaining] = World is null ? 0 : ClutterField.Present(World.Layout, State).Count(),
            [ThoughtFacts.CharmLabel] = Charm.LabelIndex,
            [ThoughtFacts.FinaleReached] = State.Flags.GetValueOrDefault(FinaleReadyFlag) != 0 || Ending != 0 ? 1 : 0,
        };
    }

    private ThoughtDef? PickThought(string set)
    {
        var context = new ThoughtContext(Domain.Story.StoryService.Chapter(State), State.Date.Season, State.Forecast.Today.Kind, ThoughtFactsNow(), set);
        var recent = RecentThoughts();
        var pick = ThoughtSelector.Pick(Content.Thoughts, context, recent, State.Rng.Get(RngStreams.Bench));
        if (pick is null) return null;

        recent.Add(pick.Id);
        while (recent.Count > Math.Max(1, Content.Bench.ThoughtsRemembered)) recent.RemoveAt(0);
        State.Notes[RecentThoughtsNote] = string.Join(',', recent);
        return pick;
    }

    private List<string> RecentThoughts() =>
        State.Notes.TryGetValue(RecentThoughtsNote, out string? text) && text.Length > 0 ? [.. text.Split(',')] : [];
}
