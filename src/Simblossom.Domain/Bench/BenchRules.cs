namespace Simblossom.Domain.Bench;

/// <summary>The camera while sitting: the zoom step it eases to and how long that takes (SB-25).</summary>
public sealed record BenchCameraRules(float Zoom, float EaseSeconds);

/// <summary>SB-34: one level of the cottage bench: points of rest a second, and whether the bell-flowers, the visitors and the rested buff come with it.</summary>
public sealed record BenchLevelRules(int RestPerSecond, bool Chimes, bool Visitors, bool Rested);

/// <summary>Everything numeric about the bench moments (content/bench.json): SB-25 to SB-30.</summary>
public sealed record BenchRules
{
    public BenchCameraRules Camera { get; init; } = new(0.8f, 0.6f);

    /// <summary>The HUD fades out over this long when the farmer sits (instant with Reduced effects).</summary>
    public float HudFadeSeconds { get; init; } = 0.15f;

    /// <summary>SB-27: a thought appears this long after sitting, stays this long, and never repeats any of the last few shown.</summary>
    public float ThoughtDelaySeconds { get; init; } = 2f;
    public float ThoughtShowSeconds { get; init; } = 6f;
    public int ThoughtsRemembered { get; init; } = 5;

    /// <summary>SB-29: stay seated this long after the bar is full and the next few tool actions cost nothing.</summary>
    public float RestedAfterSeconds { get; init; } = 10f;
    public int RestedCharges { get; init; } = 3;
    public string RestedText { get; init; } = "You feel properly rested.";

    public ChimeRules Chimes { get; init; } = new();

    /// <summary>SB-34: what each level of the cottage bench gives (index 0 is internal level 1, the Tree stump seat).</summary>
    public IReadOnlyList<BenchLevelRules> Levels { get; init; } = [new(15, true, true, true), new(15, true, true, true), new(15, true, true, true)];

    /// <summary>The rules of a bench level (internal 1 to 3); anything outside that range uses the nearest.</summary>
    public BenchLevelRules ForLevel(int level) => Levels[Math.Clamp(level, 1, Levels.Count) - 1];

    /// <summary>The top level: today's bench. Garden benches and the village bench always use it.</summary>
    public BenchLevelRules Top => Levels[^1];

    public VisitorRules Visitors { get; init; } = new();

    public static BenchRules Empty { get; } = new();
}

/// <summary>SB-26: five bell-flowers and the three tubes of a Wind chime; the echo, the ducking and the bend (content/bench.json "chimes").</summary>
public sealed record ChimeRules
{
    public int Flowers { get; init; } = 5;
    public int Tubes { get; init; } = 3;
    /// <summary>The echo comes this long after the last tap, if at least <see cref="EchoMinNotes"/> notes were played; it replays the last <see cref="EchoBuffer"/>.</summary>
    public float EchoDelaySeconds { get; init; } = 2f;
    public int EchoMinNotes { get; init; } = 3;
    public int EchoBuffer { get; init; } = 8;
    public float EchoVolume { get; init; } = 0.5f;
    /// <summary>The music ducks to this fraction for this long after each tap.</summary>
    public float DuckGain { get; init; } = 0.5f;
    public float DuckSeconds { get; init; } = 1.5f;
    public float BendSeconds { get; init; } = 0.3f;
    /// <summary>The gap between notes of the echo.</summary>
    public int EchoStepMs { get; init; } = 220;
}

/// <summary>One small animal that may come to a bench (SB-28). It comes in the listed seasons, from this farmhouse level, to the listed kinds of bench ("cottage", "garden", "village").</summary>
public sealed record VisitorDef(string Id, string Name, IReadOnlyList<Calendar.Season> Seasons, int MinFarmhouse, IReadOnlyList<string> Benches, string Text);

/// <summary>SB-28: four seconds into a sit, one roll; 40 percent a visitor comes, chosen evenly among those allowed.</summary>
public sealed record VisitorRules
{
    public float DelaySeconds { get; init; } = 4f;
    public int ChancePercent { get; init; } = 40;
    public IReadOnlyList<VisitorDef> Kinds { get; init; } = [];
    /// <summary>How long the tap reaction lasts (the App animates it).</summary>
    public float ReactSeconds { get; init; } = 1.2f;

    public VisitorDef? Find(string id) => Kinds.FirstOrDefault(v => v.Id == id);
}
