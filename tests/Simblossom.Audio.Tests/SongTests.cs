using Simblossom.Audio;
using Simblossom.Audio.Music;

namespace Simblossom.Audio.Tests;

/// <summary>Writing a piece section by section, and the small imperfections that make it sound played.</summary>
public class SongTests
{
    private static Song NewSong(int seed = 3) => new("test", "Test", MusicPlace.Farm, bpm: 90, beatsPerBar: 4, unitsPerBeat: 2, rootMidi: 67, seed: seed);

    private static MusicScore Little(int seed = 3)
    {
        var song = NewSong(seed);
        var flute = song.Instrument(73, Patches.Whistle, Layer.Melody, Feel.Wind);
        var guitar = song.Instrument(24, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked);
        var piano = song.Instrument(0, Patches.FeltPiano, Layer.Motif, Feel.Keys);
        var strings = song.Instrument(48, Patches.Fiddle, Layer.Pad, Feel.Pad);
        var drums = song.DrumKit(Patches.Shaker);
        song.Section("G | Em | C D | G", s =>
        {
            s.Play(flute, "D5:4 B4:4 | G4:8 | E5:2 D5:2 C5:2 A4:2 | G4:8");
            s.Pick(guitar);
            s.Bass(bass);
            s.Pad(strings);
            s.Beat(drums, 82, "x . x . X . x .");
        });
        song.Section("C | D", s => s.Arpeggio(piano));
        return song.Build();
    }

    [Fact]
    public void TheSectionsFollowOneAnother()
    {
        var score = Little();

        Assert.Equal(6, score.Bars);
        Assert.Equal(90, score.TempoBpm);
        Assert.Contains(score.Events, e => e.Start >= 4 * 384);
    }

    [Fact]
    public void EveryNote_IsInsideTheLoop_InOrder_AndLasts()
    {
        var score = Little();

        Assert.All(score.Events, e => Assert.True(e.Start >= 0 && e.Duration >= 1 && e.Start + e.Duration <= score.LoopTicks, e.ToString()));
        Assert.Equal(score.Events.Select(e => e.Start).Order(), score.Events.Select(e => e.Start));
        Assert.Equal(score.Controls.Select(c => c.Start).Order(), score.Controls.Select(c => c.Start));
        Assert.All(score.Events, e => Assert.InRange(e.Velocity, 1, 127));
    }

    [Fact]
    public void EachInstrument_HasItsOwnChannel_AndTheDrumsHaveTheDrumChannel()
    {
        var score = Little();

        Assert.Equal(score.Patches.Length, score.Channels.Length);
        Assert.Equal(score.Channels.Length, score.Channels.Select(c => c.Channel).Distinct().Count());
        Assert.Equal(9, score.Channels[^1].Channel);
        Assert.DoesNotContain(score.Channels.Take(score.Channels.Length - 1), c => c.Channel == 9);
    }

    [Fact]
    public void TheSameSeed_PlaysItTheSameWay_AndAnotherSeedALittleDifferently()
    {
        Assert.Equal(Little().Events, Little().Events);
        Assert.NotEqual(Little(3).Events, Little(4).Events);
    }

    [Fact]
    public void Notes_AreOnlyEverSlightlyOffTheBeat()
    {
        var song = NewSong();
        var flute = song.Instrument(73, Patches.Whistle, Layer.Melody, Feel.Wind);
        song.Section("G | G", s => s.Play(flute, "G4:2 A4:2 B4:2 C5:2 | D5:2 C5:2 B4:2 A4:2"));

        var score = song.Build();

        for (int i = 0; i < 8; i++) Assert.InRange(score.Events[i].Start, Math.Max(0, i * 96 - Feel.Wind.Jitter), i * 96 + Feel.Wind.Jitter);
    }

    [Fact]
    public void AMelodyThatDoesNotFillTheSection_IsAMistake()
    {
        var song = NewSong();
        var flute = song.Instrument(73, Patches.Whistle, Layer.Melody, Feel.Wind);

        Assert.Throws<FormatException>(() => song.Section("G | C", s => s.Play(flute, "G4:8")));
    }

    [Fact]
    public void ThePianoUsesItsPedal_AndStringsSwell()
    {
        var score = Little();
        var piano = score.Channels[Array.FindIndex(score.Channels, c => c.Program == 0)].Channel;
        var strings = score.Channels[Array.FindIndex(score.Channels, c => c.Program == 48)].Channel;

        Assert.Contains(score.Controls, c => c.Channel == piano && c.Controller == 64 && c.Value > 63);
        Assert.Equal(0, score.Controls.Last(c => c.Channel == piano && c.Controller == 64).Value);
        Assert.Contains(score.Controls, c => c.Channel == strings && c.Controller == 11);
    }

    [Fact]
    public void AWaltzAndAJig_PutTheBassOnTheStrongBeats()
    {
        var waltz = new Song("w", "W", MusicPlace.Village, bpm: 110, beatsPerBar: 3, unitsPerBeat: 2, rootMidi: 62, seed: 1);
        var g1 = waltz.Instrument(24, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked);
        waltz.Section("D | A7", s => s.Waltz(g1));
        var jig = new Song("j", "J", MusicPlace.Market, bpm: 110, beatsPerBar: 2, unitsPerBeat: 3, rootMidi: 69, seed: 1);
        var g2 = jig.Instrument(25, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked);
        jig.Section("A | E", s => s.Jig(g2));

        var w = waltz.Build();
        var j = jig.Build();

        Assert.Equal(576, w.LoopTicks);
        Assert.Equal(384, j.LoopTicks);
        Assert.True(w.Events[0].Midi < 55, "the first thing in a waltz bar is a low bass note");
        Assert.True(j.Events[0].Midi < 55);
    }

    [Fact]
    public void ABanjoRoll_FillsEveryUnit_WithChordNotesInReachOfTheBanjo()
    {
        var song = NewSong();
        var banjo = song.Instrument(105, Patches.NylonGuitar, Layer.Pulse, Feel.Plucked);
        song.Section("D | A7", s => s.Roll(banjo));

        var score = song.Build();

        Assert.Equal(16, score.Events.Length);
        Assert.All(score.Events, e => Assert.InRange(e.Midi, 55, 72));
        Assert.All(score.Events.Take(8), e => Assert.Contains(e.Midi % 12, new[] { 2, 6, 9 }));
    }

    [Fact]
    public void AWaltzBass_PlaysOnceABar_RootThenFifth()
    {
        var song = new Song("w", "W", MusicPlace.Village, bpm: 110, beatsPerBar: 3, unitsPerBeat: 2, rootMidi: 62, seed: 1);
        var bass = song.Instrument(32, Patches.UprightBass, Layer.Bass, Feel.Plucked);
        song.Section("D | D", s => s.WaltzBass(bass));

        var score = song.Build();

        Assert.Equal([38, 45], score.Events.Select(e => (int)e.Midi).ToArray());
    }

    [Fact]
    public void ItPlays_WithAndWithoutTheSoundFont()
    {
        foreach (var sampled in new[] { false, true })
        {
            var engine = new AudioEngine();
            if (sampled) engine.UseSoundFont(Bank.Font);
            engine.LoadScore(new ScoreRequest(Little(), 0, StateMask.All, Enumerable.Repeat(1f, MusicScore.LayerCount).ToArray(), 0f, 0f));

            var audio = OfflineRenderer.Render(engine, 3);

            Assert.Contains(audio, s => MathF.Abs(s) > 0.05f);
            Assert.Equal(sampled, engine.PlayingSampled);
        }
    }
}
