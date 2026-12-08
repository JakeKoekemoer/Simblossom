namespace Simblossom.Audio.Music;

/// <summary>
/// "A Different Kind of Success", the finale: the farm's spring tune again, taken slower and built up from the piano alone
/// to oboe, flute, harp and strings.
/// </summary>
internal static class Finale
{
    private const string BChords = "Em | C | G | D | C | G/B | Am7 | D7sus4 D";
    private const string Soaring = "B5:4 G5:2 A5:2 | C6:4 E5:4 | D6:4 B5:2 G5:2 | A5:6 r:2 | E5:2 G5:2 C6:4 | B5:4 D5:4 | C5:2 E5:2 A5:4 | G5:4 F#5:4";
    private const string Under = "G4:4 B4:4 | G4:8 | B4:4 D5:4 | A4:8 | G4:8 | G4:4 B4:4 | A4:8 | A4:4 F#4:4";
    private const string LowA = "G2:8 | E2:8 | C3:8 | D3:8 | G2:8 | C3:8 | A2:4 D3:4 | G2:8";
    private const string LowB = "E2:8 | C3:8 | G2:8 | D3:8 | C3:8 | B2:8 | A2:8 | D3:8";

    public static MusicScore Write()
    {
        var song = new Song("finale", "A Different Kind of Success", MusicPlace.Finale, bpm: 84, beatsPerBar: 4, unitsPerBeat: 2, rootMidi: 67, seed: 97);

        var piano = song.Instrument(0, Patches.FeltPiano, Layer.Motif, Feel.Keys, volume: 120, pan: 54, reverb: 60);
        var oboe = song.Instrument(68, Patches.Whistle, Layer.Counter, Feel.Wind, volume: 76, pan: 74, reverb: 68);
        var flute = song.Instrument(73, Patches.Whistle, Layer.Melody, Feel.Wind, volume: 86, pan: 56, reverb: 70);
        var harp = song.Instrument(46, Patches.Harp, Layer.Pulse, Feel.Keys, volume: 90, pan: 86, reverb: 72);
        var strings = song.Instrument(49, Patches.Accordion, Layer.Pad, Feel.Pad, volume: 76, reverb: 84);
        var cello = song.Instrument(42, Patches.UprightBass, Layer.Bass, Feel.Bowed, volume: 88, pan: 44, reverb: 62);

        song.Section("G | Cadd9 | G | D7sus4 D", s => s.Arpeggio(piano, low: 55, velocity: 62));

        // The tune alone at the piano, as if remembered.
        song.Section(FarmSpring.AChords, s =>
        {
            s.Play(piano, "mf " + FarmSpring.ATune);
            s.Arpeggio(piano, low: 50, velocity: 48);
            s.Pad(strings, low: 55, velocity: 32);
        });

        song.Section(FarmSpring.AChords, s =>
        {
            s.Play(oboe, "mp " + FarmSpring.ATune);
            s.Arpeggio(harp, low: 52, velocity: 48);
            s.Pad(strings, low: 55, velocity: 44);
            s.Play(cello, "p " + LowA);
        });

        song.Section(BChords, s =>
        {
            s.Play(flute, "mf " + Soaring);
            s.Play(oboe, "p " + Under);
            s.Arpeggio(piano, low: 52, velocity: 48);
            s.Pad(strings, low: 55, velocity: 52);
            s.Play(cello, "mp " + LowB);
        });

        song.Section(FarmSpring.AChords, s =>
        {
            s.Play(flute, "f " + FarmSpring.ATune);
            s.Play(oboe, FarmSpring.Counter);
            s.Arpeggio(harp, low: 52, velocity: 54);
            s.Pad(strings, low: 55, voices: 4, velocity: 56);
            s.Play(cello, "mf " + LowA);
        });

        // Everyone, at its fullest.
        song.Section(FarmSpring.AChords, s =>
        {
            s.Play(flute, "f " + FarmSpring.ATune);
            s.Play(oboe, "mf " + FarmSpring.ATune);
            s.Arpeggio(piano, low: 52, velocity: 56);
            s.Arpeggio(harp, low: 59, velocity: 46, bass: false);
            s.Pad(strings, low: 55, voices: 4, velocity: 62);
            s.Play(cello, "f " + LowA);
        });

        // And quietly home.
        song.Section("C | G/B | Am7 D | G", s =>
        {
            s.Play(oboe, "p E5:4 G5:4 | D5:8 | C5:4 A4:4 | B4:8");
            s.Arpeggio(harp, low: 52, velocity: 42);
            s.Pad(strings, low: 55, velocity: 34);
            s.Play(cello, "p C3:8 | B2:8 | A2:4 D3:4 | G2:8");
        });

        return song.Build();
    }
}
