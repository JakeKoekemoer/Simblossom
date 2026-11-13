namespace Simblossom.Audio;

/// <summary>How a place's band plays under the tune.</summary>
public enum Accompaniment
{
    /// <summary>4/4: a rolling fingerpicked guitar over a walking bass and a soft shaker.</summary>
    FingerPicking,

    /// <summary>3/4: bass on one, accordion chords on two and three (oom-pah-pah).</summary>
    Waltz,

    /// <summary>6/8: strummed guitar, bass and fifth, boot stomps and a clave.</summary>
    Jig,

    /// <summary>3/4, slow: harp arpeggios and a single low bass note a bar.</summary>
    Lullaby,

    /// <summary>4/4, lonely: a felt piano with a syncopated left hand and a ticking clave.</summary>
    Ostinato,

    /// <summary>4/4, full: strummed guitar, stomps, shaker and a held accordion chord.</summary>
    Strum,
}

/// <summary>
/// One place's music, as data: a tune written out, the chords under it, the band that plays it, and what to hear in the air.
/// A profile never changes; the composer turns it into a looping score.
/// </summary>
/// <param name="Scale">The seven notes of the mode, as semitones above <paramref name="RootMidi"/> (major: 0 2 4 5 7 9 11; natural minor: 0 2 3 5 7 8 10).</param>
/// <param name="BeatsPerBar">Beats in a bar: 4 for 4/4, 3 for a waltz, 2 for a jig (a beat is a dotted quarter).</param>
/// <param name="UnitsPerBeat">How many of the shortest written steps (the melody's "units", usually eighth notes) make a beat.</param>
/// <param name="Repeat">How many times the written tune plays before the loop starts again.</param>
/// <param name="Chords">One chord per bar, as Roman numerals: I ii iii IV V vi, or in a minor key i III iv v VI VII.</param>
/// <param name="Melody">
/// The tune, a bar at a time, bars divided by "|": each note is a scale degree 1 to 7 (with "+" an octave up, "-" an octave down)
/// and ":" the number of units it lasts; "r:n" is a rest. A bar's lengths always add up to its units.
/// </param>
/// <param name="LeadShift">Semitones to move the tune up for the instrument that plays it (a music box sits an octave high).</param>
/// <param name="CounterBars">The bars (1-based, "9-12 16") where the counter instrument joins in; empty for none.</param>
/// <param name="Arrangement">
/// How the piece changes as it goes, one letter for every four bars of the whole loop: t the plain tune with the band, q quiet
/// (no percussion, softer), c the counter instrument takes the tune, h the counter instrument plays a third below the tune,
/// o ornamented (grace notes, played out). See <see cref="Composer.ParseArrangement"/>.
/// </param>
public sealed record MusicProfile(
    MusicPlace Place,
    string Name,
    int RootMidi,
    int[] Scale,
    bool Minor,
    int TempoBpm,
    int BeatsPerBar,
    int UnitsPerBeat,
    int Repeat,
    string Chords,
    string Melody,
    int LeadShift,
    Accompaniment Style,
    string LeadPatch,
    string ChordPatch,
    string BassPatch,
    string CounterPatch,
    string CounterBars,
    int CounterShift,
    bool CounterTriad,
    bool Percussion,
    float ReverbWet,
    AmbienceStyle? Ambience,
    string Arrangement = "");

/// <summary>
/// The six places of Simblossom, in the sound of a countryside folk band: whistle, fiddle, accordion, guitar, upright bass, harp,
/// music box and a felt piano, with a shaker, a clave and boot stomps. Each place has its own tune, key, mode, time signature and
/// way of accompanying it. The Farm's tune comes back in the Finale, played by the whole band.
/// </summary>
public static class MusicProfiles
{
    private static readonly int[] Major = [0, 2, 4, 5, 7, 9, 11];
    private static readonly int[] NaturalMinor = [0, 2, 3, 5, 7, 8, 10];

    /// <summary>Soft birdsong: a few high chirps now and then over a quiet bed of air.</summary>
    private static readonly AmbienceStyle Birdsong = new()
    {
        BedHz = 420f,
        BedLevel = 0.07f,
        BedFloor = 0.03f,
        Events =
        [
            new AmbientEvent { Patch = Patches.Chirp, Midis = [88, 91, 93, 96], MinGapSeconds = 6f, MaxGapSeconds = 14f, MinVelocity = 0.14f, MaxVelocity = 0.26f, HoldMs = 60f, GlideSemis = 2f, GlideMs = 50f, Pan = 0.7f },
        ],
    };

