using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Story;

/// <summary>The saved counters objectives read. Every one is a flag, so it is saved with the farm.</summary>
public static class Stats
{
    public const string Cleared = "stat.cleared", Planted = "stat.planted", Watered = "stat.watered", Nights = "stat.nights";
    public const string Harvest = "stat.harvest", Sold = "stat.sold", Recurring = "stat.recurring", Lease = "stat.lease";
    public const string Cooked = "stat.cooked", KitchenRequests = "stat.requests";
    public const string MarketRuns = "stat.marketruns", MarketDistinct = "stat.marketdistinct", Compost = "stat.compost";
    public const string Supplier = "stat.supplier", Opinions = "stat.opinions", StallDistinct = "stat.stalldistinct";
    public const string RecurringBase = "stat.recurring.base";
    /// <summary>Pieces of starting clutter cleared (SB-22).</summary>
    public const string Clutter = "stat.clutter";
    public const string MarketRunsChapter = "stat.marketruns.chapter", MarketDistinctChapter = "stat.marketdistinct.chapter";

    public static string Arrived(string target) => $"stat.arrived.{target}";

    public static string Chat(string resident) => $"stat.chat.{resident}";

    public static string HarvestOf(string item) => $"stat.harvest.{item}";

    public static string SoldOf(string item) => $"stat.sold.{item}";

    public static string SlipDelivered(int id) => $"slip.delivered.{id}";

    public static void Bump(GameState s, string key, int by = 1) => s.Flags[key] = s.Flags.GetValueOrDefault(key) + by;

    public static void Max(GameState s, string key, int value) => s.Flags[key] = Math.Max(s.Flags.GetValueOrDefault(key), value);
}

/// <summary>How far an objective has got: "3 of 6". Pure: reads the saved counters and nothing else.</summary>
public static class ObjectiveEvaluator
{
    public static readonly IReadOnlyList<string> KnownTypes =
    [
        "ArriveAt", "ClearPlots", "PlantCount", "WaterCount", "DayEnded", "HarvestAny", "Harvest", "SellToStore", "OpenChat",
        "BuildingLevel", "DeliverSlip", "RecurringSlipsDelivered", "PayLease", "MarketRun", "CompostUses", "SupplierGoodSold",
        "SceneSeen", "OpinionsHeard", "StallDistinctItems", "Flag", "AllOf", "ClutterCleared", "KitchenRequestsDone", "DishCooked", "StarsEarned",
    ];

    public static (int Current, int Target) Progress(GameState s, PredicateDef p)
    {
        int Flag(string key) => s.Flags.GetValueOrDefault(key);
        (int, int) Counted(string key) => (Math.Min(Flag(key), p.Count), p.Count);

        switch (p.Type)
        {
            case "ArriveAt": return (Flag(Stats.Arrived(p.Target ?? "")) > 0 ? 1 : 0, 1);
            case "ClearPlots": return Counted(Stats.Cleared);
            case "PlantCount": return Counted(Stats.Planted);
            case "WaterCount": return Counted(Stats.Watered);
            case "DayEnded": return Counted(Stats.Nights);
            case "HarvestAny": return (Flag(Stats.Harvest) > 0 ? 1 : 0, 1);
            case "Harvest": return Counted(Stats.HarvestOf(p.Item ?? ""));
            case "SellToStore": return Counted(p.Item is null ? Stats.Sold : Stats.SoldOf(p.Item));
            case "OpenChat": return (Flag(Stats.Chat(p.Resident ?? "")) > 0 ? 1 : 0, 1);
            case "BuildingLevel": return (Math.Min(s.Level(p.Building ?? ""), p.Level), p.Level);
            case "DeliverSlip": return (int.TryParse(p.Id, out int slip) && Flag(Stats.SlipDelivered(slip)) > 0 ? 1 : 0, 1);
            case "RecurringSlipsDelivered": return (Math.Min(Math.Max(0, Flag(Stats.Recurring) - Flag(Stats.RecurringBase)), p.Count), p.Count);
            case "PayLease": return (Math.Min(Flag(Stats.Lease), p.Amount), p.Amount);
            case "MarketRun": return (Flag(Stats.MarketRunsChapter) > 0 && Flag(Stats.MarketDistinctChapter) >= p.Count ? 1 : 0, 1);
            case "CompostUses": return Counted(Stats.Compost);
            case "SupplierGoodSold": return (Flag(Stats.Supplier) > 0 ? 1 : 0, 1);
            case "SceneSeen": return (StoryService.Seen(s, p.Id ?? "") ? 1 : 0, 1);
            case "OpinionsHeard": return Counted(Stats.Opinions);
            case "StallDistinctItems": return Counted(Stats.StallDistinct);
            case "ClutterCleared": return Counted(Stats.Clutter);
            case "KitchenRequestsDone": return Counted(Stats.KitchenRequests);
            case "StarsEarned": return Counted(Village.InnService.StarsFlag);
            case "DishCooked": return ((p.Item is null ? Flag(Stats.Cooked) : Kitchen.KitchenService.TimesCooked(s, p.Item)) > 0 ? 1 : 0, 1);
            case "Flag":
            {
                int need = Math.Max(1, p.Amount);
                return (Math.Min(Flag(p.Name ?? ""), need), need);
            }
            case "AllOf":
            {
                var parts = p.All ?? [];
                int done = parts.Count(c => IsDone(s, c));
                return (done, Math.Max(1, parts.Count));
            }
            default: return (0, 1);
        }
    }

