namespace Simblossom.Domain.Bench;

/// <summary>The camera while sitting: the zoom step it eases to and how long that takes (SB-25).</summary>
public sealed record BenchCameraRules(float Zoom, float EaseSeconds);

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

    public ChimeRules Chimes { get; init; } = new();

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
