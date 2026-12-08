using Simblossom.Audio;
using Simblossom.Audio.Music;

namespace Simblossom.Audio.Tests;

/// <summary>The written form the tunes are composed in.</summary>
public class NotationTests
{
    // Eighth-note units in four-four: 48 ticks each, eight to a bar.
    private static IReadOnlyList<Written> Read(string text) => Notation.Read(text, unitTicks: 48, barTicks: 384).Notes;

    [Theory]
    [InlineData("C4", 60)]
    [InlineData("F#5", 78)]
    [InlineData("Bb3", 58)]
    [InlineData("G2", 43)]
    public void Pitches_AreNamedWithTheirOctave(string name, int midi)
    {
        Assert.Equal(midi, Read($"{name}:8")[0].Midi);
    }

    [Fact]
    public void Lengths_AreCountedInUnits_OneIfNotSaid()
    {
        var notes = Read("G4:4 A4 B4:1 r:0.5 C5:1.5");

        Assert.Equal([(0, 192), (192, 48), (240, 48), (312, 72)], notes.Select(n => (n.Start, n.Ticks)).ToArray());
    }

    [Fact]
    public void ATie_HoldsTheNoteOn_EvenOverTheBarLine()
    {
        var notes = Read("r:4 G4:4 | _:2 A4:6");

        Assert.Equal((192, 288), (notes[0].Start, notes[0].Ticks));
        Assert.Equal((480, 288), (notes[1].Start, notes[1].Ticks));
    }

    [Fact]
    public void SquareBrackets_SoundNotesTogether()
    {
        var notes = Read("[C4 E4 G4]:8");

        Assert.Equal([60, 64, 67], notes.Select(n => n.Midi).ToArray());
        Assert.All(notes, n => Assert.Equal((0, 384), (n.Start, n.Ticks)));
    }

    [Fact]
    public void DynamicMarks_SetHowHard_UntilTheNextOne()
    {
        var notes = Read("p C4:2 D4:2 f E4:2 F4:2");

        Assert.Equal(notes[0].Velocity, notes[1].Velocity);
        Assert.True(notes[2].Velocity > notes[1].Velocity + 20);
        Assert.Equal(notes[2].Velocity, notes[3].Velocity);
    }

    [Fact]
    public void AGraceNote_IsAQuickOneJustBeforeTheBeat()
    {
        var notes = Read("r:4 {A4}G4:4");

        Assert.Equal(69, notes[0].Midi);
        Assert.True(notes[0].Start < 192 && notes[0].Start >= 192 - 16);
        Assert.Equal((192, 67), (notes[1].Start, notes[1].Midi));
    }

    [Fact]
    public void AccentsAndShortNotes_AreMarked()
    {
        var notes = Read("C4:2! D4:2' E4:4");

        Assert.True(notes[0].Velocity > notes[2].Velocity);
        Assert.True(notes[1].Ticks < 96);
    }

    [Theory]
    [InlineData("C4:8 | D4:7 | E4:8", "bar 2")]
    [InlineData("C4:9", "bar 1")]
    [InlineData("C4:8 | H4:8", "bar 2")]
    public void AMistake_IsReportedWithItsBar(string text, string where)
    {
        var error = Assert.Throws<FormatException>(() => Read(text));

        Assert.Contains(where, error.Message);
    }

    [Theory]
    [InlineData("C", new[] { 0, 4, 7 }, 0)]
    [InlineData("Am", new[] { 9, 0, 4 }, 9)]
    [InlineData("G7", new[] { 7, 11, 2, 5 }, 7)]
    [InlineData("Fmaj7", new[] { 5, 9, 0, 4 }, 5)]
    [InlineData("Dsus4", new[] { 2, 7, 9 }, 2)]
    [InlineData("Cadd9", new[] { 0, 4, 7, 2 }, 0)]
    [InlineData("D/F#", new[] { 2, 6, 9 }, 6)]
    [InlineData("Bbm7", new[] { 10, 1, 5, 8 }, 10)]
    public void ChordSymbols_GiveTheirNotesAndBass(string symbol, int[] classes, int bass)
    {
        var chord = Chord.Parse(symbol);

        Assert.Equal(classes.Order(), chord.Classes.Order());
        Assert.Equal(bass, chord.Bass);
    }

    [Fact]
    public void AChord_CanBeLaidOutUpwardsFromANote()
    {
        Assert.Equal([55, 60, 64, 67], Chord.Parse("C").Tones(from: 55, count: 4));
        Assert.Equal(42, Chord.Parse("D/F#").BassFrom(40));
    }
}
