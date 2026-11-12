using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>
/// The character voices. Nobody can listen to a unit test, so these measure what the synthesis claims: the pitch of each voice
/// (by autocorrelation), the way a question ends higher than a statement, the formants that make an "i" bright and an "o" dark
/// (by spectral energy), the speaking rate, the pauses, and that every clip is finite, quiet enough and never longer than the cap.
/// </summary>
public class SpeechTests
{
    private const int Rate = 44100;
    private const string Sentence = "I have been growing carrots on this hill for years";

    private static float[] Say(string text, VoiceProfile voice) => Speech.Render(text, voice, Rate);

    private static double Seconds(float[] clip) => clip.Length / (double)Rate;

    private static float Rms(float[] x, int from, int to)
    {
        double sum = 0;
        for (int i = from; i < to; i++) sum += x[i] * x[i];
        return (float)Math.Sqrt(sum / Math.Max(1, to - from));
    }

    /// <summary>The pitch of a short stretch of voiced sound by autocorrelation, or null when it is not clearly voiced.</summary>
    private static float? Pitch(float[] x, int start, int length)
    {
        int minLag = Rate / 420, maxLag = Rate / 70;
        if (start < 0 || start + length + maxLag >= x.Length) return null;

        double energy = 0;
        for (int i = 0; i < length; i++) energy += x[start + i] * x[start + i];
        if (energy < 1e-6) return null;

        double best = 0;
        int bestLag = 0;
        for (int lag = minLag; lag <= maxLag; lag++)
        {
            double sum = 0, other = 0;
            for (int i = 0; i < length; i++)
            {
                sum += x[start + i] * x[start + i + lag];
                other += x[start + i + lag] * x[start + i + lag];
            }
            double normalised = sum / Math.Sqrt(energy * Math.Max(other, 1e-9));
            if (normalised > best)
            {
                best = normalised;
                bestLag = lag;
            }
        }
        return best > 0.45 ? Rate / (float)bestLag : null;
    }

    private static float MedianPitch(float[] clip)
    {
        var pitches = new List<float>();
        int window = (int)(Rate * 0.045), hop = (int)(Rate * 0.02);
        for (int at = 0; at + window < clip.Length; at += hop)
            if (Rms(clip, at, at + window) > 0.06f && Pitch(clip, at, window) is { } p) pitches.Add(p);
        Assert.True(pitches.Count >= 8, $"only {pitches.Count} voiced windows");
        pitches.Sort();
        return pitches[pitches.Count / 2];
    }

    /// <summary>The pitch near the end of the last voiced sound (before the final pause and fade).</summary>
    private static float? EndPitch(float[] clip)
    {
        int window = (int)(Rate * 0.045), hop = (int)(Rate * 0.01);
        for (int at = clip.Length - window - hop; at > window; at -= hop)
            if (Rms(clip, at, at + window) > 0.10f) return Pitch(clip, at - window / 2, window);
        return null;
    }

