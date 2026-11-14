using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>SB-26: the chimes sound in the key of whatever music is playing, and render audibly offline.</summary>
public class ChimeTests
{
    [Fact]
    public void EveryProfile_GivesEightChimes_InItsOwnKey()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var scalePitchClasses = profile.Scale.Select(s => (profile.RootMidi + s) % 12).ToHashSet();
            for (int i = 0; i < 8; i++)
            {
                int midi = ChimeScale.Midi(profile, i)!.Value;
                Assert.Contains(midi % 12, scalePitchClasses);
                double hz = ChimeScale.Hz(midi);
                Assert.InRange(hz, 200.0, 4200.0);
            }
            Assert.Null(ChimeScale.Midi(profile, 8));
            Assert.Null(ChimeScale.Midi(profile, -1));
        }
    }

    [Fact]
    public void TheFarmProfile_PlaysCDEGA_AndTheTubesTheOctaveAbove()
    {
        var farm = MusicProfiles.For(MusicPlace.Farm);
        int root = farm.RootMidi;
        Assert.Equal(new[] { 0, 2, 4, 7, 9 }.Select(s => root + 12 + s), Enumerable.Range(0, 5).Select(i => ChimeScale.Midi(farm, i)!.Value));
        for (int t = 0; t < 3; t++)
            Assert.Equal(ChimeScale.Midi(farm, new[] { 0, 2, 4 }[t])!.Value + 12, ChimeScale.Midi(farm, 5 + t)!.Value);
    }

    [Fact]
    public void FrequencyOfA4_Is440() => Assert.Equal(440.0, ChimeScale.Hz(69), 6);

    [Fact]
    public void ATapRendersAudible_AndDucksTheMusicToHalfForOneAndAHalfSeconds()
    {
        var cue = ChimeScale.Tap(MusicProfiles.For(MusicPlace.Farm), 2);
        var samples = OfflineRenderer.RenderCue(cue);
        Assert.All(samples, s => Assert.True(float.IsFinite(s)));
        Assert.InRange(samples.Max(MathF.Abs), 0.01f, 0.95f);
        Assert.Equal(6.02f, cue.DuckDb, 0.05f);
        Assert.Equal(1500f, cue.DuckMs);
    }

    [Fact]
    public void TheEchoPlaysEveryNoteInOrder_AndIsAudible()
    {
        var farm = MusicProfiles.For(MusicPlace.Farm);
        var cue = ChimeScale.Echo(farm, [0, 3, 4], 220);
        var firsts = cue.Notes.Where(n => n.Velocity >= 0.5f).ToArray();
        Assert.Equal(3, firsts.Length);
        Assert.Equal([0f, 220f, 440f], firsts.Select(n => n.DelayMs));
        Assert.Equal(new[] { 0, 3, 4 }.Select(i => (float)ChimeScale.Midi(farm, i)!.Value), firsts.Select(n => n.Midi));
        Assert.InRange(OfflineRenderer.RenderCue(cue).Max(MathF.Abs), 0.01f, 0.95f);
    }
}
