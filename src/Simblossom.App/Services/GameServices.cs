using Microsoft.Extensions.Logging;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Engine;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Saves;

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
        var source = new PackageContentSource(assets);
        Content = ContentLoader.Load(source);
        Layout = FarmLayoutLoader.Load(source);
        Saves = new SaveRepository(FileSystem.AppDataDirectory, Content);
        log.LogInformation("Content loaded: {Crops} crops, {Items} items, {Fields} fields", Content.Crops.Count, Content.Items.Count, Layout.Fields.Count);
    }

    public GameContent Content { get; }

    public FarmLayout Layout { get; }

    public SaveRepository Saves { get; }

    /// <summary>The farm being played, or null on the title screen.</summary>
    public GameSession? Session { get; private set; }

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
    }

    /// <summary>Loads a slot. Returns false when it is empty or unreadable.</summary>
    public bool Load(int slot)
    {
        var result = Saves.Load(slot);
        if (result.State is null)
        {
            if (result.Message is not null) LoadMessage?.Invoke(result.Message);
            return false;
        }
        Attach(new GameSession(result.State, Content), slot);
        if (result.Message is not null) LoadMessage?.Invoke(result.Message);
        return true;
    }

    public void Close()
    {
        Save("quit");
        Session = null;
        SessionChanged?.Invoke();
    }

    /// <summary>Writes the current farm to its slot. Never throws: a failed save is logged and the game goes on.</summary>
    public void Save(string why)
    {
        if (Session is null) return;
        try
        {
            Saves.Save(Slot, Session.State, DateTimeOffset.UtcNow.ToString("o"), Session.CurrentTaskText());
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
        session.AutosaveRequested += Save;
        Session = session;
        Slot = slot;
        SessionChanged?.Invoke();
    }
}
