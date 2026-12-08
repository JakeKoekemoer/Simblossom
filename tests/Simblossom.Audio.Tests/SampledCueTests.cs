using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>The little sounds that are notes are played on real instruments; the ones that are noise stay as they were.</summary>
public class SampledCueTests
{
    private static readonly Sound[] Tonal =
    [
        Sound.Tap, Sound.PanelOpen, Sound.PanelClose, Sound.HarvestPick, Sound.Coins, Sound.Error, Sound.Toast, Sound.FishBite,
        Sound.FishSlip, Sound.CatchCommon, Sound.CatchRare, Sound.CatchLegendary, Sound.Cooking, Sound.SendDish, Sound.StarEarned,
    ];

    public static TheoryData<Sound> TonalSounds => new(Tonal);

    public static TheoryData<Sound> OtherSounds => new(Enum.GetValues<Sound>().Except(Tonal));

    private static (float Peak, AudioEngine Engine) Hear(SfxCue cue, bool font, float volume = 1f, float semitones = 0f, float sfxGain = 1f)
    {
        var engine = new AudioEngine();
        if (font) engine.UseSoundFont(Bank.Font);
        engine.SetBusGain(Bus.Sfx, sfxGain, 0f);
        engine.PlayCue(cue, volume, semitones);
        var audio = OfflineRenderer.Render(engine, 1.5f);
        return (audio.Max(MathF.Abs), engine);
    }

    [Theory]
    [MemberData(nameof(TonalSounds))]
    public void ATonalSound_HasInstrumentsFromTheSoundFont(Sound sound)
    {
        var sampled = Sfx.For(sound).Sampled;

        Assert.NotNull(sampled);
        var notes = sampled.Where(n => n.Program >= 0).ToArray();
        Assert.NotEmpty(notes);
        Assert.All(notes, n => Assert.Contains(Bank.Font.Presets, p => p.BankNumber == 0 && p.PatchNumber == n.Program));
    }

    [Theory]
    [MemberData(nameof(OtherSounds))]
    public void ANoiseOrCreatureSound_IsLeftAlone(Sound sound) => Assert.Null(Sfx.For(sound).Sampled);

    [Theory]
    [MemberData(nameof(TonalSounds))]
    public void OnSamples_ItIsAboutAsLoudAsItWasBefore(Sound sound)
    {
        var before = Hear(Sfx.For(sound), font: false).Peak;
        var (after, engine) = Hear(Sfx.For(sound), font: true);

        Assert.True(engine.SampledCueNotes > 0);
        double change = 20 * Math.Log10(after / before);
        Assert.True(change is > -8 and < 8, $"{change:0.0} dB");
    }

    [Fact]
    public void WithoutTheSoundFont_TheSynthesiserPlaysIt()
    {
        var (peak, engine) = Hear(Sfx.For(Sound.Coins), font: false);

        Assert.True(peak > 0.01f);
        Assert.Equal(0, engine.SampledCueNotes);
    }

    [Fact]
    public void ItFollowsTheKey()
    {
        var (_, engine) = Hear(Sfx.For(Sound.Coins), font: true, semitones: 2);

        Assert.Equal(Sfx.For(Sound.Coins).Sampled!.Last(n => n.Program >= 0).Midi + 2, engine.LastSampledCueKey);
    }

    [Fact]
    public void ItFollowsTheEffectsVolume()
    {
        Assert.True(Hear(Sfx.For(Sound.Coins), font: true, sfxGain: 0f).Peak < 0.001f);
    }

    [Fact]
    public void TheChimes_AreOnSamplesToo()
    {
        Assert.Contains(ChimeScale.Tap(MusicProfiles.Farm, 0).Sampled!, n => n.Program >= 0);
        Assert.Contains(ChimeScale.Echo(MusicProfiles.Farm, [0, 1]).Sampled!, n => n.Program >= 0);

        var (peak, engine) = Hear(ChimeScale.Tap(MusicProfiles.Farm, 2), font: true);

        Assert.True(peak > 0.02f);
        Assert.True(engine.SampledCueNotes > 0);
    }

    [Fact]
    public void ThePlayersNumbers_ChangeTheSampledVersionToo()
    {
        var tuned = new AudioTuning(new Dictionary<string, double>
        {
            ["audio:cue.Coins.pitch"] = 3,
            ["audio:cue.Coins.length"] = 200,
        }).Cue(Sound.Coins);
        var written = Sfx.For(Sound.Coins);

        Assert.Equal(written.Sampled![0].Midi + 3, tuned.Sampled![0].Midi);
        Assert.Equal(written.Sampled![0].DurationMs * 2, tuned.Sampled![0].DurationMs);
        Assert.Equal(written.Sampled![0].Program, tuned.Sampled![0].Program);
    }
}
