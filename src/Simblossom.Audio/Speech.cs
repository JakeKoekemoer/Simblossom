namespace Simblossom.Audio;

/// <summary>
/// Who is talking, as numbers: how high their voice sits, how far it moves, how bright or hollow it sounds, how fast they talk
/// and how much their voice rises and falls. Nothing here is a recording; <see cref="Speech"/> calculates the sound.
/// </summary>
/// <param name="PitchHz">The middle of their speaking pitch.</param>
/// <param name="PitchRangeSemitones">How far the voice moves between its lowest and highest vowel.</param>
/// <param name="Brightness">0 to 1: a dark, mellow tone or a bright, clear one (how strong the upper harmonics are).</param>
/// <param name="Hollow">0 to 1: a woody, hollow tone (weaker even harmonics, like a clarinet) rather than a full one.</param>
/// <param name="Rate">Syllables per second, relative: 1 is average, 1.25 brisk, 0.8 slow.</param>
/// <param name="VibratoCents">A slow waver on long syllables.</param>
/// <param name="Expression">1 is average: how much the voice lifts on stressed syllables and questions.</param>
/// <param name="Softness">0 to 1: how gently each syllable starts (0 crisp, 1 very soft).</param>
public sealed record VoiceProfile(
    string Id,
    float PitchHz,
    float PitchRangeSemitones,
    float Brightness,
    float Hollow,
    float Rate,
    float VibratoCents,
    float Expression,
    float Softness = 0.5f);

/// <summary>The voices of Simblossom: nine neighbours and the farmer. The narrator and letters are not spoken.</summary>
public static class Voices
{
    /// <summary>Warm, low and unhurried: the shopkeeper who has heard everything first.</summary>
    public static readonly VoiceProfile Shopkeeper = new("shopkeeper", 140, 4.0f, 0.35f, 0.25f, 0.90f, 6, 0.9f, 0.6f);

    /// <summary>Bright and warm, with a lilt.</summary>
    public static readonly VoiceProfile CafeOwner = new("cafe_owner", 250, 6.0f, 0.60f, 0.00f, 1.00f, 12, 1.25f, 0.5f);

    /// <summary>Quick and crisp: a cook with sixty lunches to get out.</summary>
    public static readonly VoiceProfile SchoolCook = new("school_cook", 215, 4.0f, 0.70f, 0.10f, 1.25f, 3, 1.0f, 0.2f);

    /// <summary>Soft, slow and mellow: someone who talks to people who are listening hard.</summary>
    public static readonly VoiceProfile CareWorker = new("care_worker", 235, 5.0f, 0.30f, 0.30f, 0.84f, 9, 1.0f, 0.9f);

    /// <summary>Low, clear and brisk, like someone used to being on the road.</summary>
    public static readonly VoiceProfile DeliveryDriver = new("delivery_driver", 125, 4.0f, 0.55f, 0.00f, 1.12f, 3, 0.9f, 0.3f);

    /// <summary>Slow, woody and a little wavering: the neighbour who has been farming for decades.</summary>
    public static readonly VoiceProfile NeighbouringGrower = new("neighbouring_grower", 155, 3.5f, 0.30f, 0.50f, 0.80f, 16, 0.85f, 0.7f);

    /// <summary>Bright and very expressive: opinions, with feeling.</summary>
    public static readonly VoiceProfile MarketRegular = new("market_regular", 200, 8.0f, 0.85f, 0.00f, 1.05f, 8, 1.5f, 0.3f);

    /// <summary>Warm and low, taking their time over the good words.</summary>
    public static readonly VoiceProfile Chef = new("chef", 108, 6.0f, 0.70f, 0.10f, 0.92f, 7, 1.3f, 0.4f);

    /// <summary>Deep, gravelly and unhurried: someone who has been telling people which end of the pick to hold for thirty years.</summary>
    public static readonly VoiceProfile Foreman = new("foreman", 95, 4.5f, 0.40f, 0.20f, 0.76f, 5, 0.9f, 0.4f);

    /// <summary>The player's voice when the farmer is a woman.</summary>
    public static readonly VoiceProfile FarmerWoman = new("farmer_woman", 225, 5.0f, 0.50f, 0.10f, 1.00f, 5, 1.0f, 0.5f);

    /// <summary>The player's voice when the farmer is a man.</summary>
    public static readonly VoiceProfile FarmerMan = new("farmer_man", 135, 5.0f, 0.50f, 0.10f, 1.00f, 5, 1.0f, 0.5f);

    /// <summary>The player's voice when the farmer is non-binary: in between.</summary>
    public static readonly VoiceProfile FarmerNonBinary = new("farmer_nb", 180, 5.0f, 0.50f, 0.10f, 1.00f, 5, 1.0f, 0.5f);

