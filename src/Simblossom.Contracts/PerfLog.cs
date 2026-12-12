using System.Globalization;
using System.Net;
using System.Text;

namespace Simblossom.Contracts;

/// <summary>One part of the game and what it has cost.</summary>
public sealed record PerfArea(string Name, int Count, double TotalMs, double AverageMs, double P95Ms, double WorstMs, double BudgetMs, int OverBudget);

/// <summary>One slow moment: what took how long, how far into the session and on which screen.</summary>
public sealed record PerfMoment(string Area, double Ms, double AtSeconds, string Where);

/// <summary>Memory at one moment.</summary>
public sealed record PerfSample(double AtSeconds, string Where, double TotalMb, double ManagedMb, int Collections);

/// <summary>
/// Collects how long things took and turns it into a page to read. It has no clock of its own: the app times things and
/// tells it. Safe to call from any thread, and recording an area already seen allocates nothing, so the audio thread can
/// use it. Only Debug builds feed it.
/// </summary>
public sealed class PerfLog
{
    /// <summary>How many of the slowest moments are remembered.</summary>
    public const int WorstKept = 40;

    // Times are counted in buckets for the percentile: quarter milliseconds up to 50 ms, then 5 ms up to a second.
    private const int Fine = 200, Coarse = 191;

    private sealed class Tally
    {
        public int Count, OverBudget;
        public double Total, Worst, Budget;
        public readonly int[] Buckets = new int[Fine + Coarse];
    }

    private struct Moment
    {
        public string Area, Where;
        public double Ms, At;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, Tally> _areas = new(StringComparer.Ordinal);
    private readonly Moment[] _worst = new Moment[WorstKept];
    private readonly List<PerfSample> _samples = [];
    private int _worstCount;

    /// <summary>Sets what an area is allowed to take, so overruns are counted.</summary>
    public void Budget(string area, double ms)
    {
        lock (_gate) Of(area).Budget = ms;
    }

    public void Record(string area, double ms, double atSeconds, string where)
    {
        lock (_gate)
        {
            var tally = Of(area);
            tally.Count++;
            tally.Total += ms;
            tally.Worst = Math.Max(tally.Worst, ms);
            if (tally.Budget > 0 && ms > tally.Budget) tally.OverBudget++;
            tally.Buckets[BucketOf(ms)]++;

            int slot = _worstCount;
            if (_worstCount < WorstKept)
            {
                _worstCount++;
            }
            else
            {
                slot = 0;
                for (int i = 1; i < WorstKept; i++)
                    if (_worst[i].Ms < _worst[slot].Ms) slot = i;
                if (_worst[slot].Ms >= ms) return;
            }
            _worst[slot] = new Moment { Area = area, Where = where, Ms = ms, At = atSeconds };
        }
    }

    public void Sample(double atSeconds, string where, double totalMb, double managedMb, int collections)
    {
        lock (_gate) _samples.Add(new PerfSample(atSeconds, where, totalMb, managedMb, collections));
    }

    /// <summary>Every area that has been timed, the one that has cost the most altogether first.</summary>
    public IReadOnlyList<PerfArea> Areas()
    {
        lock (_gate)
        {
            return _areas.Where(a => a.Value.Count > 0)
                .Select(a => new PerfArea(a.Key, a.Value.Count, a.Value.Total, a.Value.Total / a.Value.Count, Percentile(a.Value, 0.95),
                    a.Value.Worst, a.Value.Budget, a.Value.OverBudget))
                .OrderByDescending(a => a.TotalMs)
                .ToList();
        }
    }

    public IReadOnlyList<PerfMoment> Worst()
    {
        lock (_gate)
        {
            return _worst.Take(_worstCount).Select(m => new PerfMoment(m.Area, m.Ms, m.At, m.Where)).OrderByDescending(m => m.Ms).ToList();
        }
    }

    public IReadOnlyList<PerfSample> Samples()
    {
        lock (_gate) return _samples.ToList();
    }

