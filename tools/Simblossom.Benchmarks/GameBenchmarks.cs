using BenchmarkDotNet.Attributes;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Engine;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Benchmarks;

/// <summary>The game's slower moments that have nothing to do with drawing: loading the rules, a night, a save.</summary>
[MemoryDiagnoser]
public class GameBenchmarks
{
    private GameContent _content = null!;
    private GameState _state = null!;
    private GameSession _session = null!;

    [GlobalSetup]
    public void Setup()
    {
        _content = ContentLoader.Load(new DirectoryContentSource(Repo.Content));
        _state = NewGame.Create(_content, new NewGameOptions(2026, Pace: Pace.Relaxed));
        _session = new GameSession(_state, _content);
        // A refused command would be quick to time and mean nothing.
        if (!_session.Execute(new Sleep()).Ok) throw new InvalidOperationException("The farm would not sleep.");
    }

    [Benchmark]
    public GameContent LoadContent() => ContentLoader.Load(new DirectoryContentSource(Repo.Content));

    [Benchmark]
    public GameState NewFarm() => NewGame.Create(_content, new NewGameOptions(7, Pace: Pace.Relaxed));

    [Benchmark]
    public string WriteSave() => SaveRepository.Serialize(_state);

    /// <summary>One night after another, so the farm ages as it would in play.</summary>
    [Benchmark]
    public CommandResult Night() => _session.Execute(new Sleep());

    /// <summary>One frame's worth of game time.</summary>
    [Benchmark]
    public bool Tick() => _session.Tick(TimeSpan.FromMilliseconds(16));
}
