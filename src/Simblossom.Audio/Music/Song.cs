namespace Simblossom.Audio.Music;

/// <summary>
/// How an instrument is played: how far its notes stray from the beat (ticks), how much its strength varies, how long a note
/// runs into the next, and whether long notes grow a vibrato.
/// </summary>
internal sealed record Feel(int Jitter, int VelocityJitter, int Legato, bool Vibrato = false)
{
    public static Feel Plucked { get; } = new(3, 6, 0);
    public static Feel Bowed { get; } = new(3, 5, 6, Vibrato: true);
    public static Feel Wind { get; } = new(3, 5, 4, Vibrato: true);
    public static Feel Reed { get; } = new(2, 4, 4);
    public static Feel Keys { get; } = new(2, 6, 0);
    public static Feel Pad { get; } = new(1, 2, 12);
    public static Feel Drum { get; } = new(2, 8, 0);
}

/// <summary>One instrument of a song.</summary>
internal sealed class Part
{
    internal Part(int index, GmChannel channel, InstrumentPatch fallback, Layer layer, Feel feel)
    {
        Index = index;
        Channel = channel;
        Fallback = fallback;
        Layer = layer;
        Feel = feel;
    }

    public int Index { get; }
    public GmChannel Channel { get; }
    public InstrumentPatch Fallback { get; }
    public Layer Layer { get; }
    public Feel Feel { get; }
}

/// <summary>
/// A piece being written, section by section: tunes given in <see cref="Notation"/>, and accompaniments worked out from
/// the section's chords. <see cref="Build"/> adds the small imperfections of a played performance (seeded, so it is the same
/// every time) and gives the finished <see cref="MusicScore"/>.
/// </summary>
internal sealed class Song
{
    private const int DrumChannel = 9;

    private readonly string _id, _title;
    private readonly MusicPlace _place;
    private readonly int _bpm, _beatsPerBar, _rootMidi, _seed;
    private readonly int[] _scale;
    private readonly List<Part> _parts = [];
    private readonly List<(Part Part, Written Note)> _notes = [];
    private readonly List<ControlEvent> _controls = [];
    private int _bars;
    private int _nextChannel;

    /// <param name="scale">The seven notes of the mode above <paramref name="rootMidi"/>; major if not said.</param>
    public Song(string id, string title, MusicPlace place, int bpm, int beatsPerBar, int unitsPerBeat, int rootMidi, int seed, int[]? scale = null)
    {
        _scale = scale ?? [0, 2, 4, 5, 7, 9, 11];
        _id = id;
        _title = title;
        _place = place;
        _bpm = bpm;
        _beatsPerBar = beatsPerBar;
        _rootMidi = rootMidi;
        _seed = seed;
        UnitTicks = MusicScore.TicksPerBeat / unitsPerBeat;
        UnitsPerBar = beatsPerBar * unitsPerBeat;
    }

    internal int UnitTicks { get; }
    internal int UnitsPerBar { get; }
    internal int BarTicks => _beatsPerBar * MusicScore.TicksPerBeat;

    /// <summary>Adds an instrument by its General MIDI program number, with the synthesiser patch that stands in without a SoundFont.</summary>
    public Part Instrument(int program, InstrumentPatch fallback, Layer layer, Feel feel, int volume = 100, int pan = 64, int reverb = 55, int chorus = 0)
    {
        if (_nextChannel == DrumChannel) _nextChannel++;
        var channel = new GmChannel((byte)_nextChannel++, (byte)program, (byte)volume, (byte)pan, (byte)reverb, (byte)chorus);
        return Add(channel, fallback, layer, feel);
    }

    /// <summary>The General MIDI drum kit (its notes are instruments: 54 tambourine, 70 maracas, 82 shaker…).</summary>
    public Part DrumKit(InstrumentPatch fallback, int volume = 80, int reverb = 35, int program = 0) =>
        Add(new GmChannel(DrumChannel, (byte)program, (byte)volume, 64, (byte)reverb), fallback, Layer.Accent, Feel.Drum);

    private Part Add(GmChannel channel, InstrumentPatch fallback, Layer layer, Feel feel)
    {
        var part = new Part(_parts.Count, channel, fallback, layer, feel);
        _parts.Add(part);
        return part;
    }

    /// <summary>Adds the next section: its chords (bars separated by <c>|</c>, evenly shared when a bar has more than one) and what plays them.</summary>
    public void Section(string chords, Action<Section> write)
    {
        var section = new Section(this, _bars * BarTicks, chords);
        write(section);
        _bars += section.Bars;
    }

    internal void Note(Part part, Written note) => _notes.Add((part, note));

