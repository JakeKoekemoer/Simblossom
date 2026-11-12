namespace Simblossom.Audio;

/// <summary>
/// Who is talking, as numbers: how high and how wide their voice is, the size of their vocal tract, how fast they talk, how breathy
/// and rough they sound, and how much their voice rises and falls. Nothing here is a recording; <see cref="Speech"/> calculates the sound.
/// </summary>
/// <param name="PitchHz">The middle of their speaking pitch.</param>
/// <param name="PitchRangeSemitones">How far their pitch wanders from word to word.</param>
/// <param name="FormantScale">1 is an average adult; below 1 a bigger, deeper vocal tract, above 1 a smaller, brighter one.</param>
/// <param name="Rate">Syllables per second, relative: 1 is average, 1.25 brisk, 0.8 slow.</param>
/// <param name="Breathiness">0 to 1: air in the voice.</param>
/// <param name="Roughness">0 to 1: gravel (a wobble in the pitch and loudness).</param>
/// <param name="VibratoCents">A slow waver on long vowels.</param>
/// <param name="Expression">1 is average: how much the voice lifts on stressed syllables and questions.</param>
/// <param name="Nasal">0 to 1: a pinched, nasal colour.</param>
public sealed record VoiceProfile(
    string Id,
    float PitchHz,
    float PitchRangeSemitones,
    float FormantScale,
    float Rate,
    float Breathiness,
    float Roughness,
    float VibratoCents,
    float Expression,
    float Nasal = 0f);

/// <summary>The voices of Simblossom: seven neighbours and the farmer. The narrator and letters are not spoken.</summary>
public static class Voices
{
    /// <summary>Warm, low and unhurried: the shopkeeper who has heard everything first.</summary>
    public static readonly VoiceProfile Shopkeeper = new("shopkeeper", 118, 2.5f, 0.92f, 0.90f, 0.06f, 0.10f, 8, 0.9f);

    /// <summary>Bright and warm, a little fluttery when she is nervous.</summary>
    public static readonly VoiceProfile CafeOwner = new("cafe_owner", 215, 4.0f, 1.12f, 1.00f, 0.10f, 0.00f, 14, 1.2f);

    /// <summary>Quick and clipped: a cook with sixty lunches to get out.</summary>
    public static readonly VoiceProfile SchoolCook = new("school_cook", 185, 3.0f, 1.05f, 1.28f, 0.04f, 0.05f, 4, 1.0f);

    /// <summary>Soft, slow and breathy: someone who talks to people who are listening hard.</summary>
    public static readonly VoiceProfile CareWorker = new("care_worker", 205, 3.5f, 1.10f, 0.84f, 0.26f, 0.00f, 10, 1.0f);

    /// <summary>Low and rough, brisk like someone used to being on the road.</summary>
    public static readonly VoiceProfile DeliveryDriver = new("delivery_driver", 100, 3.0f, 0.88f, 1.12f, 0.08f, 0.40f, 3, 1.0f);

    /// <summary>Slow, gravelly and a little wavering: the neighbour who has been farming for decades.</summary>
    public static readonly VoiceProfile NeighbouringGrower = new("neighbouring_grower", 135, 2.5f, 0.95f, 0.80f, 0.10f, 0.32f, 22, 0.85f);

    /// <summary>Nasal, bright and very expressive: opinions, loudly.</summary>
    public static readonly VoiceProfile MarketRegular = new("market_regular", 170, 6.5f, 1.00f, 1.05f, 0.05f, 0.05f, 12, 1.5f, Nasal: 0.55f);

    /// <summary>The player's voice when the farmer is a woman.</summary>
    public static readonly VoiceProfile FarmerWoman = new("farmer_woman", 198, 3.0f, 1.08f, 1.00f, 0.08f, 0.00f, 6, 1.0f);

