using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>SB-30: the bench's cues render audibly offline with the length their notes say; the birdsong swells while sitting and settles after.</summary>
public class BenchCueTests
{
    private static readonly Sound[] BenchSounds = [Sound.SitDown, Sound.StandUp, Sound.RobinChirp, Sound.CatPurr, Sound.HedgehogRustle];

    [Fact]
    public void EveryBenchCue_RendersAudible_Finite_AndShort()
    {
        foreach (var sound in BenchSounds)
        {
            var samples = OfflineRenderer.RenderCue(Sfx.For(sound));
            Assert.All(samples, s => Assert.True(float.IsFinite(s)));
            Assert.InRange(samples.Max(MathF.Abs), 0.01f, 0.95f);
        }
    }

    [Theory]
    [InlineData(Sound.SitDown, 150, 250)]
    [InlineData(Sound.StandUp, 150, 250)]
    [InlineData(Sound.RobinChirp, 180, 260)]
    [InlineData(Sound.CatPurr, 700, 800)]
    [InlineData(Sound.HedgehogRustle, 480, 560)]
    public void EveryCue_HasTheLengthItsNotesSay(Sound sound, double min, double max) =>
        Assert.InRange(Sfx.For(sound).TotalMs, min, max);

    [Fact]
    public void TheRobinIsTwoHighPlucks_TheCatPurrIsLowNoiseInTremolo()
    {
        var robin = Sfx.For(Sound.RobinChirp).Notes;
        Assert.Equal(2, robin.Length);
        Assert.All(robin, n => Assert.True(n.Midi >= 90f));

        var purr = Sfx.For(Sound.CatPurr).Notes;
        Assert.True(purr.Length >= 8);
        Assert.All(purr, n => Assert.True(n.NoiseFromHz is > 0 and < 500));
        Assert.Equal(75f, purr[1].DelayMs - purr[0].DelayMs); // about thirteen pulses a second
    }

    [Fact]
    public void TheButterflyMakesNoSound()
    {
        Assert.Null(VisitorSounds.For("butterfly", VisitorSounds.Moment.Arrived));
        Assert.Null(VisitorSounds.For("butterfly", VisitorSounds.Moment.Reacted));
        Assert.Null(VisitorSounds.For("butterfly", VisitorSounds.Moment.Left));
    }

    [Fact]
    public void EachVisitorHasItsSound_AtTheRightMoment()
    {
        Assert.Equal(Sound.RobinChirp, VisitorSounds.For("robin", VisitorSounds.Moment.Arrived));
        Assert.Equal(Sound.RobinChirp, VisitorSounds.For("robin", VisitorSounds.Moment.Left));
        Assert.Equal(Sound.CatPurr, VisitorSounds.For("cat", VisitorSounds.Moment.Reacted));
        Assert.Null(VisitorSounds.For("cat", VisitorSounds.Moment.Arrived));
        Assert.Equal(Sound.HedgehogRustle, VisitorSounds.For("hedgehog", VisitorSounds.Moment.Reacted));
    }

    [Fact]
    public void TheBirdsongSwellsByFortyPercentWhileSitting_AndSettlesAfter()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(Music: true, MusicVolume: 70));
        audio.Start();
        audio.SetPlace(MusicPlace.Farm);
        float resting = audio.AmbienceTarget;
        Assert.True(resting > 0);

        audio.SetSitting(true);
        Assert.Equal(resting * 1.4f, audio.AmbienceTarget, 4);
        audio.SetSitting(false);
        Assert.Equal(resting, audio.AmbienceTarget, 4);
    }

    [Fact]
    public void MusicOff_KeepsTheBirdsongSilent_EvenWhileSitting()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(Music: false));
        audio.Start();
        audio.SetSitting(true);
        Assert.Equal(0f, audio.AmbienceTarget);
    }

    [Fact]
    public void SoundEffectsOff_PlaysNoCue_ButNothingBreaks()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(SoundEffects: false));
        audio.Start();
        int before = audio.Engine.CuesPlayed;
        audio.Play(Sound.RobinChirp);
        audio.PlayChime(2);
        audio.PlayChimeEcho([0, 1, 2]);
        Assert.Equal(before, audio.Engine.CuesPlayed);
    }

    [Fact]
    public void WithSoundEffectsOn_AChimeAndItsEchoArePlayed()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());
        audio.Start();
        int before = audio.Engine.CuesPlayed;
        audio.PlayChime(2);
        audio.PlayChimeEcho([0, 1, 2]);
        Assert.Equal(before + 2, audio.Engine.CuesPlayed);
    }
}
