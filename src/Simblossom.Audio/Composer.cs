namespace Simblossom.Audio;

/// <summary>
/// Turns a <see cref="MusicProfile"/> into a looping <see cref="MusicScore"/>: a pad on the chords, a bass, a melody that
/// wanders the scale, and (where the profile asks) a soft pulse and bells. The same profile always gives the same score:
/// the only randomness is a generator seeded from the profile's name. Every note is from the key.
/// </summary>
public static class Composer
{
    public const int Bars = 16;
    public const int BeatsPerBar = 4;
    private const int Ticks = MusicScore.TicksPerBeat;

    private static int SeedOf(string name)
    {
        int h = 17;
        foreach (char c in name) h = h * 31 + c;
        return h;
    }

    public static MusicScore Compose(MusicProfile profile)
    {
        var rng = new Rng(SeedOf(profile.Name));
        var patches = new[] { Patches.Get(profile.PadPatch), Patches.Get(profile.BassPatch), Patches.Get(profile.MelodyPatch), Patches.RoundBell, Patches.Tick };
        const byte pad = 0, bass = 1, melody = 2, bell = 3, tick = 4;
        var events = new List<NoteEvent>();

        int third = profile.Minor ? 3 : 4;
        int barTicks = BeatsPerBar * Ticks;
        var scale = profile.Scale;

        int previousDegree = 2;
        for (int bar = 0; bar < Bars; bar++)
        {
            int start = bar * barTicks;
            int chord = profile.ChordSteps[bar % profile.ChordSteps.Length];
            int chordRoot = profile.RootMidi + chord;

            // The pad: the chord's triad held for the whole bar, spread left and right.
            foreach (var (offset, pan) in new[] { (0, -30), (third, 0), (7, 30) })
                events.Add(new NoteEvent(start, barTicks - 8, (byte)(chordRoot - 12 + offset), 46, Layer.Pad, pad, (sbyte)pan, StateMask.All));

            // The bass: the chord root on beats one and three.
            events.Add(new NoteEvent(start, 2 * Ticks - 10, (byte)(chordRoot - 24), 62, Layer.Bass, bass, 0, StateMask.All));
            events.Add(new NoteEvent(start + 2 * Ticks, 2 * Ticks - 10, (byte)(chordRoot - 24 + (rng.Chance(0.4f) ? 7 : 0)), 52, Layer.Bass, bass, 0, StateMask.All));

            // The melody: a walk along the scale, in half and whole beats, with rests.
            int at = 0;
            while (at < BeatsPerBar * 2)
            {
                int halves = rng.Chance(0.35f) ? 2 : 1;
                if (at + halves > BeatsPerBar * 2) halves = BeatsPerBar * 2 - at;
                if (rng.Chance(profile.MelodyDensity))
                {
                    int step = rng.Range(-1, 1);
                    previousDegree = Math.Clamp(previousDegree + step, 0, scale.Length * 2 - 1);
                    int degree = previousDegree;
                    int midi = profile.RootMidi + 12 + scale[degree % scale.Length] + 12 * (degree / scale.Length);
                    events.Add(new NoteEvent(start + at * Ticks / 2, halves * Ticks / 2 - 6, (byte)midi, (byte)rng.Range(52, 74), Layer.Melody, melody, (sbyte)rng.Range(-20, 20), StateMask.All));
                }
                at += halves;
            }

            if (profile.Bells && bar % 2 == 0)
                events.Add(new NoteEvent(start, 3 * Ticks, (byte)(chordRoot + 24), 40, Layer.Accent, bell, 25, StateMask.All));

            if (profile.Pulse)
                for (int beat = 0; beat < BeatsPerBar; beat++)
                    events.Add(new NoteEvent(start + beat * Ticks, Ticks / 4, (byte)(beat % 2 == 0 ? 84 : 91), (byte)(beat % 2 == 0 ? 34 : 24), Layer.Pulse, tick, 0, StateMask.All));
        }

        return new MusicScore
        {
            Id = profile.Name.ToLowerInvariant().Replace(' ', '-'),
            Title = profile.Name,
            Place = profile.Place,
            TempoBpm = profile.TempoBpm,
            BeatsPerBar = BeatsPerBar,
            Bars = Bars,
            PhraseBars = 4,
            Events = [.. events.OrderBy(e => e.Start).ThenBy(e => e.Midi)],
            Patches = patches,
            RootMidi = profile.RootMidi,
            Scale = profile.Scale,
            ReverbRoom = 0.55f,
            ReverbDamping = 0.45f,
            ReverbWet = profile.ReverbWet,
        };
    }

    /// <summary>The loudness of each layer for a place: the strands that place uses are in, the rest are out.</summary>
    public static float[] LayerTargets(MusicProfile profile)
    {
        var targets = new float[MusicScore.LayerCount];
        targets[(int)Layer.Pad] = 1f;
        targets[(int)Layer.Bass] = 0.9f;
        targets[(int)Layer.Melody] = 1f;
        targets[(int)Layer.Accent] = profile.Bells ? 0.8f : 0f;
        targets[(int)Layer.Pulse] = profile.Pulse ? 0.7f : 0f;
        return targets;
    }
}