    /// <summary>The player's voice when the farmer is a man.</summary>
    public static readonly VoiceProfile FarmerMan = new("farmer_man", 122, 3.0f, 0.93f, 1.00f, 0.06f, 0.05f, 5, 1.0f);

    /// <summary>The player's voice when the farmer is non-binary: in between.</summary>
    public static readonly VoiceProfile FarmerNonBinary = new("farmer_nb", 158, 3.0f, 1.00f, 1.00f, 0.07f, 0.02f, 6, 1.0f);

    public static IReadOnlyList<VoiceProfile> All { get; } =
        [Shopkeeper, CafeOwner, SchoolCook, CareWorker, DeliveryDriver, NeighbouringGrower, MarketRegular, FarmerWoman, FarmerMan, FarmerNonBinary];

    /// <summary>The voice of a resident by id ("shopkeeper"…), or of the farmer ("farmer" with the look's face), or null for narration and letters.</summary>
    public static VoiceProfile? For(string speaker, string farmerFace = "woman") => speaker switch
    {
        "shopkeeper" => Shopkeeper,
        "cafe_owner" => CafeOwner,
        "school_cook" => SchoolCook,
        "care_worker" => CareWorker,
        "delivery_driver" => DeliveryDriver,
        "neighbouring_grower" => NeighbouringGrower,
        "market_regular" => MarketRegular,
        "farmer" => ForFarmer(farmerFace),
        _ => null,
    };

    public static VoiceProfile ForFarmer(string face) => face switch { "man" => FarmerMan, "nb" => FarmerNonBinary, _ => FarmerWoman };
}

/// <summary>
/// Calculates a character's voice for a line of text, with the same oscillators, filters and random source as the music and effects.
/// It is the babble of an invented language, not speech: each syllable of the text becomes a pitched, vowel-coloured sound with
/// consonant bursts and hisses in front, the words keep their stress, commas and full stops give pauses, a question lifts at the end,
/// a statement falls. The same text with the same voice always gives the same sound.
///
/// How a syllable is made: a glottal pulse train (the buzz of the vocal cords) goes through three resonators tuned to the vowel's
/// formants (scaled by the speaker's vocal-tract size), with a little noise for breath; the vowel's formants glide from the last
/// vowel's into this one's so the sound flows. Consonants are shaped noise: plosives a short burst, fricatives a hiss, nasals a low hum.
/// </summary>
public static class Speech
{
    /// <summary>The most syllables spoken for a line; a longer line is spoken to this point and then fades out.</summary>
    public const int MaxSyllables = 40;

    // Vowel formants of an average adult (Hz): F1, F2, F3.
    private static readonly Dictionary<char, (float F1, float F2, float F3)> Vowels = new()
    {
        ['a'] = (730, 1090, 2440),
        ['e'] = (530, 1840, 2480),
        ['i'] = (270, 2290, 3010),
        ['o'] = (570, 840, 2410),
        ['u'] = (300, 870, 2240),
    };

    internal enum Onset { None, Plosive, Fricative, Nasal, Liquid }

    internal readonly record struct Syllable(Onset Onset, char Place, bool Voiced, char Vowel, bool Stressed, bool WordEnd, int PauseAfterMs, int Ending, char Tail);

