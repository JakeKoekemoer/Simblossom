namespace Simblossom.Domain.Rng;

/// <summary>
/// The named random streams of one farm (Appendix B21). Each stream is derived from the save's seed with
/// SplitMix64, so using one never changes another, and each keeps its state in the save.
/// </summary>
public sealed class RngStreams
{
    public const string Weather = "weather";
    public const string Yield = "yield";
    public const string Market = "market";
    public const string Events = "events";
    public const string Orders = "orders";
    public const string Fishing = "fishing";
    /// <summary>SB-27, SB-28: the bench's thought and visitor rolls. Its own stream so sitting never shifts later debris or clutter rolls.</summary>
    public const string Bench = "bench";

    /// <summary>0.2.0: which residents ask for which dishes (weekly requests and the Inn board).</summary>
    public const string Requests = "requests";

    public static readonly IReadOnlyList<string> Names = [Weather, Yield, Market, Events, Orders, Fishing, Bench, Requests];

    private readonly Dictionary<string, Pcg32> _streams = new(StringComparer.Ordinal);

    private RngStreams(ulong seed) => Seed = seed;

    public ulong Seed { get; }

    public static RngStreams FromSeed(ulong seed)
    {
        var streams = new RngStreams(seed);
        foreach (string name in Names) streams._streams[name] = Derive(seed, name);
        return streams;
    }

    /// <summary>Rebuilds the streams from a save. A stream missing from the save starts fresh from the seed.</summary>
    public static RngStreams Import(ulong seed, IReadOnlyDictionary<string, RngState> states)
    {
        var streams = new RngStreams(seed);
        foreach (string name in Names)
            streams._streams[name] = states.TryGetValue(name, out var state) ? new Pcg32(state) : Derive(seed, name);
        return streams;
    }

    public Pcg32 Get(string name) =>
        _streams.TryGetValue(name, out var rng) ? rng : throw new ArgumentException($"Unknown random stream '{name}'.", nameof(name));

    public Dictionary<string, RngState> Export()
    {
        var result = new Dictionary<string, RngState>(StringComparer.Ordinal);
        foreach (var (name, rng) in _streams) result[name] = rng.State;
        return result;
    }

    private static Pcg32 Derive(ulong seed, string name)
    {
        // Mix the seed with a stable hash of the name, then take two SplitMix64 outputs as state and sequence.
        ulong x = seed ^ Fnv1a(name);
        ulong state = SplitMix64(ref x);
        ulong sequence = SplitMix64(ref x);
        return Pcg32.Seeded(state, sequence);
    }

    private static ulong SplitMix64(ref ulong x)
    {
        unchecked
        {
            x += 0x9E3779B97F4A7C15UL;
            ulong z = x;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    private static ulong Fnv1a(string text)
    {
        unchecked
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 1099511628211UL;
            }
            return hash;
        }
    }
}