    public static IReadOnlyList<VoiceProfile> All { get; } =
        [Shopkeeper, CafeOwner, SchoolCook, CareWorker, DeliveryDriver, NeighbouringGrower, MarketRegular, Chef, Foreman, FarmerWoman, FarmerMan, FarmerNonBinary];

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
        "chef" => Chef,
        "farmer" => ForFarmer(farmerFace),
        _ => null,
    };

    public static VoiceProfile ForFarmer(string face) => face switch { "man" => FarmerMan, "nb" => FarmerNonBinary, _ => FarmerWoman };
}

/// <summary>
/// Calculates a character's voice for a line of text. It is the sing-song babble of an invented language, not speech: every syllable
/// of the text becomes one soft, clear note, so a line sounds like someone humming the shape of the sentence. The words keep their
/// rhythm and stress, commas and full stops give pauses, a question lifts at the end and a statement falls. The same text with the
/// same voice always gives the same sound.
///
/// How a syllable is made (second version, 13 Nov: the first used buzzing pulses, ringing filters and bursts of noise for the
/// consonants, and came out as a garbled mess): the voice is only ever a sum of pure tones, the harmonics of one pitch, exactly like
/// the instruments of the music. The vowel decides which harmonics are strong ("ee" bright, "oh" dark) and nudges the pitch (an "ee"
/// sits higher than an "oo"); a consonant is a short dip in loudness, never a hiss or a click; pitch and loudness always glide, so
/// nothing ever jumps. There is no noise anywhere in it.
/// </summary>
public static class Speech
{
    /// <summary>The most syllables spoken for a line; a longer line is spoken to this point and trails off.</summary>
    public const int MaxSyllables = 28;

    /// <summary>The highest harmonic the voice ever sounds, so it stays soft (and nothing can alias).</summary>
    private const float TopHz = 4200f;

    private const int MaxHarmonics = 32;

    // Where each vowel's colour sits (Hz): its two strongest regions, and how far it nudges the pitch (in units of the voice's range).
    private static readonly Dictionary<char, (float F1, float F2, float Step)> Vowels = new()
    {
        ['a'] = (750, 1200, 0.00f),
        ['e'] = (500, 1900, 0.22f),
        ['i'] = (300, 2300, 0.45f),
        ['o'] = (500, 850, -0.30f),
        ['u'] = (330, 800, -0.50f),
    };

    internal enum Onset { None, Plosive, Fricative, Nasal, Liquid }

    internal readonly record struct Syllable(Onset Onset, char Place, bool Voiced, char Vowel, bool Stressed, bool WordEnd, int PauseAfterMs, int Ending, char Tail);

    /// <summary>One syllable as it will be sung: a dip for its consonant, the note, and the silence after a word or sentence.</summary>
    private readonly record struct Note(float DipSeconds, float DipLevel, float DipDull, float Seconds, float StartSemis, float EndSemis, char Vowel, float Loudness, float GapSeconds, bool Long);

    /// <summary>Renders <paramref name="text"/> in a voice as mono samples in -1..1, or an empty array when there is nothing to say.</summary>
    public static float[] Render(string text, VoiceProfile voice, int sampleRate = 44100)
    {
        var notes = Plan(text, voice, out bool cut);
        if (notes.Count == 0) return [];

        var clip = Sing(notes, voice, sampleRate);

        // A line longer than the cap trails off; every clip starts and stops without a click and leaves headroom.
        if (cut)
        {
            int trail = Math.Min(clip.Length, (int)(sampleRate * 0.35f));
            for (int i = 0; i < trail; i++) clip[clip.Length - trail + i] *= 1f - i / (float)trail;
        }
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
        var notes = Plan(text, voice, out _);
        float seconds = 0;
        for (int i = 0; i < notes.Count; i++) seconds += notes[i].DipSeconds + notes[i].Seconds + (i < notes.Count - 1 ? notes[i].GapSeconds : TailSeconds);
        return seconds;
    }

    /// <summary>The quiet moment kept after the last note so its release is never cut.</summary>
    private const float TailSeconds = 0.07f;