    /// <summary>Renders <paramref name="text"/> in a voice as mono samples in -1..1, or an empty array when there is nothing to say.</summary>
    public static float[] Render(string text, VoiceProfile voice, int sampleRate = 44100)
    {
        var syllables = Syllabify(text);
        if (syllables.Count == 0) return [];
        if (syllables.Count > MaxSyllables) syllables.RemoveRange(MaxSyllables, syllables.Count - MaxSyllables);

        var rng = new Rng(HashOf(text) ^ HashOf(voice.Id));

        // A long line is said a little faster, so even the longest takes about as long to say as to read.
        float pace = syllables.Count > 24 ? 1f + (syllables.Count - 24) / 32f : 1f;
        float rate = Math.Max(0.4f, voice.Rate) * pace;
        var samples = new List<float>(sampleRate * 3);
        var synth = new Formants(sampleRate, voice, rng);
        float sentencePitch = 1f;

        for (int i = 0; i < syllables.Count; i++)
        {
            var s = syllables[i];
            bool last = i == syllables.Count - 1 || s.PauseAfterMs >= 250;

            // Pitch: the stressed syllable lifts, the line gently falls; a question lifts at the end and a statement falls.
            float semis = voice.PitchRangeSemitones * 0.5f * (rng.NextFloat() * 2f - 1f);
            if (s.Stressed) semis += 2.2f * voice.Expression;
            semis += (s.WordEnd ? -0.8f : 0f);
            float startPitch = sentencePitch * MathF.Pow(2f, semis / 12f);
            float endPitch = startPitch * MathF.Pow(2f, (s.Ending == 1 ? 3.6f * voice.Expression : s.Ending == 2 ? 1.4f * voice.Expression : last ? -2.4f : -0.4f) / 12f);
            sentencePitch *= MathF.Pow(2f, -0.22f / 12f);
            if (s.PauseAfterMs >= 250) sentencePitch = 1f;

            // Length: the written pace, with the stressed and the last syllable of a word and of a line a little longer.
            float length = 0.098f / rate * (s.Stressed ? 1.18f : 1f) * (s.WordEnd ? 1.12f : 1f) * (last ? 1.3f : 1f);
            float loudness = (s.Stressed ? 1f : 0.82f) * (s.Ending == 2 ? 1.12f : 1f) * (last ? 0.85f : 1f);

            synth.Onset(samples, s, rate);
            synth.Vowel(samples, s.Vowel, voice.PitchHz * startPitch, voice.PitchHz * endPitch, length, loudness);
            synth.Tail(samples, s, rate);

            int gap = (int)(sampleRate * (s.PauseAfterMs > 0 ? s.PauseAfterMs / 1000f : s.WordEnd ? 0.028f / rate : 0.004f));
            synth.Silence(samples, gap);
        }

        // A short fade at both ends so the clip starts and stops without a click, then a level that leaves headroom.
        var clip = samples.ToArray();
        int fade = Math.Min(clip.Length / 2, (int)(sampleRate * 0.012f));
        for (int i = 0; i < fade; i++)
        {
            float g = i / (float)fade;
            clip[i] *= g;
            clip[clip.Length - 1 - i] *= g;
        }
        float peak = 0f;
        foreach (float v in clip) peak = MathF.Max(peak, MathF.Abs(v));
        if (peak > 0f)
        {
            float scale = 0.72f / peak;
            for (int i = 0; i < clip.Length; i++) clip[i] *= scale;
        }
        return clip;
    }

    /// <summary>How long a line takes to say, in seconds, without making the sound.</summary>
    public static float EstimateSeconds(string text, VoiceProfile voice)
    {
        var syllables = Syllabify(text);
        if (syllables.Count > MaxSyllables) syllables.RemoveRange(MaxSyllables, syllables.Count - MaxSyllables);
        float seconds = 0;
        float pace = syllables.Count > 24 ? 1f + (syllables.Count - 24) / 32f : 1f;
        foreach (var s in syllables) seconds += (0.098f * 1.2f + 0.05f) / (Math.Max(0.4f, voice.Rate) * pace) + s.PauseAfterMs / 1000f;
        return seconds;
    }

    // ------------------------------------------------------------------------------------------------ the text

    private static int HashOf(string s)
    {
        int h = 17;
        foreach (char c in s) h = h * 31 + c;
        return h;
    }

