using Simblossom.Contracts;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>The story runner's place in the engine (Appendix C): counters, evaluation, scenes and the task chip.</summary>
public sealed partial class GameSession
{
    public const string LeaseAmountMessage = "The lease instalment is 400 coins.";

    private bool _inStory;

    /// <summary>A place opened (store, farm, resident.shopkeeper…): a scene for it may start now.</summary>
    public void PlaceOpened(string place)
    {
        if (IsPractice) return; // the practice farm has no story
        string? id = StoryService.SceneOnOpen(State, Content.Story, place);
        if (id is null || StoryService.Pending(State).Contains(id)) return;
        StoryService.Enqueue(State, id);
        Raise(new ScenePending(id));
    }

    /// <summary>Story text with the player's name, farm and pronouns filled in.</summary>
    public string Say(string text) => StoryText.Format(text, State);

    /// <summary>The scene the player should see next, or null.</summary>
    public string? PendingScene => StoryService.Pending(State).FirstOrDefault();

    public SceneDef? Scene(string id) => Content.Story.Scene(id);

    /// <summary>
    /// Looks at the counters: finishes objectives, unlocks chapters, queues scenes and slips, and tells everyone.
    /// Safe to call as often as you like.
    /// </summary>
    internal void RunStory()
    {
        if (_inStory || IsPractice) return;
        _inStory = true;
        try
        {
            var update = StoryService.Evaluate(State, Content);
            foreach (var done in update.Completed)
            {
                Raise(new ObjectiveCompleted(done.Id, done.Text));
                if (done.Id.StartsWith('c') || done.Id.StartsWith('p')) Raise(new ToastEvent($"Done: {done.Text}"));
            }
            foreach (string toast in update.Toasts) Raise(new ToastEvent(toast));
            foreach (var chapter in update.ChaptersCompleted)
            {
                if (Content.Story.Chapter(chapter.Number + 1) is { } next) Raise(new ChapterUnlocked(next.Number, next.Label, next.Title));
                foreach (string note in update.Notes) _morningNotes.Add(note);
            }
            if (update.Completed.Count > 0 || update.ChaptersCompleted.Count > 0) ArriveSlips(update);
            foreach (string scene in update.ScenesQueued) Raise(new ScenePending(scene));
            if (update.Changed) RequestAutosave("story");
        }
        finally
        {
            _inStory = false;
        }
    }

    private readonly List<string> _morningNotes = [];

    /// <summary>Night step 7: the story looks at the day, and chapter notes join the Morning summary.</summary>
    internal void RunStoryNight(NightReport report)
    {
        if (IsPractice) return; // no story and no order slips overnight on the practice farm
        RunStory();
        // SB-22: when the farm's label changed since the last morning, say so, with a shortcut to the Charm sheet.
        var charm = Charm;
        if (State.Notes.TryGetValue("charm.morning", out string? last) && last != charm.Label)
        {
            var snap = CharmReader.ToSnapshot(charm);
            report.ExtraRows.Add(new MorningRow("ui/icons/seeds", $"Your farm now looks {charm.Label} · {CharmPresenter.PricesText(snap)}", "charm"));
        }
        State.Notes["charm.morning"] = charm.Label;
        foreach (string note in _morningNotes) report.ExtraRows.Add(new MorningRow("ui/icons/journal", note, "journal"));
        _morningNotes.Clear();
        RunFishingNight(report);
        RunSlipsNight(report);
        RunRequestsNight(report);
        RunInnNight(report);
        RunRiverNight();
    }


    private CommandResult DoFinishScene(string sceneId)
    {
        var scene = Content.Story.Scene(sceneId);
        if (scene is null) return CommandResult.Refused("There is no such scene.");

        string? note = StoryService.Finish(State, Content, scene);
        if (scene.Effects?.Any(e => e.Type == "hen") == true) Raise(new ToastEvent("A hen has arrived at the coop."));
        if (State.Flags.GetValueOrDefault("greenhouse.open") != 0) SyncGreenhouse();
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("scene");
        return new CommandResult(true, Note: note);
    }

