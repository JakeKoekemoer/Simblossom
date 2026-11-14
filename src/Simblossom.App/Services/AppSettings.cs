namespace Simblossom.App.Services;

/// <summary>
/// The player's settings (Appendix D "Settings", SPEC §3.12). Kept on the device with MAUI Preferences so they
/// also apply on the title screen, before any farm is loaded. Every change takes effect straight away.
/// </summary>
public sealed class AppSettings : Simblossom.Audio.IAudioSettings
{
    private const string Prefix = "settings.";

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
    public bool IconLabels { get => Get(nameof(IconLabels), false); set => Set(nameof(IconLabels), value); }

    public bool Haptics { get => Get(nameof(Haptics), true); set => Set(nameof(Haptics), value); }

    public bool LeftHanded { get => Get(nameof(LeftHanded), false); set => Set(nameof(LeftHanded), value); }

    public bool StrongOutlines { get => Get(nameof(StrongOutlines), false); set => Set(nameof(StrongOutlines), value); }

    /// <summary>The short tutorial cards that show the first time something is opened. They stay readable in How to play.</summary>
    public bool Tips { get => Get(nameof(Tips), true); set => Set(nameof(Tips), value); }

    /// <summary>The slot that was played last, so Continue on the title screen can point at it.</summary>
    public int LastSlot { get => Get(nameof(LastSlot), 0); set => Set(nameof(LastSlot), value); }

    /// <summary>A short buzz, when haptics are on and the device can do it.</summary>
    public void Buzz(bool strong = false)
    {
        if (!Haptics) return;
        try
        {
            HapticFeedback.Default.Perform(strong ? HapticFeedbackType.LongPress : HapticFeedbackType.Click);
        }
        catch (Exception e) when (e is FeatureNotSupportedException or InvalidOperationException)
        {
            // No vibrator: stay quiet.
        }
    }

    private static bool Get(string key, bool fallback) => Preferences.Default.Get(Prefix + key, fallback);

    private static int Get(string key, int fallback) => Preferences.Default.Get(Prefix + key, fallback);

    private void Set(string key, bool value)
    {
        if (Get(key, !value) == value) return;
        Preferences.Default.Set(Prefix + key, value);
        Changed?.Invoke();
    }

    private void Set(string key, int value)
    {
        if (Get(key, int.MinValue) == value) return;
        Preferences.Default.Set(Prefix + key, value);
        Changed?.Invoke();
    }
}
