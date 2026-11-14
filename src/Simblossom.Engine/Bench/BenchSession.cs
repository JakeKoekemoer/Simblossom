using Simblossom.Contracts;
using Simblossom.Domain.Bench;

namespace Simblossom.Engine;

/// <summary>What the App reads each frame while the farmer sits: the scene's own clock, whether the rest bar is full and the thought showing now.</summary>
public sealed record BenchView(string BenchId, float SecondsSat, bool Full, string? ThoughtId = null, string? ThoughtText = null);

/// <summary>
/// SB-25 to SB-29: one sit on one bench. Everything that happens while sitting (timers, thoughts, visitors, chimes, the buff) is
/// decided here from the seconds the App's animation clock supplies, so it can be tested with a fake clock. The App only draws.
/// </summary>
public sealed class BenchSession
{
    private readonly BenchRules _rules;
    private readonly Func<ThoughtDef?> _pickThought;
    private readonly Action<IGameEvent> _raise;
    private bool _thoughtDone;
    private float _thoughtShownAt;
    private ThoughtDef? _thought;

    public BenchSession(string benchId, BenchRules rules, Func<ThoughtDef?> pickThought, Action<IGameEvent> raise)
    {
        BenchId = benchId;
        _rules = rules;
        _pickThought = pickThought;
        _raise = raise;
    }

    public string BenchId { get; }

    public float SecondsSat { get; private set; }

    public bool Full { get; private set; }

    public void Tick(float seconds, bool full)
    {
        SecondsSat += seconds;
        Full = full;

        // SB-27: one thought a sit, a couple of seconds in, on screen for a few seconds.
        if (!_thoughtDone && SecondsSat >= _rules.ThoughtDelaySeconds)
        {
            _thoughtDone = true;
            if (_pickThought() is { } t)
            {
                _thought = t;
                _thoughtShownAt = SecondsSat;
                _raise(new ThoughtShown(t.Id, t.Text));
            }
        }
        if (_thought is not null && SecondsSat >= _thoughtShownAt + _rules.ThoughtShowSeconds) _thought = null;
    }

    public BenchView View => new(BenchId, SecondsSat, Full, _thought?.Id, _thought?.Text);
}
