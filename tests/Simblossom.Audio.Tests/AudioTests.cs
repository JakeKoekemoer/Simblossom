using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

public class MusicProfileTests
{
    [Fact]
    public void ThereAreSixPlaces_WithTheKeysAndTemposOfTheSpec()
    {
        Assert.Equal(6, MusicProfiles.All.Count);
        Assert.Equal((60, 72), (MusicProfiles.Farm.RootMidi, MusicProfiles.Farm.TempoBpm));          // C major, 72
        Assert.Equal((5, 80), (MusicProfiles.Village.RootMidi % 12, MusicProfiles.Village.TempoBpm)); // F major, 80
        Assert.Equal((7, 92), (MusicProfiles.Market.RootMidi % 12, MusicProfiles.Market.TempoBpm));   // G major, 92
        Assert.Equal((3, 60), (MusicProfiles.Evening.RootMidi % 12, MusicProfiles.Evening.TempoBpm)); // E-flat major, 60
        Assert.Equal((9, 66), (MusicProfiles.IntroCity.RootMidi % 12, MusicProfiles.IntroCity.TempoBpm)); // A minor, 66
        Assert.Equal((0, 70), (MusicProfiles.Finale.RootMidi % 12, MusicProfiles.Finale.TempoBpm));   // C major, 70
        Assert.True(MusicProfiles.IntroCity.Minor);
        Assert.All(MusicProfiles.All.Where(p => p.Place != MusicPlace.IntroCity), p => Assert.False(p.Minor));
    }

    [Fact]
    public void EachPlace_NamesItsInstruments_ThatExist()
    {
        foreach (var p in MusicProfiles.All)
        {
            Assert.Contains(p.PadPatch, Patches.ById.Keys);
            Assert.Contains(p.BassPatch, Patches.ById.Keys);
            Assert.Contains(p.MelodyPatch, Patches.ById.Keys);
        }
        Assert.Equal(Patches.WoodenMarimba.Id, MusicProfiles.Village.MelodyPatch);
        Assert.True(MusicProfiles.Market.Pulse);
        Assert.True(MusicProfiles.Evening.Bells);
        Assert.NotNull(MusicProfiles.Farm.Ambience); // light birdsong
    }

    [Fact]
    public void ForPlace_FindsTheProfile()
    {
        foreach (MusicPlace place in Enum.GetValues<MusicPlace>()) Assert.Equal(place, MusicProfiles.For(place).Place);
    }
}

public class ComposerTests
{
    [Fact]
    public void TheSameProfile_GivesTheSameScore()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var a = Composer.Compose(profile);
            var b = Composer.Compose(profile);

            Assert.Equal(a.Events.Length, b.Events.Length);
            Assert.True(a.Events.SequenceEqual(b.Events), profile.Name);
        }
    }

    [Fact]
    public void EveryScore_LoopsSixteenBars_AtItsTempo()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Composer.Compose(profile);

            Assert.Equal((16, 4, profile.TempoBpm), (score.Bars, score.BeatsPerBar, score.TempoBpm));
            Assert.InRange(score.LoopSeconds, 16 * 4 * 60.0 / 92, 16 * 4 * 60.0 / 60 + 0.01);
            Assert.All(score.Events, e => Assert.InRange(e.Start, 0, score.LoopTicks - 1));
            Assert.All(score.Events, e => Assert.True(e.Start + e.Duration <= score.LoopTicks + 8, $"{profile.Name}: a note runs past the loop"));
        }
    }

    [Fact]
    public void EveryMelodyNote_IsInTheKey()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Composer.Compose(profile);
            var scalePitchClasses = profile.Scale.Select(s => (profile.RootMidi + s) % 12).ToHashSet();

            foreach (var note in score.Events.Where(e => e.Layer == Layer.Melody))
                Assert.Contains(note.Midi % 12, scalePitchClasses);
        }
    }

    [Fact]
    public void ThePad_SoundsTheChordsTriad_MajorOrMinor()
    {
        var major = Composer.Compose(MusicProfiles.Farm);
        var minor = Composer.Compose(MusicProfiles.IntroCity);

        var firstBarMajor = major.Events.Where(e => e.Layer == Layer.Pad && e.Start == 0).Select(e => e.Midi - 48).Order().ToArray();
        var firstBarMinor = minor.Events.Where(e => e.Layer == Layer.Pad && e.Start == 0).Select(e => e.Midi - (57 - 12)).Order().ToArray();

        Assert.Equal([0, 4, 7], firstBarMajor);
        Assert.Equal([0, 3, 7], firstBarMinor);
    }

    [Fact]
    public void OnlyTheMarketPulses_AndOnlyEveningAndFinaleHaveBells()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Composer.Compose(profile);

            Assert.Equal(profile.Pulse, score.Events.Any(e => e.Layer == Layer.Pulse));
            Assert.Equal(profile.Bells, score.Events.Any(e => e.Layer == Layer.Accent));
        }
        Assert.Equal([MusicPlace.Market], MusicProfiles.All.Where(p => p.Pulse).Select(p => p.Place));
    }

    [Fact]
    public void LayerTargets_BringInTheStrandsThePlaceUses()
    {
        var farm = Composer.LayerTargets(MusicProfiles.Farm);
        var market = Composer.LayerTargets(MusicProfiles.Market);

        Assert.Equal(MusicScore.LayerCount, farm.Length);
        Assert.Equal(0f, farm[(int)Layer.Pulse]);
        Assert.True(market[(int)Layer.Pulse] > 0f);
        Assert.True(farm[(int)Layer.Melody] > 0f);
    }
}

