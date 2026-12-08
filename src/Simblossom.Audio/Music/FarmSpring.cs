namespace Simblossom.Audio.Music;

/// <summary>
/// "Morning Dew", the farm in spring: G major, four in a bar, for a small folk band. A fingerpicked guitar and double bass
/// carry a tune that passes from the whistle to the fiddle and back, with a quiet middle for harp and cello.
/// </summary>
internal static class FarmSpring
{
    internal const string ATune = """
        B4:2 D5:2 {A5}G5:3 F#5:1 | E5:2 D5:1 E5:1 B4:4 | C5:2 E5:2 G5:2 E5:2 | F#5:3 E5:1 {E5}D5:4 |
        B4:2 D5:2 G5:2 A5:2 | {C6}B5:3 A5:1 G5:2 E5:2 | C5:2 E5:2 D5:2 F#5:2 | G5:6 r:2
        """;

    internal const string AChords = "G | Em7 | C | D | G | Cmaj7 | Am7 D | G";
    private const string BChords = "Em | C | G | D | Em | C | Am7 | D7sus4 D7";
    private const string CChords = "Cadd9 | G/B | Am7 | G | Cadd9 | G/B | Am7 | D7sus4 D7";

    private const string BFiddle = """
        G4:2 B4:2 E5:3 D5:1 | E5:2 C5:2 G4:4 | B4:2 D5:2 G5:3 D5:1 | E5:2 D5:1 C5:1 A4:4 |
        G4:2 B4:2 E5:2 F#5:2 | G5:3 E5:1 C5:4 | A4:2 C5:2 E5:2 G5:2 | F#5:4 D5:2 r:2
        """;

    private const string BWhistle = """
        B5:4 G5:4 | G5:4 E5:4 | D5:4 B5:4 | A5:4 F#5:4 |
        B5:4 G5:2 A5:2 | B5:4 G5:4 | E5:4 C6:4 | A5:6 r:2
        """;

    internal const string Counter = """
        p D4:8 | G4:8 | E4:8 | F#4:4 A4:4 | B4:8 | G4:4 E4:4 | E4:4 F#4:4 | G4:6 r:2
        """;

    public static MusicScore Write()
    {
        var song = new Song("farm-spring", "Morning Dew", MusicPlace.Farm, bpm: 92, beatsPerBar: 4, unitsPerBeat: 2, rootMidi: 67, seed: 11);

        var whistle = song.Instrument(74, Patches.Whistle, Layer.Melody, Feel.Wind, volume: 84, pan: 74, reverb: 70);
        var fiddle = song.Instrument(110, Patches.Fiddle, Layer.Counter, Feel.Bowed, volume: 78, pan: 46, reverb: 62);
        var guitar = song.Instrument(24, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked, volume: 108, pan: 54, reverb: 45);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked, volume: 96, reverb: 20);
        var strings = song.Instrument(49, Patches.Accordion, Layer.Pad, Feel.Pad, volume: 62, reverb: 75);
        var harp = song.Instrument(46, Patches.Harp, Layer.Motif, Feel.Keys, volume: 90, pan: 82, reverb: 72);
        var cello = song.Instrument(42, Patches.Fiddle, Layer.Counter, Feel.Bowed, volume: 90, pan: 50, reverb: 66);
        var drums = song.DrumKit(Patches.Shaker, volume: 68);

        const int Maracas = 70, Tambourine = 54;

        // The morning begins: the guitar alone, then the bass, and the whistle picks up the tune.
        song.Section("G | Cadd9 | G | D7sus4 D", s =>
        {
            s.Pick(guitar, velocity: 58);
            s.Play(bass, "r:8 | r:8 | p G2:4 D2:4 | D2:4 F#2:4");
            s.Play(whistle, "r:8 | r:8 | r:8 | p r:4 D5:2 C5:2");
        });

        // The tune, simply.
        song.Section(AChords, s =>
        {
            s.Play(whistle, "mf " + ATune);
            s.Pick(guitar);
            s.Bass(bass);
        });

        // The fiddle has it, an octave down, with the first shake of the maracas.
        song.Section(AChords, s =>
        {
            s.Play(fiddle, "mp " + ATune, transpose: -12, louder: 6);
            s.Pick(guitar);
            s.Bass(bass);
            s.Pad(strings, low: 55, velocity: 44);
            s.Beat(drums, Maracas, ". x . x . x . x", velocity: 34);
        });

        // Second tune: fiddle below, whistle in long notes above.
        song.Section(BChords, s =>
        {
            s.Play(fiddle, "mf " + BFiddle);
            s.Play(whistle, "p " + BWhistle);
            s.Strum(guitar, "D . d u . u d u", velocity: 54);
            s.Bass(bass);
            s.Pad(strings, low: 52, velocity: 46);
            s.Beat(drums, Maracas, "x x X x x x X x", velocity: 34);
        });

        // Everyone: the whistle's tune over a fiddle counter-line.
        song.Section(AChords, s =>
        {
            s.Play(whistle, "f " + ATune);
            s.Play(fiddle, Counter);
            s.Pick(guitar, velocity: 70);
            s.Bass(bass);
            s.Beat(drums, Maracas, ". x . x . x . x", velocity: 40);
            s.Beat(drums, Tambourine, ". . x . . . x .", velocity: 34);
        });

        // A quiet middle: harp and cello, the whistle answering from far off.
        song.Section(CChords, s =>
        {
            s.Arpeggio(harp, low: 55, velocity: 50, bass: false);
            s.Play(cello, "mp E3:4 G3:4 | D4:6 B3:2 | C4:4 E4:4 | D4:8 | E4:4 G4:4 | D4:6 B3:2 | C4:4 B3:2 A3:2 | A3:4 F#3:4");
            s.Play(whistle, "p r:8 | r:8 | r:8 | r:2 B4:2 D5:2 B4:2 | r:8 | r:8 | r:8 | r:4 A4:2 D5:2");
            s.Pad(strings, low: 55, velocity: 36);
        });

        // The second tune again, warmer.
        song.Section(BChords, s =>
        {
            s.Play(fiddle, "f " + BFiddle);
            s.Play(whistle, "mp " + BWhistle);
            s.Play(cello, "p E3:8 | C3:8 | G3:8 | D3:8 | E3:8 | C3:8 | A2:8 | D3:8");
            s.Pick(guitar);
            s.Bass(bass);
            s.Beat(drums, Maracas, "x x X x x x X x", velocity: 36);
        });

        // Home: whistle and fiddle together, easing off so the loop can begin again.
        song.Section(AChords, s =>
        {
            s.Play(whistle, "mf " + ATune);
            s.Play(fiddle, "p " + ATune, transpose: -12);
            s.Pick(guitar);
            s.Bass(bass);
            s.Pad(strings, low: 55, velocity: 42);
            s.Beat(drums, Maracas, ". x . x . x . x", velocity: 30);
        });

        return song.Build();
    }
}
