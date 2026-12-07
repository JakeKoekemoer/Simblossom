using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Rng;

public class Pcg32Tests
{
    [Fact]
    public void ReferenceVector_MatchesThePcgDemoOutput()
    {
        // The pcg32 demo seeds with state 42, sequence 54 and prints these first values.
        var rng = Pcg32.Seeded(42, 54);

        uint[] expected = [0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e];
        foreach (uint e in expected) Assert.Equal(e, rng.NextUInt());
    }

    [Fact]
    public void SameSeed_GivesTheSameSequence()
    {
        var a = Pcg32.Seeded(123, 7);
        var b = Pcg32.Seeded(123, 7);

        for (int i = 0; i < 100; i++) Assert.Equal(a.NextUInt(), b.NextUInt());
    }

    [Fact]
    public void DifferentSequences_Differ()
    {
        var a = Pcg32.Seeded(123, 1);
        var b = Pcg32.Seeded(123, 2);

        Assert.NotEqual(
            Enumerable.Range(0, 8).Select(_ => a.NextUInt()).ToArray(),
            Enumerable.Range(0, 8).Select(_ => b.NextUInt()).ToArray());
    }

    [Fact]
    public void State_CanBeSavedAndRestored_MidSequence()
    {
        var rng = Pcg32.Seeded(99, 3);
        for (int i = 0; i < 10; i++) rng.NextUInt();

        var saved = rng.State;
        uint[] next = [rng.NextUInt(), rng.NextUInt(), rng.NextUInt()];
        var restored = new Pcg32(saved);

        Assert.Equal(next, new[] { restored.NextUInt(), restored.NextUInt(), restored.NextUInt() });
    }

    [Fact]
    public void NextInt_StaysBelowTheBound_AndCoversIt()
    {
        var rng = Pcg32.Seeded(5, 5);
        var seen = new HashSet<int>();

        for (int i = 0; i < 2000; i++)
        {
            int v = rng.NextInt(6);
            Assert.InRange(v, 0, 5);
            seen.Add(v);
        }

        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void NextInt_IsRoughlyUniform()
    {
        var rng = Pcg32.Seeded(2026, 11);
        int[] counts = new int[4];

        for (int i = 0; i < 40_000; i++) counts[rng.NextInt(4)]++;

        Assert.All(counts, c => Assert.InRange(c, 9_500, 10_500));
    }

    [Fact]
    public void NextInt_RejectsANonPositiveBound()
    {
        var rng = Pcg32.Seeded(1, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(0));
    }

    [Fact]
    public void Range_IsInclusiveAtBothEnds()
    {
        var rng = Pcg32.Seeded(8, 8);
        var seen = new HashSet<int>();

        for (int i = 0; i < 500; i++) seen.Add(rng.Range(2, 4));

        Assert.Equal([2, 3, 4], seen.Order());
    }

    [Fact]
    public void Range_WithEqualEnds_ReturnsThatValue_WithoutUsingARoll()
    {
        var rng = Pcg32.Seeded(8, 8);
        var before = rng.State;

        Assert.Equal(3, rng.Range(3, 3));
        Assert.Equal(before, rng.State);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 10_000)]
    public void Chance_ZeroNeverHits_AndAHundredAlwaysHits(int percent, int expectedHits)
    {
        var rng = Pcg32.Seeded(4, 4);
        int hits = 0;

        for (int i = 0; i < 10_000; i++) if (rng.Chance(percent)) hits++;

        Assert.Equal(expectedHits, hits);
    }

    [Fact]
    public void Chance_FourPercent_HitsAboutFourInAHundred()
    {
        var rng = Pcg32.Seeded(77, 77);
        int hits = 0;

        for (int i = 0; i < 50_000; i++) if (rng.Chance(4)) hits++;

        Assert.InRange(hits, 1_800, 2_200);
    }

    [Fact]
    public void PerMille_GivesFinerChances()
    {
        var rng = Pcg32.Seeded(3, 9);
        int hits = 0;

        for (int i = 0; i < 100_000; i++) if (rng.ChancePerMille(605)) hits++;

        Assert.InRange(hits, 59_500, 61_500);
    }
}

public class RngStreamsTests
{
    [Fact]
    public void NamedStreams_AreIndependent()
    {
        var streams = RngStreams.FromSeed(12345);

        uint weather = streams.Get(RngStreams.Weather).NextUInt();
        uint yield = streams.Get(RngStreams.Yield).NextUInt();

        Assert.NotEqual(weather, yield);
    }

    [Fact]
    public void UsingOneStream_DoesNotMoveAnother()
    {
        var a = RngStreams.FromSeed(12345);
        var b = RngStreams.FromSeed(12345);

        for (int i = 0; i < 50; i++) a.Get(RngStreams.Market).NextUInt();

        Assert.Equal(b.Get(RngStreams.Weather).NextUInt(), a.Get(RngStreams.Weather).NextUInt());
    }

    [Fact]
    public void SameSeed_SameStreams_DifferentSeed_DifferentStreams()
    {
        Assert.Equal(RngStreams.FromSeed(7).Get(RngStreams.Events).NextUInt(), RngStreams.FromSeed(7).Get(RngStreams.Events).NextUInt());
        Assert.NotEqual(RngStreams.FromSeed(7).Get(RngStreams.Events).NextUInt(), RngStreams.FromSeed(8).Get(RngStreams.Events).NextUInt());
    }

    [Fact]
    public void AllFiveNamedStreams_Exist()
    {
        var streams = RngStreams.FromSeed(1);

        // SB-27 added the "bench" stream (thoughts and visitors), so sitting never shifts the other rolls.
        Assert.Equal(["bench", "events", "fishing", "market", "orders", "requests", "weather", "yield"], streams.Export().Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ExportAndImport_ContinueTheSameSequences()
    {
        var original = RngStreams.FromSeed(2026);
        original.Get(RngStreams.Yield).NextUInt();
        original.Get(RngStreams.Orders).Range(1, 10);

        var copy = RngStreams.Import(original.Seed, original.Export());

        foreach (string name in RngStreams.Names)
            Assert.Equal(original.Get(name).NextUInt(), copy.Get(name).NextUInt());
    }

    [Fact]
    public void Import_WithAMissingStream_RebuildsItFromTheSeed()
    {
        var states = RngStreams.FromSeed(5).Export();
        states.Remove(RngStreams.Orders);

        var imported = RngStreams.Import(5, states);

        Assert.Equal(RngStreams.FromSeed(5).Get(RngStreams.Orders).NextUInt(), imported.Get(RngStreams.Orders).NextUInt());
    }

    [Fact]
    public void UnknownStreamName_Throws()
    {
        Assert.Throws<ArgumentException>(() => RngStreams.FromSeed(1).Get("luck"));
    }
}