public class SfxTests
{
    [Fact]
    public void EverySoundHasACue()
    {
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            var cue = Sfx.For(sound);
            Assert.NotEmpty(cue.Notes);
            Assert.True(cue.TotalMs is > 20 and < 1500, $"{sound} lasts {cue.TotalMs} ms");
        }
        Assert.Equal(16, Enum.GetValues<Sound>().Length);
    }

    [Fact]
    public void KeyShift_NeverMovesMoreThanHalfAnOctave_AndIsZeroInC()
    {
        Assert.Equal(0f, Sfx.KeyShift(60));
        foreach (var p in MusicProfiles.All) Assert.InRange(Sfx.KeyShift(p.RootMidi), -6f, 6f);
        for (int root = 48; root < 72; root++) Assert.InRange(Sfx.KeyShift(root), -6f, 6f);
    }

    [Fact]
    public void EveryCue_RendersAudible_Finite_AndWellUnderTheLimit()
    {
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            var samples = OfflineRenderer.RenderCue(Sfx.For(sound));

            Assert.All(samples, s => Assert.True(float.IsFinite(s)));
            float peak = samples.Max(MathF.Abs);
            Assert.InRange(peak, 0.01f, 0.95f);
        }
    }

    [Fact]
    public void ErrorIsASoftLowTone_NotAHighBuzz()
    {
        var error = Sfx.For(Sound.Error);

        Assert.All(error.Notes, n => Assert.True(n.Midi < 60f));
        Assert.All(error.Notes, n => Assert.True(n.Velocity <= 0.45f));
    }
}

public class GameAudioTests
{
    private static float Rms(float[] samples, int from = 0)
    {
        double sum = 0;
        int n = 0;
        for (int i = from; i < samples.Length; i++) { sum += samples[i] * samples[i]; n++; }
        return n == 0 ? 0f : (float)Math.Sqrt(sum / n);
    }

    private static float[] RenderMusic(IAudioSettings settings, bool dialogue = false, double seconds = 4)
    {
        var audio = new GameAudio(new NullAudioOutput(), settings);
        audio.Start();
        audio.SetPlace(MusicPlace.Farm);
        return OfflineRenderer.Render(audio.Engine, seconds, dialogue ? [new OfflineRenderer.Step(0.0, _ => audio.SetDialogue(true))] : null);
    }