    /// <summary>Breaks text into syllables: each word by its vowels, with its consonants, its stress and the pause after it.</summary>
    internal static List<Syllable> Syllabify(string text)
    {
        var result = new List<Syllable>();
        int i = 0;
        while (i < text.Length)
        {
            // A word: letters and apostrophes.
            while (i < text.Length && !char.IsLetter(text[i])) i++;
            int start = i;
            while (i < text.Length && (char.IsLetter(text[i]) || text[i] == '\'' || text[i] == '’')) i++;
            if (i == start) break;
            string word = text[start..i].ToLowerInvariant().Replace("'", "").Replace("’", "");

            // What follows: punctuation decides the pause and the way the voice ends.
            int pause = 0, ending = 0;
            int j = i;
            while (j < text.Length && !char.IsLetter(text[j]) && text[j] != ' ') j++;
            string after = text[i..j];
            if (after.Contains('?')) { pause = 340; ending = 1; }
            else if (after.Contains('!')) { pause = 320; ending = 2; }
            else if (after.Contains('.') || after.Contains('…')) pause = 330;
            else if (after.Contains('—') || after.Contains('–') || after.Contains(" - ")) pause = 230;
            else if (after.Contains(',') || after.Contains(';') || after.Contains(':')) pause = 170;

            var syllables = SyllablesOfWord(word);
            for (int s = 0; s < syllables.Count; s++)
            {
                var syl = syllables[s];
                bool lastOfWord = s == syllables.Count - 1;
                result.Add(syl with
                {
                    Stressed = s == 0 && (syllables.Count > 1 || word.Length > 3),
                    WordEnd = lastOfWord,
                    PauseAfterMs = lastOfWord ? pause : 0,
                    Ending = lastOfWord ? ending : 0,
                });
            }
        }
        return result;
    }

    private static bool IsVowel(char c) => c is 'a' or 'e' or 'i' or 'o' or 'u';

    /// <summary>A letter that sounds as a vowel here: a, e, i, o, u, and y anywhere but at the start of a word ("lovely", "my").</summary>
    private static bool VowelAt(string w, int p) => IsVowel(w[p]) || (w[p] == 'y' && p > 0);

    /// <summary>The syllables of one lower-case word, by its vowel groups. Silent trailing e is dropped; "y" counts as a vowel when there is none.</summary>
    private static List<Syllable> SyllablesOfWord(string word)
    {
        var list = new List<Syllable>();
        if (word.Length == 0) return list;

        string w = word;
        if (w.Length > 2 && w.EndsWith('e') && !IsVowel(w[^2]) && w.Any(c => IsVowel(c) && c != w[^1])) w = w[..^1];
        if (!w.Any(IsVowel)) w = w.Replace('y', 'i');
        if (!w.Any(IsVowel)) return [new Syllable(Onset.None, ' ', false, 'u', false, true, 0, 0, ' ')];

        int p = 0;
        while (p < w.Length)
        {
            // The consonants before this vowel group.
            int c0 = p;
            while (p < w.Length && !VowelAt(w, p)) p++;
            string consonants = w[c0..p];
            if (p >= w.Length)
            {
                // Trailing consonants belong to the last syllable as its tail.
                if (list.Count > 0) list[^1] = list[^1] with { Tail = consonants.Length > 0 ? consonants[^1] : ' ' };
                break;
            }

            // The vowel group and the quality it gets.
            int v0 = p;
            while (p < w.Length && VowelAt(w, p)) p++;
            string group = w[v0..p];
            char vowel = VowelOf(group);

            // A single consonant between vowels goes with the next vowel; two or more are split (the first ends this syllable).
            var (onset, place, voiced) = OnsetOf(consonants.Length > 0 ? consonants : "");
            list.Add(new Syllable(onset, place, voiced, vowel, false, false, 0, 0, ' '));
        }
        return list;
    }

    private static char VowelOf(string group) => group switch
    {
        "ee" or "ea" or "ie" or "ei" or "ey" or "ye" => 'i',
        "oo" or "ou" or "ew" or "ue" or "ui" => 'u',
        "ai" or "ay" or "ae" => 'e',
        "oa" or "ow" or "oi" or "oy" or "au" or "aw" => 'o',
        _ => group[0] == 'y' ? 'i' : group[0],
    };

