using MeltySynth;
using Simblossom.Audio;

// MusicLab presets <soundfont>                 lists the instruments in a SoundFont.
// MusicLab render <soundfont> <folder> [name]  writes each piece (or those whose name contains [name]) as a WAV: one whole loop.
const int Rate = 44100;

if (args.Length >= 2 && args[0] == "presets")
{
    foreach (var p in new SoundFont(args[1]).Presets.OrderBy(p => p.BankNumber).ThenBy(p => p.PatchNumber))
        Console.WriteLine($"{p.BankNumber,3} {p.PatchNumber,3}  {p.Name}");
    return 0;
}

if (args.Length >= 3 && args[0] == "render")
{
    var font = new SoundFont(args[1]);
    Directory.CreateDirectory(args[2]);
    var tuning = new AudioTuning(new Dictionary<string, double>());
    foreach (var (name, place, season) in Pieces())
    {
        if (args.Length > 3 && !name.Contains(args[3], StringComparison.OrdinalIgnoreCase)) continue;
        var score = Soundtrack.For(tuning.Music(place), season);
        var engine = new AudioEngine(Rate);
        engine.UseSoundFont(font);
        engine.LoadScore(new ScoreRequest(score, 0, StateMask.All, Enumerable.Repeat(1f, MusicScore.LayerCount).ToArray(), 0f, 0f));
        var audio = OfflineRenderer.Render(engine, score.LoopSeconds);

        double square = 0;
        float peak = 0;
        foreach (float s in audio)
        {
            square += s * (double)s;
            peak = MathF.Max(peak, MathF.Abs(s));
        }

        string path = Path.Combine(args[2], name.Replace(' ', '-').ToLowerInvariant() + ".wav");
        using (var file = File.Create(path)) WavWriter.WriteStereo16(file, audio, Rate);
        Console.WriteLine($"{name,-14} {score.Title,-28} {score.LoopSeconds,6:0.0} s  {score.Events.Length,5} notes  " +
                          $"rms {20 * Math.Log10(Math.Sqrt(square / audio.Length)),6:0.0} dB  peak {20 * Math.Log10(peak),5:0.0} dB  {path}");
    }
    if (args.Length <= 3 || "effects".Contains(args[3], StringComparison.OrdinalIgnoreCase)) Effects(font, Path.Combine(args[2], "effects.wav"));
    return 0;
}

Console.Error.WriteLine("usage: MusicLab presets <soundfont> | MusicLab render <soundfont> <folder> [name]");
return 1;

// Every sound that is played on the instruments, one after another, then the bell-flowers.
static void Effects(SoundFont font, string path)
{
    var engine = new AudioEngine(Rate);
    engine.UseSoundFont(font);
    var audio = new List<float>();
    var cues = Enum.GetValues<Sound>().Select(Sfx.For).Where(c => c.Sampled is not null)
        .Append(ChimeScale.Echo(MusicProfiles.Farm, [0, 1, 2, 3, 4, 5, 6, 7])).ToList();
    foreach (var cue in cues)
    {
        Console.WriteLine($"  {audio.Count / 2 / (float)Rate,5:0.0} s  {cue.Name}");
        engine.PlayCue(cue);
        audio.AddRange(OfflineRenderer.Render(engine, cue.TotalMs / 1000f + 1.2f));
    }
    using var file = File.Create(path);
    WavWriter.WriteStereo16(file, audio.ToArray(), Rate);
    Console.WriteLine(path);
}

static IEnumerable<(string, MusicPlace, MusicSeason)> Pieces()
{
    foreach (var season in Enum.GetValues<MusicSeason>()) yield return ($"Farm {season}", MusicPlace.Farm, season);
    foreach (var place in Enum.GetValues<MusicPlace>().Where(p => p != MusicPlace.Farm)) yield return (place.ToString(), place, MusicSeason.Spring);
}
