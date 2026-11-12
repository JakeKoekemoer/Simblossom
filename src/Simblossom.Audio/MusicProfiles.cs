namespace Simblossom.Audio;

/// <summary>
/// One place's music, as data (Appendix 3.9): the key, the tempo, the instruments, and what to hear in the air.
/// A profile never changes; the composer turns it into a looping score.
/// </summary>
public sealed record MusicProfile(
    MusicPlace Place,
    string Name,
    int RootMidi,
    int[] Scale,
    bool Minor,
    int TempoBpm,
    int[] ChordSteps,
    string PadPatch,
    string BassPatch,
    string MelodyPatch,
    bool Pulse,
    bool Bells,
    float MelodyDensity,
    float ReverbWet,
    AmbienceStyle? Ambience);

/// <summary>The six places of Simblossom (Appendix 3.9).</summary>
public static class MusicProfiles
{
    private static readonly int[] MajorPentatonic = [0, 2, 4, 7, 9];
    private static readonly int[] MinorPentatonic = [0, 3, 5, 7, 10];

    /// <summary>Soft birdsong: a few high glassy chirps now and then over a quiet bed of air.</summary>
    private static readonly AmbienceStyle Birdsong = new()
    {
        BedHz = 420f,
        BedLevel = 0.08f,
        BedFloor = 0.04f,
        Events =
        [
            new AmbientEvent { Patch = Patches.GlassChime, Midis = [96, 98, 100, 103], MinGapSeconds = 7f, MaxGapSeconds = 16f, MinVelocity = 0.10f, MaxVelocity = 0.2f, HoldMs = 70f, GlideSemis = 3f, GlideMs = 60f, Pan = 0.7f },
        ],
    };

    private static readonly AmbienceStyle Breeze = new() { BedHz = 380f, BedLevel = 0.07f, BedFloor = 0.04f };

    /// <summary>Farm: C major pentatonic, 72 BPM, soft pluck and warm pad, light birdsong.</summary>
    public static MusicProfile Farm { get; } = new(MusicPlace.Farm, "Farm", 60, MajorPentatonic, false, 72, [0, 9, 5, 7],
        Patches.WarmPad.Id, Patches.SoftBass.Id, Patches.SoftPluck.Id, Pulse: false, Bells: false, MelodyDensity: 0.55f, ReverbWet: 0.26f, Birdsong);

    /// <summary>Village: F major, 80 BPM, wooden marimba.</summary>
    public static MusicProfile Village { get; } = new(MusicPlace.Village, "Village", 65, MajorPentatonic, false, 80, [0, 7, 9, 5],
        Patches.WarmPad.Id, Patches.SoftBass.Id, Patches.WoodenMarimba.Id, Pulse: false, Bells: false, MelodyDensity: 0.65f, ReverbWet: 0.22f, Breeze);

    /// <summary>Market: G major, 92 BPM, plucks with a light percussion pulse.</summary>
    public static MusicProfile Market { get; } = new(MusicPlace.Market, "Market", 67, MajorPentatonic, false, 92, [0, 5, 7, 5],
        Patches.WarmPad.Id, Patches.SoftBass.Id, Patches.BrightPluck.Id, Pulse: true, Bells: false, MelodyDensity: 0.75f, ReverbWet: 0.2f, null);

    /// <summary>Evening: E-flat major, 60 BPM, pad and bell (End of day, and the intro's last page).</summary>
    public static MusicProfile Evening { get; } = new(MusicPlace.Evening, "Evening", 63, MajorPentatonic, false, 60, [0, 9, 5, 0],
        Patches.WarmPad.Id, Patches.SoftBass.Id, Patches.RoundBell.Id, Pulse: false, Bells: true, MelodyDensity: 0.4f, ReverbWet: 0.34f, Breeze);

    /// <summary>Intro city: A minor pentatonic, 66 BPM, muted.</summary>
    public static MusicProfile IntroCity { get; } = new(MusicPlace.IntroCity, "The Last Commute", 57, MinorPentatonic, true, 66, [0, 8, 5, 7],
        Patches.WarmPad.Id, Patches.SoftBass.Id, Patches.WoodNote.Id, Pulse: false, Bells: false, MelodyDensity: 0.35f, ReverbWet: 0.3f, null);

    /// <summary>Finale: C major, 70 BPM, the full arrangement.</summary>
    public static MusicProfile Finale { get; } = new(MusicPlace.Finale, "A Different Kind of Success", 60, MajorPentatonic, false, 70, [0, 5, 9, 7],
        Patches.WarmPad.Id, Patches.SoftBass.Id, Patches.SoftPluck.Id, Pulse: false, Bells: true, MelodyDensity: 0.8f, ReverbWet: 0.3f, Birdsong);

    public static IReadOnlyList<MusicProfile> All { get; } = [Farm, Village, Market, Evening, IntroCity, Finale];

    public static MusicProfile For(MusicPlace place) => All.First(p => p.Place == place);
}