    /// <summary>Turns the text into the notes to sing: lengths, pitches (in semitones from the voice's middle), loudness and pauses.</summary>
    private static List<Note> Plan(string text, VoiceProfile voice, out bool cut)
    {
        var syllables = Syllabify(text);
        cut = syllables.Count > MaxSyllables;
        if (cut) syllables.RemoveRange(MaxSyllables, syllables.Count - MaxSyllables);
        var notes = new List<Note>(syllables.Count);
        if (syllables.Count == 0) return notes;

        var rng = new Rng(HashOf(text) ^ HashOf(voice.Id));

        // A long line is said a little faster, so even the longest takes about as long to say as to read.
        float pace = syllables.Count > 18 ? 1f + (syllables.Count - 18) / 40f : 1f;
        float rate = Math.Max(0.4f, voice.Rate) * pace;
        float range = voice.PitchRangeSemitones;
        float drift = 0f;            // the line gently falls as it goes, and starts again after a full stop
        bool wordStart = true;

        for (int i = 0; i < syllables.Count; i++)
        {
            var s = syllables[i];
            bool sentenceEnd = i == syllables.Count - 1 || s.PauseAfterMs >= 250;

            // The pitch: the vowel's place in the voice's range, a lift on the stressed syllable, a small personal wander.
            float semis = Vowels[s.Vowel].Step * range + drift + (rng.NextFloat() - 0.5f) * 0.6f * voice.Expression;
            if (s.Stressed) semis += 1.2f * voice.Expression;
            float end = semis;
            if (s.Ending == 1) end += 4.5f * voice.Expression;                      // a question lifts
            else if (s.Ending == 2) { semis += 1.5f * voice.Expression; end = semis + 0.5f; }     // an exclamation jumps up
            else if (sentenceEnd) end -= 3.0f;                                      // a statement falls
            drift -= 0.18f;
            if (s.PauseAfterMs >= 250) drift = 0f;

            // The consonant in front: a dip in loudness, deeper and longer for a stop than for an "m" or an "l". Never a noise.
            var (dipSeconds, dipLevel, dipDull) = s.Onset switch
            {
                Onset.Plosive => (0.034f, 0.00f, 0.0f),
                Onset.Fricative => (0.030f, 0.10f, 0.0f),
                Onset.Nasal => (0.036f, 0.42f, 1.0f),
                Onset.Liquid => (0.030f, 0.55f, 0.7f),
                _ => (0.016f, 0.72f, 0.0f),
            };
            if (wordStart) dipSeconds = 0f; // a word starts from the silence before it

            float seconds = 0.108f / rate * (s.Stressed ? 1.15f : 1f) * (s.WordEnd ? 1.10f : 1f) * (sentenceEnd ? 1.40f : 1f);
            float loudness = (s.Stressed ? 1f : 0.84f) * (s.Ending == 2 ? 1.1f : 1f) * (sentenceEnd ? 0.9f : 1f);
            float gap = s.PauseAfterMs > 0 ? s.PauseAfterMs / 1000f : s.WordEnd ? 0.050f / rate : 0f;

            notes.Add(new Note(dipSeconds / rate, dipLevel, dipDull, seconds, semis, end, s.Vowel, loudness, gap, sentenceEnd || s.Stressed));
            wordStart = s.WordEnd;
        }
        return notes;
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
    /// Sings the notes: one running pitch whose harmonics are added up, like every instrument of the music. Loudness, pitch and
    /// the strength of each harmonic are all eased towards their targets, so a consonant's dip, a new vowel or a new note never
    /// arrives as a jump. There is no noise source and no filter that could ring.
    /// </summary>
    private static float[] Sing(List<Note> notes, VoiceProfile voice, int rate)
    {
        float total = TailSeconds;
        for (int i = 0; i < notes.Count; i++) total += notes[i].DipSeconds + notes[i].Seconds + (i < notes.Count - 1 ? notes[i].GapSeconds : 0f);
        var output = new float[(int)(total * rate) + 1];

        // Easing speeds. Loudness rises as softly as the voice asks and always falls gently; pitch and colour glide.
        float attack = 1f - MathF.Exp(-1f / ((0.004f + 0.016f * Math.Clamp(voice.Softness, 0f, 1f)) * rate));
        float release = 1f - MathF.Exp(-1f / (0.011f * rate));
        float pitchGlide = 1f - MathF.Exp(-1f / (0.014f * rate));
        const int Block = 32;                                   // the harmonics' strengths are refreshed every 32 samples
        float colourGlide = 1f - MathF.Exp(-Block / (0.022f * rate));

        var target = new float[MaxHarmonics + 1];
        var strength = new float[MaxHarmonics + 1];
        float amp = 0f, ampTarget = 0f, dull = 0f, dullTarget = 0f;
        float semis = notes[0].StartSemis, semisTarget = semis;
        double phase = 0;
        float vibratoPhase = 0f, vibratoDepth = 0f;
        int at = 0;
        char vowel = notes[0].Vowel;

        void Run(int samples, float fromSemis, float toSemis, bool vibrato)
        {
            for (int i = 0; i < samples && at < output.Length; i++, at++)
            {
                semisTarget = fromSemis + (toSemis - fromSemis) * (samples > 1 ? i / (float)(samples - 1) : 1f);
                semis += (semisTarget - semis) * pitchGlide;
                amp += (ampTarget - amp) * (ampTarget > amp ? attack : release);
                dull += (dullTarget - dull) * release;

                // A slow waver that only grows on the longer notes.
                vibratoDepth += ((vibrato && i > 0.07f * rate ? 1f : 0f) - vibratoDepth) * 0.0008f;
                vibratoPhase += 5.4f / rate;
                if (vibratoPhase >= 1f) vibratoPhase -= 1f;
                float cents = voice.VibratoCents * vibratoDepth * Dsp.Sin(vibratoPhase);
                float hz = voice.PitchHz * MathF.Pow(2f, (semis + cents / 100f) / 12f);

                if (at % Block == 0)
                {
                    Colour(target, vowel, hz, voice, dull);
                    for (int h = 1; h <= MaxHarmonics; h++) strength[h] += (target[h] - strength[h]) * colourGlide;
                }

                phase += hz / rate;
                if (phase >= 1) phase -= 1;

                // The harmonics, by the recurrence sin(n x) = 2 cos(x) sin((n-1) x) - sin((n-2) x): one sine and one cosine a sample.
                float x = (float)(2 * Math.PI * phase);
                float s1 = MathF.Sin(x), c2 = 2f * MathF.Cos(x), s0 = 0f, sum = 0f;
                for (int h = 1; h <= MaxHarmonics; h++)
                {
                    if (strength[h] > 1e-5f) sum += strength[h] * s1;
                    float next = c2 * s1 - s0;
                    s0 = s1;
                    s1 = next;
                }
                output[at] = sum * amp;
            }
        }

        // Start with the first vowel's colour already in place (nothing to glide from).
        Colour(strength, vowel, voice.PitchHz * MathF.Pow(2f, semis / 12f), voice, 0f);

        for (int n = 0; n < notes.Count; n++)
        {
            var note = notes[n];

            // The consonant: loudness dips (and an "m" or an "l" goes dull) while the pitch moves to the new note.
            if (note.DipSeconds > 0f)
            {
                ampTarget = note.DipLevel * note.Loudness;
                dullTarget = note.DipDull;
                Run((int)(note.DipSeconds * rate), note.StartSemis, note.StartSemis, false);
            }
            else
            {
                semis = note.StartSemis; // out of a silence the voice simply starts on its note
            }

            // The note itself.
            vowel = note.Vowel;
            ampTarget = note.Loudness;
            dullTarget = 0f;
            Run((int)(note.Seconds * rate), note.StartSemis, note.EndSemis, note.Long);

            // The silence after a word or a sentence (the voice lets go; nothing is cut).
            float gap = n < notes.Count - 1 ? note.GapSeconds : TailSeconds;
            if (gap > 0f)
            {
                ampTarget = 0f;
                Run((int)(gap * rate), note.EndSemis, note.EndSemis, false);
            }
        }
        return output;
    }

    /// <summary>
    /// How strong each harmonic is for a vowel at a pitch: a smooth roll-off (the voice's brightness), lifted gently where the
    /// vowel's colour sits, with the even harmonics held back for a hollow voice. Harmonics above <see cref="TopHz"/> are silent.
    /// The strengths are scaled so every vowel is about as loud as every other.
    /// </summary>
    private static void Colour(float[] strength, char vowel, float hz, VoiceProfile voice, float dull)
    {
        var (f1, f2, _) = Vowels[vowel];
        float slope = 2.1f - 1.2f * Math.Clamp(voice.Brightness, 0f, 1f);
        float even = 1f - 0.75f * Math.Clamp(voice.Hollow, 0f, 1f);
        float energy = 0f;
        for (int h = 1; h <= MaxHarmonics; h++)
        {
            float f = h * hz;
            if (f > TopHz)
            {
                strength[h] = 0f;
                continue;
            }
            float a = (f - f1) / (150f + 0.20f * f1), b = (f - f2) / (240f + 0.10f * f2);
            float lift = 0.22f + 1.0f * MathF.Exp(-0.5f * a * a) + 0.85f * MathF.Exp(-0.5f * b * b);
            float v = MathF.Pow(h, -slope) * lift * (h % 2 == 0 ? even : 1f);
            if (h > 2) v *= 1f - 0.8f * dull;                // a hum ("m", "n", "l") keeps only its lowest tones
            if (f > TopHz * 0.8f) v *= (TopHz - f) / (TopHz * 0.2f); // the top fades out rather than stopping dead
            strength[h] = v;
            energy += v * v;
        }
        float scale = energy > 0f ? 0.5f / MathF.Sqrt(energy) : 0f;
        for (int h = 1; h <= MaxHarmonics; h++) strength[h] *= scale;
    }
}
