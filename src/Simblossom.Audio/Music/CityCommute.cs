namespace Simblossom.Audio.Music;

/// <summary>
/// "The Last Commute", the city in the introduction: A minor, a piano figure that goes round and round, strings, and a
/// clarinet that slowly finds a way out of it.
/// </summary>
internal static class CityCommute
{
    private const string Am = "A3 E4 A4 E4 C5 E4 A4 E4";
    private const string F = "F3 C4 A4 C4 C5 C4 A4 C4";
    private const string C = "C3 G3 E4 G3 G4 G3 E4 G3";
    private const string G = "G3 D4 B4 D4 D5 D4 B4 D4";
    private const string Dm = "D3 A3 F4 A3 A4 A3 F4 A3";
    private const string Em = "E3 B3 G4 B3 B4 B3 G4 B3";
    private const string E7 = "E3 B3 G#4 B3 D5 B3 G#4 B3";

    private const string AChords = "Am | F | C | G | Am | F | Dm | E7";
    private const string AFigure = $"{Am} | {F} | {C} | {G} | {Am} | {F} | {Dm} | {E7}";
    private const string ATune = "r:4 E5:4 | C5:6 r:2 | r:2 G4:2 C5:2 E5:2 | D5:8 | E5:4 A5:4 | F5:4 C5:4 | D5:2 F5:2 E5:2 D5:2 | B4:6 r:2";

    private const string BChords = "F | G | Em | Am | F | G | C | E7";
    private const string BFigure = $"{F} | {G} | {Em} | {Am} | {F} | {G} | {C} | {E7}";
    private const string BTune = "A4:4 C5:4 | B4:4 D5:4 | E5:4 G5:4 | E5:6 r:2 | F5:3 G5:1 A5:4 | G5:4 D5:4 | E5:4 C5:4 | B4:2 G#4:6";

    public static MusicScore Write()
    {
        var song = new Song("intro-city", "The Last Commute", MusicPlace.IntroCity, bpm: 66, beatsPerBar: 4, unitsPerBeat: 2, rootMidi: 57, seed: 83,
            scale: [0, 2, 3, 5, 7, 8, 10]);

        var piano = song.Instrument(0, Patches.FeltPiano, Layer.Pulse, Feel.Keys, volume: 124, pan: 52, reverb: 52);
        var clarinet = song.Instrument(71, Patches.Whistle, Layer.Melody, Feel.Wind, volume: 106, pan: 76, reverb: 70);
        var strings = song.Instrument(49, Patches.Accordion, Layer.Pad, Feel.Pad, volume: 88, reverb: 80);

        song.Section("Am | F | Am | F", s => s.Play(piano, $"mp {Am} | {F} | {Am} | {F}"));

        song.Section(AChords, s =>
        {
            s.Play(piano, "mp " + AFigure);
            s.Play(clarinet, "p " + ATune);
        });

        song.Section(AChords, s =>
        {
            s.Play(piano, "mp " + AFigure);
            s.Play(clarinet, "mp " + ATune);
            s.Pad(strings, low: 52, velocity: 40);
        });

        // Something like hope.
        song.Section(BChords, s =>
        {
            s.Play(piano, "mf " + BFigure);
            s.Play(clarinet, "mf " + BTune);
            s.Pad(strings, low: 55, velocity: 52);
        });

        // And back to the platform.
        song.Section(AChords, s =>
        {
            s.Play(piano, "p " + AFigure);
            s.Play(clarinet, "p " + ATune);
            s.Pad(strings, low: 52, velocity: 34);
        });

        return song.Build();
    }
}
