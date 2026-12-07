using System.Text.Json;
using System.Text.Json.Serialization;
using Simblossom.Contracts;

namespace Simblossom.Infrastructure.Tuning;

/// <summary>Keeps the player's numbers with the app, outside the farm saves and their backups (Appendix B30).</summary>
public sealed class TuningStore(string folder)
{
    private string FilePath => Path.Combine(folder, "tuning.json");

    public TuningProfile Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new TuningProfile();
            var read = JsonSerializer.Deserialize(File.ReadAllText(FilePath), TuningJson.Default.TuningProfile);
            return read is { Dials: not null, Values: not null } ? read.Copy() : new TuningProfile();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new TuningProfile(); // a damaged file means the standard game, never a game that will not start
        }
    }

    public void Save(TuningProfile profile)
    {
        Directory.CreateDirectory(folder);
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(profile, TuningJson.Default.TuningProfile));
        File.Move(temp, FilePath, overwrite: true);
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(TuningProfile))]
internal sealed partial class TuningJson : JsonSerializerContext;