    private static (Onset, char, bool) OnsetOf(string consonants)
    {
        if (consonants.Length == 0) return (Onset.None, ' ', false);
        string c = consonants.Length >= 2 && consonants[^2..] is "sh" or "ch" or "th" or "ph" or "wh" ? consonants[^2..] : consonants[^1..];
        return c switch
        {
            "p" => (Onset.Plosive, 'p', false), "b" => (Onset.Plosive, 'p', true),
            "t" => (Onset.Plosive, 't', false), "d" => (Onset.Plosive, 't', true),
            "k" or "c" or "q" => (Onset.Plosive, 'k', false), "g" => (Onset.Plosive, 'k', true),
            "s" or "x" => (Onset.Fricative, 's', false), "z" => (Onset.Fricative, 's', true),
            "sh" or "ch" or "j" => (Onset.Fricative, 'h', false),
            "f" or "ph" => (Onset.Fricative, 'f', false), "v" => (Onset.Fricative, 'f', true),
            "th" => (Onset.Fricative, 't', false), "h" or "wh" => (Onset.Fricative, 'a', false),
            "m" => (Onset.Nasal, 'm', true), "n" => (Onset.Nasal, 'n', true),
            "l" => (Onset.Liquid, 'l', true), "r" => (Onset.Liquid, 'r', true), "w" => (Onset.Liquid, 'w', true), "y" => (Onset.Liquid, 'y', true),
            _ => (Onset.Fricative, 'f', false),
        };
    }

    // ------------------------------------------------------------------------------------------------ the sound

    /// <summary>
    /// The voice's sound sources and filters: a glottal pulse, three formant resonators and some noise. It keeps its filter state from
    /// one syllable to the next so the sound runs on without clicks.
    /// </summary>
    private sealed class Formants
    {
        private readonly int _rate;
        private readonly VoiceProfile _voice;
        private readonly Rng _rng;
        private float _phase, _vibratoPhase;
        private float _f1 = 500, _f2 = 1500, _f3 = 2500;
        private float _y1a, _y2a, _y1b, _y2b, _y1c, _y2c;
        private float _lastPulse;
        private float _pitchWobble, _ampWobble = 1f, _airBefore;

        public Formants(int rate, VoiceProfile voice, Rng rng)
        {
            _rate = rate;
            _voice = voice;
            _rng = rng;
        }

        private float Rng1() => _rng.NextFloat() * 2f - 1f;

        public void Silence(List<float> output, int samples)
        {
            for (int i = 0; i < samples; i++)
            {
                output.Add(Resonate(0f));
            }
        }

