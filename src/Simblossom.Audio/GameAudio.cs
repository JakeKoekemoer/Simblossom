using MeltySynth;

namespace Simblossom.Audio;

/// <summary>What the audio needs to know about the player's choices (Settings: Music and Sound effects, each with a volume).</summary>
public interface IAudioSettings
{
    bool Music { get; }

    int MusicVolume { get; }

    bool SoundEffects { get; }

    int SoundVolume { get; }

    /// <summary>Character voices on or off (they speak the dialogue).</summary>
    bool Voices { get; }

    int VoiceVolume { get; }
}

/// <summary>The audio choices as plain numbers (for tests and defaults).</summary>
public sealed record FixedAudioSettings(bool Music = true, int MusicVolume = 70, bool SoundEffects = true, int SoundVolume = 80, bool Voices = true, int VoiceVolume = 80) : IAudioSettings;

/// <summary>
/// Simblossom's sound, in one place: the engine, the output, the music of the current place and the little sounds.
/// Dialogue ducks the music to about 62%. Every call is safe at any time and never throws: a sound problem only ever
/// means silence (Appendix 3.9).
/// </summary>
public sealed class GameAudio : IDisposable
{
    /// <summary>Music at about 62% while someone is talking (PopBlocks' behaviour).</summary>
    public const float DialogueDuck = 0.62f;

    private readonly Dictionary<(MusicPlace, MusicSeason), MusicScore> _scores = [];
    private MusicSeason _season = MusicSeason.Spring;

    /// <summary>The root note of the piece playing, which the little sounds are tuned to.</summary>
    public int KeyRoot { get; private set; } = 60;

    private int[]? _scale;
    private readonly Dictionary<(string Voice, string Text), float[]> _speech = [];
    private int _speechToken;
    private readonly IAudioSettings _settings;
    private bool _started, _dialogue, _disposed;
    private bool _idle;     // nothing can be heard: the output is idle and nothing is posted to the engine (P30.9)
    private MusicPlace? _place;

    public GameAudio(IAudioOutput output, IAudioSettings settings, AudioEngine? engine = null)
    {
        Output = output;
        _settings = settings;
        Engine = engine ?? new AudioEngine();
        Output.Interruption += OnInterruption;
    }

    private AudioTuning _tuning = new(new Dictionary<string, double>());
    private List<KeyValuePair<string, double>> _tunedWith = [];

