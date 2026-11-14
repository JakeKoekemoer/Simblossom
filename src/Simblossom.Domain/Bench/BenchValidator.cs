using Simblossom.Domain.Content;

namespace Simblossom.Domain.Bench;

/// <summary>Checks content/bench.json (and, as the bench tasks arrive, bench-thoughts.json).</summary>
public static class BenchValidator
{
    public static IReadOnlyList<string> Validate(GameContent content)
    {
        var errors = new List<string>();
        const string file = "bench.json";
        var b = content.Bench;
        if (b.Camera.Zoom <= 0 || b.Camera.Zoom > 3) errors.Add($"{file}: camera.zoom must be above 0 and at most 3.");
        if (b.Camera.EaseSeconds < 0 || b.Camera.EaseSeconds > 5) errors.Add($"{file}: camera.easeSeconds must be 0 to 5.");
        if (b.HudFadeSeconds < 0 || b.HudFadeSeconds > 5) errors.Add($"{file}: hudFadeSeconds must be 0 to 5.");
        return errors;
    }
}