        /// <summary>One vowel sound: a buzz through the formants, gliding from the last vowel's to this one's, at a pitch that moves from start to end.</summary>
        public void Vowel(List<float> output, char vowel, float startHz, float endHz, float seconds, float loudness)
        {
            var (a, b, c) = Vowels[vowel];
            float scale = _voice.FormantScale;
            float nasal = _voice.Nasal;
            // A nasal voice lowers F1 and brings F2 and F3 together a little: a pinched colour.
            float t1 = a * scale * (1f - 0.18f * nasal), t2 = b * scale * (1f - 0.08f * nasal), t3 = c * scale * (1f - 0.04f * nasal);
            int n = Math.Max(8, (int)(seconds * _rate));
            int attack = Math.Min(n / 3, (int)(_rate * 0.012f));
            int release = Math.Min(n / 2, (int)(_rate * 0.03f));
            float glide = 0.035f * _rate;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float hz = startHz + (endHz - startHz) * t;

                // Vibrato on the long vowels, and a roughness that wobbles pitch and loudness a little.
                float vibrato = _voice.VibratoCents * 0.000578f * Dsp.Sin(_vibratoPhase) * MathF.Min(1f, i / (0.12f * _rate));
                _vibratoPhase += 5.3f / _rate;
                if (_vibratoPhase >= 1f) _vibratoPhase -= 1f;
                if (i % 24 == 0)
                {
                    _pitchWobble += (Rng1() * 0.025f * _voice.Roughness - _pitchWobble) * 0.35f;
                    _ampWobble += ((1f - 0.45f * _voice.Roughness * (_rng.NextFloat())) - _ampWobble) * 0.5f;
                }
                float f0 = hz * (1f + vibrato + _pitchWobble);

                // The formants glide towards the vowel's.
                float k = MathF.Min(1f, 1f / glide * 4f);
                _f1 += (t1 - _f1) * k; _f2 += (t2 - _f2) * k; _f3 += (t3 - _f3) * k;

                float source = Pulse(f0) * (1f - 0.55f * _voice.Breathiness) + Rng1() * 0.22f * _voice.Breathiness;
                float env = 1f;
                if (i < attack) env = i / (float)attack;
                else if (i > n - release) env = (n - i) / (float)release;
                env *= 0.92f + 0.08f * (1f - t);
                float air = Rng1();
                float hiss = _voice.Breathiness * 0.20f * (air - _airBefore) * env * loudness;
                _airBefore = air;
                output.Add(Resonate(source * env * loudness * _ampWobble) + hiss);
            }
        }

        /// <summary>The consonant before a vowel: a burst, a hiss, a hum, or a glide.</summary>
        public void Onset(List<float> output, Syllable s, float rate)
        {
            switch (s.Onset)
            {
                case Speech.Onset.Plosive:
                {
                    Silence(output, (int)(_rate * 0.012f));
                    float lo = s.Place switch { 'p' => 600f, 't' => 3800f, _ => 1900f };
                    Noise(output, (int)(_rate * 0.014f / rate), lo, 1.1f, s.Voiced ? 0.33f : 0.55f, formantColoured: false);
                    break;
                }
                case Speech.Onset.Fricative:
                {
                    float centre = s.Place switch { 's' => 6200f, 'h' => 3200f, 'f' => 4200f, 't' => 5200f, _ => 1800f };
                    float amount = s.Place switch { 's' => 0.36f, 'h' => 0.36f, 'f' => 0.2f, 't' => 0.24f, _ => 0.28f };
                    Noise(output, (int)(_rate * 0.060f / rate), centre, s.Place == 'f' || s.Place == 'a' ? 0.5f : 0.9f, amount, formantColoured: s.Place == 'a');
                    break;
                }
                case Speech.Onset.Nasal:
                    Hum(output, (int)(_rate * 0.042f / rate), s.Place == 'm' ? 250f : 270f, s.Place == 'm' ? 1000f : 1450f);
                    break;
                case Speech.Onset.Liquid:
                {
                    var (f1, f2) = s.Place switch { 'l' => (360f, 1050f), 'r' => (340f, 1350f), 'w' => (300f, 700f), _ => (280f, 2150f) };
                    Hum(output, (int)(_rate * 0.034f / rate), f1, f2);
                    break;
                }
            }
        }

        /// <summary>The sound a word ends on: a small hiss for s, a tiny click for t, a hum for n or m.</summary>
        public void Tail(List<float> output, Syllable s, float rate)
        {
            if (!s.WordEnd) return;
            switch (s.Tail)
            {
                case 's' or 'z' or 'x':
                    Noise(output, (int)(_rate * 0.04f / rate), 6200f, 0.9f, 0.2f, formantColoured: false);
                    break;
                case 't' or 'd' or 'k' or 'p' or 'c':
                    Noise(output, (int)(_rate * 0.012f / rate), 3000f, 1.1f, 0.2f, formantColoured: false);
                    break;
                case 'n' or 'm':
                    Hum(output, (int)(_rate * 0.03f / rate), 260f, 1200f);
                    break;
                case 'h' or 'f' or 'v':
                    Noise(output, (int)(_rate * 0.03f / rate), 4200f, 0.5f, 0.14f, formantColoured: false);
                    break;
            }
        }

