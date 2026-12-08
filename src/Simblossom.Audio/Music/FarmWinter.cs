namespace Simblossom.Audio.Music;

/// <summary>
/// "Quiet Snow", the farm in winter: C major, slow and thin, for harp, celesta, flute, soft strings and piano.
/// It opens on the farm's four-note figure, high up on the celesta.
/// </summary>
internal static class FarmWinter
{
    private const string AChords = "C | Am | F | G | C | Em | F G | C";
    private const string ATune = "E5:2 G5:2 C6:3 B5:1 | A5:4 E5:4 | F5:2 A5:2 C6:2 A5:2 | B5:6 r:2 | E5:2 G5:2 C6:3 D6:1 | B5:4 G5:4 | A5:2 F5:2 G5:2 D5:2 | E5:2 C5:6";

    private const string BChords = "Am | Em | F | C | Dm | Am | F | G7sus4 G";
    private const string BTune = "C5:4 E5:4 | B4:4 G4:4 | A4:2 C5:2 F5:4 | E5:6 r:2 | F5:4 A5:4 | G5:2 E5:2 C5:4 | A5:4 F5:4 | G5:4 D5:4";

    public static MusicScore Write()
    {
        var song = new Song("farm-winter", "Quiet Snow", MusicPlace.Farm, bpm: 72, beatsPerBar: 4, unitsPerBeat: 2, rootMidi: 60, seed: 41);

        var celesta = song.Instrument(8, Patches.Harp, Layer.Motif, Feel.Keys, volume: 84, pan: 84, reverb: 88);
        var flute = song.Instrument(73, Patches.Whistle, Layer.Melody, Feel.Wind, volume: 84, pan: 56, reverb: 80);
        var harp = song.Instrument(46, Patches.Harp, Layer.Pulse, Feel.Keys, volume: 100, pan: 40, reverb: 74);
        var piano = song.Instrument(0, Patches.FeltPiano, Layer.Counter, Feel.Keys, volume: 90, pan: 62, reverb: 62);
        var strings = song.Instrument(49, Patches.Accordion, Layer.Pad, Feel.Pad, volume: 70, reverb: 90);

        song.Section("C | F | C | G", s => s.Arpeggio(harp, low: 55, velocity: 56));

        song.Section(AChords, s =>
        {
            s.Play(celesta, "mp " + ATune);
            s.Arpeggio(harp, low: 52, velocity: 52);
        });

        song.Section(AChords, s =>
        {
            s.Play(flute, "mp " + ATune);
            s.Arpeggio(piano, low: 52, velocity: 48);
            s.Pad(strings, low: 55, velocity: 38);
        });

        // The long middle of winter.
        song.Section(BChords, s =>
        {
            s.Play(flute, "mf " + BTune);
            s.Arpeggio(harp, low: 52, velocity: 48);
            s.Pad(strings, low: 52, velocity: 44);
            s.Play(celesta, "p r:8 | r:6 E6:2 | r:8 | r:4 G5:2 C6:2 | r:8 | r:6 C6:2 | r:8 | r:4 B5:2 D6:2");
        });

        // By the stove: the piano sings it, an octave lower.
        song.Section(AChords, s =>
        {
            s.Play(piano, "mf " + ATune, transpose: -12);
            s.Arpeggio(harp, low: 52, velocity: 44);
            s.Pad(strings, low: 55, velocity: 36);
        });

        song.Section(AChords, s =>
        {
            s.Play(flute, "mf " + ATune);
            s.Play(celesta, "p " + ATune);
            s.Arpeggio(piano, low: 52, velocity: 46);
            s.Pad(strings, low: 55, velocity: 40);
        });

        return song.Build();
    }
}
