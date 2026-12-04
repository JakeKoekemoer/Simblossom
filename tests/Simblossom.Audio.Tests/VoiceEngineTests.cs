using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>Voices as the game plays them: through the engine's mixer, on their own switch and volume, one line at a time.</summary>
public class VoiceEngineTests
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

    private static (GameAudio Audio, Settings Settings) Make(Action<Settings>? tweak = null)
    {
        var settings = new Settings();
        tweak?.Invoke(settings);
        var audio = new GameAudio(new NullAudioOutput(), settings);
        audio.Start();
        return (audio, settings);
    }

    private static float Peak(float[] samples, int fromFrame = 0, int? toFrame = null)
    {
        float peak = 0;
        int end = toFrame is { } t ? Math.Min(samples.Length, t * 2) : samples.Length;
        for (int i = fromFrame * 2; i < end; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
        return peak;
    }

    private const string Line = "Morning, neighbour. Lovely day for it, isn't it?";

    [Fact]
    public void ALine_IsHeard_ThroughTheMixer_ThenFinishes()
    {
        var (audio, _) = Make();
        audio.Speak("shopkeeper", Line, inBackground: false);

        var played = new List<bool>();
        var samples = OfflineRenderer.Render(audio.Engine, 6, Enumerable.Range(0, 24).Select(i => new OfflineRenderer.Step(i * 0.25, e => played.Add(e.VoicePlaying))));

        Assert.All(samples, s => Assert.True(float.IsFinite(s)));
        Assert.InRange(Peak(samples), 0.1f, 1.0f);
        Assert.Contains(true, played);
        Assert.False(audio.Engine.VoicePlaying); // and it is over by the end
        Assert.Equal("shopkeeper", audio.LastVoice);
        Assert.InRange(audio.LastLineSeconds, 1.0, 6.0);
    }

    [Fact]
    public void TheNarrator_AndLetters_AreNotSpoken()
    {
        var (audio, _) = Make();

        audio.Speak("narration", Line, inBackground: false);
        audio.Speak("letter", Line, inBackground: false);
        var samples = OfflineRenderer.Render(audio.Engine, 3);

        Assert.True(Peak(samples) < 0.001f);
        Assert.Equal(0, audio.LinesSpoken);
    }

    [Fact]
    public void TheFarmersVoice_FollowsTheirFace()
    {
        var (audio, _) = Make();

        audio.Speak("farmer", "I think so.", farmerFace: "man", inBackground: false);
        Assert.Equal("farmer_man", audio.LastVoice);
        audio.Speak("farmer", "I think so.", farmerFace: "nb", inBackground: false);
        Assert.Equal("farmer_nb", audio.LastVoice);
        audio.Speak("farmer", "I think so.", farmerFace: "woman", inBackground: false);
        Assert.Equal("farmer_woman", audio.LastVoice);
    }

    [Fact]
    public void VoicesSwitchedOff_OrAtZero_SaySilence()
    {
        var (off, _) = Make(s => s.Voices = false);
        off.Speak("shopkeeper", Line, inBackground: false);
        Assert.True(Peak(OfflineRenderer.Render(off.Engine, 3)) < 0.001f);

        var (zero, _) = Make(s => s.VoiceVolume = 0);
        zero.Speak("shopkeeper", Line, inBackground: false);
        Assert.True(Peak(OfflineRenderer.Render(zero.Engine, 3)) < 0.001f);
    }

    [Fact]
    public void TheVoiceVolume_ScalesTheLoudness_ApartFromTheMusicAndEffects()
    {
        float Loudness(int volume, Action<Settings>? more = null)
        {
            var (audio, _) = Make(s => { s.VoiceVolume = volume; more?.Invoke(s); });
            audio.Speak("cafe_owner", Line, inBackground: false);
            return Peak(OfflineRenderer.Render(audio.Engine, 4));
        }

        Assert.True(Loudness(90) > Loudness(30) * 2f);
        // Sound effects and music switched off do not silence the voices.
        Assert.True(Loudness(80, s => { s.SoundEffects = false; s.Music = false; }) > 0.1f);
    }

    [Fact]
    public void ChangingTheSetting_WhileSpeaking_TakesEffectAtOnce()
    {
        var (audio, settings) = Make();
        audio.Speak("neighbouring_grower", Line, inBackground: false);
        var script = new[] { new OfflineRenderer.Step(0.5, _ => { settings.Voices = false; audio.ApplySettings(); }) };

        var samples = OfflineRenderer.Render(audio.Engine, 4, script);

        Assert.True(Peak(samples, 0, 22050) > 0.1f);                       // it was speaking
        Assert.True(Peak(samples, 3 * 44100, 4 * 44100) < 0.001f);         // and fell silent
    }

    [Fact]
    public void ANewLine_TakesOverFromTheOneStillSpeaking_NeverTwoAtOnce()
    {
        var (audio, _) = Make();
        audio.Speak("shopkeeper", string.Join(' ', Enumerable.Repeat("well now then", 8)), inBackground: false);
        var script = new[] { new OfflineRenderer.Step(0.4, _ => audio.Speak("school_cook", "Hello.", inBackground: false)) };

        var samples = OfflineRenderer.Render(audio.Engine, 6, script);

        Assert.InRange(Peak(samples), 0.1f, 1.0f);
        Assert.Equal("school_cook", audio.LastVoice);
        Assert.False(audio.Engine.VoicePlaying);
        // Quiet again well before the long first line would have finished (it would run for several seconds).
        Assert.True(Peak(samples, 3 * 44100, 6 * 44100) < 0.001f);
    }

    [Fact]
    public void StoppingTheVoice_FadesItOutQuickly_WithoutAClick()
    {
        var (audio, _) = Make();
        audio.Speak("delivery_driver", string.Join(' ', Enumerable.Repeat("is that so then", 8)), inBackground: false);
        var script = new[] { new OfflineRenderer.Step(0.5, _ => audio.StopSpeaking()) };

        var samples = OfflineRenderer.Render(audio.Engine, 2, script);

        Assert.True(Peak(samples, 0, 22000) > 0.1f);
        Assert.True(Peak(samples, (int)(0.5 * 44100) + 5000, 2 * 44100) < 0.001f);
        // The fade-out is smooth: no sample jumps by more than a fraction of the peak.
        float maxStep = 0;
        for (int i = 2 * 22050; i < 2 * 28000; i += 2) maxStep = Math.Max(maxStep, Math.Abs(samples[i] - samples[i - 2]));
        Assert.True(maxStep < 0.3f, $"largest step {maxStep}");
    }

    [Fact]
    public void ABackgroundLine_ArrivesWithoutBlockingTheCaller()
    {
        var (audio, _) = Make();

        audio.Speak("market_regular", Line); // returns at once
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (audio.LastLineSeconds == 0 && DateTime.UtcNow < deadline) Thread.Sleep(10);

        Assert.InRange(audio.LastLineSeconds, 1.0, 6.0);
        Assert.InRange(Peak(OfflineRenderer.Render(audio.Engine, 4)), 0.1f, 1.0f);
    }

    [Fact]
    public void AStoppedBackgroundLine_NeverPlaysLate()
    {
        var (audio, _) = Make();

        audio.Speak("market_regular", Line);
        audio.StopSpeaking();
        Thread.Sleep(600); // long enough for the calculation to have finished
        var samples = OfflineRenderer.Render(audio.Engine, 3);

        Assert.True(Peak(samples) < 0.001f);
    }

    [Fact]
    public void TheMusicStillPlays_AndIsLimited_WhileSomeoneSpeaks()
    {
        var (audio, _) = Make();
        audio.SetPlace(MusicPlace.Farm);
        audio.SetDialogue(true);
        audio.Speak("shopkeeper", Line, inBackground: false);

        var samples = OfflineRenderer.Render(audio.Engine, 5);

        Assert.All(samples, s => Assert.True(float.IsFinite(s)));
        Assert.InRange(Peak(samples), 0.1f, 1.0f);
        Assert.True(audio.Engine.ActiveVoices <= AudioEngine.VoiceLimit);
    }
}
