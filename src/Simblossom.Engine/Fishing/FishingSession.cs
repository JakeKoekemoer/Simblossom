using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;

namespace Simblossom.Engine.Fishing;

/// <summary>What one cast needs from the farm: the day, the rod, the pace and the "fishing" random stream.</summary>
public sealed record FishingContext(Season Season, WeatherKind Weather, int RodLevel, bool Relaxed, bool ReducedEffects, Pcg32 Rng, FishLuck Luck = default);

/// <summary>
/// SB-10: cast, wait, bite, reel. Idle, Casting, Waiting, Bite, Reeling, then the fish is caught or slips away and it is Idle again.
/// Advanced by <see cref="Tick"/> with elapsed seconds from the App's animation clock; there is no real clock in here.
/// The fish is rolled at the moment of the bite; the reel never changes it (the same rule as the market scene).
/// </summary>
public sealed class FishingSession(FishRules rules, Action<IGameEvent> raise)
{
    private const double Epsilon = 1e-6;
    private const double SubStepMs = 40;

    private readonly MinigameRules _m = rules.Minigame;
    private FishingContext? _ctx;
    private double _timerMs;
    private int _waitMs;
    private int _windowMs;

    // reeling
    private Pcg32? _reelRng;
    private MarkerRules _marker = new(0, 0, 0);
    private float _markerY, _markerTarget, _markerSpeed;
    private double _markerHoldMs;
    private float _zoneY, _zoneVelocity, _zoneHeight;
    private float _progress;
    private double _zeroMs;
    private bool _holding;

    public FishingPhase Phase { get; private set; } = FishingPhase.Idle;

#if SB_HOOKS
    /// <summary>Test builds only (the Debug "Animations off" switch): the cast and the wait take no time. The bite window is unchanged.</summary>
    public bool NoWaits { get; set; }
#else
    private static bool NoWaits => false;
#endif

    public bool Active => Phase != FishingPhase.Idle;

    /// <summary>The fish rolled at the bite (null before the bite and after the catch). The reel never changes it.</summary>
    public FishInstance? Rolled { get; private set; }

    public FishingSnapshot Snapshot => Phase switch
    {
        FishingPhase.Idle => FishingSnapshot.Idle,
        FishingPhase.Casting => FishingSnapshot.Idle with { Phase = Phase, CastProgress = (float)Math.Clamp(1 - _timerMs / _m.CastMs, 0, 1), Relaxed = _ctx!.Relaxed },
        FishingPhase.Waiting => FishingSnapshot.Idle with { Phase = Phase, CastProgress = 1, Relaxed = _ctx!.Relaxed },
        FishingPhase.Bite => FishingSnapshot.Idle with { Phase = Phase, CastProgress = 1, BiteRemainingMs = (int)Math.Round(Math.Max(0, _timerMs)), Relaxed = _ctx!.Relaxed },
        _ => new FishingSnapshot(Phase, 1, 0, _markerY, _zoneY, _zoneHeight, _progress, _holding, _ctx!.Relaxed),
    };

    /// <summary>Casts the line. Ignored while a cast is already out.</summary>
    public void Cast(FishingContext context)
    {
        if (Active) return;
        _ctx = context;
        var rod = rules.Rod(context.RodLevel);
        int reduction = (rod?.BiteWaitReductionMs ?? 0) + (context.Weather == WeatherKind.Rain ? _m.RainWaitReductionMs : 0);
        int baseWait = context.Rng.Range(_m.WaitMinMs, _m.WaitMaxMs);
        _waitMs = Math.Max(_m.WaitFloorMs, baseWait - reduction);
        _windowMs = (context.Relaxed ? _m.BiteWindowRelaxedMs : _m.BiteWindowClassicMs) + (rod?.BiteWindowBonusMs ?? 0);
        Rolled = null;
        _holding = false;
        Phase = FishingPhase.Casting;
        _timerMs = _m.CastMs;
        if (NoWaits) _timerMs = _waitMs = 0;
        raise(new CastStarted());
    }

    /// <summary>The player taps in the bite window: the fish is on.</summary>
    public bool TapBite()
    {
        if (Phase != FishingPhase.Bite) return false;
        BeginReel();
        return true;
    }

    public void HoldReel(bool held)
    {
        if (Phase == FishingPhase.Reeling) _holding = held;
    }

    /// <summary>Reels in quietly (back button, a tap on the world). Only before a fish is on.</summary>
    public bool Interrupt()
    {
        if (Phase is not (FishingPhase.Casting or FishingPhase.Waiting or FishingPhase.Bite)) return false;
        Phase = FishingPhase.Idle;
        Rolled = null;
        raise(new FishingStopped());
        return true;
    }

    /// <summary>Puts the line away in any phase, even with a fish on (the player has left the farm): the fish gets off, nothing is lost or kept.</summary>
    public bool Abandon()
    {
        if (Phase == FishingPhase.Idle) return false;
        Phase = FishingPhase.Idle;
        Rolled = null;
        raise(new FishingStopped());
        return true;
    }