    public static bool IsDone(GameState s, PredicateDef p)
    {
        var (current, target) = Progress(s, p);
        return current >= target;
    }
}

/// <summary>What one evaluation of the story changed.</summary>
public sealed class StoryUpdate
{
    public List<ObjectiveDef> Completed { get; } = [];
    public List<ChapterDef> ChaptersCompleted { get; } = [];
    public List<string> ScenesQueued { get; } = [];
    public List<string> Notes { get; } = [];
    /// <summary>Words to show now (an optional task finished: "The yard looks like someone lives here.").</summary>
    public List<string> Toasts { get; } = [];
    public bool Changed => Completed.Count > 0 || ChaptersCompleted.Count > 0 || ScenesQueued.Count > 0;
}

/// <summary>
/// The story runner (Appendix C): which objectives are showing, which are done, chapter unlocks, scene triggers and
/// effects. All of its memory lives in the farm's flags and notes.
/// </summary>
public static class StoryService
{
    public const string ChapterFlag = "chapter";
    public const string DoneNote = "story.done", SeenNote = "story.seen", PendingNote = "story.pending", ChoicesNote = "story.choices", EndedFlag = "story.ended";

    // ---- small saved sets (comma separated ids in the notes) ----

    private static HashSet<string> Set(GameState s, string key) =>
        s.Notes.TryGetValue(key, out string? text) && text.Length > 0 ? [.. text.Split(',')] : [];

    private static void Store(GameState s, string key, IEnumerable<string> values)
    {
        var list = values.Distinct().Order(StringComparer.Ordinal).ToList();
        if (list.Count == 0) s.Notes.Remove(key);
        else s.Notes[key] = string.Join(',', list);
    }

    public static bool IsDone(GameState s, string objectiveId) => Set(s, DoneNote).Contains(objectiveId);

    public static bool Seen(GameState s, string sceneId) => Set(s, SeenNote).Contains(sceneId);

    public static void MarkSeen(GameState s, string sceneId)
    {
        var seen = Set(s, SeenNote);
        seen.Add(sceneId);
        Store(s, SeenNote, seen);
        var pending = Set(s, PendingNote);
        if (pending.Remove(sceneId)) Store(s, PendingNote, pending);
    }

    public static bool ChoiceUsed(GameState s, string sceneId, int line, int choice) => Set(s, ChoicesNote).Contains($"{sceneId}.{line}.{choice}");

    public static void UseChoice(GameState s, string sceneId, int line, int choice)
    {
        var used = Set(s, ChoicesNote);
        used.Add($"{sceneId}.{line}.{choice}");
        Store(s, ChoicesNote, used);
    }

    /// <summary>Scenes waiting to be shown, in the order they were queued.</summary>
    public static IReadOnlyList<string> Pending(GameState s) =>
        s.Notes.TryGetValue(PendingNote, out string? text) && text.Length > 0 ? text.Split(',') : [];

    public static void Enqueue(GameState s, string sceneId) => Queue(s, sceneId);

    private static void Queue(GameState s, string sceneId)
    {
        if (Seen(s, sceneId)) return;
        var pending = Pending(s).ToList();
        if (pending.Contains(sceneId)) return;
        pending.Add(sceneId);
        s.Notes[PendingNote] = string.Join(',', pending);
    }

