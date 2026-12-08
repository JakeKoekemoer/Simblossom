namespace Simblossom.Audio;

/// <summary>The small sounds of the game (Appendix 3.9). Each is a quiet cue, written in C and moved into the current key.</summary>
public enum Sound
{
    Tap,
    PanelOpen,
    PanelClose,
    PlopIn,
    PlopOut,
    DirtPuff,
    Watering,
    HarvestPick,
    Coins,
    Error,
    Toast,
    Footstep,
    Door,
    HenCluck,
    PageTurn,
    SitStand,
    // Pond fishing (SB-15)
    FishCast,
    BobberPlop,
    FishBite,
    ReelTick,
    FishSlip,
    CatchCommon,
    CatchRare,
    CatchLegendary,
    // The bench (SB-30)
    SitDown,
    StandUp,
    RobinChirp,
    CatPurr,
    HedgehogRustle,
    // The kitchen, the Inn and the sprinklers (0.2.0)
    Cooking,
    SendDish,
    StarEarned,
    Sprinklers,
}

/// <summary>The cues for every <see cref="Sound"/>. Nothing here is ever harsh: errors are a soft low tone.</summary>
public static class Sfx
{
    private static CueNote Note(InstrumentPatch patch, float midi, float delayMs, float durationMs, float velocity,
        float pan = 0f, float gain = 1f, bool transposes = true, float glideSemis = 0f, float glideMs = 0f) =>
        new()
        {
            Patch = patch, Midi = midi, DelayMs = delayMs, DurationMs = durationMs, Velocity = velocity,
            Pan = pan, Gain = gain, Transposes = transposes, GlideSemis = glideSemis, GlideMs = glideMs,
        };

    // General MIDI instruments the tonal sounds are played on.
    private const int Celesta = 8, Glockenspiel = 9, Marimba = 12, OrchestralHarp = 46, Kalimba = 108;

    /// <summary>A note on a sampled instrument.</summary>
    private static CueNote On(int program, float midi, float delayMs, float durationMs, float velocity) =>
        new() { Program = program, Midi = midi, DelayMs = delayMs, DurationMs = durationMs, Velocity = velocity };

    private static CueNote Noise(InstrumentPatch patch, float delayMs, float durationMs, float fromHz, float toHz, float velocity, float gain = 1f, float pan = 0f) =>
        new()
        {
            Patch = patch, Hz = 440f, DelayMs = delayMs, DurationMs = durationMs, Velocity = velocity, Gain = gain, Pan = pan,
            NoiseFromHz = fromHz, NoiseToHz = toHz, NoiseSweepMs = durationMs, Transposes = false,
        };

