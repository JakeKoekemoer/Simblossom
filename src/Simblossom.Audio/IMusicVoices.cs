namespace Simblossom.Audio;

/// <summary>
/// Whatever plays the music's notes: the built-in synthesiser, or sampled instruments from a SoundFont. Everything here runs
/// on the audio thread.
/// </summary>
internal interface IMusicVoices
{
    /// <summary>A piece is about to play: set up its instruments.</summary>
    void Configure(MusicScore score);

    /// <summary>Starts a note that lasts <paramref name="holdSamples"/>; <paramref name="gain"/> is its layer's level.</summary>
    void NoteOn(MusicScore score, in NoteEvent note, float gain, int holdSamples);

    void Control(in ControlEvent control);

    /// <summary>Let go of everything (a change of piece).</summary>
    void AllOff();

    /// <summary>
    /// Adds what is sounding to the music bus. Voices that share the engine's synthesiser add nothing here, because the engine
    /// renders that itself.
    /// </summary>
    void Render(int frames, float[] left, float[] right);
}

/// <summary>The music on the built-in synthesiser: the fallback when there is no SoundFont.</summary>
internal sealed class SynthMusicVoices(Synth synth) : IMusicVoices
{
    public void Configure(MusicScore score)
    {
    }

    public void NoteOn(MusicScore score, in NoteEvent note, float gain, int holdSamples)
    {
        var np = new NoteParams
        {
            Hz = Dsp.MidiToHz(note.Midi),
            Velocity = note.Velocity * (1f / 127f) * gain,
            Pan = note.Pan * 0.01f,
            Gain = 1f,
            HoldSamples = holdSamples,
        };
        synth.NoteOn(score.Patches[note.Patch], Bus.Music, in np);
    }

    public void Control(in ControlEvent control)
    {
    }

    public void AllOff() => synth.KillBus(Bus.Music, 0.02f);

    public void Render(int frames, float[] left, float[] right)
    {
    }
}
