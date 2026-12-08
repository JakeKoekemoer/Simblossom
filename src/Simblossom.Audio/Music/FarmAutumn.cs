namespace Simblossom.Audio.Music;

/// <summary>
/// "Falling Leaves", the farm in autumn: E dorian in a slow three, with clarinet, accordion, cello and a picked guitar.
/// It opens on the farm's four-note figure, bent into the older mode.
/// </summary>
internal static class FarmAutumn
{
    private const string AChords = "Em | Em | D | D | Em | A | Em | Em | G | D | A | Em | G | A | Em | Em";
    private const string ATune = """
        G4:1 B4:1 E5:3 D5:1 | B4:4 A4:1 B4:1 | D5:2 A4:2 F#4:2 | A4:4 B4:2 |
        G4:1 B4:1 E5:3 F#5:1 | G5:2 E5:2 C#5:2 | B4:6 | _:4 r:2 |
        D5:2 G5:2 B5:2 | A5:3 F#5:1 D5:2 | E5:2 C#5:2 A4:2 | B4:3 G4:1 E4:2 |
        B4:2 D5:2 G5:2 | E5:2 F#5:1 E5:1 C#5:2 | E5:6 | _:4 r:2
        """;

    private const string ACounter = """
        E3:6 | G3:6 | F#3:6 | A3:6 | G3:6 | A3:6 | B3:6 | G3:6 |
        B3:6 | A3:6 | C#4:6 | B3:6 | D4:6 | C#4:6 | B3:6 | G3:6
        """;

    private const string BChords = "G | D | Em | Bm | G | D | A | A";
    private const string BTune = "B3:3 C#4:1 D4:2 | F#4:4 D4:2 | E4:3 F#4:1 G4:2 | F#4:4 D4:2 | D4:2 G4:2 B4:2 | A4:4 F#4:2 | E4:2 G4:2 C#5:2 | A4:6";

    public static MusicScore Write()
    {
        var song = new Song("farm-autumn", "Falling Leaves", MusicPlace.Farm, bpm: 96, beatsPerBar: 3, unitsPerBeat: 2, rootMidi: 64, seed: 37,
            scale: [0, 2, 3, 5, 7, 9, 10]);

        var clarinet = song.Instrument(71, Patches.Whistle, Layer.Melody, Feel.Wind, volume: 92, pan: 76, reverb: 64);
        var accordion = song.Instrument(21, Patches.Accordion, Layer.Pad, Feel.Reed, volume: 66, pan: 40, reverb: 58);
        var cello = song.Instrument(42, Patches.Fiddle, Layer.Counter, Feel.Bowed, volume: 96, pan: 52, reverb: 66);
        var guitar = song.Instrument(24, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked, volume: 106, pan: 56, reverb: 46);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked, volume: 92, reverb: 22);

        song.Section("Em | D | Em | D", s =>
        {
            s.Pick(guitar, velocity: 60);
            s.Play(bass, "p E2:6 | D2:6 | E2:6 | D2:6");
        });

        song.Section(AChords, s =>
        {
            s.Play(clarinet, "mp " + ATune);
            s.Pick(guitar);
            s.Bass(bass);
        });

        // The accordion has the tune and the cello walks underneath.
        song.Section(AChords, s =>
        {
            s.Play(accordion, "mf " + ATune);
            s.Play(cello, "p " + ACounter);
            s.Pick(guitar);
            s.Bass(bass);
        });

        song.Section(BChords, s =>
        {
            s.Play(cello, "mf " + BTune);
            s.Pad(accordion, low: 55, velocity: 42);
            s.Pick(guitar, velocity: 58);
            s.WaltzBass(bass);
        });

        song.Section(BChords, s =>
        {
            s.Play(clarinet, "mf " + BTune, transpose: 12);
            s.Play(cello, "p G3:6 | A3:6 | B3:6 | B3:6 | B3:6 | D4:6 | C#4:6 | C#4:6");
            s.Pad(accordion, low: 55, velocity: 40);
            s.Pick(guitar);
            s.Bass(bass);
        });

        song.Section(AChords, s =>
        {
            s.Play(clarinet, "mf " + ATune);
            s.Play(accordion, "pp " + ATune);
            s.Play(cello, "p " + ACounter);
            s.Pick(guitar);
            s.Bass(bass);
        });

        return song.Build();
    }
}
