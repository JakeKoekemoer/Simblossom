using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Fishing;

/// <summary>One caught fish: its species, length and colour, all whole numbers so it saves and compares exactly (SB-11).</summary>
/// <param name="PatternSeed">0 to 255; picks plain, spots or stripes for the art.</param>
/// <param name="ReelSeed">Seeds how the fish moves on the reel bar. The reel is presentation only and never changes the result.</param>
public sealed record FishInstance(string SpeciesId, int LengthCm, FishColour Colour, int PatternSeed, uint ReelSeed);

/// <summary>SB-10/SB-11: rolls a fish at the moment of the bite from the "fishing" stream. The same stream state gives the same fish.</summary>
public static class FishRoller
{
    public static FishInstance Roll(FishRules rules, Season season, WeatherKind weather, int rodLevel, Pcg32 rng, FishLuck luck = default)
    {
        var weights = FishCatalog.WeightsFor(rules, season, weather, rodLevel, luck).Where(w => w.Weight > 0).ToList();
        long total = weights.Sum(w => w.Weight);
        var species = Pick(weights, rng.NextInt((int)Math.Min(total, int.MaxValue))).Fish;
        return Finish(species, rng);
    }

    /// <summary>The same roll for a chosen species (the debug "catch" command, tests).</summary>
    public static FishInstance RollSpecies(FishDefinition species, Pcg32 rng) => Finish(species, rng);

    private static FishInstance Finish(FishDefinition species, Pcg32 rng)
    {

        int length = rng.Range(species.MinCm, species.MaxCm);
        var b = species.BaseColour;
        var j = species.Jitter;
        int hue = ((b.H + rng.Range(-j.Hue, j.Hue)) % 360 + 360) % 360;
        int sat = Math.Clamp(b.S + rng.Range(-j.Saturation, j.Saturation), 0, 100);
        int light = Math.Clamp(b.L + rng.Range(-j.Lightness, j.Lightness), 0, 100);
        int pattern = rng.NextInt(256);
        uint reel = rng.NextUInt();
        return new FishInstance(species.Id, length, new FishColour(hue, sat, light), pattern, reel);
    }

    private static FishWeight Pick(IReadOnlyList<FishWeight> weights, long roll)
    {
        long running = 0;
        foreach (var w in weights)
        {
            running += w.Weight;
            if (roll < running) return w;
        }
        return weights[^1];
    }
}
