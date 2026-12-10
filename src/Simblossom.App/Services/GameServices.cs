using Microsoft.Extensions.Logging;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Tips;
using Simblossom.Engine;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Saves;
using Simblossom.Infrastructure.Tuning;

namespace Simblossom.App.Services;

/// <summary>Reads content files from the APK ("content/…").</summary>
public sealed class PackageContentSource(PackageAssetSource assets) : IContentSource
{
    public Stream? Open(string name) => assets.Open("content/" + name);
}

/// <summary>
/// The running game for the App: content and layout loaded once, the save slots, and the current session.
/// It holds no rules; it wires Engine, Infrastructure and the screens together.
/// </summary>
public sealed class GameServices
{
    private readonly ILogger<GameServices> _log;

    public GameServices(PackageAssetSource assets, ILogger<GameServices> log)
    {
        _log = log;
        // The player's own numbers (B30) are kept with the app and written over the packaged content before anything reads it.
        _tuningStore = new TuningStore(FileSystem.AppDataDirectory);
        var sounds = Simblossom.Audio.AudioTuning.Numbers()
            .Select(n => new TunableNumber(n.Key, "Music and sounds", n.Name, n.Standard, n.Min, n.Max, n.Step)).ToList();
        var source = new PackageContentSource(assets);
        Tuner = new Tuner(source, _tuningStore.Load(), sounds);
        Spaces = Simblossom.Infrastructure.Content.SpaceLayoutLoader.Load(source);
        Domain.Calendar.GameDate.SetSeasonLength(Content.Rules.Calendar.DaysPerSeason);
        Saves = new SaveRepository(FileSystem.AppDataDirectory, Content, SaveMigrations.All);
        log.LogInformation("Content loaded: {Crops} crops, {Items} items, {Fields} fields", Content.Crops.Count, Content.Items.Count, Layout.Fields.Count);
    }

    private readonly TuningStore _tuningStore;

    /// <summary>Every number the player can change, and the game as it comes out with their changes.</summary>
    public Tuner Tuner { get; }

    public GameContent Content => Tuner.Content;

    public FarmLayout Layout => Tuner.Layout;

    /// <summary>The places to walk besides the farm: the forest, the old quarry and the iron mine (32.3).</summary>
    public IReadOnlyList<PlaySpace> Spaces { get; }

    /// <summary>Raised after the player's numbers changed and the farm has taken them up.</summary>
    public event Action? TuningChanged;

    /// <summary>Call after any change through <see cref="Tuner"/>: keeps it, and hands it to the farm being played.</summary>
    public void ApplyTuning()
    {
        try
        {
            _tuningStore.Save(Tuner.Profile);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.LogError(e, "Keeping the tuning numbers failed");
        }
        Domain.Calendar.GameDate.SetSeasonLength(Content.Rules.Calendar.DaysPerSeason);
        _real?.Retune(Content, Layout);
        Session?.Retune(Content, Layout);
        Save("tuning");
        TuningChanged?.Invoke();
    }

    public SaveRepository Saves { get; }

    /// <summary>The farm being played, or null on the title screen.</summary>
    public GameSession? Session { get; private set; }

    /// <summary>The real farm, kept aside while the practice farm is being played; null otherwise.</summary>
    private GameSession? _real;

    private bool _practiceFirstRun;

    /// <summary>True while the practice farm (the guided walkthrough, apart from the real game) is up. It is never saved.</summary>
    public bool IsPractice => _real is not null;

    /// <summary>True when this practice is the one a new farm starts with (the intro storybook and the real farm follow it), not a replay.</summary>
    public bool PracticeIsFirstRun => _practiceFirstRun;

    /// <summary>The save slot of the current session (1–3).</summary>
    public int Slot { get; private set; } = 1;

    /// <summary>The market day just worked out, for the market scene and the results screen to play back and show.</summary>
    public Simblossom.Contracts.MarketReport? LastMarket { get; set; }

    /// <summary>Raised when a session starts or ends, so screens can attach to it.</summary>
    public event Action? SessionChanged;

    /// <summary>Raised when loading had to fall back to the backup save: the message to show.</summary>
    public event Action<string>? LoadMessage;

