using Simblossom.Contracts;
using Simblossom.Domain.Bench;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>The bench scene (SB-24): thoughts, and later the chimes, visitors and the rested buff.</summary>
public sealed partial class GameSession
{
    /// <summary>The last thoughts shown, newest last, comma separated, kept in the save's notes.</summary>
    public const string RecentThoughtsNote = "bench.recent";

    private BenchSession NewBenchSession(string benchId, string set, Pt anchor)
    {
        var level = BenchLevelFor(benchId);
        return new(benchId, Content.Bench, () => PickThought(set), () => level.Visitors ? RollVisitor(benchId) : null, () => level.Rested && GrantRested(), Raise)
        { HasChimes = benchId == "cottage" && level.Chimes, RestPerSecond = level.RestPerSecond, AnchorX = anchor.X, AnchorY = anchor.Y };
    }

    /// <summary>SB-34: the cottage bench follows the farm's bench level; a Garden bench and the village bench always give the top level.</summary>
    private BenchLevelRules BenchLevelFor(string benchId) =>
        benchId == "cottage" ? Content.Bench.ForLevel(State.Level(Buildings.Bench)) : Content.Bench.Top;

    /// <summary>Points of rest a second while sitting on this bench (see <see cref="BenchLevelFor"/>).</summary>
    public int RestPerSecondFor(string benchId) => BenchLevelFor(benchId).RestPerSecond;

    /// <summary>"cottage", "garden" (any "garden:&lt;spot&gt;") or "village".</summary>
    private static string BenchKind(string benchId) => benchId.StartsWith("garden", StringComparison.Ordinal) ? "garden" : benchId;

    private bool GrantRested()
    {
        if (!StaminaService.GrantRested(State.Player.Stamina, Content.Bench.RestedCharges)) return false;
        Raise(new RestedGranted(Content.Bench.RestedCharges));
        RaiseStamina();
        Touch();
        return true;
    }

    private string? RollVisitor(string benchId) =>
        VisitorRoller.Roll(Content.Bench.Visitors, State.Date.Season, State.Level(Buildings.Farmhouse), BenchKind(benchId), State.Rng.Get(RngStreams.Bench))?.Id;

    private CommandResult DoTapVisitor()
    {
        if (_bench?.TapVisitor() is not { } id) return CommandResult.Refused("There's nobody here.");
        bool first = VisitorAlmanac.Record(State.Notes, id, State.Date.Season);
        Raise(new VisitorReacted(id, first));
        if (first) RequestAutosave("almanac");
        return CommandResult.Done;
    }

    /// <summary>Debug builds and tests: a visitor comes to the bench now. False when the farmer is not sitting or one is already there.</summary>
    public bool DebugVisitor(string id) => _bench?.ForceVisitor(id) ?? false;

    /// <summary>The Journal's Visitors page: the four small visitors, met or not, with the season each was first seen in.</summary>
    public VisitorAlmanacSnapshot BuildVisitorAlmanac()
    {
        var met = VisitorsMet;
        var slots = Content.Bench.Visitors.Kinds.Select(k =>
            met.TryGetValue(k.Id, out var season)
                ? new VisitorSlot(k.Id, k.Name, true, $"First met in {season}", k.Text, "props/visitor_" + k.Id + "_a", "")
                : new VisitorSlot(k.Id, "?", false, "Not met yet", "", "props/visitor_" + k.Id + "_a", "Sit quietly on a bench and see who comes.")).ToList();
        int count = slots.Count(s => s.Met);
        return new VisitorAlmanacSnapshot(slots, count, slots.Count, $"{count} of {slots.Count} visitors met");
    }

    /// <summary>The visitors met so far and the season each was first seen (the Journal's Visitors page).</summary>
    public IReadOnlyDictionary<string, Domain.Calendar.Season> VisitorsMet => VisitorAlmanac.Read(State.Notes);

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