    // ---- chapters and objectives ----

    /// <summary>The current chapter: 0 is the Prologue.</summary>
    public static int Chapter(GameState s, int fallback = 1) => s.Flags.GetValueOrDefault(ChapterFlag, fallback);

    /// <summary>The objectives showing now: one at a time in a sequential chapter, otherwise every one not yet done.</summary>
    public static IReadOnlyList<ObjectiveDef> Showing(GameState s, StoryContent story)
    {
        var chapter = story.Chapter(Chapter(s));
        if (chapter is null) return [];

        var open = chapter.Objectives.Where(o => !o.Optional && !IsDone(s, o.Id)).ToList();
        return chapter.Sequential ? open.Take(1).ToList() : open;
    }

    /// <summary>Optional tasks the player can see now: from this chapter or an earlier one, once the step they come after is done.</summary>
    public static IReadOnlyList<ObjectiveDef> Extras(GameState s, StoryContent story)
    {
        int current = Chapter(s);
        return story.Chapters.Where(c => c.Number <= current)
            .SelectMany(c => c.Objectives)
            .Where(o => o.Optional && (o.After is null || IsDone(s, o.After)))
            .ToList();
    }

    /// <summary>The task chip text: the first showing objective, or null when the chapter is waiting on something else.</summary>
    public static string? TaskText(GameState s, StoryContent story) => Showing(s, story).FirstOrDefault()?.Text;

    /// <summary>Marks everything that is now true as done, finishes chapters, unlocks the next, and queues scenes.</summary>
    public static StoryUpdate Evaluate(GameState s, GameContent content)
    {
        var update = new StoryUpdate();
        var story = content.Story;

        for (int guard = 0; guard < 64; guard++)
        {
            bool progressed = false;
            var chapter = story.Chapter(Chapter(s));
            if (chapter is null) break;

            foreach (var extra in Extras(s, story).Where(o => !IsDone(s, o.Id)).ToList())
            {
                if (!ObjectiveEvaluator.IsDone(s, extra.Predicate)) continue;
                var finished = Set(s, DoneNote);
                finished.Add(extra.Id);
                Store(s, DoneNote, finished);
                update.Completed.Add(extra);
                if (Apply(s, content, extra.Effects) is { Length: > 0 } words && extra.Toast is null) update.Toasts.Add(words);
                if (extra.Toast is not null) update.Toasts.Add(extra.Toast);
                QueueTriggered(s, story, "afterObjective", extra.Id, update);
                progressed = true;
            }

            foreach (var objective in Showing(s, story).ToList())
            {
                if (!ObjectiveEvaluator.IsDone(s, objective.Predicate)) continue;

                var done = Set(s, DoneNote);
                done.Add(objective.Id);
                Store(s, DoneNote, done);
                update.Completed.Add(objective);
                QueueTriggered(s, story, "afterObjective", objective.Id, update);
                progressed = true;
                if (chapter.Sequential) break; // the next one may be done already: look again
            }

            if (chapter.Objectives.Where(o => !o.Optional).All(o => IsDone(s, o.Id)) && story.Chapter(chapter.Number + 1) is not null && Chapter(s) == chapter.Number)
            {
                update.ChaptersCompleted.Add(chapter);
                if (chapter.EndScene is not null) { Queue(s, chapter.EndScene); update.ScenesQueued.Add(chapter.EndScene); }
                if (chapter.MorningNote is not null) update.Notes.Add(chapter.MorningNote);
                QueueTriggered(s, story, "afterChapter", chapter.Id, update);
                s.Flags[ChapterFlag] = chapter.Number + 1;
                s.Flags[Stats.RecurringBase] = s.Flags.GetValueOrDefault(Stats.Recurring); // "during this chapter" counts from here
                s.Flags[Stats.MarketRunsChapter] = 0;
                s.Flags[Stats.MarketDistinctChapter] = 0;
                QueueTriggered(s, story, "chapterStart", story.Chapter(chapter.Number + 1)!.Id, update);
                progressed = true;
            }
            else if (chapter.Objectives.Where(o => !o.Optional).All(o => IsDone(s, o.Id)) && story.Chapter(chapter.Number + 1) is null && s.Flags.GetValueOrDefault(EndedFlag) == 0)
            {
                // The last chapter: its end is the finale; the story runner only records it.
                s.Flags[EndedFlag] = 1;
                if (chapter.EndScene is not null) { Queue(s, chapter.EndScene); update.ScenesQueued.Add(chapter.EndScene); }
                update.ChaptersCompleted.Add(chapter);
                progressed = true;
            }

            if (!progressed) break;
        }

        return update;
    }

