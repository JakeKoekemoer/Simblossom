using BenchmarkDotNet.Attributes;
using MeltySynth;
using Simblossom.Audio;

namespace Simblossom.Benchmarks;

/// <summary>
/// Calculating one block of sound (512 samples, which last 11.6 ms), for each piece. The "Allocated" column should be
/// zero: garbage on the audio thread is what makes a phone's sound stutter.
/// </summary>
[MemoryDiagnoser]
public class AudioBlockBenchmarks
{
    private const int Frames = 512;
    private readonly float[] _block = new float[Frames * 2];
    private AudioEngine _engine = null!;

    [Params("Farm-Spring", "Farm-Summer", "Farm-Autumn", "Farm-Winter", "Village", "Market", "Evening", "IntroCity", "Finale")]
    public string Piece { get; set; } = "";

    [Params(true, false)]
    public bool Sampled { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _engine = new AudioEngine(44100);
        if (Sampled) _engine.UseSoundFont(new SoundFont(Repo.SoundFont));
        var layers = new float[MusicScore.LayerCount];
        Array.Fill(layers, 1f);
        _engine.LoadScore(new ScoreRequest(Pieces.Write(Piece), 0, StateMask.All, layers, 0f, 0f));
        // Into the thick of the piece, with everyone playing.
        for (int i = 0; i < 44100 * 30 / Frames; i++) _engine.Render(_block, 0, Frames);
    }

    [Benchmark]
    public void RenderBlock() => _engine.Render(_block, 0, Frames);
}

/// <summary>Writing a piece out, which happens on the screen's own thread the first time a place is visited.</summary>
[MemoryDiagnoser]
public class PieceBenchmarks
{
    [Params("Farm-Spring", "Market", "Finale")]
    public string Piece { get; set; } = "";

    [Benchmark]
    public MusicScore Write() => Pieces.Write(Piece);
}

internal static class Pieces
{
    public static MusicScore Write(string name)
    {
        var parts = name.Split('-');
        var place = Enum.Parse<MusicPlace>(parts[0]);
        var season = parts.Length > 1 ? Enum.Parse<MusicSeason>(parts[1]) : MusicSeason.Spring;
        return Soundtrack.For(new AudioTuning(new Dictionary<string, double>()).Music(place), season);
    }
}