    private static readonly Dictionary<Sound, SfxCue> Cues = new()
    {
        [Sound.Tap] = new() { Name = "tap", Sampled = [On(Marimba, 86f, 0, 60, 0.42f)], Notes = [Note(Patches.Tick, 86f, 0, 45, 0.55f, gain: 0.9f), Note(Patches.PureTone, 79f, 0, 70, 0.12f, gain: 0.7f)] },
        [Sound.PanelOpen] = new() { Name = "panel-open", Sampled = [On(OrchestralHarp, 72f, 0, 200, 0.4f), On(OrchestralHarp, 79f, 80, 300, 0.42f)], Notes = [Note(Patches.SoftPluck, 72f, 0, 130, 0.36f), Note(Patches.SoftPluck, 79f, 80, 200, 0.38f)] },
        [Sound.PanelClose] = new() { Name = "panel-close", Sampled = [On(OrchestralHarp, 79f, 0, 180, 0.36f), On(OrchestralHarp, 72f, 80, 280, 0.36f)], Notes = [Note(Patches.SoftPluck, 79f, 0, 120, 0.32f), Note(Patches.SoftPluck, 72f, 80, 190, 0.32f)] },
        [Sound.PlopIn] = new() { Name = "plop-in", Notes = [Note(Patches.Bloop, 64f, 0, 200, 0.4f, glideSemis: 7f, glideMs: 120f), Note(Patches.Tick, 90f, 70, 40, 0.18f)] },
        [Sound.PlopOut] = new() { Name = "plop-out", Notes = [Note(Patches.Bloop, 71f, 0, 220, 0.38f, glideSemis: -9f, glideMs: 160f)] },
        [Sound.DirtPuff] = new() { Name = "dirt-puff", Notes = [Noise(Patches.AirNoise, 0, 180, 900f, 350f, 0.5f, gain: 0.8f), Note(Patches.Thump, 43f, 0, 120, 0.32f, transposes: false)] },
        [Sound.Watering] = new() { Name = "watering", Notes = [Noise(Patches.AirNoise, 0, 520, 2400f, 1500f, 0.34f, gain: 0.7f), Note(Patches.PureTone, 91f, 120, 120, 0.1f, gain: 0.5f)] },
        [Sound.HarvestPick] = new() { Name = "harvest-pick", Sampled = [On(Kalimba, 72f, 0, 160, 0.55f), On(Kalimba, 76f, 70, 160, 0.55f), On(Kalimba, 79f, 140, 320, 0.6f)], Notes = [Note(Patches.BrightPluck, 72f, 0, 110, 0.5f), Note(Patches.BrightPluck, 76f, 70, 110, 0.5f), Note(Patches.BrightPluck, 79f, 140, 200, 0.55f)] },
        [Sound.Coins] = new() { Name = "coins", Sampled = [On(Glockenspiel, 84f, 0, 200, 0.45f), On(Glockenspiel, 91f, 90, 320, 0.48f)], Notes = [Note(Patches.RoundBell, 84f, 0, 160, 0.4f), Note(Patches.RoundBell, 91f, 90, 240, 0.42f, gain: 0.9f)] },
        [Sound.Error] = new() { Name = "error", Sampled = [On(Marimba, 50f, 0, 100, 0.5f), On(Marimba, 48f, 100, 140, 0.42f)], Notes = [Note(Patches.WoodNote, 50f, 0, 90, 0.4f, gain: 0.8f), Note(Patches.WoodNote, 48f, 100, 110, 0.32f, gain: 0.8f)] },
        [Sound.Toast] = new() { Name = "toast", Sampled = [On(Celesta, 88f, 0, 260, 0.4f)], Notes = [Note(Patches.GlassChime, 88f, 0, 160, 0.3f), Note(Patches.PureTone, 95f, 70, 140, 0.12f, gain: 0.6f)] },
        [Sound.Footstep] = new() { Name = "footstep", Notes = [Note(Patches.Tick, 55f, 0, 40, 0.2f, gain: 0.5f, transposes: false)] },
        [Sound.Door] = new() { Name = "door", Notes = [Note(Patches.WoodNote, 45f, 0, 160, 0.46f, gain: 0.9f), Noise(Patches.AirNoise, 30, 140, 700f, 300f, 0.3f, gain: 0.6f)] },
        [Sound.HenCluck] = new() { Name = "hen-cluck", Notes = [Noise(Patches.AirNoise, 0, 60, 1800f, 1100f, 0.5f, gain: 0.8f), Noise(Patches.AirNoise, 90, 60, 1700f, 1000f, 0.45f, gain: 0.8f), Noise(Patches.AirNoise, 190, 90, 2000f, 1200f, 0.4f, gain: 0.7f)] },
        [Sound.PageTurn] = new() { Name = "page-turn", Notes = [Noise(Patches.AirNoise, 0, 200, 3200f, 1200f, 0.34f, gain: 0.7f)] },
        // SB-15: the pond. A whoosh, a plop, two high plucks for the bite, a ratchet tick, the soft low error tone for a slip, and a rising arpeggio
        // for the catch: three notes, a fourth for a Rare, and a six-note bell fanfare for the Legendary that dips the music to 40 percent for 3 s.
        [Sound.FishCast] = new() { Name = "fish-cast", Notes = [Noise(Patches.AirNoise, 0, 380, 700f, 2800f, 0.42f, gain: 0.8f), Note(Patches.PureTone, 79f, 250, 120, 0.08f, gain: 0.4f)] },
        [Sound.BobberPlop] = new() { Name = "bobber-plop", Notes = [Note(Patches.Bloop, 62f, 0, 190, 0.38f, glideSemis: 5f, glideMs: 110f), Note(Patches.Tick, 88f, 60, 40, 0.16f)] },
        [Sound.FishBite] = new() { Name = "fish-bite", Sampled = [On(Marimba, 91f, 0, 90, 0.55f), On(Marimba, 96f, 95, 140, 0.57f)], Notes = [Note(Patches.BrightPluck, 91f, 0, 70, 0.42f), Note(Patches.BrightPluck, 96f, 95, 110, 0.44f)] },
        [Sound.ReelTick] = new() { Name = "reel-tick", Notes = [Note(Patches.Tick, 74f, 0, 35, 0.3f, gain: 0.7f, transposes: false)] },
        [Sound.FishSlip] = new() { Name = "fish-slip", Sampled = [On(Marimba, 50f, 0, 100, 0.5f), On(Marimba, 48f, 100, 140, 0.42f)], Notes = [Note(Patches.WoodNote, 50f, 0, 90, 0.4f, gain: 0.8f), Note(Patches.WoodNote, 48f, 100, 110, 0.32f, gain: 0.8f)] },
        [Sound.CatchCommon] = new() { Name = "catch-common", Sampled = [On(Glockenspiel, 72f, 0, 220, 0.46f), On(Glockenspiel, 76f, 120, 220, 0.46f), On(Glockenspiel, 79f, 240, 380, 0.5f)], Notes = [Note(Patches.RoundBell, 72f, 0, 200, 0.42f), Note(Patches.RoundBell, 76f, 120, 200, 0.42f), Note(Patches.RoundBell, 79f, 240, 320, 0.46f)] },
        [Sound.CatchRare] = new() { Name = "catch-rare", Sampled = [On(Glockenspiel, 72f, 0, 220, 0.46f), On(Glockenspiel, 76f, 120, 220, 0.46f), On(Glockenspiel, 79f, 240, 260, 0.5f), On(Celesta, 84f, 360, 500, 0.5f)], Notes = [Note(Patches.RoundBell, 72f, 0, 200, 0.42f), Note(Patches.RoundBell, 76f, 120, 200, 0.42f), Note(Patches.RoundBell, 79f, 240, 220, 0.46f), Note(Patches.GlassChime, 84f, 360, 420, 0.46f)] },
        [Sound.CatchLegendary] = new()
        {
            Name = "catch-legendary", Sampled = [On(Glockenspiel, 72f, 0, 300, 0.5f), On(Glockenspiel, 76f, 130, 300, 0.5f), On(Glockenspiel, 79f, 260, 300, 0.52f), On(Celesta, 84f, 390, 360, 0.54f), On(Celesta, 88f, 540, 400, 0.54f), On(Glockenspiel, 91f, 700, 620, 0.58f), On(OrchestralHarp, 60f, 700, 900, 0.5f), On(OrchestralHarp, 67f, 760, 900, 0.46f)], DuckDb = 7.96f, DuckMs = 3000f,
            Notes = [Note(Patches.RoundBell, 72f, 0, 260, 0.46f), Note(Patches.RoundBell, 76f, 130, 260, 0.46f), Note(Patches.RoundBell, 79f, 260, 260, 0.48f),
                     Note(Patches.GlassChime, 84f, 390, 300, 0.5f), Note(Patches.GlassChime, 88f, 540, 340, 0.5f), Note(Patches.RoundBell, 91f, 700, 520, 0.54f)],
        },
        // SB-30: the bench. A soft cushion of filtered noise to sit and to stand; the robin's two high plucks; the cat's purr as a low filtered-noise
        // tremolo; the hedgehog's rustle as a few short, uneven bursts. The butterfly makes no sound.
        [Sound.SitDown] = new() { Name = "sit-down", Notes = [Noise(Patches.AirNoise, 0, 200, 900f, 380f, 0.26f, gain: 0.55f), Note(Patches.Thump, 45f, 0, 150, 0.16f, transposes: false)] },
        [Sound.StandUp] = new() { Name = "stand-up", Notes = [Noise(Patches.AirNoise, 0, 170, 380f, 1000f, 0.4f, gain: 0.8f)] },
        [Sound.RobinChirp] = new() { Name = "robin-chirp", Notes = [Note(Patches.BrightPluck, 93f, 0, 70, 0.36f), Note(Patches.BrightPluck, 98f, 95, 120, 0.38f)] },
        [Sound.CatPurr] = new()
        {
            Name = "cat-purr",
            Notes = Enumerable.Range(0, 10).Select(i => Noise(Patches.AirNoise, i * 75f, 62f, 420f, 260f, 0.6f, gain: 1f)).ToArray(),
        },
        [Sound.HedgehogRustle] = new()
        {
            Name = "hedgehog-rustle",
            Notes = new[] { 0f, 110f, 190f, 330f, 420f }.Select((at, i) => Noise(Patches.AirNoise, at, 70f + (i % 2) * 25f, 2600f - i * 120f, 1500f, 0.4f, gain: 0.7f)).ToArray(),
        },
        // 0.2.0: a lid and a simmer for a dish; a small send-off; a bright pair of chimes for stars; soft ticks of water for the sprinklers.
        [Sound.Cooking] = new() { Name = "cooking", Sampled = [On(Marimba, 60f, 0, 120, 0.46f), Noise(Patches.AirNoise, 60, 420, 1300f, 700f, 0.28f, gain: 0.6f), On(Glockenspiel, 79f, 380, 320, 0.4f)], Notes = [Note(Patches.WoodNote, 60f, 0, 90, 0.34f), Noise(Patches.AirNoise, 60, 420, 1300f, 700f, 0.28f, gain: 0.6f), Note(Patches.RoundBell, 79f, 380, 260, 0.34f)] },
        [Sound.SendDish] = new() { Name = "send-dish", Sampled = [On(OrchestralHarp, 72f, 0, 220, 0.44f), On(OrchestralHarp, 76f, 110, 220, 0.44f), On(Glockenspiel, 84f, 230, 380, 0.46f)], Notes = [Note(Patches.SoftPluck, 72f, 0, 150, 0.4f), Note(Patches.SoftPluck, 76f, 110, 150, 0.4f), Note(Patches.RoundBell, 84f, 230, 300, 0.42f)] },
        [Sound.StarEarned] = new() { Name = "star-earned", Sampled = [On(Glockenspiel, 84f, 0, 300, 0.48f), On(Glockenspiel, 91f, 140, 520, 0.52f)], Notes = [Note(Patches.GlassChime, 84f, 0, 220, 0.44f), Note(Patches.GlassChime, 91f, 140, 420, 0.48f), Note(Patches.PureTone, 96f, 260, 260, 0.12f, gain: 0.6f)] },
        [Sound.Sprinklers] = new()
        {
            Name = "sprinklers",
            Notes = Enumerable.Range(0, 7).Select(i => Noise(Patches.AirNoise, i * 130f, 90f, 3000f, 1800f, 0.55f, gain: 0.9f, pan: i % 2 == 0 ? -0.3f : 0.3f)).ToArray(),
        },
        [Sound.SitStand] = new() { Name = "sit-stand", Notes = [Note(Patches.Thump, 45f, 0, 160, 0.3f, transposes: false), Noise(Patches.AirNoise, 0, 120, 500f, 250f, 0.2f, gain: 0.5f)] },
    };

    public static SfxCue For(Sound sound) => Cues[sound];

    public static IReadOnlyCollection<SfxCue> All => Cues.Values;

    /// <summary>Semitones to move a cue written in C into a profile's key, never by more than half an octave.</summary>
    public static float KeyShift(int rootMidi) => ((rootMidi % 12) + 18) % 12 - 6;
}