    private static readonly AmbienceStyle Breeze = new() { BedHz = 380f, BedLevel = 0.06f, BedFloor = 0.03f };

    // ---- the tunes ---------------------------------------------------------------------------------------------------

    /// <summary>"Morning Dew": sixteen bars in G major (verse, answer, contrasting middle, return). The Finale plays it again.</summary>
    private const string FarmChords = "I IV I V | I IV V I | vi IV I V | I IV V I";

    private const string FarmMelody =
        "5:2 3:1 5:1 6:2 5:2 | 6:2 1+:1 6:1 5:2 3:2 | 5:2 3:1 5:1 6:2 1+:2 | 7:3 6:1 5:4 |" +
        "5:2 3:1 5:1 6:2 5:2 | 6:2 1+:1 6:1 5:2 6:2 | 7:2 6:2 5:2 4:2 | 3:4 1:4 |" +
        "6:2 1+:2 1+:2 7:1 6:1 | 6:2 1+:1 2+:1 1+:2 6:2 | 5:2 3:2 5:2 1+:2 | 2+:3 1+:1 7:2 5:2 |" +
        "5:2 3:1 5:1 6:2 5:2 | 6:2 1+:1 6:1 5:2 3:2 | 7:2 6:1 7:1 2+:2 5:2 | 1+:4 5:2 3:2";

    /// <summary>
    /// Farm: G major, 92 BPM, whistle over fingerpicked guitar, upright bass and a shaker; a fiddle drone in the middle.
    /// The second time through, the fiddle takes the verse, then whistle and fiddle play it in thirds, the whistle ornaments the
    /// middle, and the last four bars are quiet before it all starts again.
    /// </summary>
    public static MusicProfile Farm { get; } = new(MusicPlace.Farm, "Morning Dew", 67, Major, false, 92, 4, 2, 2,
        FarmChords, FarmMelody, 0, Accompaniment.FingerPicking,
        Patches.Whistle.Id, Patches.NylonGuitar.Id, Patches.UprightBass.Id, Patches.Fiddle.Id, "9-12 16", 0, false,
        Percussion: true, ReverbWet: 0.14f, Birdsong, Arrangement: "t t t t | c h o q");

    /// <summary>Village: D major waltz, 112 BPM, fiddle over accordion chords; the second time round a guitar joins.</summary>
    public static MusicProfile Village { get; } = new(MusicPlace.Village, "Market Lane Waltz", 62, Major, false, 112, 3, 2, 2,
        "I I IV V | I vi IV V | I I IV V | I IV V I",
        "5:2 5:1 6:1 5:1 3:1 | 3:2 1:2 3:2 | 4:2 6:1 4:1 2:2 | 5:3 7:1 5:2 |" +
        "5:2 5:1 6:1 5:1 3:1 | 6:2 5:1 6:1 1+:2 | 4:2 2:1 4:1 6:2 | 5:3 3:1 2:2 |" +
        "1+:3 7:1 5:2 | 3:2 5:2 1+:2 | 6:3 5:1 4:2 | 5:2 6:2 7:2 |" +
        "1+:2 5:2 3:2 | 4:2 6:2 2+:2 | 7:2 5:2 2:2 | 1:6",
        0, Accompaniment.Waltz,
        Patches.Fiddle.Id, Patches.Accordion.Id, Patches.UprightBass.Id, Patches.NylonGuitar.Id, "17-32", 0, true,
        Percussion: true, ReverbWet: 0.12f, Breeze, Arrangement: "t t q t | c t h o");

