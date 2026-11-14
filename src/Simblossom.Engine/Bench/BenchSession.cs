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
    private readonly List<int> _played = [];
    private int _sinceEcho;
    private float _echoTimer = -1;

    public BenchSession(string benchId, BenchRules rules, Func<ThoughtDef?> pickThought, Action<IGameEvent> raise)
    {
        BenchId = benchId;
        _rules = rules;
        _pickThought = pickThought;
        _raise = raise;
    }

    public string BenchId { get; }

    /// <summary>Only the cottage bench has the bell-flowers at its feet (SB-30).</summary>
    public bool HasChimes { get; init; }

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

        // SB-26: call and response. Two seconds after the last tap, with at least three notes played, the last eight come back.
        if (_echoTimer >= 0)
        {
            _echoTimer += seconds;
            if (_echoTimer >= _rules.Chimes.EchoDelaySeconds - 1e-4f)
            {
                _echoTimer = -1;
                if (_sinceEcho >= _rules.Chimes.EchoMinNotes)
                {
                    _sinceEcho = 0;
                    _raise(new ChimeEcho(_played.ToArray()));
                }
            }
        }
    }

    /// <summary>A chime was struck: remembered for the echo (the last few only), the two seconds start over.</summary>
    public void Tap(int index)
    {
        _played.Add(index);
        if (_played.Count > _rules.Chimes.EchoBuffer) _played.RemoveAt(0);
        _sinceEcho++;
        _echoTimer = 0;
        _raise(new ChimeTapped(index));
    }

    public BenchView View => new(BenchId, SecondsSat, Full, _thought?.Id, _thought?.Text);
}
