using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>What every piece composed for the sampled instruments has to be.</summary>
public class PieceTests
{
    /// <summary>The pieces written for sampled instruments, by place and season.</summary>
    public static TheoryData<MusicPlace, MusicSeason> Composed => new()
    {
        { MusicPlace.Farm, MusicSeason.Spring },
    };

    /// <summary>What each General MIDI instrument used can comfortably play (MIDI note numbers).</summary>
    private static readonly Dictionary<int, (int Low, int High)> Range = new()
    {
        [0] = (24, 103),   // piano
        [8] = (60, 105),   // celesta
        [21] = (48, 93),   // accordion
        [24] = (40, 83),   // nylon guitar
        [25] = (40, 84),   // steel guitar
        [32] = (28, 60),   // acoustic bass
        [40] = (55, 100),  // violin
        [42] = (36, 81),   // cello
        [46] = (24, 103),  // harp
        [49] = (36, 96),   // slow strings
        [68] = (58, 91),   // oboe
        [71] = (50, 91),   // clarinet
        [73] = (60, 96),   // flute
        [74] = (67, 98),   // recorder
        [105] = (48, 86),  // banjo
        [110] = (55, 96),  // fiddle
    };

    private static MusicScore Write(MusicPlace place, MusicSeason season, Dictionary<string, double>? tuning = null) =>
        Soundtrack.For(new AudioTuning(tuning ?? []).Music(place), season);

    [Theory]
    [MemberData(nameof(Composed))]
    public void ALoop_IsLongEnoughNotToWear(MusicPlace place, MusicSeason season)
    {
        Assert.InRange(Write(place, season).LoopSeconds, 100, 200);
    }

    [Theory]
    [MemberData(nameof(Composed))]
    public void EveryInstrument_IsInTheSoundFont_AndPlaysSomething(MusicPlace place, MusicSeason season)
    {
        var score = Write(place, season);

        Assert.NotEmpty(score.Channels);
        for (int i = 0; i < score.Channels.Length; i++)
        {
            var c = score.Channels[i];
            int bank = c.Channel == 9 ? 128 : c.Bank;
            Assert.True(Bank.Font.Presets.Any(p => p.BankNumber == bank && p.PatchNumber == c.Program), $"no preset {bank}:{c.Program}");
            Assert.True(score.Events.Any(e => e.Patch == i), $"program {c.Program} never plays");
        }
    }

    [Theory]
    [MemberData(nameof(Composed))]
    public void EveryNote_IsOneTheInstrumentCanPlay(MusicPlace place, MusicSeason season)
    {
        var score = Write(place, season);

        foreach (var e in score.Events)
        {
            var c = score.Channels[e.Patch];
            if (c.Channel == 9)
            {
                Assert.InRange(e.Midi, 35, 82); // the General MIDI drum map
                continue;
            }
            var (low, high) = Range[c.Program];
            Assert.True(e.Midi >= low && e.Midi <= high, $"program {c.Program} asked for note {e.Midi} at bar {e.Start / score.TicksPerBar + 1}");
        }
    }

    [Theory]
    [MemberData(nameof(Composed))]
    public void ItSoundsOnTheSampledInstruments_AtASensibleLevel(MusicPlace place, MusicSeason season)
    {
        var engine = new AudioEngine();
        engine.UseSoundFont(Bank.Font);
        engine.LoadScore(new ScoreRequest(Write(place, season), 0, StateMask.All, Enumerable.Repeat(1f, MusicScore.LayerCount).ToArray(), 0f, 0f));

        var audio = OfflineRenderer.Render(engine, 40);

        double rms = 20 * Math.Log10(Math.Sqrt(audio.Sum(s => s * (double)s) / audio.Length));
        float peak = audio.Max(MathF.Abs);
        Assert.InRange(rms, -30, -14);
        Assert.True(peak < 0.99f, $"peak {peak}");
        Assert.True(engine.PlayingSampled);
    }

    [Theory]
    [MemberData(nameof(Composed))]
    public void ThePlayersTuning_ChangesSpeedAndKey_ButNotTheDrums(MusicPlace place, MusicSeason season)
    {
        var written = Write(place, season);
        var profile = MusicProfiles.For(place);
        var tuned = Write(place, season, new Dictionary<string, double>
        {
            [$"audio:music.{place}.tempo"] = profile.TempoBpm * 2,
            [$"audio:music.{place}.key"] = 2,
        });

        Assert.Equal(written.TempoBpm * 2, tuned.TempoBpm);
        Assert.Equal(written.RootMidi + 2, tuned.RootMidi);
        for (int i = 0; i < written.Events.Length; i++)
        {
            bool drum = written.Channels[written.Events[i].Patch].Channel == 9;
            Assert.Equal(written.Events[i].Midi + (drum ? 0 : 2), tuned.Events[i].Midi);
        }
    }

    [Fact]
    public void EveryPiece_IsGivenItsKey_SoTheLittleSoundsFollowIt()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());

        audio.SetPlace(MusicPlace.Farm);

        Assert.Equal(Write(MusicPlace.Farm, MusicSeason.Spring).RootMidi, audio.KeyRoot);
    }
}