    /// <summary>Market: A major jig in 6/8, 112 BPM, fiddle, strummed guitar, boot stomps and a clave; an accordion joins the second time.</summary>
    public static MusicProfile Market { get; } = new(MusicPlace.Market, "Saturday Jig", 57, Major, false, 112, 2, 3, 3,
        "I I IV V | I I V I | vi IV I V | I IV V I",
        "5:1 5:1 3:1 5:1 1+:1 5:1 | 3:1 3:1 1:1 3:1 5:1 3:1 | 4:1 4:1 6:1 4:1 1+:1 6:1 | 5:1 7:1 2+:1 7:1 5:1 7:1 |" +
        "5:1 5:1 3:1 5:1 1+:1 5:1 | 1+:1 5:1 3:1 5:3 | 7:1 5:1 7:1 2+:3 | 1+:3 3:3 |" +
        "6:1 6:1 1+:1 6:1 3+:1 1+:1 | 4:1 4:1 6:1 4:1 1+:1 6:1 | 5:1 3:1 5:1 1+:3 | 2+:2 1+:1 7:1 5:1 7:1 |" +
        "5:1 5:1 3:1 5:1 1+:1 5:1 | 6:1 6:1 4:1 6:1 1+:1 6:1 | 7:1 7:1 5:1 7:1 2+:1 7:1 | 1+:3 5:3",
        12, Accompaniment.Jig,
        Patches.Fiddle.Id, Patches.NylonGuitar.Id, Patches.UprightBass.Id, Patches.Accordion.Id, "17-32", -12, true,
        Percussion: true, ReverbWet: 0.10f, null, Arrangement: "t t q t | h t c o | t h o q");

    /// <summary>Evening: F major lullaby in 3/4, 58 BPM, a music box over a harp.</summary>
    public static MusicProfile Evening { get; } = new(MusicPlace.Evening, "Lullaby for the Field", 65, Major, false, 58, 3, 2, 2,
        "I IV I V | I IV V I | vi IV I V | I IV V I",
        "3:2 5:2 3:2 | 4:2 6:2 4:2 | 3:2 5:2 1+:2 | 2+:3 7:1 5:2 |" +
        "3:2 5:2 3:2 | 4:2 6:2 1+:2 | 7:2 5:2 2:2 | 1:6 |" +
        "6:2 1+:2 6:2 | 4:2 6:2 4:2 | 5:2 3:2 5:2 | 7:2 5:2 7:2 |" +
        "3:2 5:2 1+:2 | 6:2 4:2 6:2 | 7:2 5:2 2:2 | 1:6",
        12, Accompaniment.Lullaby,
        Patches.MusicBox.Id, Patches.Harp.Id, Patches.UprightBass.Id, Patches.Whistle.Id, "", 0, false,
        Percussion: false, ReverbWet: 0.2f, Breeze, Arrangement: "t t t t | o c t q");

    /// <summary>Intro city: A minor, 4/4, 66 BPM, a lonely felt piano over a ticking clave.</summary>
    public static MusicProfile IntroCity { get; } = new(MusicPlace.IntroCity, "The Last Commute", 57, NaturalMinor, true, 66, 4, 2, 1,
        "i VI III VII | i VI III VII | i VI III VII | i VI III VII",
        "5:2 r:2 3:2 r:2 | 4:2 r:1 3:1 4:4 | 5:3 3:1 r:4 | 2:2 r:2 7:4 |" +
        "5:2 r:2 3:2 5:2 | 6:2 5:1 4:1 3:4 | 5:3 3:1 2:4 | 2:2 3:2 1:4 |" +
        "1+:2 r:2 5:2 r:2 | 6:2 5:1 6:1 4:4 | 3:3 5:1 r:4 | 2:2 r:2 7:4 |" +
        "5:2 r:2 3:2 5:2 | 6:2 5:1 4:1 3:4 | 5:3 3:1 2:4 | 2:2 3:2 1:4",
        12, Accompaniment.Ostinato,
        Patches.FeltPiano.Id, Patches.FeltPiano.Id, Patches.UprightBass.Id, Patches.Fiddle.Id, "", 0, false,
        Percussion: true, ReverbWet: 0.16f, null, Arrangement: "t t c q");

    /// <summary>Finale: the Farm's tune again in G major, 84 BPM, played by the whole band: fiddle, strummed guitar, stomps and a held accordion.</summary>
    public static MusicProfile Finale { get; } = new(MusicPlace.Finale, "A Different Kind of Success", 67, Major, false, 84, 4, 2, 2,
        FarmChords, FarmMelody, 0, Accompaniment.Strum,
        Patches.Fiddle.Id, Patches.NylonGuitar.Id, Patches.UprightBass.Id, Patches.Accordion.Id, "1-32", -12, true,
        Percussion: true, ReverbWet: 0.16f, Birdsong, Arrangement: "t t t t | h o c t");

    public static IReadOnlyList<MusicProfile> All { get; } = [Farm, Village, Market, Evening, IntroCity, Finale];

    public static MusicProfile For(MusicPlace place) => All.First(p => p.Place == place);
}
