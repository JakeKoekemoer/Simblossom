using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>The music clock hands notes and controller changes to whatever plays them (synthesised or sampled).</summary>
public class MusicVoicesTests
{
    private const int Rate = 44100;

    internal sealed class RecordingVoices : IMusicVoices
    {
        public List<string> Log { get; } = [];

        public void Configure(MusicScore score) => Log.Add($"configure {score.Id}");

        public void NoteOn(MusicScore score, in NoteEvent note, float gain, int holdSamples) => Log.Add($"note {note.Midi} hold {holdSamples}");

        public void Control(in ControlEvent control) => Log.Add($"control {control.Channel} {control.Controller} {control.Value}");

        public void AllOff() => Log.Add("all off");

        public void Render(int frames, float[] left, float[] right) { }
    }

    // 60 BPM: one beat (96 ticks) lasts exactly one second.
    private static MusicScore Score(NoteEvent[] notes, ControlEvent[]? controls = null) => new()
    {
        Id = "test",
        Title = "Test",
        TempoBpm = 60,
        BeatsPerBar = 2,
        Bars = 1,
        Events = notes,
        Controls = controls ?? [],
        Patches = [Patches.NylonGuitar],
    };

    private static NoteEvent Note(int start, int duration, byte midi, Layer layer = Layer.Melody) =>
        new(start, duration, midi, 100, layer, 0, 0, StateMask.All);

    private static (MusicSequencer, RecordingVoices) Playing(MusicScore score)
    {
        var voices = new RecordingVoices();
        var sequencer = new MusicSequencer(voices, Rate);
        sequencer.SetScore(score, 0);
        sequencer.SetStateNow(StateMask.All);
        return (sequencer, voices);
    }

    [Fact]
    public void EachNote_IsHandedOver_WithHowLongItLasts()
    {
        var (sequencer, voices) = Playing(Score([Note(0, 96, 60), Note(96, 48, 64)]));

        sequencer.Advance(Rate / 2);
        Assert.Equal(["note 60 hold 44100"], voices.Log);

        sequencer.Advance(Rate);
        Assert.Equal(["note 60 hold 44100", "note 64 hold 22050"], voices.Log);
    }

    [Fact]
    public void AControllerChange_ComesBeforeTheNotesOfItsMoment()
    {
        var (sequencer, voices) = Playing(Score([Note(96, 48, 64)], [new ControlEvent(96, 2, 64, 127)]));

        sequencer.Advance(Rate + 100);

        Assert.Equal(["control 2 64 127", "note 64 hold 22050"], voices.Log);
    }

    [Fact]
    public void ControllersAndNotes_ComeRoundAgain_WithTheLoop()
    {
        var (sequencer, voices) = Playing(Score([Note(0, 96, 60)], [new ControlEvent(0, 0, 11, 90)]));

        sequencer.Advance(Rate);
        sequencer.Advance(Rate + 100); // the loop is two seconds long

        Assert.Equal(2, voices.Log.Count(l => l == "control 0 11 90"));
        Assert.Equal(2, voices.Log.Count(l => l == "note 60 hold 44100"));
    }

    [Fact]
    public void ASilencedLayer_SendsNoNotes_ButItsControllersStillMove()
    {
        var voices = new RecordingVoices();
        var sequencer = new MusicSequencer(voices, Rate);
        sequencer.SetScore(Score([Note(0, 96, 60, Layer.Counter)], [new ControlEvent(0, 0, 64, 0)]), 0);
        sequencer.SetStateNow(StateMask.All);
        var layers = new float[MusicScore.LayerCount];
        sequencer.SetLayersNow(layers, snap: true);

        sequencer.Advance(1000);

        Assert.Equal(["control 0 64 0"], voices.Log);
    }

    [Fact]
    public void TheSequencer_CanBeHandedOtherVoices_PartWayThrough()
    {
        var (sequencer, first) = Playing(Score([Note(0, 96, 60), Note(96, 48, 64)]));
        sequencer.Advance(1000);
        var second = new RecordingVoices();

        sequencer.Voices = second;
        sequencer.Advance(Rate);

        Assert.Single(first.Log);
        Assert.Equal(["note 64 hold 22050"], second.Log);
    }
}
