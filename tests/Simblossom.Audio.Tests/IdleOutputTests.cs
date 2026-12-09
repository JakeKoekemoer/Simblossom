using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>P30.9: with every sound off the output sits idle, and wakes with the right music when one is switched back on.</summary>
public class IdleOutputTests
{
    private sealed class Settings : IAudioSettings
    {
        public bool Music { get; set; } = true;
        public int MusicVolume { get; set; } = 70;
        public bool SoundEffects { get; set; } = true;
        public int SoundVolume { get; set; } = 80;
        public bool Voices { get; set; } = true;
        public int VoiceVolume { get; set; } = 80;
    }

    [Fact]
    public void AllSilent_IsTrueOnlyWhenNothingCanBeHeard()
    {
        var s = new Settings();
        using var audio = new GameAudio(new NullAudioOutput(), s);
        Assert.False(audio.AllSilent);

        s.Music = false; s.SoundEffects = false; s.Voices = false;
        Assert.True(audio.AllSilent);

        s.Music = true; s.MusicVolume = 0;          // on but at 0 is silent too
        Assert.True(audio.AllSilent);

        s.SoundVolume = 0; s.SoundEffects = true;
        Assert.True(audio.AllSilent);

        s.SoundVolume = 10;
        Assert.False(audio.AllSilent);
    }

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void AnyOneSoundOn_KeepsTheOutputGoing(bool music, bool effects, bool voices)
    {
        var s = new Settings { Music = music, SoundEffects = effects, Voices = voices };
        var output = new NullAudioOutput();
        using var audio = new GameAudio(output, s);
        audio.Start();
        Assert.False(output.Idle);
    }

    [Fact]
    public void EverythingOff_IdlesTheOutput_AndSwitchingOnWakesIt()
    {
        var s = new Settings { Music = false, SoundEffects = false, Voices = false };
        var output = new NullAudioOutput();
        using var audio = new GameAudio(output, s);
        audio.Start();
        Assert.True(output.Idle);

        s.Music = true;
        audio.ApplySettings();
        Assert.False(output.Idle);
    }

    [Fact]
    public void ThePlaceChosenWhileIdle_IsTheMusicThatPlaysOnWaking()
    {
        var s = new Settings { Music = false, SoundEffects = false, Voices = false };
        using var audio = new GameAudio(new NullAudioOutput(), s);
        audio.Start();
        audio.SetPlace(MusicPlace.Farm);
        audio.SetPlace(MusicPlace.Market);   // the latest place wins

        s.Music = true;
        audio.ApplySettings();

        Assert.Equal(MusicPlace.Market, audio.Place);
        var heard = OfflineRenderer.Render(audio.Engine, 3.0);
        Assert.Contains(heard, v => v != 0f);
    }
}
