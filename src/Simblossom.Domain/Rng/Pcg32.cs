namespace Simblossom.Domain.Rng;

/// <summary>The whole state of one generator: what the save file keeps.</summary>
public readonly record struct RngState(ulong State, ulong Increment);

/// <summary>
/// PCG32 (XSH-RR 64/32). Our own generator, so results are the same on every .NET version and device
/// (Appendix B21). Never use System.Random in Domain or Engine.
/// </summary>
public sealed class Pcg32
{
    private const ulong Multiplier = 6364136223846793005UL;

    private ulong _state;
    private readonly ulong _increment;

    public Pcg32(RngState state)
    {
        _state = state.State;
        _increment = state.Increment | 1UL; // the increment must be odd
    }

    /// <summary>The standard pcg32 seeding routine.</summary>
    public static Pcg32 Seeded(ulong seed, ulong sequence)
    {
        var rng = new Pcg32(new RngState(0, (sequence << 1) | 1UL));
        rng.NextUInt();
        rng._state += seed;
        rng.NextUInt();
        return rng;
    }

    public RngState State => new(_state, _increment);

    public uint NextUInt()
    {
        ulong old = _state;
        _state = unchecked(old * Multiplier + _increment);
        uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
        int rotation = (int)(old >> 59);
        return (xorShifted >> rotation) | (xorShifted << ((-rotation) & 31));
    }

    /// <summary>A whole number from 0 up to but not including <paramref name="bound"/>, with no modulo bias.</summary>
    public int NextInt(int bound)
    {
        if (bound <= 0) throw new ArgumentOutOfRangeException(nameof(bound), "The bound must be positive.");
        uint b = (uint)bound;
        uint threshold = unchecked((uint)-b) % b;
        while (true)
        {
            uint r = NextUInt();
            if (r >= threshold) return (int)(r % b);
        }
    }

    /// <summary>A whole number from <paramref name="min"/> to <paramref name="max"/>, both included. Equal ends use no roll.</summary>
    public int Range(int min, int max)
    {
        if (max < min) throw new ArgumentOutOfRangeException(nameof(max), "max must not be below min.");
        return max == min ? min : min + NextInt(max - min + 1);
    }

    /// <summary>True <paramref name="percent"/> times in a hundred.</summary>
    public bool Chance(int percent) => NextInt(100) < percent;

    /// <summary>True <paramref name="perMille"/> times in a thousand.</summary>
    public bool ChancePerMille(int perMille) => NextInt(1000) < perMille;
}
