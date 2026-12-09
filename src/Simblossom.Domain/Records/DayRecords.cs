namespace Simblossom.Domain.Records;

/// <summary>Where coins came from or went (P30.26). The reports say "Store", "Market", never a bare total.</summary>
public enum CoinFlow { Store, Market, Stand, Orders, Story, Animals, Kitchen, Inn, Build, Land, Seeds, Other }

/// <summary>Today so far: coins in and out by source, crops harvested and sold. Written by the rules, read by the reports; never by a view.</summary>
public sealed class DayLedger
{
    private readonly Dictionary<CoinFlow, int> _in = new();
    private readonly Dictionary<CoinFlow, int> _out = new();

    public Dictionary<string, int> HarvestedCrops { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> SoldCrops { get; } = new(StringComparer.Ordinal);

    public int TotalEarned { get; private set; }
    public int TotalSpent { get; private set; }

    public void Earn(CoinFlow flow, int amount)
    {
        if (amount <= 0) return;
        _in[flow] = _in.GetValueOrDefault(flow) + amount;
        TotalEarned += amount;
    }

    public void Spend(CoinFlow flow, int amount)
    {
        if (amount <= 0) return;
        _out[flow] = _out.GetValueOrDefault(flow) + amount;
        TotalSpent += amount;
    }

    public int Earned(CoinFlow flow) => _in.GetValueOrDefault(flow);
    public int Spent(CoinFlow flow) => _out.GetValueOrDefault(flow);

    public void Harvested(string cropId, int quantity)
    {
        if (quantity > 0) HarvestedCrops[cropId] = HarvestedCrops.GetValueOrDefault(cropId) + quantity;
    }

    public void Sold(string itemId, int quantity)
    {
        if (quantity > 0) SoldCrops[itemId] = SoldCrops.GetValueOrDefault(itemId) + quantity;
    }

    public IReadOnlyDictionary<CoinFlow, int> EarnedBySource => _in;
    public IReadOnlyDictionary<CoinFlow, int> SpentBySource => _out;

    public void Clear()
    {
        _in.Clear();
        _out.Clear();
        HarvestedCrops.Clear();
        SoldCrops.Clear();
        TotalEarned = TotalSpent = 0;
    }
}

/// <summary>One finished day.</summary>
public sealed class DayRecord
{
    public int DayIndex { get; init; }
    public int CoinsAtEnd { get; init; }
    public int Earned { get; init; }
    public int Spent { get; init; }
    public Dictionary<CoinFlow, int> EarnedBySource { get; init; } = new();
    public Dictionary<CoinFlow, int> SpentBySource { get; init; } = new();
    public Dictionary<string, int> Harvested { get; init; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> Sold { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Plots by state at the end of the day.</summary>
    public int Growing { get; init; }
    public int Ready { get; init; }
    public int NeedWater { get; init; }
    public int Empty { get; init; }
}

/// <summary>The last two years of days (the oldest drop off), saved with the farm.</summary>
public sealed class RecordsJournal
{
    public const int MaxDays = 2 * 4 * 56; // two years of the longest seasons

    private readonly List<DayRecord> _days = [];

    public IReadOnlyList<DayRecord> Days => _days;

    public void Add(DayRecord record)
    {
        int at = _days.FindIndex(d => d.DayIndex == record.DayIndex);
        if (at >= 0) _days[at] = record;
        else _days.Add(record);
        while (_days.Count > MaxDays) _days.RemoveAt(0);
    }

    public DayRecord? Find(int dayIndex) => _days.Find(d => d.DayIndex == dayIndex);
}
