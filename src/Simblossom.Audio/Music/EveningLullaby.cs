namespace Simblossom.Audio.Music;

/// <summary>"Lullaby for the Field", the end of the day: F major in a slow three, for piano, cello, harp and soft strings.</summary>
internal static class EveningLullaby
{
    private const string AChords = "F | Dm | Bb | C | F | Am | Bb C | F";
    private const string ATune = "A4:2 C5:2 F5:2 | E5:4 D5:2 | D5:2 F5:2 Bb5:2 | G5:4 r:2 | A5:2 G5:2 F5:2 | E5:4 C5:2 | D5:2 F5:1 E5:3 | F5:4 r:2";

    private const string BChords = "Dm | Am | Bb | F | Gm | Dm | Bb | C7sus4 C";
    private const string BTune = "D4:2 F4:2 A4:2 | C5:4 A4:2 | Bb4:2 A4:2 F4:2 | A4:6 | G4:2 Bb4:2 D5:2 | F5:4 D5:2 | D5:2 C5:2 Bb4:2 | G4:3 E4:3";

    public static MusicScore Write()
    {
        var song = new Song("evening", "Lullaby for the Field", MusicPlace.Evening, bpm: 58, beatsPerBar: 3, unitsPerBeat: 2, rootMidi: 65, seed: 71);

        var piano = song.Instrument(0, Patches.FeltPiano, Layer.Melody, Feel.Keys, volume: 124, pan: 60, reverb: 66);
        var cello = song.Instrument(42, Patches.Fiddle, Layer.Counter, Feel.Bowed, volume: 112, pan: 46, reverb: 72);
        var harp = song.Instrument(46, Patches.Harp, Layer.Pulse, Feel.Keys, volume: 116, pan: 82, reverb: 76);
        var strings = song.Instrument(49, Patches.Accordion, Layer.Pad, Feel.Pad, volume: 82, reverb: 84);

        song.Section("F | Bb | F | C", s => s.Arpeggio(harp, low: 53, velocity: 52));

        // The piano, with its own left hand.
        song.Section(AChords, s =>
        {
            s.Play(piano, "mp " + ATune);
            s.Arpeggio(piano, low: 50, velocity: 40);
        });

        song.Section(AChords, s =>
        {
            s.Play(cello, "mp " + ATune, transpose: -12);
            s.Arpeggio(harp, low: 53, velocity: 46);
            s.Pad(strings, low: 55, velocity: 34);
        });

        song.Section(BChords, s =>
        {
            s.Play(cello, "mf " + BTune);
            s.Arpeggio(piano, low: 50, velocity: 40);
            s.Pad(strings, low: 55, velocity: 40);
        });

        song.Section(AChords, s =>
        {
            s.Play(piano, "mp " + ATune);
            s.Play(cello, "p F3:6 | A3:6 | Bb3:6 | G3:6 | A3:6 | C4:6 | Bb3:3 G3:3 | A3:6");
            s.Arpeggio(harp, low: 53, velocity: 42);
            s.Pad(strings, low: 55, velocity: 36);
        });

        // Settling.
        song.Section("Bb | F/A | Gm C7 | F", s =>
        {
            s.Play(piano, "p D5:4 F5:2 | C5:4 A4:2 | Bb4:3 G4:3 | A4:6");
            s.Arpeggio(harp, low: 53, velocity: 40);
            s.Pad(strings, low: 55, velocity: 30);
        });

        return song.Build();
    }
}