    internal void Control(Part part, int tick, int controller, int value) =>
        _controls.Add(new ControlEvent(Math.Max(0, tick), part.Channel.Channel, (byte)controller, (byte)Math.Clamp(value, 0, 127)));

    public MusicScore Build()
    {
        var random = new Random(_seed);
        int loop = _bars * BarTicks;
        var events = new List<NoteEvent>(_notes.Count);

        foreach (var (part, note) in _notes)
        {
            var feel = part.Feel;
            int start = Math.Clamp(note.Start + random.Next(-feel.Jitter, feel.Jitter + 1), 0, loop - 1);
            int velocity = note.Velocity + Accent(note.Start) + Phrase(note.Start) + random.Next(-feel.VelocityJitter, feel.VelocityJitter + 1);
            int duration = Math.Clamp(note.Ticks + feel.Legato, 1, loop - start);
            events.Add(new NoteEvent(start, duration, (byte)Math.Clamp(note.Midi, 0, 127), (byte)Math.Clamp(velocity, 1, 127),
                part.Layer, (byte)part.Index, 0, StateMask.All));

            if (feel.Vibrato && note.Ticks > MusicScore.TicksPerBeat)
            {
                Control(part, start, 1, 0);
                Control(part, start + MusicScore.TicksPerBeat * 2 / 3, 1, 36);
                Control(part, start + duration - 1, 1, 0);
            }
        }

        return new MusicScore
        {
            Id = _id,
            Title = _title,
            Place = _place,
            TempoBpm = _bpm,
            BeatsPerBar = _beatsPerBar,
            Bars = _bars,
            PhraseBars = 4,
            Events = events.OrderBy(e => e.Start).ThenBy(e => e.Patch).ThenBy(e => e.Midi).ToArray(),
            Patches = _parts.Select(p => p.Fallback).ToArray(),
            Channels = _parts.Select(p => p.Channel).ToArray(),
            // A stable sort: at one moment, changes keep the order they were written in (pedal up before pedal down).
            Controls = _controls.Where(c => c.Start < loop).OrderBy(c => c.Start).ToArray(),
            RootMidi = _rootMidi,
            Scale = _scale,
            ReverbRoom = 0.5f,
            ReverbWet = 0.2f,
        };
    }

    /// <summary>The weight of the beat: the first of a bar is leaned on, the notes between beats are lighter.</summary>
    private int Accent(int tick)
    {
        int inBar = tick % BarTicks;
        if (inBar == 0) return 6;
        if (_beatsPerBar % 2 == 0 && inBar == BarTicks / 2) return 3;
        return inBar % MusicScore.TicksPerBeat == 0 ? 0 : -5;
    }

    /// <summary>A phrase of four bars swells a little towards its middle and eases off.</summary>
    private int Phrase(int tick)
    {
        int length = BarTicks * 4;
        return (int)Math.Round(7 * Math.Sin(Math.PI * (tick % length) / length)) - 3;
    }
}

/// <summary>A stretch of a song with its own chords.</summary>
internal sealed class Section
{
    private readonly Song _song;
    private readonly int _start;
    private readonly List<(int Start, int Ticks, Chord Chord)> _chords = [];

    internal Section(Song song, int start, string chords)
    {
        _song = song;
        _start = start;
        var bars = chords.Trim().Trim('|').Split('|');
        Bars = bars.Length;
        for (int bar = 0; bar < bars.Length; bar++)
        {
            var names = bars[bar].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (names.Length == 0) throw new FormatException($"bar {bar + 1} has no chord");
            int each = song.BarTicks / names.Length;
            for (int i = 0; i < names.Length; i++)
                _chords.Add((bar * song.BarTicks + i * each, each, Chord.Parse(names[i])));
        }
    }

    public int Bars { get; }

    private int Unit => _song.UnitTicks;
    private int Units => _song.UnitsPerBar;

    private void Add(Part part, int tick, int ticks, int midi, int velocity) =>
        _song.Note(part, new Written(_start + tick, ticks, midi, velocity));

    private (int Start, int Ticks, Chord Chord) At(int tick)
    {
        for (int i = _chords.Count - 1; i >= 0; i--)
            if (_chords[i].Start <= tick) return _chords[i];
        return _chords[0];
    }

    /// <summary>A written line. It must fill the section exactly.</summary>
    public void Play(Part part, string tune, int transpose = 0, int louder = 0)
    {
        var (notes, bars) = Notation.Read(tune, Unit, _song.BarTicks);
        if (bars != Bars) throw new FormatException($"the line has {bars} bars, the section {Bars}");
        foreach (var n in notes) Add(part, n.Start, n.Ticks, n.Midi + transpose, n.Velocity + louder);
    }

