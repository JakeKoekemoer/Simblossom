namespace Simblossom.Contracts;

/// <summary>One labelled number in a report ("Store", 86).</summary>
public sealed record ReportLine(string Label, int Amount);

/// <summary>One crop's day: what was picked and what was sold (P30.27).</summary>
public sealed record CropDayLine(string CropId, string Name, int Harvested, int Sold);

/// <summary>
/// A day's report (P30.27): money in and out with where it came from, the crops picked and sold, and every crop growing now with its bars.
/// Built by the Engine from the day records; a view only lays it out.
/// </summary>
public sealed record DayReport(
    string Title,
    string Subtitle,
    int Earned,
    int Spent,
    IReadOnlyList<ReportLine> EarnedBy,
    IReadOnlyList<ReportLine> SpentBy,
    IReadOnlyList<CropDayLine> Crops,
    IReadOnlyList<PlotSnapshot> Growing,
    int Empty,
    bool HasRecord);
