using Simblossom.Contracts;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>The story runner's place in the engine (Appendix C): counters, evaluation, scenes and the task chip.</summary>
public sealed partial class GameSession
{
    public const string LeaseAmountMessage = "The lease instalment is 400 coins.";

    private bool _inStory;

    /// <summary>The scene the player should see next, or null.</summary>
    public string? PendingScene => StoryService.Pending(State).FirstOrDefault();

    public SceneDef? Scene(string id) => Content.Story.Scene(id);

    /// <summary>
    /// Looks at the counters: finishes objectives, unlocks chapters, queues scenes and slips, and tells everyone.
    /// Safe to call as often as you like.
    /// </summary>
    internal void RunStory()
    {
        if (_inStory) return;
        _inStory = true;
        try
        {
            var update = StoryService.Evaluate(State, Content);
            foreach (var done in update.Completed)
            {
                Raise(new ObjectiveCompleted(done.Id, done.Text));
                if (done.Id.StartsWith('c') || done.Id.StartsWith('p')) Raise(new ToastEvent($"Done: {done.Text}"));
            }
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
        RunStory();
        foreach (string note in _morningNotes) report.ExtraRows.Add(new MorningRow("ui/icons/journal", note, "journal"));
        _morningNotes.Clear();
    }

    private void ArriveSlips(StoryUpdate update)
    {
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

    /// <summary>The task chip: the first objective showing, or what to do while the chapter waits.</summary>
    public string StoryTaskText() => StoryService.TaskText(State, Content.Story) ?? "Keep farming. The village is watching.";
}