    private CommandResult DoPickChoice(string sceneId, int line, int choice)
    {
        var scene = Content.Story.Scene(sceneId);
        var choices = scene is not null && line >= 0 && line < scene.Lines.Count ? scene.Lines[line].Choices : null;
        if (choices is null || choice < 0 || choice >= choices.Count) return CommandResult.Refused("That isn't a choice here.");

        var picked = choices[choice];
        if (picked.Once) StoryService.UseChoice(State, sceneId, line, choice);
        string? note = StoryService.Apply(State, Content, picked.Effects);
        return new CommandResult(true, Note: note);
    }

    private CommandResult DoOpenChat(string residentId)
    {
        if (!Content.Residents.ContainsKey(residentId)) return CommandResult.Refused("There's nobody by that name here.");
        State.Resident(residentId).Met = true;
        Stats.Bump(State, Stats.Chat(residentId));
        return CommandResult.Done;
    }

    private CommandResult DoPayLease(int amount)
    {
        if (StoryService.Chapter(State) != 1 || StoryService.IsDone(State, "c1g")) return CommandResult.Refused("There is no lease instalment due right now.");
        if (amount != 400) return CommandResult.Refused(LeaseAmountMessage);
        if (State.Wallet.Coins < amount) return CommandResult.Refused($"You need {amount - State.Wallet.Coins} more coins for the instalment.");

        State.Wallet.Coins -= amount;
        Stats.Bump(State, Stats.Lease, amount);
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("lease");
        return new CommandResult(true, Note: "Lease instalment paid: 400 coins.");
    }

    private CommandResult DoVisitGreenhouse()
    {
        bool ready = StoryService.IsDone(State, "c1c") || StoryService.Chapter(State) > 1;
        if (State.Flags.GetValueOrDefault("greenhouse.open") != 0) return CommandResult.Done;
        if (!ready) return CommandResult.Refused("The polytunnel is still torn and taped. Sell something first and the shopkeeper will lend the tape.");

        State.Flags["greenhouse.open"] = 1;
        SyncGreenhouse();
        return new CommandResult(true, Note: "You patched the polytunnel: three beds that grow in any weather.");
    }

    /// <summary>The Story tab: every chapter, the current one with its objectives and progress, later ones sealed.</summary>
    public JournalSnapshot BuildJournal()
    {
        int current = StoryService.Chapter(State);
        var showing = StoryService.Showing(State, Content.Story).Select(o => o.Id).ToHashSet(StringComparer.Ordinal);
        var rows = new List<ChapterRow>();

        foreach (var chapter in Content.Story.Chapters)
        {
            string state = chapter.Number < current ? "Done" : chapter.Number == current ? "Current" : "Sealed";
            var objectives = new List<ObjectiveRow>();
            if (state != "Sealed")
            {
                foreach (var o in chapter.Objectives)
                {
                    bool done = StoryService.IsDone(State, o.Id);
                    if (o.Optional && !done && o.After is not null && !StoryService.IsDone(State, o.After)) continue; // an extra shows once the step before it is done
                    if (!o.Optional && state == "Current" && !done && !showing.Contains(o.Id)) continue; // later steps of a sequential chapter stay hidden
                    var (have, need) = ObjectiveEvaluator.Progress(State, o.Predicate);
                    objectives.Add(new ObjectiveRow(o.Id, o.Text, o.Hint, done ? need : have, need, done, o.GoTo, o.Optional));
                }
            }
            rows.Add(new ChapterRow(chapter.Number, chapter.Label, chapter.Title, chapter.Blurb, state, objectives));
        }
        return new JournalSnapshot(rows, StoryTaskText(), current);
    }

    /// <summary>The task chip: the first objective showing, or what to do while the chapter waits.</summary>
    public string StoryTaskText() => IsPractice
        ? "Practice farm: learn the basics"
        : StoryService.TaskText(State, Content.Story) ?? "Keep farming. The village is watching.";
}
