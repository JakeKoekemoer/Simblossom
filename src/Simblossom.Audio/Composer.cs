namespace Simblossom.Audio;

/// <summary>
/// Turns a <see cref="MusicProfile"/> into a looping <see cref="MusicScore"/>: the written tune on the lead instrument, an
/// accompaniment in the place's style (fingerpicking, waltz, jig, lullaby…), a bass, an optional counter instrument for part of
/// the loop, and hand percussion where the style has it. The same profile always gives the same score: the only randomness is a
/// tiny, seeded looseness in the accompaniment's timing and loudness so it plays like people, not a machine.
/// </summary>
public static class Composer
{
    private const int Ticks = MusicScore.TicksPerBeat;
    private const byte Lead = 0, Chord = 1, Bass = 2, Counter = 3, Shaker = 4, Stomp = 5, Clave = 6;

    /// <summary>The boot stomp is a low knock; the shaker is noise and needs no pitch.</summary>
    private const int StompMidi = 40;

    /// <summary>A chord of the tune: its root in semitones above the key's tonic, and whether it is minor.</summary>
    public readonly record struct ChordSpec(int Root, bool Minor);

    /// <summary>One written note of the tune, in units from the start of its bar.</summary>
    public readonly record struct TuneNote(int Bar, int Unit, int Length, int Degree, int Octave);

    private static readonly Dictionary<string, ChordSpec> Numerals = new(StringComparer.Ordinal)
    {
        ["I"] = new(0, false), ["ii"] = new(2, true), ["iii"] = new(4, true), ["IV"] = new(5, false), ["V"] = new(7, false), ["vi"] = new(9, true),
        ["i"] = new(0, true), ["III"] = new(3, false), ["iv"] = new(5, true), ["v"] = new(7, true), ["VI"] = new(8, false), ["VII"] = new(10, false),
    };

    private static int SeedOf(string name)
    {
        int h = 17;
        foreach (char c in name) h = h * 31 + c;
        return h;
    }