    [Fact]
    public void ThePlaceChanges_OnlyWhenItIsANewPlace()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());
        audio.Start();

        audio.SetPlace(MusicPlace.Farm);
        audio.SetPlace(MusicPlace.Farm);
        Assert.Equal(MusicPlace.Farm, audio.Place);
        audio.SetPlace(MusicPlace.Market);

        Assert.Equal(MusicPlace.Market, audio.Place);
    }

    [Fact]
    public void Music_IsAudible_WhenOn_AndSilent_WhenOff()
    {
        float on = Rms(RenderMusic(new FixedAudioSettings(Music: true)), 44100);
        float off = Rms(RenderMusic(new FixedAudioSettings(Music: false)), 44100);

        Assert.True(on > 0.002f, $"on = {on}");
        Assert.True(off < on * 0.05f, $"off = {off}, on = {on}");
    }

    [Fact]
    public void TheMusicVolume_ScalesTheLoudness()
    {
        float loud = Rms(RenderMusic(new FixedAudioSettings(MusicVolume: 100)), 44100);
        float quiet = Rms(RenderMusic(new FixedAudioSettings(MusicVolume: 30)), 44100);

        Assert.True(quiet < loud * 0.6f, $"quiet {quiet}, loud {loud}");
    }

    [Fact]
    public void Dialogue_StepsTheMusicBack()
    {
        float normal = Rms(RenderMusic(new FixedAudioSettings(), dialogue: false), 88200);
        float ducked = Rms(RenderMusic(new FixedAudioSettings(), dialogue: true), 88200);

        Assert.True(ducked < normal * 0.9f, $"ducked {ducked}, normal {normal}");
        Assert.True(ducked > normal * 0.3f, "it should step back, not vanish");
        Assert.Equal(0.62f, GameAudio.DialogueDuck);
    }

    [Fact]
    public void SoundEffects_PlayOnlyWhenSwitchedOn()
    {
        var on = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(SoundEffects: true));
        var off = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(SoundEffects: false));
        foreach (var a in new[] { on, off }) a.Start();

        on.Play(Sound.Coins);
        off.Play(Sound.Coins);
        OfflineRenderer.Render(on.Engine, 0.5);
        OfflineRenderer.Render(off.Engine, 0.5);

        Assert.True(on.Engine.CuesPlayed >= 1);
        Assert.Equal(0, off.Engine.CuesPlayed);
    }

    [Fact]
    public void WhenTheDeviceFails_StartSaysSo_AndNothingElseThrows()
    {
        var output = new NullAudioOutput { CanStart = false };
        var audio = new GameAudio(output, new FixedAudioSettings());

        Assert.False(audio.Start());
        audio.SetPlace(MusicPlace.Farm);
        audio.Play(Sound.Tap);
        audio.SetDialogue(true);
        audio.ApplySettings();
        audio.Pause();
        audio.Resume();
        audio.Dispose();
        audio.Play(Sound.Tap); // after dispose: still quiet, never a crash
    }

    [Fact]
    public void AudioFocus_IsOnlyHeld_WhileTheMusicCanBeHeard()
    {
        var output = new NullAudioOutput();
        var audio = new GameAudio(output, new FixedAudioSettings(Music: true));
        audio.Start();
        Assert.True(output.HoldsFocus);

        var muted = new NullAudioOutput();
        var quiet = new GameAudio(muted, new FixedAudioSettings(Music: false));
        quiet.Start();
        Assert.False(muted.HoldsFocus); // the player's own music keeps playing
    }

    [Fact]
    public void AnInterruption_MutesUntilTheAudioIsOursAgain()
    {
        var output = new NullAudioOutput();
        var audio = new GameAudio(output, new FixedAudioSettings());
        audio.Start();
        audio.SetPlace(MusicPlace.Farm);
        var script = new List<OfflineRenderer.Step>
        {
            new(0.5, _ => output.Raise(AudioInterruption.FocusLost)),
            new(3.0, _ => output.Raise(AudioInterruption.FocusGained)),
        };

        var samples = OfflineRenderer.Render(audio.Engine, 6, script);

        float during = Rms(samples[(2 * 44100 * 2)..(3 * 44100 * 2)]);
        float after = Rms(samples[(5 * 44100 * 2)..]);
        Assert.True(during < 0.0005f, $"during = {during}");
        Assert.True(after > 0.002f, $"after = {after}");
    }

    [Fact]
    public void EveryPlace_RendersFiniteMusic_UnderTheLimit()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());
            audio.Start();
            audio.SetPlace(profile.Place);

            var samples = OfflineRenderer.Render(audio.Engine, 6);

            Assert.All(samples, s => Assert.True(float.IsFinite(s)));
            Assert.InRange(samples.Max(MathF.Abs), 0.01f, 1.0f);
            Assert.True(audio.Engine.ActiveVoices <= AudioEngine.VoiceLimit);
        }
    }
}
