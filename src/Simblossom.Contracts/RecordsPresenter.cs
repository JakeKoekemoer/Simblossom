namespace Simblossom.Contracts;

/// <summary>One finished day as the charts see it.</summary>
public sealed record DayPoint(int DayIndex, string Season, int DayOfSeason, int Coins, int Earned, int Spent, int Harvested, int Sold);

public enum RecordsWindow { Last14, Season, All }

public sealed record LinePoint(float X, float Y, int Value, int DayIndex);
public sealed record BarItem(float X, float Height, int Value, int DayIndex);
public sealed record SeasonMark(float X, string Label);

public sealed record LineChartModel(IReadOnlyList<LinePoint> Points, int YMax, IReadOnlyList<string> YTicks, string Description);
public sealed record BarChartModel(IReadOnlyList<BarItem> Bars, int YMax, IReadOnlyList<string> YTicks, string Description);

/// <summary>
/// P30.28: what the Records tab draws. Positions are fractions (0..1) of the chart's width and height, so the drawable only scales them.
/// Every chart has labelled ticks and a sentence for a screen reader, so the picture never carries meaning by colour alone.
/// </summary>
public sealed record RecordsView(
    LineChartModel Coins,
    BarChartModel Harvest,
    IReadOnlyList<SeasonMark> SeasonMarks,
    int FirstDay,
    int LastDay,
    string StartLabel,
    string EndLabel,
    bool IsEmpty,
    string EmptyMessage);

public static class RecordsPresenter
{
    public const int ShortWindow = 14;

    /// <summary>The next tidy top of a scale: 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 2500…</summary>
    public static int NiceMax(int value)
    {
        if (value <= 10) return 10;
        for (long scale = 10; scale <= 1_000_000_000; scale *= 10)
            foreach (double step in new[] { 1, 2, 2.5, 5 })
            {
                long candidate = (long)(scale * step);
                if (value <= candidate) return (int)candidate;
            }
        return int.MaxValue;
    }

    public static RecordsView Build(IReadOnlyList<DayPoint> all, RecordsWindow window)
    {
        var days = Window(all, window);
        if (days.Count == 0)
        {
            var emptyLine = new LineChartModel([], 10, ["0", "5", "10"], "No days recorded yet.");
            var emptyBars = new BarChartModel([], 10, ["0", "5", "10"], "No days recorded yet.");
            return new RecordsView(emptyLine, emptyBars, [], 0, 0, "", "", true, "Nothing recorded yet. Each night you sleep adds a day here.");
        }

        int last = days.Count - 1;
        float XAt(int i) => last == 0 ? 0.5f : i / (float)last;

        int coinsMax = NiceMax(days.Max(d => d.Coins));
        var line = new List<LinePoint>(days.Count);
        for (int i = 0; i < days.Count; i++)
            line.Add(new LinePoint(XAt(i), Math.Clamp(days[i].Coins / (float)coinsMax, 0f, 1f), days[i].Coins, days[i].DayIndex));

        int harvestMax = NiceMax(days.Max(d => d.Harvested));
        var bars = new List<BarItem>(days.Count);
        for (int i = 0; i < days.Count; i++)
            bars.Add(new BarItem(XAt(i), Math.Clamp(days[i].Harvested / (float)harvestMax, 0f, 1f), days[i].Harvested, days[i].DayIndex));

        var marks = new List<SeasonMark>();
        for (int i = 1; i < days.Count; i++)
            if (days[i].Season != days[i - 1].Season) marks.Add(new SeasonMark(XAt(i), days[i].Season));

        int picked = days.Sum(d => d.Harvested);
        string coinsWords = $"Coins at the end of each day, {days.Count} {(days.Count == 1 ? "day" : "days")}: from {days[0].Coins} to {days[last].Coins}, highest {days.Max(d => d.Coins)}.";
        string harvestWords = $"Crops picked each day, {days.Count} {(days.Count == 1 ? "day" : "days")}: {picked} in all, most in a day {days.Max(d => d.Harvested)}.";

        return new RecordsView(
            new LineChartModel(line, coinsMax, Ticks(coinsMax), coinsWords),
            new BarChartModel(bars, harvestMax, Ticks(harvestMax), harvestWords),
            marks, days[0].DayIndex, days[last].DayIndex, $"{days[0].Season} {days[0].DayOfSeason}", $"{days[last].Season} {days[last].DayOfSeason}", false, "");
    }

    private static List<DayPoint> Window(IReadOnlyList<DayPoint> all, RecordsWindow window)
    {
        var ordered = all.OrderBy(d => d.DayIndex).ToList();
        switch (window)
        {
            case RecordsWindow.Last14:
                return ordered.Count <= ShortWindow ? ordered : ordered.GetRange(ordered.Count - ShortWindow, ShortWindow);
            case RecordsWindow.Season:
                if (ordered.Count == 0) return ordered;
                int start = ordered.Count - 1;
                while (start > 0 && ordered[start].DayOfSeason > 1 && ordered[start - 1].Season == ordered[start].Season) start--;
                return ordered.GetRange(start, ordered.Count - start);
            default:
                return ordered;
        }
    }

    private static List<string> Ticks(int max) => ["0", (max / 2).ToString(), max.ToString()];
}
