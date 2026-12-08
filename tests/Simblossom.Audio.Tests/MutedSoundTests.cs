using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>Sound that has been switched off must cost no more than sound that is on.</summary>
public class MutedSoundTests
{
    private const int Rate = 44100;

    [Fact]
    public void SwitchedOff_TheOutputBecomesExactSilence()
    {
        var engine = new AudioEngine(Rate);
        var score = new MusicScore { Id = "muted", Title = "Muted", TempoBpm = 60, Bars = 4, Events = [new NoteEvent(0, 1536, 72, 100, Layer.Melody, 0, 0, StateMask.All)], Patches = [Patches.Whistle] };
        engine.LoadScore(new ScoreRequest(score, 0, StateMask.All, Enumerable.Repeat(1f, MusicScore.LayerCount).ToArray(), 0f, 0f));
        engine.SetBusGain(Bus.Music, 0f);
        engine.SetBusGain(Bus.Sfx, 0f);
        engine.SetBusGain(Bus.Ambience, 0f, 0.9f);
        engine.SetVoiceGain(0f);

        var audio = OfflineRenderer.Render(engine, 8.0);

        // A fader that only creeps towards zero leaves numbers too small to hear that processors handle very slowly.
        var lastSecond = audio.AsSpan(audio.Length - Rate * 2);
        Assert.Equal(lastSecond.Length, lastSecond.Count(0f));
    }
}