    /// <summary>Fingerpicked guitar: the thumb alternates the bass while the fingers roll the upper strings, left ringing.</summary>
    public void Pick(Part part, int velocity = 66)
    {
        int[] fingers = Units == 8 ? [-1, 1, 2, 0, -2, 2, 3, 1] : [-1, 0, 1, 2, 1, 0];
        for (int bar = 0; bar < Bars; bar++)
        {
            for (int u = 0; u < Units; u++)
            {
                int tick = bar * _song.BarTicks + u * Unit;
                var (from, length, chord) = At(tick);
                int ring = Math.Min(from + length - tick, 4 * Unit);
                int finger = fingers[u % fingers.Length];
                int bass = chord.BassFrom(40);
                if (finger == -1) Add(part, tick, ring, bass, velocity + 10);
                else if (finger == -2) Add(part, tick, ring, chord.Nearest(bass + 7), velocity + 4);
                else Add(part, tick, ring, chord.Tones(55, 4)[finger], velocity - 6);
            }
        }
    }

    /// <summary>
    /// Strummed chords. One letter per unit: <c>D</c> a strong down stroke, <c>d</c> a light one, <c>u</c> an up stroke,
    /// <c>.</c> nothing. The strings are brushed one after another.
    /// </summary>
    public void Strum(Part part, string pattern, int velocity = 68)
    {
        var strokes = pattern.Replace(" ", "");
        if (strokes.Length != Units) throw new FormatException($"a strum needs {Units} strokes");
        for (int bar = 0; bar < Bars; bar++)
        {
            for (int u = 0; u < Units; u++)
            {
                char stroke = strokes[u];
                if (stroke == '.') continue;
                int tick = bar * _song.BarTicks + u * Unit;
                var chord = At(tick).Chord;
                int next = u + 1;
                while (next < Units && strokes[next] == '.') next++;
                var strings = chord.Tones(stroke == 'u' ? 55 : 48, stroke == 'u' ? 3 : 5);
                if (stroke == 'u') Array.Reverse(strings);
                int hard = stroke switch { 'D' => velocity + 12, 'd' => velocity, _ => velocity - 10 };
                for (int s = 0; s < strings.Length; s++)
                    Add(part, tick + s * 3, (next - u) * Unit, strings[s], hard - s * 2);
            }
        }
    }

    /// <summary>A banjo roll: the thumb and two fingers going round the chord, one note to a unit.</summary>
    public void Roll(Part part, int velocity = 58)
    {
        int[] fingers = Units == 8 ? [0, 1, 3, 0, 2, 3, 1, 3] : [0, 1, 3, 2, 1, 3];
        for (int bar = 0; bar < Bars; bar++)
        {
            for (int u = 0; u < Units; u++)
            {
                int tick = bar * _song.BarTicks + u * Unit;
                Add(part, tick, Unit, At(tick).Chord.Tones(55, 4)[fingers[u]], velocity + (u % 3 == 0 ? 8 : -4));
            }
        }
    }

    /// <summary>The bass of a waltz: one note on the first beat, the chord's bass and its fifth by turns.</summary>
    public void WaltzBass(Part part, int velocity = 78)
    {
        for (int bar = 0; bar < Bars; bar++)
        {
            var chord = At(bar * _song.BarTicks).Chord;
            int root = chord.BassFrom(31);
            Add(part, bar * _song.BarTicks, 4 * Unit, bar % 2 == 0 ? root : chord.Nearest(root + 7), velocity);
        }
    }

    /// <summary>Waltz time: a bass note, then two light chords.</summary>
    public void Waltz(Part part, int velocity = 66)
    {
        for (int bar = 0; bar < Bars; bar++)
        {
            int at = bar * _song.BarTicks;
            var chord = At(at).Chord;
            int bass = bar % 2 == 0 ? chord.BassFrom(40) : chord.Nearest(chord.BassFrom(40) + 7);
            Add(part, at, 2 * Unit, bass, velocity + 12);
            foreach (int beat in new[] { 2, 4 })
            {
                int tick = at + beat * Unit;
                var tones = At(tick).Chord.Tones(55, 3);
                for (int s = 0; s < tones.Length; s++) Add(part, tick + s * 2, Unit + Unit / 2, tones[s], velocity - 8);
            }
        }
    }

