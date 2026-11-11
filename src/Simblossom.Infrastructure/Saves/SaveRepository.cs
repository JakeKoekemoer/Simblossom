using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;

namespace Simblossom.Infrastructure.Saves;

/// <summary>One step of a save upgrade: takes a file at <see cref="FromVersion"/> and returns it one version newer.</summary>
public interface ISaveMigration
{
    int FromVersion { get; }

    JsonObject Migrate(JsonObject save);
}

public enum LoadStatus
{
    /// <summary>Loaded normally.</summary>
    Ok,
    /// <summary>The save was damaged; the one before it was loaded instead.</summary>
    RecoveredFromBackup,
    /// <summary>The slot is empty.</summary>
    Empty,
    /// <summary>The save and its backup are both unreadable.</summary>
    Damaged,
}

public sealed record LoadResult(LoadStatus Status, GameState? State, string? Message)
{
    public const string RecoveredMessage = "Your last save was damaged, so we loaded the one before it.";
    public const string DamagedMessage = "This farm's save could not be read, and neither could the one before it.";
}

/// <summary>
/// Three save slots on local storage (SPEC §3.8): <c>Saves/Slot{1-3}/save.json</c>, <c>save.backup.json</c> and
/// <c>metadata.json</c>. Writes are atomic (temp file, flush, replace), the previous save is kept as the backup,
/// and a damaged save falls back to it.
/// </summary>
public sealed class SaveRepository
{
    public const int SlotCount = 3;
    private const string SaveFile = "save.json", BackupFile = "save.backup.json", TempFile = "save.tmp", MetadataFile = "metadata.json";

    private static readonly UTF8Encoding Utf8 = new(false);
    private readonly string _root;
    private readonly GameContent _content;
    private readonly List<ISaveMigration> _migrations;

    /// <param name="appDataDirectory">The app's private data folder (FileSystem.AppDataDirectory).</param>
    /// <param name="content">Content, used to check that a save only names things that exist.</param>
    /// <param name="migrations">Upgrade steps for older schema versions.</param>
    public SaveRepository(string appDataDirectory, GameContent content, IEnumerable<ISaveMigration>? migrations = null)
    {
        _root = Path.Combine(appDataDirectory, "Saves");
        _content = content;
        _migrations = migrations?.OrderBy(m => m.FromVersion).ToList() ?? [];
    }

