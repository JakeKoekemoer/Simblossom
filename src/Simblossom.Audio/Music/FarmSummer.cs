namespace Simblossom.Audio.Music;

/// <summary>
/// "Long Afternoon", the farm in summer: D major and a bit quicker than spring, with a strummed steel guitar, a rolling
/// banjo, fiddle and flute, and hand drums. It opens on the farm's four-note figure.
/// </summary>
internal static class FarmSummer
{
    private const string AChords = "D | G | D | A7 | D | G | Em7 A7 | D";
    private const string ATune = """
        F#4:2 A4:2 D5:3 C#5:1 | B4:2 D5:2 G5:2 D5:2 | A4:1 B4:1 D5:2 F#5:2 D5:2 | E5:3 D5:1 C#5:2 A4:2 |
        F#4:2 A4:2 D5:3 C#5:1 | B4:2 D5:2 G5:2 A5:2 | B5:2 G5:2 A5:1 G5:1 E5:2 | D5:4 r:2 A4:1 B4:1
        """;

    private const string BChords = "G | A | F#m | Bm | G | A | D | A7";
    private const string BTune = """
        D5:3 B4:1 G4:2 B4:2 | C#5:3 A4:1 E5:4 | A5:2 F#5:2 C#5:2 F#5:2 | D5:4 B4:2 C#5:2 |
        D5:2 G5:2 B5:3 A5:1 | G5:1 F#5:1 E5:2 C#5:2 E5:2 | F#5:3 E5:1 D5:4 | E5:4 r:2 A4:2
        """;

    private const string BDescant = "B4:8 | A4:4 C#5:4 | C#5:8 | B4:4 D5:4 | B4:8 | C#5:8 | A4:4 F#4:4 | G4:6 r:2";
    private const string Counter = "p A3:8 | B3:8 | D4:8 | C#4:4 E4:4 | F#4:8 | D4:4 B3:4 | E4:4 C#4:4 | D4:6 r:2";
    private const string CChords = "Bm | G | D | A | Bm | G | Em7 | A7";

    public static MusicScore Write()
    {
        var song = new Song("farm-summer", "Long Afternoon", MusicPlace.Farm, bpm: 104, beatsPerBar: 4, unitsPerBeat: 2, rootMidi: 62, seed: 23);

        var fiddle = song.Instrument(110, Patches.Fiddle, Layer.Melody, Feel.Bowed, volume: 82, pan: 46, reverb: 52);
        var flute = song.Instrument(73, Patches.Whistle, Layer.Counter, Feel.Wind, volume: 84, pan: 80, reverb: 62);
        var guitar = song.Instrument(25, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked, volume: 84, pan: 40, reverb: 38);
        var banjo = song.Instrument(105, Patches.Harp, Layer.Motif, Feel.Plucked, volume: 66, pan: 88, reverb: 34);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked, volume: 96, reverb: 18);
        var drums = song.DrumKit(Patches.Shaker, volume: 70);

        const int OpenConga = 63, LowConga = 64, Maracas = 70, Tambourine = 54;
        const string Strumming = "D . d u . u d u";

        void Drums(Section s)
        {
            s.Beat(drums, LowConga, "X . . . x . . .", velocity: 42);
            s.Beat(drums, OpenConga, ". . . x . . x x", velocity: 34);
        }

        // The sun is already up: guitar and drums, and the fiddle steps in.
        song.Section("D | G | D | A7", s =>
        {
            s.Strum(guitar, Strumming, velocity: 58);
            Drums(s);
            s.Play(bass, "r:8 | r:8 | p D2:4 A2:4 | A2:4 C#2:4");
            s.Play(fiddle, "r:8 | r:8 | r:8 | p r:6 D4:1 E4:1");
        });

        song.Section(AChords, s =>
        {
            s.Play(fiddle, "mf " + ATune);
            s.Strum(guitar, Strumming);
            s.Bass(bass);
            Drums(s);
        });

        // The flute takes it, and the banjo starts to roll.
        song.Section(AChords, s =>
        {
            s.Play(flute, "mf " + ATune);
            s.Roll(banjo);
            s.Strum(guitar, "D . . . d . . .", velocity: 54);
            s.Bass(bass);
            s.Beat(drums, Maracas, ". x . x . x . x", velocity: 34);
        });

        song.Section(BChords, s =>
        {
            s.Play(fiddle, "mf " + BTune);
            s.Play(flute, "p " + BDescant);
            s.Strum(guitar, Strumming);
            s.Bass(bass);
            Drums(s);
        });

        song.Section(AChords, s =>
        {
            s.Play(flute, "f " + ATune);
            s.Play(fiddle, Counter);
            s.Roll(banjo, velocity: 54);
            s.Strum(guitar, Strumming);
            s.Bass(bass);
            Drums(s);
            s.Beat(drums, Tambourine, ". . x . . . x .", velocity: 32);
        });

        // Shade of the big tree: banjo and flute, the guitar barely touched.
        song.Section(CChords, s =>
        {
            s.Roll(banjo, velocity: 50);
            s.Play(flute, "mp F#5:4 D5:4 | B4:6 r:2 | A5:4 F#5:4 | E5:6 r:2 | F#5:4 B5:4 | D6:4 B5:4 | G5:4 E5:4 | A5:4 r:2 A4:2");
            s.Play(fiddle, "pp D4:8 | D4:8 | F#4:8 | E4:8 | D4:8 | D4:8 | E4:8 | C#4:4 E4:4");
            s.Strum(guitar, "d . . . . . . .", velocity: 48);
            s.Bass(bass, velocity: 66);
        });

        song.Section(BChords, s =>
        {
            s.Play(fiddle, "f " + BTune);
            s.Play(flute, "mp " + BDescant);
            s.Roll(banjo);
            s.Strum(guitar, Strumming);
            s.Bass(bass);
            Drums(s);
        });

        // All together for the last time round.
        song.Section(AChords, s =>
        {
            s.Play(fiddle, "mf " + ATune);
            s.Play(flute, "p " + ATune);
            s.Strum(guitar, Strumming);
            s.Bass(bass);
            Drums(s);
        });

        return song.Build();
    }
}