    /// <summary>Jig time (six units): the bass on one and four, a brushed chord on three and six.</summary>
    public void Jig(Part part, int velocity = 68)
    {
        for (int bar = 0; bar < Bars; bar++)
        {
            int at = bar * _song.BarTicks;
            for (int half = 0; half < 2; half++)
            {
                int tick = at + half * 3 * Unit;
                var chord = At(tick).Chord;
                Add(part, tick, 2 * Unit, half == 0 ? chord.BassFrom(40) : chord.Nearest(chord.BassFrom(40) + 7), velocity + 10);
                var tones = chord.Tones(55, 3);
                for (int s = 0; s < tones.Length; s++) Add(part, tick + 2 * Unit + s * 2, Unit, tones[s], velocity - 10);
            }
        }
    }

    /// <summary>
    /// A walking-pace bass: the chord's bass at its start, its fifth half way through, and a step towards the next chord when
    /// one is coming.
    /// </summary>
    public void Bass(Part part, int velocity = 80)
    {
        for (int bar = 0; bar < Bars; bar++)
        {
            int at = bar * _song.BarTicks;
            var chord = At(at).Chord;
            int root = chord.BassFrom(31);
            int half = Units == 8 ? 4 : Units == 6 && _song.BarTicks == 2 * MusicScore.TicksPerBeat ? 3 : 4;
            Add(part, at, (half - 1) * Unit, root, velocity + 6);

            int middle = at + half * Unit;
            var second = At(middle).Chord;
            int next = At(Math.Min(at + _song.BarTicks, Bars * _song.BarTicks - 1)).Chord.BassFrom(31);
            bool changing = bar + 1 < Bars && next != second.BassFrom(31);
            int low = second.Symbol == chord.Symbol ? second.Nearest(root + 7) : second.BassFrom(31);
            int rest = Units - half;
            if (changing && rest >= 3)
            {
                Add(part, middle, (rest - 1) * Unit, low, velocity - 4);
                Add(part, at + (Units - 1) * Unit, Unit, next > root ? next - 2 : next + 2, velocity - 10);
            }
            else
            {
                Add(part, middle, (rest - (rest > 2 ? 1 : 0)) * Unit, low, velocity - 4);
            }
        }
    }

    /// <summary>Long chords that move as little as they can from one to the next, swelling and easing.</summary>
    public void Pad(Part part, int low = 55, int voices = 3, int velocity = 56)
    {
        int[]? held = null;
        foreach (var (start, ticks, chord) in _chords)
        {
            held = held is null ? chord.Tones(low, voices) : held.Select(chord.Nearest).Distinct().ToArray();
            if (held.Length < voices)
                held = held.Concat(chord.Tones(low, voices + 2).Where(t => !held.Contains(t))).Take(voices).Order().ToArray();
            foreach (int midi in held) Add(part, start, ticks, midi, velocity);

            _song.Control(part, _start + start, 11, 72);
            _song.Control(part, _start + start + ticks / 4, 11, 88);
            _song.Control(part, _start + start + ticks / 2, 11, 104);
            _song.Control(part, _start + start + ticks * 3 / 4, 11, 90);
        }
    }

    /// <summary>Broken chords for piano or harp, rolling up and down over a held bass, with the sustain pedal changed at each chord.</summary>
    public void Arpeggio(Part part, int low = 52, int velocity = 56, bool bass = true)
    {
        int[] shape = Units == 8 ? [0, 1, 2, 3, 4, 3, 2, 1] : [0, 1, 2, 3, 2, 1];
        foreach (var (start, ticks, chord) in _chords)
        {
            var tones = chord.Tones(low, 5);
            if (bass) Add(part, start, ticks, chord.BassFrom(36), velocity + 6);
            for (int u = 0; u * Unit < ticks; u++)
                Add(part, start + u * Unit, Unit * 2, tones[shape[u % shape.Length]], velocity + (u == 0 ? 6 : -4));

            _song.Control(part, _start + start, 64, 0);
            _song.Control(part, _start + start + 6, 64, 127);
        }
        _song.Control(part, _start + Bars * _song.BarTicks - 4, 64, 0);
    }

    /// <summary>A drum pattern, one letter per unit and repeated every bar: <c>x</c> a hit, <c>X</c> a strong one, <c>.</c> nothing.</summary>
    public void Beat(Part part, int drum, string pattern, int velocity = 52)
    {
        var hits = pattern.Replace(" ", "");
        if (hits.Length != Units) throw new FormatException($"a beat needs {Units} steps");
        for (int bar = 0; bar < Bars; bar++)
            for (int u = 0; u < Units; u++)
                if (hits[u] != '.') Add(part, bar * _song.BarTicks + u * Unit, Unit, drum, velocity + (hits[u] == 'X' ? 16 : 0));
    }
}