    public string SlotDirectory(int slot)
    {
        if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot), $"Slots are 1 to {SlotCount}.");
        return Path.Combine(_root, $"Slot{slot}");
    }

    public string BackupsDirectory => Path.Combine(_root, "Backups");

    public bool Exists(int slot) => File.Exists(Path.Combine(SlotDirectory(slot), SaveFile)) || File.Exists(Path.Combine(SlotDirectory(slot), BackupFile));

    /// <summary>The first empty slot, or null when all three are taken.</summary>
    public int? FirstEmptySlot()
    {
        for (int slot = 1; slot <= SlotCount; slot++) if (!Exists(slot)) return slot;
        return null;
    }

    /// <summary>The save as JSON text (also what Back up exports).</summary>
    public static string Serialize(GameState state) => JsonSerializer.Serialize(SaveMapper.ToSave(state), SaveJson.Default.SaveData);

    /// <summary>
    /// Writes the save atomically: serialise → save.tmp → flush to disk → replace save.json, keeping the old
    /// save as save.backup.json. A crash at any point leaves either the old save or the new one, never half of one.
    /// </summary>
    public void Save(int slot, GameState state, string lastPlayed = "", string chapter = "")
    {
        string dir = SlotDirectory(slot);
        Directory.CreateDirectory(dir);
        string save = Path.Combine(dir, SaveFile), backup = Path.Combine(dir, BackupFile), temp = Path.Combine(dir, TempFile);

        WriteFlushed(temp, Serialize(state));
        if (File.Exists(save)) File.Replace(temp, save, backup, ignoreMetadataErrors: true);
        else File.Move(temp, save);

        var metadata = new SaveMetadata
        {
            FarmName = state.Player.FarmName,
            PlayerName = state.Player.Name,
            DateText = state.Date.ToLongText(),
            Chapter = chapter,
            Coins = state.Wallet.Coins,
            LastPlayed = lastPlayed,
        };
        WriteFlushed(Path.Combine(dir, MetadataFile), JsonSerializer.Serialize(metadata, SaveJson.Default.SaveMetadata));
    }

    /// <summary>Loads a slot. A damaged save falls back to the backup and says so.</summary>
    public LoadResult Load(int slot)
    {
        string dir = SlotDirectory(slot);
        string save = Path.Combine(dir, SaveFile), backup = Path.Combine(dir, BackupFile);
        if (!File.Exists(save) && !File.Exists(backup)) return new LoadResult(LoadStatus.Empty, null, null);

        if (TryRead(save, out var state)) return new LoadResult(LoadStatus.Ok, state, null);
        if (TryRead(backup, out state)) return new LoadResult(LoadStatus.RecoveredFromBackup, state, LoadResult.RecoveredMessage);
        return new LoadResult(LoadStatus.Damaged, null, LoadResult.DamagedMessage);
    }

    /// <summary>The title screen reads only this small file per slot.</summary>
    public SaveMetadata? ReadMetadata(int slot)
    {
        string path = Path.Combine(SlotDirectory(slot), MetadataFile);
        if (!File.Exists(path)) return Exists(slot) ? new SaveMetadata { FarmName = "A farm" } : null;
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), SaveJson.Default.SaveMetadata);
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return new SaveMetadata { FarmName = "A farm" };
        }
    }

    /// <summary>
    /// Deletes a farm, after copying its save to <c>Saves/Backups/{farm}-{date}.json</c>. Returns the copy's path
    /// (null when the slot was already empty).
    /// </summary>
    public string? Delete(int slot, string dateStamp)
    {
        string dir = SlotDirectory(slot);
        if (!Directory.Exists(dir)) return null;

        string? copy = null;
        string save = Path.Combine(dir, SaveFile);
        string source = File.Exists(save) ? save : Path.Combine(dir, BackupFile);
        if (File.Exists(source))
        {
            Directory.CreateDirectory(BackupsDirectory);
            string farm = SafeName(ReadMetadata(slot)?.FarmName ?? "farm");
            copy = UniquePath(Path.Combine(BackupsDirectory, $"{farm}-{SafeName(dateStamp)}.json"));
            File.Copy(source, copy);
        }
        Directory.Delete(dir, recursive: true);
        return copy;
    }

    /// <summary>Reads a save from JSON text (a backup file picked by the player). Throws <see cref="SaveFormatException"/> when it is not a valid save.</summary>
    public GameState Parse(string json)
    {
        JsonObject root;
        try
        {
            root = JsonNode.Parse(json) as JsonObject ?? throw new SaveFormatException("The file is not a Simblossom save.");
        }
        catch (JsonException e)
        {
            throw new SaveFormatException($"The file is not valid JSON: {e.Message}");
        }

        int version = root["schemaVersion"]?.GetValue<int>() ?? throw new SaveFormatException("The file has no schema version, so it is not a Simblossom save.");
        if (version > SaveData.CurrentSchemaVersion)
            throw new SaveFormatException($"The save was made by a newer version of the game (schema {version}).");

        // Upgrade old files one version at a time.
        while (version < SaveData.CurrentSchemaVersion)
        {
            var step = _migrations.FirstOrDefault(m => m.FromVersion == version)
                       ?? throw new SaveFormatException($"There is no upgrade from save schema {version}.");
            root = step.Migrate(root);
            version++;
            root["schemaVersion"] = version;
        }

        SaveData data;
        try
        {
            data = root.Deserialize(SaveJson.Default.SaveData) ?? throw new SaveFormatException("The save is empty.");
        }
        catch (JsonException e)
        {
            throw new SaveFormatException($"The save has a value of the wrong kind: {e.Message}");
        }
        return SaveMapper.FromSave(data, _content);
    }

    /// <summary>Puts a parsed backup into a slot, replacing what is there (Restore).</summary>
    public void Import(int slot, string json, string lastPlayed = "")
    {
        var state = Parse(json); // throws before anything is touched when the file is bad
        Save(slot, state, lastPlayed);
    }

    private bool TryRead(string path, out GameState? state)
    {
        state = null;
        if (!File.Exists(path)) return false;
        try
        {
            state = Parse(File.ReadAllText(path, Utf8));
            return true;
        }
        catch (Exception e) when (e is SaveFormatException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void WriteFlushed(string path, string text)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        byte[] bytes = Utf8.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static string SafeName(string text)
    {
        var sb = new StringBuilder();
        foreach (char c in text.Trim())
            sb.Append(char.IsLetterOrDigit(c) || c is '-' or '_' ? c : c == ' ' ? '-' : '_');
        return sb.Length == 0 ? "farm" : sb.ToString();
    }

    private static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        string stem = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path));
        for (int i = 2; ; i++)
        {
            string candidate = $"{stem}-{i}.json";
            if (!File.Exists(candidate)) return candidate;
        }
    }
}
