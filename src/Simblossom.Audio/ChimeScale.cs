namespace Simblossom.Audio;

/// <summary>
/// SB-26: the bell-flowers and the Wind chime's tubes, as notes of the current music's key. Five notes of the profile's own mode (a major
/// pentatonic in a major key, a minor one in a minor key) so they always sound in tune with the music; the tubes are three of those five
/// an octave higher. Indices 0 to 4 are the flowers, 5 to 7 the tubes.
/// </summary>
public static class ChimeScale
{
    public const int Flowers = 5, Tubes = 3;

    private const int Celesta = 8, Vibraphone = 11; // General MIDI instruments

    private static readonly int[] MajorDegrees = [0, 1, 2, 4, 5]; // 1 2 3 5 6: C D E G A
    private static readonly int[] MinorDegrees = [0, 2, 3, 4, 6]; // 1 b3 4 5 b7: A C D E G
    private static readonly int[] TubeOf = [0, 2, 4];

    /// <summary>The five scale steps in semitones above the profile's root.</summary>
    public static int[] Steps(MusicProfile profile) => (profile.Minor ? MinorDegrees : MajorDegrees).Select(d => profile.Scale[d]).ToArray();

    /// <summary>The MIDI note of a chime: flowers an octave above the root, tubes two. Null for an index that is not a chime.</summary>
    public static int? Midi(MusicProfile profile, int index)
    {
        var steps = Steps(profile);
        if (index is >= 0 and < Flowers) return profile.RootMidi + 12 + steps[index];
        if (index is >= Flowers and < Flowers + Tubes) return profile.RootMidi + 24 + steps[TubeOf[index - Flowers]];
        return null;
    }

    public static double Hz(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

    /// <summary>One struck chime: a glassy bell and a soft round one underneath. Dips the music to half for 1.5 s.</summary>
    public static SfxCue Tap(MusicProfile profile, int index, float duckGain = 0.5f, float duckSeconds = 1.5f)
    {
        float midi = Midi(profile, index) ?? profile.RootMidi + 12;
        return new SfxCue
        {
            Name = "chime-" + index,
            Notes =
            [
                new CueNote { Patch = Patches.GlassChime, Midi = midi, DurationMs = 900, Velocity = 0.5f, Transposes = false },
                new CueNote { Patch = Patches.RoundBell, Midi = midi - 12, DurationMs = 500, Velocity = 0.22f, Gain = 0.7f, Transposes = false },
            ],
            Sampled =
            [
                new CueNote { Program = Celesta, Midi = midi, DurationMs = 900, Velocity = 0.52f, Transposes = false },
                new CueNote { Program = Vibraphone, Midi = midi - 12, DurationMs = 600, Velocity = 0.3f, Transposes = false },
            ],
            DuckDb = duckGain >= 1f ? 0f : -20f * MathF.Log10(duckGain),
            DuckMs = duckSeconds * 1000f,
        };
    }

    /// <summary>The echo: the notes again one after another, each with a quiet, slightly late copy that makes the little room round it.</summary>
    public static SfxCue Echo(MusicProfile profile, IReadOnlyList<int> notes, int stepMs = 220)
    {
        var list = new List<CueNote>();
        var sampled = new List<CueNote>();
        for (int i = 0; i < notes.Count; i++)
        {
            float midi = Midi(profile, notes[i]) ?? profile.RootMidi + 12;
            list.Add(new CueNote { Patch = Patches.GlassChime, Midi = midi, DelayMs = i * stepMs, DurationMs = 900, Velocity = 0.5f, Transposes = false });
            list.Add(new CueNote { Patch = Patches.GlassChime, Midi = midi, DelayMs = i * stepMs + 95, DurationMs = 800, Velocity = 0.2f, Gain = 0.6f, Pan = 0.25f, Transposes = false });
            sampled.Add(new CueNote { Program = Celesta, Midi = midi, DelayMs = i * stepMs, DurationMs = 900, Velocity = 0.52f, Transposes = false });
            sampled.Add(new CueNote { Program = Celesta, Midi = midi, DelayMs = i * stepMs + 95, DurationMs = 800, Velocity = 0.3f, Pan = 0.25f, Transposes = false });
        }
        return new SfxCue { Name = "chime-echo", Notes = list.ToArray(), Sampled = sampled.ToArray() };
    }
}
