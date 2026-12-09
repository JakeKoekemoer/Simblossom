using Simblossom.Contracts;

namespace Simblossom.App.Services;

/// <summary>
/// The player's settings (Appendix D "Settings", SPEC §3.12). Kept on the device with MAUI Preferences so they
/// also apply on the title screen, before any farm is loaded. Every change takes effect straight away.
/// </summary>
public sealed class AppSettings : Simblossom.Audio.IAudioSettings
{
    private const string Prefix = "settings.";

    /// <summary>A failing preference, buzz or listener is logged and skipped; it never ends the game.</summary>
    private readonly BestEffort _safe = new(e => Diagnostics.Warn($"Settings: {e.GetType().Name}: {e.Message}"), giveUpAfter: int.MaxValue);

    /// <summary>The buzz has its own switch-off: a device that cannot buzz is not asked again and again.</summary>
    private readonly BestEffort _buzzer = new(e => Diagnostics.Warn($"Vibration: {e.GetType().Name}: {e.Message}"), giveUpAfter: 3);

    public event Action? Changed;

    public bool Music { get => Get(nameof(Music), true); set => Set(nameof(Music), value); }

    public bool SoundEffects { get => Get(nameof(SoundEffects), true); set => Set(nameof(SoundEffects), value); }

    /// <summary>0–100.</summary>
    public int MusicVolume { get => Get(nameof(MusicVolume), 70); set => Set(nameof(MusicVolume), Math.Clamp(value, 0, 100)); }

    /// <summary>0–100.</summary>
    public int SoundVolume { get => Get(nameof(SoundVolume), 80); set => Set(nameof(SoundVolume), Math.Clamp(value, 0, 100)); }

    /// <summary>Character voices: the neighbours and the farmer speak the dialogue (made-up babble, calculated like the music).</summary>
    public bool Voices { get => Get(nameof(Voices), true); set => Set(nameof(Voices), value); }

    /// <summary>0–100.</summary>
    public int VoiceVolume { get => Get(nameof(VoiceVolume), 80); set => Set(nameof(VoiceVolume), Math.Clamp(value, 0, 100)); }

    public bool LargeText { get => Get(nameof(LargeText), false); set => Set(nameof(LargeText), value); }

    public bool ReducedEffects { get => Get(nameof(ReducedEffects), false); set => Set(nameof(ReducedEffects), value); }

    /// <summary>SB-6: the tags on the farm (field signs, lots for sale, build spots) show only their icon, without words.</summary>
    /// <summary>Building-view labels also say what they mean (off: icons only, the default). Was "icons instead of words" with the opposite default.</summary>
    /// <summary>Growth and water bars over the crops of the field the farmer is near (P30.19).</summary>
    public bool CropBars { get => Get(nameof(CropBars), true); set => Set(nameof(CropBars), value); }

    public bool ShowLabelWords { get => Get(nameof(ShowLabelWords), false); set => Set(nameof(ShowLabelWords), value); }

    /// <summary>Vibration: a short buzz when the farm looks better. Off stops it completely (the Settings switch).</summary>
    public bool Haptics { get => Get(nameof(Haptics), true); set => Set(nameof(Haptics), value); }

    public bool LeftHanded { get => Get(nameof(LeftHanded), false); set => Set(nameof(LeftHanded), value); }

    public bool StrongOutlines { get => Get(nameof(StrongOutlines), false); set => Set(nameof(StrongOutlines), value); }

    /// <summary>The short tutorial cards that show the first time something is opened. They stay readable in How to play.</summary>
    public bool Tips { get => Get(nameof(Tips), true); set => Set(nameof(Tips), value); }

    /// <summary>The slot that was played last, so Continue on the title screen can point at it.</summary>
    public int LastSlot { get => Get(nameof(LastSlot), 0); set => Set(nameof(LastSlot), value); }

    /// <summary>
    /// A short buzz, when vibration is on and the device can do it. It uses the window's own haptic feedback, which needs no permission
    /// (the game asks for none), and no failure in it can reach the player: it is logged and the buzz is skipped.
    /// </summary>
    public void Buzz(bool strong = false)
    {
        if (!Haptics) return;
        _buzzer.Run(() =>
        {
            var view = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView;
            if (view is null) return;
            view.PerformHapticFeedback(strong ? Android.Views.FeedbackConstants.LongPress : Android.Views.FeedbackConstants.VirtualKey);
        });
    }

    private bool Get(string key, bool fallback) => _safe.Run(() => Preferences.Default.Get(Prefix + key, fallback), fallback);

    private int Get(string key, int fallback) => _safe.Run(() => Preferences.Default.Get(Prefix + key, fallback), fallback);

    private void Set(string key, bool value)
    {
        if (Get(key, !value) == value) return;
        _safe.Run(() => Preferences.Default.Set(Prefix + key, value));
        _safe.Raise(Changed);
    }

    private void Set(string key, int value)
    {
        if (Get(key, int.MinValue) == value) return;
        _safe.Run(() => Preferences.Default.Set(Prefix + key, value));
        _safe.Raise(Changed);
    }
}
