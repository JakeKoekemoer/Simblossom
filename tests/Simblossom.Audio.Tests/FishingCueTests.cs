using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>SB-15: the pond's cues render offline, are audible, have the length their notes say, and the Legendary fanfare dips the music and gives it back.</summary>
public class FishingCueTests
{
    private static readonly Sound[] PondSounds =
        [Sound.FishCast, Sound.BobberPlop, Sound.FishBite, Sound.ReelTick, Sound.FishSlip, Sound.CatchCommon, Sound.CatchRare, Sound.CatchLegendary];

    private static float Peak(float[] s) => s.Max(MathF.Abs);

    private static double Rms(float[] interleaved, double fromSeconds, double toSeconds, int rate = 44100)
    {
        int from = (int)(fromSeconds * rate) * 2, to = Math.Min(interleaved.Length, (int)(toSeconds * rate) * 2);
        double sum = 0;
        for (int i = from; i < to; i++) sum += interleaved[i] * interleaved[i];
        return Math.Sqrt(sum / Math.Max(1, to - from));
    }

    [Fact]
    public void EveryPondCue_RendersAudible_AndFinite()
    {
        foreach (var sound in PondSounds)
        {
            var samples = OfflineRenderer.RenderCue(Sfx.For(sound));
            Assert.All(samples, s => Assert.True(float.IsFinite(s)));
            Assert.InRange(Peak(samples), 0.01f, 0.95f);
        }
    }

    [Theory]
    [InlineData(Sound.FishCast, 380, 700)]
    [InlineData(Sound.BobberPlop, 150, 300)]
    [InlineData(Sound.FishBite, 150, 250)]
    [InlineData(Sound.ReelTick, 30, 60)]
    [InlineData(Sound.FishSlip, 150, 260)]
    [InlineData(Sound.CatchCommon, 450, 700)]
    [InlineData(Sound.CatchRare, 700, 1000)]
    [InlineData(Sound.CatchLegendary, 1100, 1450)]
    public void EachCue_HasTheLengthItsNotesSay(Sound sound, int minMs, int maxMs) =>
        Assert.InRange(Sfx.For(sound).TotalMs, minMs, maxMs);

    [Fact]
    public void TheBite_IsTwoShortHighPlucks()
    {
        var notes = Sfx.For(Sound.FishBite).Notes;
        Assert.Equal(2, notes.Length);
        Assert.All(notes, n => { Assert.True(n.Midi >= 84f); Assert.True(n.DurationMs <= 120f); });
    }

    [Fact]
    public void TheSlip_ReusesTheSoftLowErrorTone()
    {
        var slip = Sfx.For(Sound.FishSlip).Notes;
        var error = Sfx.For(Sound.Error).Notes;
        Assert.Equal(error.Select(n => n.Midi), slip.Select(n => n.Midi));
        Assert.All(slip, n => Assert.True(n.Midi < 60f && n.Velocity <= 0.45f));
    }

    [Fact]
    public void TheCatchChime_RisesInKey_ThreeNotes_AFourthForRare_SixForTheLegendary()
    {
        var common = Sfx.For(Sound.CatchCommon).Notes;
        var rare = Sfx.For(Sound.CatchRare).Notes;
        var legend = Sfx.For(Sound.CatchLegendary).Notes;
        Assert.Equal((3, 4, 6), (common.Length, rare.Length, legend.Length));
        Assert.Equal(common.Select(n => n.Midi).Order(), common.Select(n => n.Midi));   // rising
        Assert.Equal(rare.Select(n => n.Midi).Order(), rare.Select(n => n.Midi));
        Assert.Equal(legend.Select(n => n.Midi).Order(), legend.Select(n => n.Midi));
        // The Rare is the common arpeggio plus a note; every note is a chord tone of C (they are moved into the music's key together).
        Assert.Equal(common.Select(n => n.Midi), rare.Take(3).Select(n => n.Midi));
        Assert.All(legend, n => Assert.Contains((int)n.Midi % 12, new[] { 0, 4, 7 }));
    }

    [Fact]
    public void OnlyTheLegendary_DipsTheMusic_To40Percent_ForThreeSeconds()
    {
        var legend = Sfx.For(Sound.CatchLegendary);
        Assert.Equal(0.4f, Dsp.DbToGain(-legend.DuckDb), 0.005f);
        Assert.Equal(3000f, legend.DuckMs);
        foreach (var other in PondSounds.Where(s => s != Sound.CatchLegendary)) Assert.Equal(0f, Sfx.For(other).DuckDb);
    }

    [Fact]
    public void TheFanfare_DucksTheMusicBus_AndRestoresIt()
    {
        // A steady music bed: a note re-struck every half second for nine seconds.
        var bed = new SfxCue
        {
            Name = "test-bed", Bus = Bus.Music,
            Notes = Enumerable.Range(0, 18).Select(i => new CueNote { Patch = Patches.WarmPad, Midi = 48f, DelayMs = i * 500f, DurationMs = 700f, Velocity = 0.6f, Transposes = false }).ToArray(),
        };
        var legend = Sfx.For(Sound.CatchLegendary);
        var plain = new SfxCue { Name = "legend-no-duck", Notes = legend.Notes };

        float[] Run(SfxCue fanfare)
        {
            var engine = new AudioEngine(44100);
            return OfflineRenderer.Render(engine, 10.0, new[]
            {
                new OfflineRenderer.Step(0.05, e => e.PlayCue(bed, 1f, 0f)),
                new OfflineRenderer.Step(1.0, e => e.PlayCue(fanfare, 1f, 0f)),
            });
        }

        var ducked = Run(legend);
        var control = Run(plain);

        // While the dip lasts (after the bells have faded) the music is clearly quieter ...
        Assert.True(Rms(ducked, 3.3, 3.9) < Rms(control, 3.3, 3.9) * 0.7, "the music should be dipped");
        // ... and a little after 3 s it is back to where it was.
        Assert.True(Rms(ducked, 6.5, 7.5) > Rms(control, 6.5, 7.5) * 0.95, "the music should be restored");
    }
}