    /// <summary>The same report as <see cref="ToHtml"/> for a script to read: areas, the worst moments and the memory samples.</summary>
    public string ToJson(string device, IReadOnlyList<string> notes, double seconds)
    {
        using var stream = new MemoryStream();
        using (var json = new System.Text.Json.Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            json.WriteString("device", device);
            json.WriteNumber("seconds", seconds);
            json.WriteStartArray("notes");
            foreach (var note in notes) json.WriteStringValue(note);
            json.WriteEndArray();
            json.WriteStartArray("areas");
            foreach (var a in Areas())
            {
                json.WriteStartObject();
                json.WriteString("name", a.Name);
                json.WriteNumber("count", a.Count);
                json.WriteNumber("totalMs", a.TotalMs);
                json.WriteNumber("averageMs", a.AverageMs);
                json.WriteNumber("p95Ms", a.P95Ms);
                json.WriteNumber("worstMs", a.WorstMs);
                json.WriteNumber("budgetMs", a.BudgetMs);
                json.WriteNumber("overBudget", a.OverBudget);
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteStartArray("worst");
            foreach (var m in Worst())
            {
                json.WriteStartObject();
                json.WriteString("area", m.Area);
                json.WriteNumber("ms", m.Ms);
                json.WriteNumber("atSeconds", m.AtSeconds);
                json.WriteString("where", m.Where);
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteStartArray("samples");
            foreach (var m in Samples())
            {
                json.WriteStartObject();
                json.WriteNumber("atSeconds", m.AtSeconds);
                json.WriteString("where", m.Where);
                json.WriteNumber("totalMb", m.TotalMb);
                json.WriteNumber("managedMb", m.ManagedMb);
                json.WriteNumber("collections", m.Collections);
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>A page that stands on its own: no scripts, nothing fetched.</summary>
    public string ToHtml(string device, IReadOnlyList<string> notes, double seconds)
    {
        var areas = Areas();
        var worst = Worst();
        var samples = Samples();
        var html = new StringBuilder();
        html.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>Simblossom performance</title><style>")
            .Append("body{font:14px/1.5 system-ui,sans-serif;margin:32px;max-width:1000px;color:#222}")
            .Append("table{border-collapse:collapse;margin:8px 0 24px;width:100%}th,td{border-bottom:1px solid #ddd;padding:4px 10px;text-align:right}")
            .Append("th:first-child,td:first-child{text-align:left}th{background:#f4f1e8}.over{font-weight:700;color:#9b2c1f}")
            .Append(".bar{display:inline-block;height:9px;background:#4f6b53;margin-right:6px}</style></head><body>")
            .Append("<h1>Simblossom performance</h1><p>").Append(Escape(device)).Append(" · ").Append(Number(seconds / 60)).Append(" minutes recorded</p>");
        if (notes.Count > 0)
        {
            html.Append("<ul>");
            foreach (var note in notes) html.Append("<li>").Append(Escape(note)).Append("</li>");
            html.Append("</ul>");
        }

        if (areas.Count == 0)
        {
            html.Append("<p>Nothing was recorded.</p></body></html>");
            return html.ToString();
        }

        double all = areas.Sum(a => a.TotalMs);
        html.Append("<h2>Biggest hits</h2><p>By time spent altogether. Areas can contain one another (a screen's opening includes what it draws), so the shares do not add up to the session.</p>")
            .Append("<table><tr><th>Area</th><th>Share</th><th>Times</th><th>Total ms</th><th>Average ms</th><th>95th ms</th><th>Worst ms</th><th>Budget ms</th><th>Over budget</th></tr>");
        foreach (var a in areas)
        {
            html.Append("<tr><td>").Append(Escape(a.Name)).Append("</td><td><span class=\"bar\" style=\"width:").Append(Number(80 * a.TotalMs / all)).Append("px\"></span>")
                .Append(Number(100 * a.TotalMs / all)).Append("%</td><td>").Append(a.Count).Append("</td><td>").Append(Number(a.TotalMs)).Append("</td><td>")
                .Append(Number(a.AverageMs)).Append("</td><td>").Append(Number(a.P95Ms)).Append("</td><td>").Append(Number(a.WorstMs)).Append("</td><td>")
                .Append(a.BudgetMs > 0 ? Number(a.BudgetMs) : "–").Append("</td><td")
                .Append(a.OverBudget > 0 ? " class=\"over\">" : ">").Append(a.BudgetMs > 0 ? a.OverBudget.ToString(CultureInfo.InvariantCulture) : "–").Append("</td></tr>");
        }
        html.Append("</table><h2>Slowest single moments</h2><table><tr><th>Area</th><th>ms</th><th>Seconds in</th><th>Screen</th></tr>");
        foreach (var m in worst)
            html.Append("<tr><td>").Append(Escape(m.Area)).Append("</td><td>").Append(Number(m.Ms)).Append("</td><td>").Append(Number(m.AtSeconds))
                .Append("</td><td>").Append(Escape(m.Where)).Append("</td></tr>");
        html.Append("</table>");

        if (samples.Count > 0)
        {
            double top = Math.Max(1, samples.Max(s => s.TotalMb));
            html.Append("<h2>Memory</h2><table><tr><th>Seconds in</th><th>Screen</th><th>Total MB</th><th>Managed MB</th><th>Garbage collections</th></tr>");
            foreach (var s in samples)
                html.Append("<tr><td>").Append(Number(s.AtSeconds)).Append("</td><td>").Append(Escape(s.Where)).Append("</td><td><span class=\"bar\" style=\"width:")
                    .Append(Number(120 * s.TotalMb / top)).Append("px\"></span>").Append(Number(s.TotalMb)).Append("</td><td>").Append(Number(s.ManagedMb))
                    .Append("</td><td>").Append(s.Collections).Append("</td></tr>");
            html.Append("</table>");
        }
        html.Append("</body></html>");
        return html.ToString();
    }

    private Tally Of(string area)
    {
        if (!_areas.TryGetValue(area, out var tally)) _areas[area] = tally = new Tally();
        return tally;
    }

    private static int BucketOf(double ms) =>
        ms < 50 ? Math.Max(0, (int)(ms * 4)) : Math.Min(Fine + Coarse - 1, Fine + (int)((ms - 50) / 5));

    private static double Percentile(Tally tally, double share)
    {
        int wanted = (int)Math.Ceiling(tally.Count * share), seen = 0;
        for (int i = 0; i < tally.Buckets.Length; i++)
        {
            seen += tally.Buckets[i];
            // The last bucket holds everything slower, so only the worst time can speak for it.
            if (seen >= wanted) return i == tally.Buckets.Length - 1 ? tally.Worst : Math.Min(tally.Worst, i < Fine ? (i + 1) / 4.0 : 50 + (i - Fine + 1) * 5.0);
        }
        return tally.Worst;
    }

    private static string Number(double value) => value.ToString(value >= 100 ? "0" : "0.#", CultureInfo.InvariantCulture);

    private static string Escape(string text) => WebUtility.HtmlEncode(text);
}
