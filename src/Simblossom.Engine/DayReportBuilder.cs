using Simblossom.Contracts;
using Simblossom.Domain.Records;

namespace Simblossom.Engine;

public enum DayReportKind { Today, Morning }

/// <summary>P30.27: builds the day report from the ledger (today so far) or the last night's record (the morning), plus every crop growing now.</summary>
public sealed partial class GameSession
{
    public DayReport BuildDayReport(DayReportKind kind)
    {
        var state = State;
        var ledger = state.Wallet.Ledger;
        DayRecord? record = null;
        string title, subtitle;
        if (kind == DayReportKind.Morning)
        {
            record = state.Records.Find(state.Date.DayIndex - 1);
            title = "Yesterday";
            subtitle = state.Date.DayIndex > 0 ? Domain.Calendar.GameDate.FromDayIndex(state.Date.DayIndex - 1).ToLongText() : "";
        }
        else
        {
            title = "Today so far";
            subtitle = state.Date.ToLongText();
        }

        IReadOnlyDictionary<CoinFlow, int> earnedBy = kind == DayReportKind.Morning ? record?.EarnedBySource ?? [] : ledger.EarnedBySource;
        IReadOnlyDictionary<CoinFlow, int> spentBy = kind == DayReportKind.Morning ? record?.SpentBySource ?? [] : ledger.SpentBySource;
        IReadOnlyDictionary<string, int> harvested = kind == DayReportKind.Morning ? record?.Harvested ?? [] : ledger.HarvestedCrops;
        IReadOnlyDictionary<string, int> sold = kind == DayReportKind.Morning ? record?.Sold ?? [] : ledger.SoldCrops;
        int earned = kind == DayReportKind.Morning ? record?.Earned ?? 0 : ledger.TotalEarned;
        int spent = kind == DayReportKind.Morning ? record?.Spent ?? 0 : ledger.TotalSpent;

        var crops = new List<CropDayLine>();
        foreach (string id in harvested.Keys.Union(sold.Keys).Order(StringComparer.Ordinal))
        {
            string name = Content.Items.TryGetValue(id, out var item) ? item.Name : id;
            crops.Add(new CropDayLine(id, name, harvested.GetValueOrDefault(id), sold.GetValueOrDefault(id)));
        }

        var plots = Snapshot.Plots;
        var growing = new List<PlotSnapshot>();
        int empty = 0;
        foreach (var plot in plots)
        {
            if (plot.CropId is not null && plot.Status is not (PlotStatus.Empty or PlotStatus.Overgrown)) growing.Add(plot);
            else if (plot.Status == PlotStatus.Empty) empty++;
        }

        return new DayReport(title, subtitle, earned, spent, Lines(earnedBy), Lines(spentBy), crops, growing, empty, kind == DayReportKind.Today || record is not null);
    }

    private static List<ReportLine> Lines(IReadOnlyDictionary<CoinFlow, int> flows) =>
        flows.Where(p => p.Value > 0).OrderByDescending(p => p.Value).ThenBy(p => p.Key).Select(p => new ReportLine(p.Key.ToString(), p.Value)).ToList();
}

public sealed partial class GameSession
{
    /// <summary>P30.28: the journal of finished days as chart points, oldest first.</summary>
    public IReadOnlyList<DayPoint> BuildRecordPoints()
    {
        var points = new List<DayPoint>(State.Records.Days.Count);
        foreach (var d in State.Records.Days.OrderBy(d => d.DayIndex))
        {
            var date = Domain.Calendar.GameDate.FromDayIndex(d.DayIndex);
            points.Add(new DayPoint(d.DayIndex, date.Season.ToString(), date.Day, d.CoinsAtEnd, d.Earned, d.Spent, d.Harvested.Values.Sum(), d.Sold.Values.Sum()));
        }
        return points;
    }
}
