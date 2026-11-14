namespace Simblossom.Domain.Bench;

/// <summary>The camera while sitting: the zoom step it eases to and how long that takes (SB-25).</summary>
public sealed record BenchCameraRules(float Zoom, float EaseSeconds);

/// <summary>Everything numeric about the bench moments (content/bench.json): SB-25 to SB-30.</summary>
public sealed record BenchRules
{
    public BenchCameraRules Camera { get; init; } = new(0.8f, 0.6f);

    /// <summary>The HUD fades out over this long when the farmer sits (instant with Reduced effects).</summary>
    public float HudFadeSeconds { get; init; } = 0.15f;

    public static BenchRules Empty { get; } = new();
}
