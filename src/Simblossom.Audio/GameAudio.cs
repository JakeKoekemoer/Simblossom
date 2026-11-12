namespace Simblossom.Audio;

/// <summary>What the audio needs to know about the player's choices (Settings: Music and Sound effects, each with a volume).</summary>
public interface IAudioSettings
{
    bool Music { get; }

    int MusicVolume { get; }

    bool SoundEffects { get; }

    int SoundVolume { get; }
}

/// <summary>The audio choices as plain numbers (for tests and defaults).</summary>
public sealed record FixedAudioSettings(bool Music = true, int MusicVolume = 70, bool SoundEffects = true, int SoundVolume = 80) : IAudioSettings;

/// <summary>
/// Simblossom's sound, in one place: the engine, the output, the music of the current place and the little sounds.
/// Dialogue ducks the music to about 62%. Every call is safe at any time and never throws: a sound problem only ever
/// means silence (Appendix 3.9).
/// </summary>
public sealed class GameAudio : IDisposable
{
    /// <summary>Music at about 62% while someone is talking (PopBlocks' behaviour).</summary>
    public const float DialogueDuck = 0.62f;

    private readonly Dictionary<MusicPlace, MusicScore> _scores = [];
    private readonly IAudioSettings _settings;
    private bool _started, _dialogue, _disposed;
    private MusicPlace? _place;

    public GameAudio(IAudioOutput output, IAudioSettings settings, AudioEngine? engine = null)
    {
        Output = output;
        _settings = settings;
        Engine = engine ?? new AudioEngine();
        Output.Interruption += OnInterruption;
    }

    public AudioEngine Engine { get; }

    public IAudioOutput Output { get; }

    public MusicPlace? Place => _place;

    public bool IsRunning => Output.IsRunning;

    /// <summary>Starts the output. False means silence (no device, or it failed): the game carries on.</summary>
    public bool Start()
    {
        if (_disposed) return false;
        try
        {
            _started = Output.Start(Engine);
            ApplySettings();
            return _started;
        }
        catch
        {
            _started = false;
            return false;
        }
    }

    /// <summary>The music for a place. The same place twice changes nothing; a new place fades into its own piece.</summary>
    public void SetPlace(MusicPlace place)
    {
        if (_disposed || _place == place) return;
        _place = place;
        try
        {
            var profile = MusicProfiles.For(place);
            if (!_scores.TryGetValue(place, out var score)) _scores[place] = score = Composer.Compose(profile);

            Engine.LoadScore(new ScoreRequest(score, 0, StateMask.All, Composer.LayerTargets(profile), 1.2f, 1.2f));
            Engine.SetAmbience(profile.Ambience);
            Output.SetFocusWanted(_settings.Music);
        }
        catch
        {
            // silence is fine
        }
    }

    /// <summary>One of the small sounds, in the key of the music that is playing.</summary>
    public void Play(Sound sound)
    {
        if (_disposed || !_settings.SoundEffects) return;
        try
        {
            int root = _place is { } p ? MusicProfiles.For(p).RootMidi : 60;
            Engine.PlayCue(Sfx.For(sound), 1f, Sfx.KeyShift(root));
        }
        catch
        {
            // silence is fine
        }
    }

    /// <summary>Someone is talking (a scene is open): the music steps back, and comes back after.</summary>
    public void SetDialogue(bool talking)
    {
        if (_disposed || _dialogue == talking) return;
        _dialogue = talking;
        try
        {
            Engine.SetMusicDuck(talking ? DialogueDuck : 1f, talking ? 0.4f : 0.9f);
        }
        catch
        {
        }
    }

    /// <summary>Applies the player's volumes and switches now (Settings changed).</summary>
    public void ApplySettings()
    {
        if (_disposed) return;
        try
        {
            Engine.SetBusGain(Bus.Music, _settings.Music ? Dsp.VolumeToGain(_settings.MusicVolume / 100f) : 0f);
            Engine.SetBusGain(Bus.Ambience, _settings.Music ? Dsp.VolumeToGain(_settings.MusicVolume / 100f) : 0f);
            Engine.SetBusGain(Bus.Sfx, _settings.SoundEffects ? Dsp.VolumeToGain(_settings.SoundVolume / 100f) : 0f);
            // Holding the phone's audio focus pauses other apps' music, so it is only held while the game's music can be heard.
            Output.SetFocusWanted(_settings.Music && _settings.MusicVolume > 0);
        }
        catch
        {
        }
    }

    /// <summary>The app went to the background: give the audio device back.</summary>
    public void Pause()
    {
        try { Output.Pause(); } catch { }
    }

    public void Resume()
    {
        if (_disposed || !_started) return;
        try { Output.Resume(); } catch { }
    }

    private void OnInterruption(AudioInterruption what)
    {
        try
        {
            switch (what)
            {
                case AudioInterruption.FocusLost:
                case AudioInterruption.RouteBecameNoisy:
                    Engine.SetMasterFade(0f, 0.2f);
                    break;
                case AudioInterruption.FocusDucked:
                    Engine.SetMasterFade(0.35f, 0.2f);
                    break;
                case AudioInterruption.FocusGained:
                    Engine.SetMasterFade(1f, 0.6f);
                    break;
            }
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            Output.Interruption -= OnInterruption;
            Output.Dispose();
        }
        catch
        {
        }
    }
}
