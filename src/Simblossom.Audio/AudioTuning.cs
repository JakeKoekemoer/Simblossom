namespace Simblossom.Audio;

/// <summary>One sound or music number the player can change: its key, what it is called, and how far it may go.</summary>
public sealed record SoundNumber(string Key, string Name, double Standard, double Min, double Max, double Step);

/// <summary>
/// The player's changes to how the game sounds (Appendix B30): each small sound's loudness, length and pitch, and each tune's speed,
/// key and echo. With nothing changed it hands back the very sounds and tunes as written.
/// </summary>
/// <param name="values">The changed numbers by key; anything else in it is not about sound and is passed over.</param>
public sealed class AudioTuning(IReadOnlyDictionary<string, double> values)
{
    public static IReadOnlyList<SoundNumber> Numbers()
    {
        var all = new List<SoundNumber>
        {
            new("audio:dialogueDuck", "Music while someone talks (%)", Percent(GameAudio.DialogueDuck), 0, 100, 5),
        };
        foreach (var music in MusicProfiles.All)
        {
            // The farm has a tune for each season; its numbers change all four in proportion.
            string tune = music.Place == MusicPlace.Farm ? "The farm, all seasons" : $"\"{music.Name}\"";
            all.Add(new($"audio:music.{music.Place}.tempo", $"{tune}: speed (beats a minute)", music.TempoBpm, 40, 220, 2));
            all.Add(new($"audio:music.{music.Place}.key", $"{tune}: key (semitones)", 0, -12, 12, 1));
            all.Add(new($"audio:music.{music.Place}.reverb", $"{tune}: echo (%)", Percent(music.ReverbWet), 0, 100, 2));
        }
        foreach (var sound in Enum.GetValues<Sound>())
        {
            string name = Words(sound.ToString());
            all.Add(new($"audio:cue.{sound}.volume", $"{name} sound: loudness (%)", 100, 0, 200, 10));
            all.Add(new($"audio:cue.{sound}.length", $"{name} sound: length (%)", 100, 25, 300, 25));
            all.Add(new($"audio:cue.{sound}.pitch", $"{name} sound: pitch (semitones)", 0, -24, 24, 1));
        }
        return all;
    }

    private static double Percent(float share) => Math.Round(share * 100);

    private static string Words(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : c.ToString()));

    private double Value(string key, double standard) => values.GetValueOrDefault(key, standard);

    public float DialogueDuck => values.TryGetValue("audio:dialogueDuck", out double d) ? (float)d / 100f : GameAudio.DialogueDuck;

    public MusicProfile Music(MusicPlace place)
    {
        var written = MusicProfiles.For(place);
        string at = $"audio:music.{place}.";
        if (!values.Keys.Any(k => k.StartsWith(at, StringComparison.Ordinal))) return written;
        return written with
        {
            TempoBpm = (int)Value(at + "tempo", written.TempoBpm),
            RootMidi = written.RootMidi + (int)Value(at + "key", 0),
            ReverbWet = (float)Value(at + "reverb", Percent(written.ReverbWet)) / 100f,
        };
    }

    public SfxCue Cue(Sound sound)
    {
        var written = Sfx.For(sound);
        string at = $"audio:cue.{sound}.";
        if (!values.Keys.Any(k => k.StartsWith(at, StringComparison.Ordinal))) return written;
        float gain = (float)Value(at + "volume", 100) / 100f, length = (float)Value(at + "length", 100) / 100f, pitch = (float)Value(at + "pitch", 0);
        return new SfxCue
        {
            Name = written.Name,
            Bus = written.Bus,
            DuckDb = written.DuckDb,
            DuckMs = written.DuckMs * length,
            Notes = written.Notes.Select(Changed).ToArray(),
            Sampled = written.Sampled?.Select(Changed).ToArray(),
        };

        CueNote Changed(CueNote n) => new()
            {
                Program = n.Program,
                Patch = n.Patch,
                Midi = n.Midi + pitch,
                Hz = n.Hz * MathF.Pow(2f, pitch / 12f),
                Velocity = n.Velocity,
                Pan = n.Pan,
                Gain = n.Gain * gain,
                DelayMs = n.DelayMs * length,
                DurationMs = n.DurationMs * length,
                GlideSemis = n.GlideSemis,
                GlideMs = n.GlideMs * length,
                NoiseFromHz = n.NoiseFromHz * MathF.Pow(2f, pitch / 12f),
                NoiseToHz = n.NoiseToHz * MathF.Pow(2f, pitch / 12f),
                NoiseSweepMs = n.NoiseSweepMs * length,
                Transposes = n.Transposes,
            };
    }
}