    private static void QueueTriggered(GameState s, StoryContent story, string on, string id, StoryUpdate update)
    {
        foreach (var scene in story.Scenes.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            if (scene.Trigger is null || scene.Trigger.On != on || scene.Trigger.Id != id) continue;
            if (Seen(s, scene.Id) && !scene.Repeatable) continue;
            Queue(s, scene.Id);
            update.ScenesQueued.Add(scene.Id);
        }
    }

    /// <summary>
    /// Scenes that start when a place opens ("openstore", "map"…): only the ones for this chapter that have not been
    /// seen. Returns the first one to show (and queues it), or null.
    /// </summary>
    public static string? SceneOnOpen(GameState s, StoryContent story, string place)
    {
        int chapter = Chapter(s);
        foreach (var scene in story.Scenes.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            var t = scene.Trigger;
            if (t is null || t.On != "open" || t.Place != place) continue;
            if (t.Chapter >= 0 && t.Chapter != chapter) continue;
            if (Seen(s, scene.Id) && !scene.Repeatable) continue;
            if (t.Id is not null && !IsDone(s, t.Id) && !Seen(s, t.Id)) continue; // needs this objective or scene first
            return scene.Id;
        }
        return null;
    }

    // ---- effects ----

    /// <summary>Applies what a scene, choice or objective gives. Returns words for the toast, or null.</summary>
    public static string? Apply(GameState s, GameContent content, IReadOnlyList<EffectDef>? effects)
    {
        if (effects is null) return null;
        var notes = new List<string>();

        foreach (var e in effects)
        {
            switch (e.Type)
            {
                case "flag": s.Flags[e.Name ?? ""] = e.Value; break;
                case "bump": Stats.Bump(s, e.Name ?? "", Math.Max(1, e.Value)); break;
                case "coins":
                    s.Wallet.Earn(e.Amount, Records.CoinFlow.Story);
                    notes.Add($"+{e.Amount} coins");
                    break;
                case "item":
                    if (content.Items.TryGetValue(e.Item ?? "", out var item))
                    {
                        var added = InventoryService.Add(s.Inventory, item.Id, Quality.Standard, e.Amount);
                        if (!added.Result.Ok) InventoryService.AddToStorageFirst(s.Inventory, item.Id, Quality.Standard, e.Amount);
                        notes.Add($"+{e.Amount} {item.Name.ToLowerInvariant()}");
                    }
                    break;
                case "seeds":
                    if (content.Crops.TryGetValue(e.Item ?? "", out var crop))
                    {
                        InventoryService.AddSeeds(s.Inventory, crop.Id, e.Amount);
                        notes.Add($"+{e.Amount} {crop.Name.ToLowerInvariant()} seeds");
                    }
                    break;
                case "friendship":
                    if (content.Residents.ContainsKey(e.Resident ?? "")) FriendshipService.Add(s.Resident(e.Resident!), e.Amount, content);
                    break;
                case "hen":
                    s.Flags["hens.arrived"] = 1;
                    notes.Add("a hen has arrived");
                    break;
                case "greenhouse": s.Flags["greenhouse.open"] = 1; break;
                case "tool" when e.Name == "rod":
                    if (s.Tools.RodLevel < e.Value)
                    {
                        s.Tools.RodLevel = e.Value;
                        string rodName = content.Fish.Rod(e.Value)?.Name ?? "rod";
                        notes.Add($"You found a {rodName.ToLowerInvariant()}");
                    }
                    break;
            }
        }
        return notes.Count == 0 ? null : string.Join(" · ", notes);
    }

    /// <summary>Marks a scene seen and applies its own effects (choices apply theirs as they are picked).</summary>
    public static string? Finish(GameState s, GameContent content, SceneDef scene)
    {
        bool already = Seen(s, scene.Id);
        MarkSeen(s, scene.Id);
        return already ? null : Apply(s, content, scene.Effects); // what a scene gives, it gives once
    }
}
