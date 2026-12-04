namespace Simblossom.Audio;

/// <summary>
/// Plays one calculated clip (a character's voice saying a line) into the mix. A new clip takes over from the old one with a short
/// fade, and <see cref="Stop"/> fades the current one out. It runs on the audio thread and never allocates.
/// </summary>
internal sealed class ClipPlayer
{
    private float[]? _clip;
    private int _position;
    private float _gain = 1f;
    private float _fade = 1f;
    private float _fadeStep;
    private bool _stopping;
    private float[]? _next;
    private float _nextGain;

    public bool Playing => _clip is not null;

    /// <summary>Starts a clip. If one is playing it is faded out first (about 25 ms), then this one starts.</summary>
    public void Play(float[] clip, float gain, float rate)
    {
        if (_clip is null)
        {
            _clip = clip;
            _position = 0;
            _gain = gain;
            _fade = 1f;
            _stopping = false;
            _next = null;
            return;
        }
        _next = clip;
        _nextGain = gain;
        Stop(0.025f, rate);
    }

    public void Stop(float seconds, float rate)
    {
        if (_clip is null) return;
        _stopping = true;
        _fadeStep = 1f / Math.Max(16f, seconds * rate);
    }

    /// <summary>Adds the next <paramref name="frames"/> samples to <paramref name="dest"/> (mono).</summary>
    public void Render(int frames, float[] dest, float rate)
    {
        for (int i = 0; i < frames && _clip is not null; i++)
        {
            if (_stopping)
            {
                _fade -= _fadeStep;
                if (_fade <= 0f) { Finish(rate); continue; }
            }
            dest[i] += _clip[_position] * _gain * _fade;
            if (++_position >= _clip.Length) Finish(rate);
        }
    }

    private void Finish(float rate)
    {
        _clip = null;
        if (_next is not null)
        {
            var next = _next;
            float gain = _nextGain;
            _next = null;
            Play(next, gain, rate);
        }
    }
}