using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>
/// The character voices. Nobody can listen to a unit test, so these measure what the synthesis claims: the pitch of each voice
/// (by autocorrelation), the way a question ends higher than a statement, the colour that makes an "i" bright and an "o" dark
/// (by spectral energy), the speaking rate, the pauses, that every clip is finite, quiet enough and never longer than the cap,
/// and (second version) that the sound is clean: always a pitched tone, no hiss, no clicks, and not a gabble.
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
        Assert.InRange(huge, 3, 7);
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
    public void ABrightVoice_HasStrongerUpperHarmonics_ThanAMellowOne_AtTheSamePitch()
    {
        var mellow = Voices.FarmerNonBinary with { Id = "mellow", Brightness = 0.1f };
        var bright = Voices.FarmerNonBinary with { Id = "bright", Brightness = 0.9f };

        double Tilt(float[] x) => Band(x, 2200, 3600) / Band(x, 150, 1200);

        Assert.True(Tilt(Say("pepe pepe pepe", bright)) > Tilt(Say("pepe pepe pepe", mellow)) * 2);
    }

    [Fact]
    public void AHollowVoice_HasWeakerEvenHarmonics()
    {
        // "papa" at about 180 Hz: the second harmonic (about 360 Hz) against the first and third.
        var full = Voices.FarmerNonBinary with { Id = "full", Hollow = 0f, PitchRangeSemitones = 0f, Expression = 0f, VibratoCents = 0f };
        var hollow = full with { Id = "hollow", Hollow = 1f };

        double Evenness(float[] x) => Band(x, 330, 390) / (Band(x, 150, 210) + Band(x, 510, 570));

        Assert.True(Evenness(Say("papa papa papa papa", hollow)) < Evenness(Say("papa papa papa papa", full)) * 0.5);
    }

    // ---- the voices are clean: the first version hissed, buzzed and clicked, and the owner called it a garbled mess ----

    /// <summary>How periodic a stretch of sound is: 1 for a pure pitched tone, near 0 for noise.</summary>
    private static double Periodicity(float[] x, int start, int length)
    {
        int minLag = Rate / 420, maxLag = Rate / 70;
        if (start < 0 || start + length + maxLag >= x.Length) return 0;
        double energy = 0;
        for (int i = 0; i < length; i++) energy += x[start + i] * x[start + i];
        if (energy < 1e-6) return 0;
        double best = 0;
        for (int lag = minLag; lag <= maxLag; lag++)
        {
            double sum = 0, other = 0;
            for (int i = 0; i < length; i++)
            {
                sum += x[start + i] * x[start + i + lag];
                other += x[start + i + lag] * x[start + i + lag];
            }
            best = Math.Max(best, sum / Math.Sqrt(energy * Math.Max(other, 1e-9)));
        }
        return best;
    }

    [Fact]
    public void EveryVoice_IsAPitchedTone_NeverNoise()
    {
        foreach (var voice in Voices.All)
        {
            var clip = Say("Is that the whole crate? She sells fresh fish, sixty of them, such a fuss!", voice);
            var values = new List<double>();
            int window = (int)(Rate * 0.03), hop = (int)(Rate * 0.015);
            for (int at = 0; at + window < clip.Length; at += hop)
                if (Rms(clip, at, at + window) > 0.05f) values.Add(Periodicity(clip, at, window));

            Assert.True(values.Count >= 20, voice.Id);
            values.Sort();
            // Even the least tone-like tenth of the sounding moments (the s, sh, f and t of this line) is clearly pitched.
            Assert.True(values[values.Count / 10] > 0.85, $"{voice.Id}: the least pitched moments score {values[values.Count / 10]:F2}");
            Assert.True(values[values.Count / 2] > 0.95, $"{voice.Id}: median {values[values.Count / 2]:F2}");
        }
    }

    [Fact]
    public void NoVoice_Hisses()
    {
        foreach (var voice in Voices.All)
        {
            var clip = Say("She sells fresh fish, sixty of them, such a fuss!", voice);

            double hiss = Band(clip, 5500, 9000) / Band(clip, 100, 4500);
            Assert.True(hiss < 0.0005, $"{voice.Id}: {hiss:E2} of the sound is above 5.5 kHz");
        }
    }

    [Fact]
    public void NoVoice_Clicks()
    {
        foreach (var voice in Voices.All)
        {
            var clip = Say("Pick it up, Pat! Take the bucket. Did Kate get back to the top paddock?", voice);

            // A click is a jump between two neighbouring samples that stands out from the voice's ordinary movement. So: the
            // largest step is small in itself, and no bigger than the steps the voice takes all the time (its 99.9th percentile:
            // a bright voice moves faster than a mellow one, but neither ever leaps).
            var steps = new float[clip.Length - 1];
            for (int i = 1; i < clip.Length; i++) steps[i - 1] = Math.Abs(clip[i] - clip[i - 1]);
            Array.Sort(steps);
            float largest = steps[^1], usual = steps[(int)(steps.Length * 0.999)];
            Assert.True(largest < 0.2f, $"{voice.Id}: a jump of {largest:F3}");
            Assert.True(largest < usual * 1.5f, $"{voice.Id}: a jump of {largest:F3} where the usual largest step is {usual:F3}");
        }
    }

    [Fact]
    public void TheVoicesTakeTheirTime()
    {
        // Calm, not a gabble: between four and nine syllables a second for every voice (the first version ran past ten).
        const string line = "the weather is lovely today and the garden is growing";   // sixteen syllables, no pauses
        foreach (var voice in Voices.All)
        {
            double perSecond = 16 / Seconds(Say(line, voice));
            Assert.InRange(perSecond, 4.0, 9.0);
        }
    }

    [Fact]
    public void TheBriskCook_SaysItQuicker_ThanTheSlowCareWorker()
    {
        double cook = Seconds(Say(Sentence, Voices.SchoolCook));
        double carer = Seconds(Say(Sentence, Voices.CareWorker));

        Assert.True(cook < carer * 0.8, $"{cook} vs {carer}");
    }

    [Fact]
    public void ASoftVoice_StartsItsSyllablesMoreGently_ThanACrispOne()
    {
        var crisp = Voices.FarmerNonBinary with { Id = "crisp", Softness = 0f };
        var soft = Voices.FarmerNonBinary with { Id = "soft", Softness = 1f };

        // How loud the first eight milliseconds are, against the loudest part of the first syllable.
        float Onset(float[] x) => Rms(x, 0, Rate * 8 / 1000) / Rms(x, Rate * 50 / 1000, Rate * 90 / 1000);

        Assert.True(Onset(Say("papa papa", soft)) < Onset(Say("papa papa", crisp)) * 0.7f);
    }

    [Fact]
    public void TheEstimate_IsCloseToTheRealLength()
    {
        foreach (var voice in new[] { Voices.Shopkeeper, Voices.SchoolCook, Voices.CareWorker })
        {
            double real = Seconds(Say(Sentence, voice));
            double guess = Speech.EstimateSeconds(Sentence, voice);

            Assert.InRange(guess, real * 0.97, real * 1.03);
        }
    }

    [Fact]
    public void EveryoneInTheGameHasAVoice_AndTheNarratorHasNone()
    {
        foreach (string resident in new[] { "shopkeeper", "cafe_owner", "school_cook", "care_worker", "delivery_driver", "neighbouring_grower", "market_regular", "chef" })
            Assert.NotNull(Voices.For(resident));
        Assert.Equal(Voices.FarmerMan, Voices.For("farmer", "man"));
        Assert.Equal(Voices.FarmerWoman, Voices.For("farmer", "woman"));
        Assert.Equal(Voices.FarmerNonBinary, Voices.For("farmer", "nb"));
        Assert.Null(Voices.For("narration"));
        Assert.Null(Voices.For("letter"));
        Assert.Equal(Voices.All.Count, Voices.All.Select(v => v.Id).Distinct().Count());
    }

    [Fact]
    public void TheNeighbours_AllSoundDifferent()
    {
        var neighbours = new[] { Voices.Shopkeeper, Voices.CafeOwner, Voices.SchoolCook, Voices.CareWorker, Voices.DeliveryDriver, Voices.NeighbouringGrower, Voices.MarketRegular, Voices.Chef, Voices.Foreman };
        var clips = neighbours.Select(v => Say(Sentence, v)).ToList();

        for (int i = 0; i < clips.Count; i++)
            for (int j = i + 1; j < clips.Count; j++)
                Assert.False(clips[i].SequenceEqual(clips[j]));

        // And they differ in at least pitch or speed: no two share both.
        Assert.Equal(9, neighbours.Select(v => (Math.Round(v.PitchHz / 15), Math.Round(v.Rate * 10 / 2))).Distinct().Count());
    }
}
