using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>The music on real instruments from the SoundFont, with the built-in synthesiser as the fallback.</summary>
public class SampledBandTests
{
    private const int Rate = 44100;
    private const byte Flute = 73;

    // 60 BPM: one beat (96 ticks) lasts one second. Four bars of four: sixteen seconds.
    private static MusicScore Score(params NoteEvent[] notes) => new()
    {
        Id = "sampled",
        Title = "Sampled",
        TempoBpm = 60,
        Bars = 4,
        Events = notes,
        Patches = [Patches.Whistle],
        Channels = [new GmChannel(Channel: 0, Program: Flute, Reverb: 0)],
    };

    private static NoteEvent Note(int start, int duration, byte midi = 72) => new(start, duration, midi, 100, Layer.Melody, 0, 0, StateMask.All);

    private static ScoreRequest Play(MusicScore? score) =>
        new(score, 0, StateMask.All, Enumerable.Repeat(1f, MusicScore.LayerCount).ToArray(), 0f, 0f);

    private static float[] Render(MusicScore score, double seconds, bool sampled = true)
    {
        var engine = new AudioEngine(Rate);
        if (sampled) engine.UseSoundFont(Bank.Font);
        engine.LoadScore(Play(score));
        return OfflineRenderer.Render(engine, seconds);
    }

    private static double Loudness(float[] stereo, double from, double to)
    {
        int a = (int)(from * Rate) * 2, b = Math.Min(stereo.Length, (int)(to * Rate) * 2);
        double sum = 0;
        for (int i = a; i < b; i++) sum += stereo[i] * (double)stereo[i];
        return Math.Sqrt(sum / (b - a));
    }

    [Fact]
    public void WithoutASoundFont_ThePieceStillPlays_OnTheSynthesiser()
    {
        var audio = Render(Score(Note(0, 192)), 1.0, sampled: false);

        Assert.True(Loudness(audio, 0.1, 1.0) > 0.005);
    }

    [Fact]
    public void WithASoundFont_ItIsPlayedOnTheSampledInstrument()
    {
        var engine = new AudioEngine(Rate);
        engine.UseSoundFont(Bank.Font);
        engine.LoadScore(Play(Score(Note(0, 192))));
        var sampled = OfflineRenderer.Render(engine, 1.0);

        Assert.True(engine.PlayingSampled);
        Assert.True(Loudness(sampled, 0.1, 1.0) > 0.01);
        Assert.NotEqual(Render(Score(Note(0, 192)), 1.0, sampled: false), sampled);
    }

    [Fact]
    public void APieceWithNoInstrumentsNamed_StaysOnTheSynthesiser()
    {
        var plain = new MusicScore { Id = "plain", Title = "Plain", Events = [Note(0, 96)], Patches = [Patches.Whistle] };
        var engine = new AudioEngine(Rate);
        engine.UseSoundFont(Bank.Font);
        engine.LoadScore(Play(plain));

        OfflineRenderer.Render(engine, 0.2);

        Assert.False(engine.PlayingSampled);
    }

    [Fact]
    public void ASoundFontThatArrivesLater_TakesOverTheSamePiece()
    {
        var engine = new AudioEngine(Rate);
        engine.LoadScore(Play(Score(Note(0, 96), Note(192, 192))));
        OfflineRenderer.Render(engine, 1.0);
        Assert.False(engine.PlayingSampled);

        engine.UseSoundFont(Bank.Font);
        var after = OfflineRenderer.Render(engine, 2.0);

        Assert.True(engine.PlayingSampled);
        Assert.True(Loudness(after, 1.2, 2.0) > 0.01, "the next note should sound on the sampled instrument");
    }

    [Fact]
    public void ANote_StopsWhenItsTimeIsUp()
    {
        var audio = Render(Score(Note(0, 96)), 4.0);

        Assert.True(Loudness(audio, 0.2, 0.9) > 0.01);
        Assert.True(Loudness(audio, 3.0, 4.0) < Loudness(audio, 0.2, 0.9) / 20);
    }

    [Fact]
    public void TheSameNoteAgain_IsNotCutShortByTheFirstOnesEnding()
    {
        var audio = Render(Score(Note(0, 96), Note(48, 288)), 3.0);

        Assert.True(Loudness(audio, 2.0, 3.0) > 0.01);
    }

    [Fact]
    public void WhenThePieceStops_SoDoTheInstruments()
    {
        var engine = new AudioEngine(Rate);
        engine.UseSoundFont(Bank.Font);
        engine.LoadScore(Play(Score(Note(0, 1500))));
        OfflineRenderer.Render(engine, 1.0);

        engine.LoadScore(Play(null));
        var after = OfflineRenderer.Render(engine, 3.0);

        Assert.True(Loudness(after, 2.0, 3.0) < 0.001);
    }

    [Fact]
    public void TheSamePiece_RendersTheSameEveryTime_AndNeverClips()
    {
        var score = Score(Note(0, 96, 60), Note(0, 96, 64), Note(0, 96, 67), Note(96, 96, 72));

        var first = Render(score, 2.5);

        Assert.Equal(first, Render(score, 2.5));
        Assert.All(first, s => Assert.True(float.IsFinite(s) && MathF.Abs(s) <= 1f));
    }

    /// <summary>A phone's asset stream can only be read from the front: no seeking, no length.</summary>
    private sealed class ForwardOnly(Stream inner) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, Math.Min(count, 4096));
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
        protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); }
    }

    [Fact]
    public void TheSoundFont_LoadsFromAStreamThatCanOnlyBeReadForwards()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());

        Assert.True(audio.UseSoundFont(new ForwardOnly(File.OpenRead(Bank.Path))));
    }

    [Fact]
    public void ABadSoundFont_OnlyMeansTheSynthesiserCarriesOn()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());

        Assert.False(audio.UseSoundFont(new MemoryStream([1, 2, 3, 4])));
        Assert.False(audio.HasSoundFont);
        Assert.True(audio.UseSoundFont(File.OpenRead(Bank.Path)));
        Assert.True(audio.HasSoundFont);
    }
}