        private void Hum(List<float> output, int samples, float f1, float f2)
        {
            float scale = _voice.FormantScale;
            float basePitch = _voice.PitchHz;
            float glide = 0.02f * _rate;
            for (int i = 0; i < samples; i++)
            {
                float k = MathF.Min(1f, 1f / glide * 4f);
                _f1 += (f1 * scale - _f1) * k; _f2 += (f2 * scale - _f2) * k; _f3 += (2400f * scale - _f3) * k;
                float env = MathF.Min(1f, MathF.Min(i, samples - 1 - i) / (0.008f * _rate));
                output.Add(Resonate(Pulse(basePitch * (1f + _pitchWobble)) * 0.55f * env));
            }
        }

        private void Noise(List<float> output, int samples, float centreHz, float q, float amount, bool formantColoured)
        {
            // A band of noise: a two-pole band-pass on white noise, centred where this consonant hisses.
            float w = 2f * MathF.PI * Math.Clamp(centreHz * (formantColoured ? 1f : Math.Clamp(_voice.FormantScale, 0.9f, 1.1f)), 200f, _rate * 0.45f) / _rate;
            float alpha = MathF.Sin(w) / (2f * Math.Max(0.3f, q));
            float b0 = alpha, b2 = -alpha, a0 = 1f + alpha, a1 = -2f * MathF.Cos(w), a2 = 1f - alpha;
            float x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < samples; i++)
            {
                float x = Rng1();
                float y = (b0 * x + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                float env = MathF.Min(1f, MathF.Min(i, samples - 1 - i) / (0.003f * _rate)) * MathF.Exp(-1.2f * i / Math.Max(1, samples));
                float v = y * amount * 3.2f * env;
                output.Add(formantColoured ? Resonate(v * 0.8f) : Resonate(0f) + v);
            }
        }

        /// <summary>The buzz of the vocal cords: a pulse that rises slowly and closes fast (richer in harmonics than a sine), as its slope.</summary>
        private float Pulse(float hz)
        {
            _phase += hz / _rate;
            if (_phase >= 1f) _phase -= 1f;
            const float open = 0.62f;
            float g;
            if (_phase < open * 0.62f) g = 0.5f * (1f - MathF.Cos(MathF.PI * _phase / (open * 0.62f)));
            else if (_phase < open) g = MathF.Cos(MathF.PI * 0.5f * (_phase - open * 0.62f) / (open * 0.38f));
            else g = 0f;
            float slope = g - _lastPulse;      // the sound that leaves the lips is the slope of the flow
            _lastPulse = g;
            return slope * 14f;
        }

        /// <summary>Three resonators in a row (F1, F2, F3) and a fixed fourth for brightness.</summary>
        private float Resonate(float x)
        {
            float y = Resonator(x, _f1, 80f + _f1 * 0.05f, ref _y1a, ref _y2a);
            y = Resonator(y, _f2, 100f + _f2 * 0.05f, ref _y1b, ref _y2b);
            y = Resonator(y, _f3, 140f + _f3 * 0.05f, ref _y1c, ref _y2c);
            return Dsp.Flush(y);
        }

        private float Resonator(float x, float hz, float bandwidth, ref float y1, ref float y2)
        {
            float f = Math.Clamp(hz, 90f, _rate * 0.45f);
            float r = MathF.Exp(-MathF.PI * bandwidth / _rate);
            float c = -r * r;
            float b = 2f * r * MathF.Cos(2f * MathF.PI * f / _rate);
            float a = 1f - b - c;
            float y = a * x + b * y1 + c * y2;
            y2 = y1;
            y1 = y;
            return y;
        }
    }
}