    /// <summary>The player's sound numbers changed (B30): the tunes are written again and the one playing starts over.</summary>
    public void Tune(IReadOnlyDictionary<string, double> values)
    {
        var sounds = values.Where(v => v.Key.StartsWith("audio:", StringComparison.Ordinal)).OrderBy(v => v.Key, StringComparer.Ordinal).ToList();
        if (sounds.SequenceEqual(_tunedWith)) return; // another number changed: the music carries on
        _tunedWith = sounds;
        _tuning = new AudioTuning(new Dictionary<string, double>(values));
        _scores.Clear();
        if (_place is not { } playing) return;
        _place = null;
        SetPlace(playing);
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

    /// <summary>True once the sampled instruments have been loaded.</summary>
    public bool HasSoundFont { get; private set; }

    /// <summary>
    /// Loads the instruments (slow: call it off the UI thread). False means they could not be read, and the synthesiser
    /// carries on. The stream is closed either way.
    /// </summary>
    public bool UseSoundFont(Stream soundFont)
    {
        try
        {
            using (soundFont)
            {
                if (_disposed) return false;
                // The reader needs a stream it can move about in; a phone's asset stream only goes forwards.
                var readable = soundFont;
                if (!soundFont.CanSeek)
                {
                    readable = new MemoryStream();
                    soundFont.CopyTo(readable);
                    readable.Position = 0;
                }
                Engine.UseSoundFont(new SoundFont(readable));
            }
            HasSoundFont = true;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>The piece now playing, e.g. "Village" or "Farm Autumn" (for the Debug probe and the tests).</summary>
    public string? NowPlaying => _place switch
    {
        null => null,
        MusicPlace.Farm => $"Farm {_season}",
        { } p => p.ToString(),
    };

    /// <summary>The game's season: the farm has a piece for each, and changes it at once if it is playing.</summary>
    public void SetSeason(MusicSeason season)
    {
        if (_disposed || _season == season) return;
        _season = season;
        if (_place == MusicPlace.Farm) Load(MusicPlace.Farm);
    }

    /// <summary>The music for a place. The same place twice changes nothing; a new place fades into its own piece.</summary>
    public void SetPlace(MusicPlace place)
    {
        if (_disposed || _place == place) return;
        _place = place;
        Load(place);
    }

    /// <summary>What the engine is asked to play for a place: its piece, with every part at the level it was written.</summary>
    internal ScoreRequest Request(MusicPlace place)
    {
        var key = (place, place == MusicPlace.Farm ? _season : MusicSeason.Spring);
        if (!_scores.TryGetValue(key, out var score)) _scores[key] = score = Soundtrack.For(_tuning.Music(place), key.Item2);
        var layers = new float[MusicScore.LayerCount];
        Array.Fill(layers, 1f);
        return new ScoreRequest(score, 0, StateMask.All, layers, 1.2f, 1.2f);
    }

    private void Load(MusicPlace place)
    {
        if (_idle) return;   // woken later with the latest place (ApplySettings)
        try
        {
            var profile = _tuning.Music(place);
            var request = Request(place);
            KeyRoot = request.Score!.RootMidi;
            _scale = request.Score.Scale;

            Engine.LoadScore(request);
            Engine.SetAmbience(profile.Ambience);
            Output.SetFocusWanted(_settings.Music);
        }
        catch
        {
            // silence is fine
        }
    }

    /// <summary>The birdsong gets 40 percent louder while someone sits on a bench (SB-30).</summary>
    public const float SittingAmbienceBoost = 1.4f;

    private bool _sitting;

    /// <summary>The ambience gain last sent to the engine (0 with Music off), for tests and the Debug probe.</summary>
    public float AmbienceTarget { get; private set; }

    /// <summary>The factor now applied to the ambience: 1.4 while sitting, otherwise 1.</summary>
    public float AmbienceBoost => _sitting ? SittingAmbienceBoost : 1f;

    /// <summary>The farmer sat down or stood up: the birdsong swells or settles, over about a second. Music off keeps it silent.</summary>
    public void SetSitting(bool sitting)
    {
        if (_disposed || _sitting == sitting) return;
        _sitting = sitting;
        ApplySettings();
    }

    /// <summary>One of the small sounds, in the key of the music that is playing.</summary>
    public void Play(Sound sound)
    {
        if (_disposed || _idle || !_settings.SoundEffects) return;
        try
        {
            Engine.PlayCue(_tuning.Cue(sound), 1f, Sfx.KeyShift(KeyRoot));
        }
        catch
        {
            // silence is fine
        }
    }

    /// <summary>SB-26: a struck bell-flower or chime tube, in the key of the music playing. Sound effects off: silence.</summary>
    public void PlayChime(int index, float duckGain = 0.5f, float duckSeconds = 1.5f)
    {
        if (_disposed || _idle || !_settings.SoundEffects) return;
        try
        {
            Engine.PlayCue(ChimeScale.Tap(InKey(), index, duckGain, duckSeconds), 1f, 0f);
        }
        catch
        {
            // silence is fine
        }
    }

    /// <summary>SB-26: the echo of the last notes, at half volume (<paramref name="volume"/>).</summary>
    public void PlayChimeEcho(IReadOnlyList<int> notes, float volume = 0.5f, int stepMs = 220)
    {
        if (_disposed || !_settings.SoundEffects || notes.Count == 0) return;
        try
        {
            Engine.PlayCue(ChimeScale.Echo(InKey(), notes, stepMs), volume, 0f);
        }
        catch
        {
            // silence is fine
        }
    }

    /// <summary>The place's profile in the key and mode of the piece playing, for the chimes.</summary>
    internal MusicProfile InKey()
    {
        var profile = _tuning.Music(_place ?? MusicPlace.Farm);
        return _scale is null ? profile : profile with { RootMidi = KeyRoot, Scale = _scale, Minor = _scale[2] == 3 };
    }

    /// <summary>How many lines have been spoken, and the last voice and how long it ran (for the Debug probe and the tests).</summary>
    public int LinesSpoken { get; private set; }

    public string? LastVoice { get; private set; }

    public double LastLineSeconds { get; private set; }

    /// <summary>
    /// A character says a line. The voice is the speaker's ("shopkeeper"â€¦, or "farmer" with the look's face); the narrator and letters
    /// have none, so nothing is said. The sound is calculated in the background (and kept for next time) so a long line never holds
    /// up the screen. A new line takes over from one still playing. Voices off, or at 0, say nothing.
    /// </summary>
    public void Speak(string speaker, string text, string farmerFace = "woman", float gain = 1f, bool inBackground = true)
    {
        if (Voices.For(speaker, farmerFace) is { } voice) Speak(voice, text, gain, inBackground);
    }

    public void Speak(VoiceProfile voice, string text, float gain = 1f, bool inBackground = true)
    {
        if (_disposed || _idle || !_settings.Voices || _settings.VoiceVolume <= 0 || string.IsNullOrWhiteSpace(text)) return;
        int token = Interlocked.Increment(ref _speechToken);
        LinesSpoken++;
        LastVoice = voice.Id;

        void Run()
        {
            try
            {
                float[] clip;
                lock (_speech)
                {
                    if (!_speech.TryGetValue((voice.Id, text), out clip!))
                    {
                        clip = Speech.Render(text, voice, Engine.SampleRate);
                        if (_speech.Count >= 96) _speech.Clear();
                        _speech[(voice.Id, text)] = clip;
                    }
                }
                LastLineSeconds = clip.Length / (double)Engine.SampleRate;
                if (clip.Length > 0 && token == Volatile.Read(ref _speechToken)) Engine.PlayVoice(clip, 0.8f * gain);
            }
            catch
            {
                // silence is fine
            }
        }

        if (inBackground) Task.Run(Run);
        else Run();
    }

    /// <summary>The line moved on or the scene ended: a voice still speaking fades out, and one still being calculated is dropped.</summary>
    public void StopSpeaking()
    {
        if (_disposed) return;
        Interlocked.Increment(ref _speechToken);
        try { Engine.StopVoice(); } catch { }
    }

    /// <summary>Someone is talking (a scene is open): the music steps back, and comes back after.</summary>
    public void SetDialogue(bool talking)
    {
        if (_disposed || _dialogue == talking) return;
        _dialogue = talking;
        try
        {
            Engine.SetMusicDuck(talking ? _tuning.DialogueDuck : 1f, talking ? 0.4f : 0.9f);
        }
        catch
        {
        }
    }

    /// <summary>True when music, effects and voices are each off or at volume 0, so nothing can be heard whatever the game plays.</summary>
    public bool AllSilent =>
        !(_settings.Music && _settings.MusicVolume > 0) && !(_settings.SoundEffects && _settings.SoundVolume > 0) && !(_settings.Voices && _settings.VoiceVolume > 0);

    /// <summary>Applies the player's volumes and switches now (Settings changed).</summary>
    public void ApplySettings()
    {
        if (_disposed) return;
        try
        {
            Engine.SetBusGain(Bus.Music, _settings.Music ? Dsp.VolumeToGain(_settings.MusicVolume / 100f) : 0f);
            AmbienceTarget = _settings.Music ? Dsp.VolumeToGain(_settings.MusicVolume / 100f) * AmbienceBoost : 0f;
            Engine.SetBusGain(Bus.Ambience, AmbienceTarget, 0.9f);
            Engine.SetBusGain(Bus.Sfx, _settings.SoundEffects ? Dsp.VolumeToGain(_settings.SoundVolume / 100f) : 0f);
            Engine.SetVoiceGain(_settings.Voices ? Dsp.VolumeToGain(_settings.VoiceVolume / 100f) : 0f);
            if (!_settings.Voices) StopSpeaking();
            // Holding the phone's audio focus pauses other apps' music, so it is only held while the game's music can be heard.
            Output.SetFocusWanted(_settings.Music && _settings.MusicVolume > 0);

            // P30.9: with nothing audible the output is idle. Waking it loads the latest place again, because loads were skipped meanwhile.
            bool idleNow = AllSilent;
            bool woke = _idle && !idleNow;
            _idle = idleNow;
            Output.SetIdle(idleNow);
            if (woke && _place is { } place) Load(place);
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