    /// <summary>Moves the line on by this many seconds. One phase change per call, so the windows are exactly as long as the content says.</summary>
    public void Tick(float seconds)
    {
        if (seconds <= 0 || Phase == FishingPhase.Idle) return;
        double ms = seconds * 1000.0;

        switch (Phase)
        {
            case FishingPhase.Casting:
                _timerMs -= ms;
                if (_timerMs <= Epsilon)
                {
                    Phase = FishingPhase.Waiting;
                    _timerMs = _waitMs;
                }
                break;

            case FishingPhase.Waiting:
                _timerMs -= ms;
                if (_timerMs <= Epsilon) BeginBite();
                break;

            case FishingPhase.Bite:
                _timerMs -= ms;
                if (_timerMs <= Epsilon)
                {
                    Phase = FishingPhase.Idle;
                    Rolled = null;
                    raise(new BiteMissed());
                    raise(new ToastEvent("It got away. Cast again."));
                }
                break;

            case FishingPhase.Reeling:
                while (ms > Epsilon && Phase == FishingPhase.Reeling)
                {
                    double step = Math.Min(ms, SubStepMs);
                    ReelStep(step);
                    ms -= step;
                }
                break;
        }
    }

    private void BeginBite()
    {
        var c = _ctx!;
        Rolled = FishRoller.Roll(rules, c.Season, c.Weather, c.RodLevel, c.Rng, c.Luck);
        Phase = FishingPhase.Bite;
        _timerMs = _windowMs;
        raise(new BiteStarted());
    }

    private void BeginReel()
    {
        var c = _ctx!;
        var fish = Rolled!;
        var tier = rules.Find(fish.SpeciesId)!.Tier;
        _marker = _m.Markers[tier];
        _reelRng = Pcg32.Seeded(fish.ReelSeed, 1);

        float zoneScale = c.ReducedEffects ? _m.ReducedZoneScalePercent / 100f : 1f;
        _zoneHeight = Math.Min(0.95f, _m.ZoneHeightPerMille / 1000f * zoneScale);
        _zoneY = _zoneHeight / 2;
        _zoneVelocity = 0;
        _markerSpeed = _marker.SpeedPerMillePerSecond / 1000f * (c.ReducedEffects ? _m.ReducedMarkerSpeedPercent / 100f : 1f);
        _markerY = 0.5f;
        _markerTarget = NextTarget();
        _markerHoldMs = 0;
        _progress = _m.StartProgressPercent / 100f;
        _zeroMs = 0;
        _holding = false;
        Phase = FishingPhase.Reeling;
        raise(new ReelStarted());
    }

    private float NextTarget() => _reelRng!.NextInt(1001) / 1000f;

    private void ReelStep(double stepMs)
    {
        float dt = (float)(stepMs / 1000.0);

        // The fish marker: drifts to a place, holds, chooses another.
        if (_markerHoldMs > 0)
        {
            _markerHoldMs -= stepMs;
            if (_markerHoldMs <= 0) _markerTarget = NextTarget();
        }
        else
        {
            float move = _markerSpeed * dt, gap = _markerTarget - _markerY;
            if (Math.Abs(gap) <= move)
            {
                _markerY = _markerTarget;
                _markerHoldMs = _reelRng!.Range(_marker.HoldMinMs, _marker.HoldMaxMs);
                if (_markerHoldMs <= 0) _markerTarget = NextTarget();
            }
            else _markerY += Math.Sign(gap) * move;
        }

        // The catch zone: eases towards rising while held and falling when released, never past the ends and never overshooting.
        float targetVelocity = _holding ? _m.ZoneRisePerMillePerSecond / 1000f : -_m.ZoneFallPerMillePerSecond / 1000f;
        _zoneVelocity += (targetVelocity - _zoneVelocity) * (1f - MathF.Exp(-(float)stepMs / _m.ZoneEaseMs));
        _zoneY += _zoneVelocity * dt;
        float low = _zoneHeight / 2, high = 1 - _zoneHeight / 2;
        if (_zoneY <= low) { _zoneY = low; _zoneVelocity = Math.Max(0, _zoneVelocity); }
        else if (_zoneY >= high) { _zoneY = high; _zoneVelocity = Math.Min(0, _zoneVelocity); }

        // Progress: fills inside the zone, drains outside it (not at all when Relaxed, so a fish always lands).
        bool relaxed = _ctx!.Relaxed;
        bool inside = Math.Abs(_markerY - _zoneY) <= _zoneHeight / 2;
        float drain = (relaxed ? _m.DrainPercentPerSecondRelaxed : _m.DrainPercentPerSecondClassic) / 100f;
        _progress += (inside ? _m.FillPercentPerSecond / 100f : -drain) * dt;
        _progress = Math.Clamp(_progress, 0f, 1f);

        if (_progress >= 1f)
        {
            Land();
            return;
        }

        if (!relaxed && _progress <= 0f)
        {
            _zeroMs += stepMs;
            if (_zeroMs >= _m.SlipMs)
            {
                Phase = FishingPhase.Idle;
                Rolled = null;
                raise(new FishSlipped());
                raise(new ToastEvent("It slipped away."));
            }
        }
        else _zeroMs = 0;
    }

    private void Land()
    {
        var f = Rolled!;
        Phase = FishingPhase.Idle;
        Rolled = null;
        raise(new FishCaught(f.SpeciesId, f.LengthCm, f.Colour.H, f.Colour.S, f.Colour.L, f.PatternSeed));
    }
}
