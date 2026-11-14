using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Fishing;

/// <summary>What the almanac knows of one species.</summary>
public sealed class SpeciesRecord
{
    public bool Seen { get; set; }
    public int TimesCaught { get; set; }
    public int BestLengthCm { get; set; }
    public FishColour BestColour { get; set; }
}

/// <summary>
/// SB-13: the Pond almanac and the Legendary's bookkeeping. A fish is Seen when it is landed (kept or released) and Caught when kept; the
/// best catch is the longest one kept. The counters feed the odds (pity) and the once-a-season rule.
/// </summary>
public sealed class FishingRecords
{
    public Dictionary<string, SpeciesRecord> Species { get; } = new(StringComparer.Ordinal);

    /// <summary>Landings since the last Legendary (the pity counter).</summary>
    public int CatchesSinceLegendary { get; set; }

    /// <summary>The season index (year x 4 + season) in which the Legendary was last landed, or -1.</summary>
    public int LegendarySeason { get; set; } = -1;

    /// <summary>A Legendary has been landed and the village does not know yet (told in the next Morning summary).</summary>
    public bool NewsPending { get; set; }

    /// <summary>The Framed fish print has been won (all fourteen kept) but not yet delivered, or delivered.</summary>
    public bool PrintPending { get; set; }
    public bool PrintGiven { get; set; }

    public static int SeasonIndex(GameDate date) => (date.Year - 1) * GameDate.SeasonsPerYear + (int)date.Season;

    public SpeciesRecord Of(string speciesId)
    {
        if (!Species.TryGetValue(speciesId, out var record)) Species[speciesId] = record = new SpeciesRecord();
        return record;
    }

    public SpeciesRecord? Find(string speciesId) => Species.GetValueOrDefault(speciesId);

    public FishLuck Luck(GameDate today) => new(CatchesSinceLegendary, LegendarySeason == SeasonIndex(today));

    /// <summary>Is this season's Legendary taken (the almanac says "seen, not biting")?</summary>
    public bool LegendaryResting(GameDate today) => LegendarySeason == SeasonIndex(today);

    /// <summary>A fish was landed. Counts for the pity and the season whether it is kept or released.</summary>
    public void Landed(FishDefinition species, GameDate today)
    {
        Of(species.Id).Seen = true;
        if (species.Tier == FishTier.Legendary)
        {
            CatchesSinceLegendary = 0;
            LegendarySeason = SeasonIndex(today);
            NewsPending = true;
        }
        else CatchesSinceLegendary++;
    }

    /// <summary>Is this the longest of its species yet (and not the first)?</summary>
    public bool WouldBeRecord(string speciesId, int lengthCm) => Find(speciesId) is { TimesCaught: > 0 } r && lengthCm > r.BestLengthCm;

    /// <summary>A fish was kept: it counts as caught, and the best is remembered. Returns true when it beat the record.</summary>
    public bool Kept(FishInstance fish, FishRules rules)
    {
        var record = Of(fish.SpeciesId);
        bool beat = record.TimesCaught > 0 && fish.LengthCm > record.BestLengthCm;
        record.Seen = true;
        record.TimesCaught++;
        if (record.TimesCaught == 1 || fish.LengthCm > record.BestLengthCm)
        {
            record.BestLengthCm = fish.LengthCm;
            record.BestColour = fish.Colour;
        }
        if (!PrintGiven && !PrintPending && rules.Species.All(s => Find(s.Id) is { TimesCaught: > 0 })) PrintPending = true;
        return beat;
    }

    public int CaughtSpecies(FishRules rules) => rules.Species.Count(s => Find(s.Id) is { TimesCaught: > 0 });
}
