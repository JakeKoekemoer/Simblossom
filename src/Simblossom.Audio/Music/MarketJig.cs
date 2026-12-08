namespace Simblossom.Audio.Music;

/// <summary>"Saturday Jig", the market: A major in six-eight, for fiddle, whistle, guitar, double bass and hand drum.</summary>
internal static class MarketJig
{
    private const string AChords = "A | A | D | E7 | A | A | D E7 | A";
    private const string ATune = """
        E5 A5 A5 A5 B5 C#6 | B5 A5 F#5 E5:2 C#5 | D5 F#5 F#5 F#5 E5 F#5 | G#5 F#5 E5 B4:3 |
        E5 A5 A5 A5 B5 C#6 | E6 C#6 A5 B5 A5 F#5 | F#5 A5 D5 G#5 B5 D5 | C#5 A4 A4 A4:2 r
        """;

    private const string BChords = "D | A | E7 | A | D | A | Bm E7 | A";
    private const string BTune = """
        F#5:2 A5 D6:2 A5 | C#6 B5 A5 E5:3 | G#5:2 B5 D6:2 B5 | C#6 B5 C#6 A5:3 |
        F#5:2 A5 D6:2 F#6 | E6 C#6 A5 E5:2 A5 | B5 D6 B5 G#5 B5 E5 | A5:3 r:3
        """;

    private const string CChords = "F#m | F#m | D | E | F#m | D | Bm | E7";
    private const string CTune = """
        C#5:2 F#5 A5:2 F#5 | C#6:3 A5:3 | D6:2 A5 F#5:2 A5 | B5:3 G#5:2 r |
        C#5:2 F#5 A5:2 C#6 | D6 C#6 B5 A5:3 | B5:2 F#5 D5:2 F#5 | E5 G#5 B5 D6:2 r
        """;

    private const string Long = "C#5:6 | A4:6 | A4:6 | B4:6 | C#5:6 | A4:6 | B4:6 | G#4:6";

    public static MusicScore Write()
    {
        var song = new Song("market", "Saturday Jig", MusicPlace.Market, bpm: 112, beatsPerBar: 2, unitsPerBeat: 3, rootMidi: 57, seed: 67);

        var fiddle = song.Instrument(110, Patches.Fiddle, Layer.Melody, Feel.Bowed, volume: 78, pan: 46, reverb: 40);
        var whistle = song.Instrument(74, Patches.Whistle, Layer.Counter, Feel.Wind, volume: 74, pan: 80, reverb: 48);
        var guitar = song.Instrument(25, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked, volume: 86, pan: 42, reverb: 30);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked, volume: 96, reverb: 14);
        var drums = song.DrumKit(Patches.Shaker, volume: 72);

        const int OpenConga = 63, LowConga = 64, Tambourine = 54;

        void Band(Section s, bool tambourine = false)
        {
            s.Jig(guitar);
            s.Bass(bass);
            s.Beat(drums, LowConga, "X . . x . .", velocity: 44);
            s.Beat(drums, OpenConga, ". . x . x x", velocity: 30);
            if (tambourine) s.Beat(drums, Tambourine, ". . x . . x", velocity: 34);
        }

        // The stalls open.
        song.Section(AChords, s => Band(s));

        song.Section(AChords, s => { s.Play(fiddle, "mf " + ATune); Band(s); });
        song.Section(AChords, s => { s.Play(whistle, "mf " + ATune); Band(s); });
        song.Section(BChords, s => { s.Play(fiddle, "mf " + BTune); Band(s); });
        song.Section(BChords, s => { s.Play(fiddle, "f " + BTune); s.Play(whistle, "mp " + BTune); Band(s, tambourine: true); });
        song.Section(AChords, s => { s.Play(fiddle, "f " + ATune); s.Play(whistle, "mf " + ATune); Band(s, tambourine: true); });

        // A turn into the shadier end of the square.
        song.Section(CChords, s => { s.Play(fiddle, "mp " + CTune); s.Jig(guitar, velocity: 56); s.Bass(bass, velocity: 70); });
        song.Section(CChords, s => { s.Play(whistle, "mf " + CTune); s.Play(fiddle, "p " + Long); Band(s); });

        song.Section(AChords, s => { s.Play(whistle, "mf " + ATune); Band(s); });
        song.Section(AChords, s => { s.Play(fiddle, "mf " + ATune); Band(s); });
        song.Section(BChords, s => { s.Play(whistle, "f " + BTune); Band(s, tambourine: true); });
        song.Section(BChords, s => { s.Play(fiddle, "f " + BTune); s.Play(whistle, "mp " + BTune); Band(s, tambourine: true); });
        song.Section(AChords, s => { s.Play(fiddle, "f " + ATune); s.Play(whistle, "mf " + ATune); Band(s, tambourine: true); });

        return song.Build();
    }
}
