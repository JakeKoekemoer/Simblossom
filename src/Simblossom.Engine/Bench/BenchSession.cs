using Simblossom.Contracts;
using Simblossom.Domain.Bench;

namespace Simblossom.Engine;

/// <summary>What the App reads each frame while the farmer sits: the scene's own clock, whether the rest bar is full and the thought showing now.</summary>
public sealed record BenchView(string BenchId, float SecondsSat, bool Full, string? ThoughtId = null, string? ThoughtText = null,
    string? VisitorId = null, float VisitorAge = 0, bool VisitorReacting = false, float AnchorX = 0, float AnchorY = 0, bool HasChimes = false);

/// <summary>
/// SB-25 to SB-29: one sit on one bench. Everything that happens while sitting (timers, thoughts, visitors, chimes, the buff) is
/// decided here from the seconds the App's animation clock supplies, so it can be tested with a fake clock. The App only draws.
/// </summary>
public sealed class BenchSession
{
    private readonly BenchRules _rules;
    private readonly Func<ThoughtDef?> _pickThought;
    private readonly Action<IGameEvent> _raise;
    private readonly Func<string?> _rollVisitor;
    private readonly Func<bool> _grantRested;
    private float _fullFor;
    private bool _restedDone;
    private bool _visitorRolled;
    private string? _visitor;
    private float _visitorArrivedAt = -1, _reactUntil = -1;
    private bool _thoughtDone;
    private float _thoughtShownAt;
    private ThoughtDef? _thought;
    private readonly List<int> _played = [];
    private int _sinceEcho;
    private float _echoTimer = -1;

    public BenchSession(string benchId, BenchRules rules, Func<ThoughtDef?> pickThought, Func<string?> rollVisitor, Func<bool> grantRested, Action<IGameEvent> raise)
    {
        _grantRested = grantRested;
        _rollVisitor = rollVisitor;
        BenchId = benchId;
        _rules = rules;
        _pickThought = pickThought;
        _raise = raise;
    }

    public string BenchId { get; }

    /// <summary>Only the cottage bench has the bell-flowers at its feet (SB-30).</summary>
    public bool HasChimes { get; init; }

    /// <summary>SB-34: points of rest a second on this bench.</summary>
    public int RestPerSecond { get; init; } = 15;

    /// <summary>Where this bench's seat is (the visitors' places are offsets from it).</summary>
    public float AnchorX { get; init; }
    public float AnchorY { get; init; }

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

        // SB-29: stay seated ten seconds after the bar is full and the farmer is rested. Once a sit; never while one is still active.
        if (full) _fullFor += seconds;
        if (!_restedDone && _fullFor >= _rules.RestedAfterSeconds - 1e-4f)
        {
            _restedDone = true;
            if (_grantRested())
            {
                _thoughtDone = true; // the rested line is the thought of this sit
                _thought = new ThoughtDef("rested", _rules.RestedText);
                _thoughtShownAt = SecondsSat;
                _raise(new ThoughtShown("rested", _rules.RestedText));
            }
        }

        // SB-28: one roll for a visitor, a few seconds in. Never more than one a sit.
        if (!_visitorRolled && SecondsSat >= _rules.Visitors.DelaySeconds)
        {
            _visitorRolled = true;
            if (_rollVisitor() is { } id) Arrive(id);
        }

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

    private void Arrive(string id)
    {
        _visitor = id;
        _visitorArrivedAt = SecondsSat;
        _raise(new VisitorArrived(id));
    }

    /// <summary>Debug builds and tests: a visitor comes now (and no roll is made later this sit).</summary>
    public bool ForceVisitor(string id)
    {
        if (_rules.Visitors.Find(id) is null || _visitor is not null) return false;
        _visitorRolled = true;
        Arrive(id);
        return true;
    }

    /// <summary>The visitor reacts to a tap. Returns its id, or null when there is none.</summary>
    public string? TapVisitor()
    {
        if (_visitor is null) return null;
        _reactUntil = SecondsSat + _rules.Visitors.ReactSeconds;
        return _visitor;
    }

    /// <summary>The farmer stood up: the visitor leaves.</summary>
    public void End()
    {
        if (_visitor is { } id) _raise(new VisitorLeft(id));
        _visitor = null;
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

    public BenchView View => new(BenchId, SecondsSat, Full, _thought?.Id, _thought?.Text,
        _visitor, _visitor is null ? 0 : SecondsSat - _visitorArrivedAt, _visitor is not null && SecondsSat < _reactUntil, AnchorX, AnchorY, HasChimes);
}