    public void StartNew(NewGameOptions options, int slot)
    {
        var state = NewGame.Create(Content, options with { SpawnX = Layout.Spawn.X, SpawnY = Layout.Spawn.Y, HomePlotIds = Layout.Fields[FarmLayout.HomeField].Plots.Select(p => p.Id).ToList() });
        Attach(new GameSession(state, Content), slot);
        Save("new farm");
        // A new farm starts with its practice farm. The real farm is already saved, marked as waiting for it.
        if (NeedsPractice) BeginPractice(firstRun: true);
    }

    private bool NeedsPractice => Session is { } s && s.State.Flags.ContainsKey(TutorialService.PendingFlag);

    /// <summary>
    /// Puts the practice farm up in place of the real one, which waits untouched. It is built from the player's name and look and is
    /// never saved. <paramref name="firstRun"/> is true for a new farm's own practice, false for a replay from How to play.
    /// </summary>
    public void BeginPractice(bool firstRun)
    {
        if (Session is not { } real || _real is not null) return;
        if (!firstRun) Save("before practice");

        var state = PracticeFarm.Create(Content, real.State.Player, Layout.Spawn.X, Layout.Spawn.Y, Layout.Fields[FarmLayout.HomeField].Plots.Select(p => p.Id).ToList());
        var practice = new GameSession(state, Content);
        practice.AttachWorld(Layout); // no autosave hook: nothing the practice does is kept
        _real = real;
        _practiceFirstRun = firstRun;
        Session = practice;
        SessionChanged?.Invoke();
    }

    /// <summary>
    /// The practice is over (finished or skipped): the real farm comes back, knowing the practice is done and that the cards it taught
    /// need not be shown again, and is saved.
    /// </summary>
    public void EndPractice()
    {
        if (_real is not { } real) return;
        _real = null;
        foreach (string tip in Content.Tutorial.CompletesTips) real.State.Flags[TipService.FlagFor(tip)] = 1;
        real.State.Flags.Remove(TutorialService.PendingFlag);
        real.State.Flags[TutorialService.DoneFlag] = 1;
        real.Touch();
        Session = real;
        SessionChanged?.Invoke();
        Save("practice done");
    }

    /// <summary>Loads a slot. Returns false when it is empty or unreadable.</summary>
    public bool Load(int slot)
    {
        long loading = Debugging.Perf.Start();
        var result = Saves.Load(slot);
        if (result.State is null)
        {
            if (result.Message is not null) LoadMessage?.Invoke(result.Message);
            return false;
        }
        Attach(new GameSession(result.State, Content), slot);
        Debugging.Perf.Add("save: load a farm", loading);
        if (result.Message is not null) LoadMessage?.Invoke(result.Message);
        if (NeedsPractice) BeginPractice(firstRun: true); // closed in the middle of the practice: it starts again
        return true;
    }

    public void Close()
    {
        SettleCatch();
        Save("quit"); // does nothing on the practice farm; the real farm was saved when it was made
        _real = null;
        Session = null;
        SessionChanged?.Invoke();
    }

    /// <summary>The game is being left: a fish still waiting on the Catch card is not in the save, so it is kept first.</summary>
    public void SettleCatch()
    {
        if (Session?.PendingCatch is not null) Session.Execute(new Simblossom.Contracts.SettleCatch());
    }

    /// <summary>Writes the current farm to its slot. Never throws: a failed save is logged and the game goes on.</summary>
    public void Save(string why)
    {
        if (Session is null || IsPractice) return;
        try
        {
            long saving = Debugging.Perf.Start();
            Saves.Save(Slot, Session.State, DateTimeOffset.UtcNow.ToString("o"), Session.CurrentTaskText());
            Debugging.Perf.Add("save: write the farm", saving);
            _log.LogInformation("Saved slot {Slot} ({Why})", Slot, why);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.LogError(e, "Saving slot {Slot} failed ({Why})", Slot, why);
        }
    }

    private void Attach(GameSession session, int slot)
    {
        session.AttachWorld(Layout);
        session.AttachSpaces(Spaces);
        session.Retune(Content); // a farm saved under other numbers takes today's sizes
        session.AutosaveRequested += Save;
        Session = session;
        Slot = slot;
        SessionChanged?.Invoke();
    }
}
