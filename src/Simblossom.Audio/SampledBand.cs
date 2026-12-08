using MeltySynth;

namespace Simblossom.Audio;

/// <summary>
/// The music on sampled instruments: a MeltySynth synthesiser playing a SoundFont, with its own reverb and chorus. It keeps
/// track of when each note should be let go, and allocates nothing while playing.
/// </summary>
internal sealed class SampledBand : IMusicVoices
{
    private const int MaxHeld = 128;

    private readonly Synthesizer _synth;
    private readonly float[] _left = new float[AudioEngine.MaxChunk];
    private readonly float[] _right = new float[AudioEngine.MaxChunk];
    private readonly Held[] _held = new Held[MaxHeld];
    private int _count;

    private struct Held
    {
        public int Channel, Key, Remaining;
    }

    public SampledBand(SoundFont font, int sampleRate)
    {
        _synth = new Synthesizer(font, new SynthesizerSettings(Math.Max(16000, sampleRate))
        {
            MaximumPolyphony = 48,
            EnableReverbAndChorus = true,
        });
    }

    /// <summary>The band's level on the music bus.</summary>
    public float Gain { get; set; } = 2.5f;

    public int ActiveVoices => _synth.ActiveVoiceCount;

    public void Configure(MusicScore score)
    {
        AllOff();
        foreach (var c in score.Channels)
        {
            // On the percussion channel the SoundFont's drum banks start at 128; a bank select there counts from that.
            _synth.ProcessMidiMessage(c.Channel, 0xB0, 0, c.Bank);
            _synth.ProcessMidiMessage(c.Channel, 0xC0, c.Program, 0);
            _synth.ProcessMidiMessage(c.Channel, 0xB0, 7, c.Volume);
            _synth.ProcessMidiMessage(c.Channel, 0xB0, 10, c.Pan);
            _synth.ProcessMidiMessage(c.Channel, 0xB0, 91, c.Reverb);
            _synth.ProcessMidiMessage(c.Channel, 0xB0, 93, c.Chorus);
        }
    }

    public void NoteOn(MusicScore score, in NoteEvent note, float gain, int holdSamples)
    {
        int velocity = Math.Clamp((int)MathF.Round(note.Velocity * gain), 1, 127);
        Start(score.Channels[note.Patch].Channel, note.Midi, velocity, holdSamples);
    }

    private void Start(int channel, int key, int velocity, int holdSamples)
    {
        int slot = Find(channel, key);
        if (slot >= 0)
        {
            // The same key again: let the first go now, or its ending would cut the new one short.
            _synth.NoteOff(channel, key);
        }
        else if (_count < MaxHeld)
        {
            slot = _count++;
        }
        else
        {
            slot = Soonest();
            _synth.NoteOff(_held[slot].Channel, _held[slot].Key);
        }

        _held[slot] = new Held { Channel = channel, Key = key, Remaining = holdSamples };
        _synth.NoteOn(channel, key, velocity);
    }

    private int Find(int channel, int key)
    {
        for (int i = 0; i < _count; i++)
            if (_held[i].Channel == channel && _held[i].Key == key) return i;
        return -1;
    }

    private int Soonest()
    {
        int best = 0;
        for (int i = 1; i < _count; i++)
            if (_held[i].Remaining < _held[best].Remaining) best = i;
        return best;
    }

    public void Control(in ControlEvent control) =>
        _synth.ProcessMidiMessage(control.Channel, 0xB0, control.Controller, control.Value);

    /// <summary>Silence at once, reverb tail and all: used between pieces, after the old one has faded.</summary>
    public void AllOff()
    {
        _count = 0;
        _synth.Reset();
    }

    public void Render(int frames, float[] left, float[] right)
    {
        _synth.Render(_left.AsSpan(0, frames), _right.AsSpan(0, frames));
        for (int i = 0; i < frames; i++)
        {
            left[i] += _left[i] * Gain;
            right[i] += _right[i] * Gain;
        }

        for (int i = 0; i < _count;)
        {
            _held[i].Remaining -= frames;
            if (_held[i].Remaining > 0) { i++; continue; }
            _synth.NoteOff(_held[i].Channel, _held[i].Key);
            _held[i] = _held[--_count];
        }
    }
}
