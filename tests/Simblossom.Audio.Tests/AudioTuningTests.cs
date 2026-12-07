namespace Simblossom.Audio.Tests;

/// <summary>The music and sound numbers the player can change (Appendix B30).</summary>
public class AudioTuningTests
{
    [Fact]
    public void EverySoundAndTune_IsListed_WithLimitsThatHoldTheStandard()
    {
        var numbers = AudioTuning.Numbers();

        Assert.Equal(numbers.Count, numbers.Select(n => n.Key).Distinct().Count());
        foreach (var sound in Enum.GetValues<Sound>())
            Assert.Contains(numbers, n => n.Key == $"audio:cue.{sound}.volume");
        foreach (var profile in MusicProfiles.All)
            Assert.Contains(numbers, n => n.Key == $"audio:music.{profile.Place}.tempo" && n.Standard == profile.TempoBpm);
        Assert.All(numbers, n => Assert.True(n.Min <= n.Standard && n.Standard <= n.Max && n.Step > 0, n.Key));
    }

    [Fact]
    public void WithStandardValues_NothingChanges()
    {
        var tuning = new AudioTuning(new Dictionary<string, double>());

        Assert.Same(Sfx.For(Sound.Tap), tuning.Cue(Sound.Tap));
        Assert.Same(MusicProfiles.Farm, tuning.Music(MusicPlace.Farm));
        Assert.Equal(GameAudio.DialogueDuck, tuning.DialogueDuck);
    }

    [Fact]
    public void ASound_CanBeQuieter_Longer_AndHigher()
    {
        var values = new Dictionary<string, double>();
        values["audio:cue.Tap.volume"] = 50;
        values["audio:cue.Tap.length"] = 200;
        values["audio:cue.Tap.pitch"] = 3;

        SfxCue was = Sfx.For(Sound.Tap), now = new AudioTuning(values).Cue(Sound.Tap);

        Assert.Equal(was.Notes[0].Gain * 0.5f, now.Notes[0].Gain, 3);
        Assert.Equal(was.Notes[0].DurationMs * 2, now.Notes[0].DurationMs, 3);
        Assert.Equal(was.Notes[0].Midi + 3, now.Notes[0].Midi, 3);
    }

    [Fact]
    public void ATune_CanBeFaster_InAnotherKey_AndDrier()
    {
        var values = new Dictionary<string, double>();
        values["audio:music.Farm.tempo"] = 120;
        values["audio:music.Farm.key"] = -2;
        values["audio:music.Farm.reverb"] = 0;

        var now = new AudioTuning(values).Music(MusicPlace.Farm);

        Assert.Equal((120, MusicProfiles.Farm.RootMidi - 2, 0f), (now.TempoBpm, now.RootMidi, now.ReverbWet));
    }
}
