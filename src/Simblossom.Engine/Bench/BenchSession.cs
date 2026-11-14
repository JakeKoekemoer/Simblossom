namespace Simblossom.Engine;

/// <summary>What the App reads each frame while the farmer sits: the scene's own clock and whether the rest bar is full.</summary>
public sealed record BenchView(string BenchId, float SecondsSat, bool Full);

/// <summary>
/// SB-25 to SB-29: one sit on one bench. Everything that happens while sitting (timers, thoughts, visitors, chimes, the buff) is
/// decided here from the seconds the App's animation clock supplies, so it can be tested with a fake clock. The App only draws.
/// </summary>
public sealed class BenchSession
{
    public BenchSession(string benchId) => BenchId = benchId;

    public string BenchId { get; }

    public float SecondsSat { get; private set; }

    public bool Full { get; private set; }

    public void Tick(float seconds, bool full)
    {
        SecondsSat += seconds;
        Full = full;
    }

    public BenchView View => new(BenchId, SecondsSat, Full);
}
