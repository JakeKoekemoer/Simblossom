namespace Simblossom.Audio.Music;

/// <summary>"Market Lane Waltz", the village: D major in a swinging three, for accordion, fiddle, guitar and double bass.</summary>
internal static class VillageWaltz
{
    private const string AChords = "D | D | A7 | A7 | A7 | A7 | D | D | D | D7 | G | G | D | A7 | D | D";
    private const string ATune = """
        F#4:2 A4:2 D5:2 | F#5:4 E5:2 | E5:2 C#5:2 A4:2 | G5:6 |
        G5:2 E5:2 C#5:2 | B4:2 C#5:2 E5:2 | F#5:6 | _:2 r:2 A4:2 |
        F#4:2 A4:2 D5:2 | C5:2 D5:2 F#5:2 | B5:4 A5:2 | G5:4 B4:2 |
        A4:2 D5:2 F#5:2 | E5:3 F#5:1 E5:2 | D5:6 | _:4 r:2
        """;

    private const string BChords = "G | G | D | D | A7 | A7 | D | D7 | G | G | D | Bm | Em | A7 | D | D";
    private const string BTune = """
        B4:2 D5:2 G5:2 | B5:4 G5:2 | A5:2 F#5:2 D5:2 | F#5:6 |
        E5:2 G5:2 C#5:2 | E5:4 A4:2 | D5:2 E5:2 F#5:2 | A5:4 C5:2 |
        B4:2 D5:2 G5:2 | B5:4 D6:2 | A5:4 F#5:2 | D5:4 F#5:2 |
        G5:2 B5:2 G5:2 | E5:2 A5:2 C#5:2 | D5:6 | _:4 r:2
        """;

    private const string CChords = "G | D7 | D7 | G | G | D7 | D7 | G | C | G | D7 | G | C | G | A7 | A7";
    private const string CTune = """
        D5:4 B4:2 | C5:4 A4:2 | F#4:2 A4:2 C5:2 | B4:6 |
        D5:4 G5:2 | F#5:4 E5:2 | D5:2 C5:2 A4:2 | B4:6 |
        E5:2 G5:2 E5:2 | D5:4 B4:2 | A4:2 B4:2 C5:2 | B4:4 D5:2 |
        E5:2 G5:2 C6:2 | B5:4 G5:2 | E5:2 G5:2 A5:2 | C#5:4 r:2
        """;

    public static MusicScore Write()
    {
        var song = new Song("village", "Market Lane Waltz", MusicPlace.Village, bpm: 112, beatsPerBar: 3, unitsPerBeat: 2, rootMidi: 62, seed: 53);

        var accordion = song.Instrument(21, Patches.Accordion, Layer.Melody, Feel.Reed, volume: 76, pan: 74, reverb: 46);
        var fiddle = song.Instrument(110, Patches.Fiddle, Layer.Counter, Feel.Bowed, volume: 80, pan: 44, reverb: 50);
        var guitar = song.Instrument(24, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked, volume: 104, pan: 52, reverb: 36);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked, volume: 98, reverb: 18);

        song.Section("D | A7 | D | A7", s =>
        {
            s.Waltz(guitar, velocity: 60);
            s.WaltzBass(bass);
        });

        song.Section(AChords, s =>
        {
            s.Play(accordion, "mf " + ATune);
            s.Waltz(guitar);
            s.WaltzBass(bass);
        });

        song.Section(BChords, s =>
        {
            s.Play(fiddle, "mf " + BTune);
            s.Pad(accordion, low: 55, velocity: 40);
            s.Waltz(guitar);
            s.WaltzBass(bass);
        });

        song.Section(AChords, s =>
        {
            s.Play(fiddle, "mf " + ATune);
            s.Pad(accordion, low: 55, velocity: 40);
            s.Waltz(guitar);
            s.WaltzBass(bass);
        });

        // The gentler tune, as a duet.
        song.Section(CChords, s =>
        {
            s.Play(accordion, "mp " + CTune);
            s.Play(fiddle, "p r:6 | r:6 | r:6 | G4:6 | B4:6 | A4:6 | A4:6 | G4:6 | G4:6 | G4:6 | F#4:6 | G4:6 | G4:6 | D5:6 | C#5:6 | A4:4 r:2");
            s.Waltz(guitar, velocity: 58);
            s.WaltzBass(bass, velocity: 70);
        });

        song.Section(AChords, s =>
        {
            s.Play(accordion, "f " + ATune);
            s.Play(fiddle, "mp " + ATune);
            s.Waltz(guitar, velocity: 70);
            s.Bass(bass);
        });

        return song.Build();
    }
}