    /// <summary>Reads "I IV | V I" into one chord per bar.</summary>
    public static ChordSpec[] ParseChords(string chords)
    {
        var tokens = chords.Replace('|', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return tokens.Select(t => Numerals.TryGetValue(t, out var spec) ? spec : throw new FormatException($"Unknown chord '{t}'.")).ToArray();
    }

    /// <summary>Reads the written tune. Degrees are 1 to 7, "+" and "-" move an octave, ":" gives the length in units, "r" is a rest.</summary>
    public static List<TuneNote> ParseMelody(string melody)
    {
        var notes = new List<TuneNote>();
        var bars = melody.Split('|', StringSplitOptions.TrimEntries);
        for (int bar = 0; bar < bars.Length; bar++)
        {
            int unit = 0;
            foreach (string token in bars[bar].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = token.IndexOf(':');
                if (colon < 1 || !int.TryParse(token[(colon + 1)..], out int length) || length < 1) throw new FormatException($"Bad note '{token}' in bar {bar + 1}.");
                string pitch = token[..colon];
                if (pitch != "r")
                {
                    int octave = pitch.EndsWith('+') ? 1 : pitch.EndsWith('-') ? -1 : 0;
                    if (!int.TryParse(pitch.TrimEnd('+', '-'), out int degree) || degree is < 1 or > 7) throw new FormatException($"Bad degree in '{token}' (bar {bar + 1}).");
                    notes.Add(new TuneNote(bar, unit, length, degree, octave));
                }
                unit += length;
            }
        }
        return notes;
    }

    /// <summary>The units each written bar adds up to (every bar of a tune must match the time signature).</summary>
    public static int[] BarLengths(string melody) =>
        melody.Split('|', StringSplitOptions.TrimEntries)
            .Select(bar => bar.Split(' ', StringSplitOptions.RemoveEmptyEntries).Sum(t => int.Parse(t[(t.IndexOf(':') + 1)..])))
            .ToArray();

    /// <summary>The bars (0-based) a "9-12 16" style list names, 1-based in the text.</summary>
    public static HashSet<int> ParseBars(string bars)
    {
        var set = new HashSet<int>();
        foreach (string part in bars.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var ends = part.Split('-');
            int from = int.Parse(ends[0]), to = ends.Length > 1 ? int.Parse(ends[1]) : from;
            for (int bar = from; bar <= to; bar++) set.Add(bar - 1);
        }
        return set;
    }

    /// <summary>The textures an arrangement may name, one per four-bar phrase.</summary>
    public const string Textures = "tqcho";

    /// <summary>
    /// Reads an arrangement: one letter for every four-bar phrase of the whole loop ("t t t t | c h o q"). t: the plain tune with
    /// the full band. q: quiet (no percussion, everyone softer). c: the counter instrument takes the tune and the lead rests.
    /// h: harmony (the counter instrument plays a third below the tune). o: ornamented (grace notes, played out).
    /// Nothing written means the plain tune throughout.
    /// </summary>
    public static char[] ParseArrangement(string arrangement, int phrases)
    {
        var tokens = arrangement.Replace('|', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0) return Enumerable.Repeat('t', phrases).ToArray();
        if (tokens.Length != phrases) throw new FormatException($"The arrangement names {tokens.Length} phrases; the piece has {phrases}.");
        foreach (string token in tokens)
            if (token.Length != 1 || !Textures.Contains(token[0])) throw new FormatException($"Unknown texture '{token}' in the arrangement.");
        return tokens.Select(x => x[0]).ToArray();
    }

    /// <summary>How a four-bar phrase swells and falls away: added to the tune's loudness in bars one to four.</summary>
    private static readonly int[] PhraseArc = [0, 3, 6, 1];

    public static MusicScore Compose(MusicProfile profile)
    {
        var rng = new Rng(SeedOf(profile.Name));
        var chords = ParseChords(profile.Chords);
        var tune = ParseMelody(profile.Melody);
        var counterBars = ParseBars(profile.CounterBars);
        var patches = new[]
        {
            Patches.Get(profile.LeadPatch), Patches.Get(profile.ChordPatch), Patches.Get(profile.BassPatch), Patches.Get(profile.CounterPatch),
            Patches.Shaker, Patches.Stomp, Patches.Clave,
        };

        int unit = Ticks / profile.UnitsPerBeat;
        int unitsPerBar = profile.BeatsPerBar * profile.UnitsPerBeat;
        int barTicks = profile.BeatsPerBar * Ticks;
        int writtenBars = chords.Length;
        int bars = writtenBars * profile.Repeat;
        int loopTicks = bars * barTicks;
        var events = new List<NoteEvent>();
        var form = ParseArrangement(profile.Arrangement, bars / 4);
        float bandScale = 1f;   // how loudly the band (chords and bass) plays in this phrase
        bool drums = true;      // whether the percussion plays in this phrase
        int[] scale = profile.Scale;

        // The note a number of scale steps away from a written degree (a third below is two steps down), in the tune's octave.
        int Pitch(int degree, int octave, int steps, int shift)
        {
            int index = degree - 1 + steps;
            int wrapped = ((index % 7) + 7) % 7;
            return profile.RootMidi + shift + scale[wrapped] + 12 * ((index - wrapped) / 7 + octave);
        }

        // The scale note a number of steps below a pitch that is in the key (the bass walks up through these).
        int StepsBelow(int midi, int steps)
        {
            int pitchClass = ((midi - profile.RootMidi) % 12 + 12) % 12;
            int index = Array.IndexOf(scale, pitchClass);
            if (index < 0) return midi - 2 * steps;
            int target = index - steps;
            int wrapped = ((target % 7) + 7) % 7;
            return midi - pitchClass + scale[wrapped] + 12 * ((target - wrapped) / 7);
        }

        // A note that never runs past the end of the loop, so the loop joins up cleanly.
        void Add(int start, int duration, int midi, int velocity, Layer layer, byte patch, int pan)
        {
            if (layer == Layer.Pulse && !drums) return;
            if (layer is Layer.Pad or Layer.Bass) velocity = (int)MathF.Round(velocity * bandScale);
            start = Math.Clamp(start, 0, loopTicks - 1);
            duration = Math.Max(6, Math.Min(duration, loopTicks - start));
            events.Add(new NoteEvent(start, duration, (byte)Math.Clamp(midi, 0, 127), (byte)Math.Clamp(velocity, 1, 127), layer, patch, (sbyte)Math.Clamp(pan, -100, 100), StateMask.All));
        }

        // The accompaniment plays a hair behind the beat, a few ticks, never before it (so a note stays in its own bar).
        int Loose(int ticks) => rng.Range(0, ticks);

        for (int pass = 0; pass < profile.Repeat; pass++)
        {
            for (int bar = 0; bar < writtenBars; bar++)
            {
                int absolute = pass * writtenBars + bar;
                int start = absolute * barTicks;
                var chord = chords[bar];
                int third = chord.Minor ? 3 : 4;
                int root = profile.RootMidi + chord.Root;
                int next = profile.RootMidi + chords[(bar + 1) % writtenBars].Root;

                // The arrangement of this phrase.
                char texture = form[absolute / 4];
                int phraseBar = absolute % 4;
                bandScale = texture switch { 'q' => 0.8f, 'c' => 0.92f, 'o' => 1.04f, _ => 1f };
                drums = texture != 'q';

                // The tune: on the lead, or handed to the counter instrument; with a third below it, or with grace notes.
                // (An instrument that takes over or joins in plays in the ordinary octave, not up where a music box sits.)
                byte tunePatch = texture == 'c' ? Counter : Lead;
                int otherShift = profile.LeadShift >= 12 ? profile.LeadShift - 12 : profile.LeadShift;
                int shift = texture == 'c' ? otherShift : profile.LeadShift;
                foreach (var note in tune.Where(n => n.Bar == bar))
                {
                    int midi = Pitch(note.Degree, note.Octave, 0, shift);
                    bool strong = note.Unit % (unitsPerBar / Math.Max(1, profile.BeatsPerBar)) == 0;
                    int velocity = 62 + (strong ? 8 : 0) + (note.Length >= 3 ? 4 : 0) + PhraseArc[phraseBar];
                    if (texture == 'q') velocity = (int)(velocity * 0.82f);
                    if (texture == 'o') velocity += 8;
                    int at = start + note.Unit * unit, length = note.Length * unit - 5;

                    if (texture == 'o' && strong && note.Length >= 2)
                    {
                        // A grace note: the note above, very short, on the beat; the written note follows at once.
                        int grace = unit / 4;
                        Add(at, grace - 2, Pitch(note.Degree, note.Octave, 1, shift), velocity - 6, Layer.Melody, tunePatch, 0);
                        Add(at + grace, length - grace, midi, velocity, Layer.Melody, tunePatch, 0);
                    }
                    else
                    {
                        Add(at, length, midi, velocity, Layer.Melody, tunePatch, 0);
                    }

                    // Harmony: the counter instrument a third below (two scale steps down), under the tune.
                    if (texture == 'h') Add(at, length, Pitch(note.Degree, note.Octave, -2, shift), velocity - 16, Layer.Counter, Counter, 22);
                }

                // In the fourth bar of a phrase the bass walks up into the next one (the four-beat styles only).
                int[]? walk = phraseBar == 3 && texture != 'q' ? [StepsBelow(next - 24, 2), StepsBelow(next - 24, 1)] : null;

                // The band.
                switch (profile.Style)
                {
                    case Accompaniment.FingerPicking:
                        FingerPicking(Add, Loose, rng, start, unit, root - 12, third, absolute % 2 == 0);
                        Bass4(Add, Loose, start, unit, root - 24, root - 24 + 7, absolute % 2 == 1, walk);
                        for (int u = 0; u < unitsPerBar; u++) Add(start + u * unit, unit / 2, 0, u % 2 == 1 ? 34 : 22, Layer.Pulse, Shaker, 12);
                        break;

                    case Accompaniment.Waltz:
                        Add(start + Loose(2), 2 * unit - 8, root - 24, 64, Layer.Bass, Bass, 0);
                        foreach (int u in new[] { 2, 4 })
                            foreach (var (offset, pan) in new[] { (0, -25), (third, 0), (7, 25) })
                                Add(start + u * unit + Loose(2), unit + 18, root - 12 + offset, 48 + rng.Range(-3, 3), Layer.Pad, Chord, pan);
                        for (int u = 2; u <= 4; u += 2) Add(start + u * unit, unit / 2, 0, 30, Layer.Pulse, Shaker, 10);
                        break;

                    case Accompaniment.Jig:
                        Add(start + Loose(2), 3 * unit - 8, root - 24, 66, Layer.Bass, Bass, 0);
                        Add(start + 3 * unit + Loose(2), 3 * unit - 8, root - 24 + 7, 54, Layer.Bass, Bass, 0);
                        foreach (int u in new[] { 0, 3 })
                            Strum(Add, start + u * unit + Loose(2), new[] { root - 12, root - 12 + 7, root + third, root + 7 }, 52 + rng.Range(-3, 3), Chord, 12);
                        foreach (int u in new[] { 2, 5 })
                            Strum(Add, start + u * unit + Loose(2), new[] { root + third, root + 7 }, 36, Chord, 12);
                        Add(start, unit, StompMidi, 56, Layer.Pulse, Stomp, 0);
                        Add(start + 3 * unit, unit, StompMidi, 44, Layer.Pulse, Stomp, 0);
                        Add(start, unit / 2, 79, 40, Layer.Pulse, Clave, 20);
                        foreach (int u in new[] { 1, 2, 4, 5 }) Add(start + u * unit, unit / 2, 0, 24, Layer.Pulse, Shaker, 12);
                        break;

                    case Accompaniment.Lullaby:
                        Add(start, 3 * Ticks - 10, root - 24, 36, Layer.Bass, Bass, 0);
                        Add(start + Loose(2), 2 * Ticks, root - 12, 44, Layer.Pad, Chord, -20);
                        Add(start + 2 * unit + Loose(2), 2 * Ticks, root - 12 + 7, 38, Layer.Pad, Chord, 0);
                        Add(start + 4 * unit + Loose(2), 2 * Ticks, root + third, 40, Layer.Pad, Chord, 20);
                        break;

                    case Accompaniment.Ostinato:
                        Add(start + Loose(2), 3 * unit - 6, root - 12, 46, Layer.Pad, Chord, -10);
                        Add(start + 3 * unit + Loose(2), 2 * unit - 6, root - 12 + 7, 38, Layer.Pad, Chord, 10);
                        Add(start + 5 * unit + Loose(2), 3 * unit - 6, root + third - 12 + 12, 34, Layer.Pad, Chord, 0);
                        Add(start, 4 * unit, root - 24, 40, Layer.Bass, Bass, 0);
                        for (int u = 0; u < unitsPerBar; u += 2) Add(start + u * unit, unit / 2, 83, u == 0 ? 26 : 18, Layer.Pulse, Clave, 18);
                        break;

                    case Accompaniment.Strum:
                        foreach (var (u, v) in new[] { (0, 62), (2, 44), (3, 52), (4, 62), (6, 44), (7, 52) })
                            Strum(Add, start + u * unit + Loose(2), new[] { root - 12, root - 12 + 7, root + third - 12 + 12, root + 7, root + 12 }, v + rng.Range(-3, 3), Chord, 14);
                        Bass4(Add, Loose, start, unit, root - 24, root - 24 + 7, absolute % 2 == 1, walk);
                        Add(start, unit, StompMidi, 58, Layer.Pulse, Stomp, 0);
                        Add(start + 4 * unit, unit, StompMidi, 58, Layer.Pulse, Stomp, 0);
                        for (int u = 0; u < unitsPerBar; u++) Add(start + u * unit, unit / 2, 0, u % 2 == 1 ? 36 : 24, Layer.Pulse, Shaker, 12);
                        break;
                }

                // The counter instrument: a held drone or chord in the bars the profile names.
                if (counterBars.Contains(absolute))
                {
                    int counterRoot = root + profile.CounterShift;
                    var held = profile.CounterTriad ? new[] { counterRoot, counterRoot + third, counterRoot + 7 } : new[] { counterRoot, counterRoot + 7 };
                    foreach (int midi in held) Add(start + Loose(2), barTicks - 8, midi, 34, Layer.Counter, Counter, midi % 3 == 0 ? -25 : 25);
                }
            }
        }

        return new MusicScore
        {
            Id = profile.Name.ToLowerInvariant().Replace(' ', '-'),
            Title = profile.Name,
            Place = profile.Place,
            TempoBpm = profile.TempoBpm,
            BeatsPerBar = profile.BeatsPerBar,
            Bars = bars,
            PhraseBars = 4,
            Events = [.. events.OrderBy(e => e.Start).ThenBy(e => e.Midi)],
            Patches = patches,
            RootMidi = profile.RootMidi,
            Scale = profile.Scale,
            ReverbRoom = 0.38f,
            ReverbDamping = 0.55f,
            ReverbWet = profile.ReverbWet,
        };
    }

    /// <summary>A rolling fingerpicked pattern: root, fifth, octave, tenth, twelfth, tenth, octave, fifth.</summary>
    private static void FingerPicking(Action<int, int, int, int, Layer, byte, int> add, Func<int, int> loose, Rng rng, int start, int unit, int root, int third, bool brighter)
    {
        int[] pattern = [root, root + 7, root + 12, root + 12 + third, root + 19, root + 12 + third, root + 12, root + 7];
        for (int u = 0; u < pattern.Length; u++)
            add(start + u * unit + loose(2), 4 * unit, pattern[u], (u % 4 == 0 ? 58 : 44) + (brighter ? 4 : 0) + rng.Range(-3, 3), Layer.Pad, Chord, (u % 2 == 0 ? -12 : 12));
    }

    /// <summary>Bass on beats one and three of a four-beat bar: the root, then the root or the fifth; with a walk, two more notes on the last beat.</summary>
    private static void Bass4(Action<int, int, int, int, Layer, byte, int> add, Func<int, int> loose, int start, int unit, int root, int fifth, bool useFifth, int[]? walk)
    {
        add(start + loose(2), 4 * unit - 8, root, 62, Layer.Bass, Bass, 0);
        add(start + 4 * unit + loose(2), (walk is null ? 4 : 2) * unit - 8, useFifth ? fifth : root, 52, Layer.Bass, Bass, 0);
        if (walk is null) return;
        add(start + 6 * unit + loose(2), unit - 4, walk[0], 50, Layer.Bass, Bass, 0);
        add(start + 7 * unit + loose(2), unit - 4, walk[1], 56, Layer.Bass, Bass, 0);
    }

    /// <summary>A strum: the notes of a chord one after another, a few ticks apart.</summary>
    private static void Strum(Action<int, int, int, int, Layer, byte, int> add, int start, int[] notes, int velocity, byte patch, int pan)
    {
        for (int i = 0; i < notes.Length; i++)
            add(start + i * 5, 190, notes[i], velocity - i * 2, Layer.Pad, patch, pan + (i - notes.Length / 2) * 6);
    }

    /// <summary>The loudness of each layer for a place: the strands that place uses are in, the rest are out.</summary>
    public static float[] LayerTargets(MusicProfile profile)
    {
        var targets = new float[MusicScore.LayerCount];
        targets[(int)Layer.Pad] = 1f;
        targets[(int)Layer.Bass] = 0.9f;
        targets[(int)Layer.Melody] = 1f;
        targets[(int)Layer.Counter] = profile.CounterBars.Length > 0 || profile.Arrangement.Contains('h') ? 0.85f : 0f;
        targets[(int)Layer.Pulse] = profile.Percussion ? 0.7f : 0f;
        return targets;
    }
}
