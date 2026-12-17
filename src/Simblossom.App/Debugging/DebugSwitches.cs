using Simblossom.Engine;

namespace Simblossom.App.Debugging;

/// <summary>
/// Two speed-ups for testing, set from the Debug menu or the adb debug commands (<c>instantmove on|off</c>, <c>animations on|off</c>).
/// Instant move: every walk lands at once and its job runs straight away. Animations off: no effects, fades, token walks or crowd
/// scenes, no pause before a scene, and the fishing cast and wait take no time. Neither is saved; both last until the app restarts.
/// Only test builds (SB_HOOKS) can switch them on; a Play build always reads false.
/// </summary>
public static class DebugSwitches
{
#if SB_HOOKS
    public static bool InstantMove { get; private set; }

    public static bool NoAnimations { get; private set; }

    /// <summary>Raised on the main thread after either switch changes.</summary>
    public static event Action? Changed;

    public static void Set(bool? instantMove = null, bool? noAnimations = null)
    {
        InstantMove = instantMove ?? InstantMove;
        NoAnimations = noAnimations ?? NoAnimations;
        Changed?.Invoke();
    }

    /// <summary>Copies the switches onto a game (a new or loaded game starts with them as they are).</summary>
    public static void ApplyTo(GameSession? session)
    {
        if (session is null) return;
        session.DebugInstantMove = InstantMove;
        session.DebugNoWaits = NoAnimations;
    }
#else
    public static bool InstantMove => false;

    public static bool NoAnimations => false;

    public static void ApplyTo(GameSession? session) { }
#endif
}