    /// <summary>Sound energy between two frequencies, by Goertzel at a spread of frequencies.</summary>
    private static double Band(float[] x, float low, float high)
    {
        double total = 0;
        for (float f = low; f <= high; f += 60f)
        {
            double w = 2 * Math.PI * f / Rate, coeff = 2 * Math.Cos(w), s1 = 0, s2 = 0;
            foreach (float v in x)
            {
                double s0 = v + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            total += s1 * s1 + s2 * s2 - coeff * s1 * s2;
        }
        return total;
    }

    [Fact]
    public void ALine_RendersFinite_Audible_AndWithHeadroom()
    {
        foreach (var voice in Voices.All)
        {
            var clip = Say("Hello there, neighbour. Lovely morning for it.", voice);

            Assert.All(clip, s => Assert.True(float.IsFinite(s)));
            Assert.InRange(clip.Max(MathF.Abs), 0.5f, 0.75f);
            Assert.InRange(Seconds(clip), 1.0, 5.0);
            Assert.True(Rms(clip, 0, clip.Length) > 0.04f, voice.Id);
            Assert.True(MathF.Abs(clip[0]) < 0.01f && MathF.Abs(clip[^1]) < 0.01f, $"{voice.Id} starts or stops with a click");
        }
    }

    [Fact]
    public void NothingToSay_MakesNoSound()
    {
        foreach (string text in new[] { "", "   ", "...", "?!", "123" })
            Assert.Empty(Say(text, Voices.Shopkeeper));
    }

    [Fact]
    public void TheSameLineInTheSameVoice_IsTheSameSound_AndAnotherVoiceOrLineIsNot()
    {
        var a = Say(Sentence, Voices.CafeOwner);

        Assert.True(a.SequenceEqual(Say(Sentence, Voices.CafeOwner)));
        Assert.False(a.SequenceEqual(Say(Sentence, Voices.Shopkeeper)));
        Assert.False(a.SequenceEqual(Say("Something else entirely", Voices.CafeOwner)));
    }

    [Fact]
    public void LongerLinesTakeLonger_AndAVeryLongOneIsCapped()
    {
        double three = Seconds(Say("Good morning neighbour", Voices.Shopkeeper));
        double twelve = Seconds(Say("Good morning neighbour, I hope the weather holds for the harvest this week", Voices.Shopkeeper));
        double huge = Seconds(Say(string.Join(' ', Enumerable.Repeat("the quick brown fox jumps over the lazy dog and keeps running", 40)), Voices.Shopkeeper));

        Assert.True(twelve > three * 2, $"{three} vs {twelve}");
        Assert.InRange(huge, 4, 9);
    }

    [Fact]
    public void Commas_AndFullStops_MakePauses()
    {
        double plain = Seconds(Say("well now then we will see", Voices.Shopkeeper));
        double pointed = Seconds(Say("well, now, then. we will see.", Voices.Shopkeeper));

        Assert.True(pointed > plain + 0.45, $"{plain} vs {pointed}");
    }

    [Fact]
    public void EachVoiceSitsAtItsOwnPitch()
    {
        foreach (var voice in Voices.All)
        {
            float median = MedianPitch(Say(Sentence, voice));
            Assert.InRange(median, voice.PitchHz * 0.8f, voice.PitchHz * 1.25f);
        }

        float Of(VoiceProfile v) => MedianPitch(Say(Sentence, v));
        Assert.True(Of(Voices.FarmerMan) < Of(Voices.FarmerNonBinary) && Of(Voices.FarmerNonBinary) < Of(Voices.FarmerWoman));
        Assert.True(Of(Voices.DeliveryDriver) < Of(Voices.CareWorker));
        Assert.True(Of(Voices.Shopkeeper) < Of(Voices.CafeOwner));
    }

    [Fact]
    public void AQuestion_EndsHigher_AndAStatementEndsLower()
    {
        foreach (var voice in new[] { Voices.Shopkeeper, Voices.CafeOwner, Voices.FarmerMan })
        {
            var question = EndPitch(Say("You came back?", voice));
            var statement = EndPitch(Say("You came back.", voice));

            Assert.NotNull(question);
            Assert.NotNull(statement);
            Assert.True(question > statement * 1.12f, $"{voice.Id}: question ends {question:F0} Hz, statement {statement:F0} Hz");
        }
    }

    [Fact]
    public void Vowels_HaveTheirFormants_IBrightAndODark()
    {
        // "i" has a high second formant (about 2300 Hz) and a low first; "o" and "u" have a low second.
        var bright = Say("pipi pipi pipi", Voices.FarmerNonBinary);
        var dark = Say("popo popo popo", Voices.FarmerNonBinary);
        var open = Say("papa papa papa", Voices.FarmerNonBinary);

        double Tilt(float[] x) => Band(x, 1900, 2700) / Band(x, 500, 1000);

        Assert.True(Tilt(bright) > Tilt(dark) * 2, $"i {Tilt(bright):F3} vs o {Tilt(dark):F3}");
        Assert.True(Tilt(bright) > Tilt(open) * 1.5, $"i {Tilt(bright):F3} vs a {Tilt(open):F3}");
        Assert.True(Band(open, 600, 900) / Band(open, 200, 400) > Band(bright, 600, 900) / Band(bright, 200, 400), "an open a has more energy near 700 Hz than an i");
    }

    [Fact]
    public void ASmallerVocalTract_SoundsBrighter_AtTheSamePitch()
    {
        var deep = Voices.FarmerNonBinary with { Id = "deep", FormantScale = 0.85f };
        var small = Voices.FarmerNonBinary with { Id = "small", FormantScale = 1.2f };

        double Tilt(float[] x) => Band(x, 2200, 3600) / Band(x, 300, 1200);

        Assert.True(Tilt(Say("pepe pepe pepe", small)) > Tilt(Say("pepe pepe pepe", deep)) * 1.3);
    }

    [Fact]
    public void TheBriskCook_SaysItQuicker_ThanTheSlowCareWorker()
    {
        double cook = Seconds(Say(Sentence, Voices.SchoolCook));
        double carer = Seconds(Say(Sentence, Voices.CareWorker));

        Assert.True(cook < carer * 0.8, $"{cook} vs {carer}");
    }

    [Fact]
    public void ABreathyVoice_HasMoreNoiseBetweenTheHarmonics_ThanAClearOne()
    {
        var clear = Voices.FarmerNonBinary with { Id = "clear", Breathiness = 0f };
        var breathy = Voices.FarmerNonBinary with { Id = "breathy", Breathiness = 0.6f };

        double Hiss(float[] x) => Band(x, 5000, 8000) / Band(x, 200, 3000);

        double b = Hiss(Say("pepe pepe pepe pepe", breathy)), c = Hiss(Say("pepe pepe pepe pepe", clear));
        Assert.True(b > c * 1.5, $"breathy {b:F4} vs clear {c:F4}");
    }

    [Fact]
    public void TheEstimate_IsCloseToTheRealLength()
    {
        foreach (var voice in new[] { Voices.Shopkeeper, Voices.SchoolCook, Voices.CareWorker })
        {
            double real = Seconds(Say(Sentence, voice));
            double guess = Speech.EstimateSeconds(Sentence, voice);

            Assert.InRange(guess, real * 0.6, real * 1.5);
        }
    }

    [Fact]
    public void EveryoneInTheGameHasAVoice_AndTheNarratorHasNone()
    {
        foreach (string resident in new[] { "shopkeeper", "cafe_owner", "school_cook", "care_worker", "delivery_driver", "neighbouring_grower", "market_regular" })
            Assert.NotNull(Voices.For(resident));
        Assert.Equal(Voices.FarmerMan, Voices.For("farmer", "man"));
        Assert.Equal(Voices.FarmerWoman, Voices.For("farmer", "woman"));
        Assert.Equal(Voices.FarmerNonBinary, Voices.For("farmer", "nb"));
        Assert.Null(Voices.For("narration"));
        Assert.Null(Voices.For("letter"));
        Assert.Equal(Voices.All.Count, Voices.All.Select(v => v.Id).Distinct().Count());
    }

    [Fact]
    public void TheSevenNeighbours_AllSoundDifferent()
    {
        var neighbours = new[] { Voices.Shopkeeper, Voices.CafeOwner, Voices.SchoolCook, Voices.CareWorker, Voices.DeliveryDriver, Voices.NeighbouringGrower, Voices.MarketRegular };
        var clips = neighbours.Select(v => Say(Sentence, v)).ToList();

        for (int i = 0; i < clips.Count; i++)
            for (int j = i + 1; j < clips.Count; j++)
                Assert.False(clips[i].SequenceEqual(clips[j]));

        // And they differ in at least pitch or speed: no two share both.
        Assert.Equal(7, neighbours.Select(v => (Math.Round(v.PitchHz / 15), Math.Round(v.Rate * 10 / 2))).Distinct().Count());
    }
}
