using System.Globalization;
using System.Text;

namespace Simblossom.Infrastructure.Crash;

/// <summary>What a list row needs: the file, a short title and when it happened (SB-36).</summary>
public sealed record CrashSummary(string FileName, string Title, DateTime When);

/// <summary>Facts about the phone and the run, collected by the App (no farm name, no save data, nothing personal).</summary>
public sealed record DeviceFacts(string AppVersion, string AndroidVersion, string Device, string Memory, string Thread);

/// <summary>A small ring of the last things the game did, so a report can say what led up to a crash.</summary>
public sealed class Breadcrumbs(int capacity = 40)
{
    private readonly Queue<string> _items = new();
    private readonly object _lock = new();

    public void Add(string text)
    {
        lock (_lock)
        {
            _items.Enqueue(text);
            while (_items.Count > capacity) _items.Dequeue();
        }
    }

    /// <summary>Oldest first.</summary>
    public IReadOnlyList<string> Snapshot()
    {
        lock (_lock) return [.. _items];
    }
}

/// <summary>
/// SB-35: crash reports are plain text files in one folder on the phone. They are written without a network, kept to the newest
/// <see cref="MaxReports"/>, and only leave the phone if the player shares one. Every method is safe to call while the app is dying:
/// failures are swallowed rather than raised.
/// </summary>
public sealed class CrashReportStore(string folder)
{
    public const int MaxReports = 20;
    private const string Prefix = "crash-", Suffix = ".txt", SeenFile = "exit-seen.txt";

    public string Folder => folder;

    public int Count => List().Count;

    /// <summary>Writes one report (atomically: a temp file, then a rename) and drops the oldest beyond twenty. Returns the file name, or "" if it could not be written.</summary>
    public string Write(DateTime when, string title, string body)
    {
        try
        {
            Directory.CreateDirectory(folder);
            string name = Unique($"{Prefix}{when:yyyyMMdd-HHmmss}");
            string path = Path.Combine(folder, name);
            string temp = path + ".tmp";
            File.WriteAllText(temp, title + "\n" + body);
            File.Move(temp, path, overwrite: true);
            Trim();
            return name;
        }
        catch (Exception)
        {
            return "";
        }
    }

    private string Unique(string stem)
    {
        string name = stem + Suffix;
        for (int i = 2; File.Exists(Path.Combine(folder, name)); i++) name = $"{stem}-{i}{Suffix}";
        return name;
    }

    private void Trim()
    {
        foreach (var old in List().Skip(MaxReports))
            try { File.Delete(Path.Combine(folder, old.FileName)); } catch (IOException) { }
    }

    /// <summary>Newest first. The title is the first line of each file.</summary>
    public IReadOnlyList<CrashSummary> List()
    {
        try
        {
            if (!Directory.Exists(folder)) return [];
            return Directory.EnumerateFiles(folder, Prefix + "*" + Suffix)
                .Select(Path.GetFileName)
                .OfType<string>()
                .Where(IsReportName)
                .OrderByDescending(n => n, StringComparer.Ordinal)
                .Select(n => new CrashSummary(n, FirstLine(Path.Combine(folder, n)), WhenOf(n)))
                .ToList();
        }
        catch (Exception)
        {
            return [];
        }
    }

    public string? Read(string fileName)
    {
        try
        {
            return IsReportName(fileName) && File.Exists(Path.Combine(folder, fileName)) ? File.ReadAllText(Path.Combine(folder, fileName)) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public bool Delete(string fileName)
    {
        try
        {
            if (!IsReportName(fileName) || !File.Exists(Path.Combine(folder, fileName))) return false;
            File.Delete(Path.Combine(folder, fileName));
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Every report in one text, newest first, each under a dividing line (one file to share, no zip).</summary>
    public string Combined()
    {
        var sb = new StringBuilder();
        foreach (var report in List())
        {
            if (Read(report.FileName) is not { } text) continue;
            if (sb.Length > 0) sb.Append("\n\n----------------------------------------\n\n");
            sb.Append(text);
        }
        return sb.ToString();
    }

    /// <summary>True when a report was written within the window of a moment (an Android exit record for a crash the game already wrote up).</summary>
    public bool HasReportNear(DateTime when, TimeSpan window) =>
        List().Any(r => (r.When - when).Duration() <= window);

    /// <summary>The timestamp (milliseconds since 1970) of the newest Android exit record already looked at, so none is reported twice.</summary>
    public long LastExitSeen
    {
        get
        {
            try { return long.TryParse(File.ReadAllText(Path.Combine(folder, SeenFile)).Trim(), CultureInfo.InvariantCulture, out long v) ? v : 0; }
            catch (Exception) { return 0; }
        }
        set
        {
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, SeenFile), value.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception) { }
        }
    }

    private static bool IsReportName(string name) =>
        name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(Suffix, StringComparison.Ordinal)
        && name.IndexOfAny(['/', '\\']) < 0 && !name.Contains("..", StringComparison.Ordinal);

    private static string FirstLine(string path)
    {
        try { return File.ReadLines(path).FirstOrDefault()?.Trim() is { Length: > 0 } line ? line : "Crash report"; }
        catch (Exception) { return "Crash report"; }
    }

    private static DateTime WhenOf(string name)
    {
        string stamp = name.Substring(Prefix.Length, Math.Min(15, name.Length - Prefix.Length - Suffix.Length));
        return DateTime.TryParseExact(stamp, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : DateTime.MinValue;
    }
}

/// <summary>The words and layout of a report, kept out of the Android hooks so they can be tested.</summary>
public static class CrashReportFormatter
{
    /// <summary>"Crash · NullReferenceException": the type only, never the message (a message can hold anything).</summary>
    public static string Title(Exception ex) => "Crash · " + ex.GetType().Name;

    /// <summary>One lap of a repeated loop of frames (up to 6 lines long) is kept, followed by how many more laps there were; the whole is capped at 120 lines.</summary>
    public static string CompactTrace(string trace)
    {
        var lines = trace.Replace(((char)13).ToString(), "").Split((char)10);
        var kept = new List<string>();
        for (int i = 0; i < lines.Length;)
        {
            bool collapsed = false;
            for (int len = 1; len <= 6 && !collapsed; len++)
            {
                int laps = 1;
                while (i + (laps + 1) * len <= lines.Length && Same(lines, i, i + laps * len, len)) laps++;
                if (laps < 3) continue;
                for (int k = 0; k < len; k++) kept.Add(lines[i + k]);
                kept.Add(len == 1 ? "   (the line above repeated " + (laps - 1) + " more times)" : "   (these " + len + " lines repeated " + (laps - 1) + " more times)");
                i += laps * len;
                collapsed = true;
            }
            if (!collapsed) kept.Add(lines[i++]);
        }
        if (kept.Count <= MaxTraceLines) return string.Join('\n', kept);
        int hidden = kept.Count - MaxTraceLines;
        var head = kept.Take(MaxTraceLines).ToList();
        head.Add("   (" + hidden + " more lines not shown)");
        return string.Join('\n', head);
    }

    private const int MaxTraceLines = 120;

    private static bool Same(string[] lines, int a, int b, int len)
    {
        for (int k = 0; k < len; k++) if (lines[a + k] != lines[b + k]) return false;
        return true;
    }

    public static string Build(DateTime when, string title, DeviceFacts device, string detail, IReadOnlyList<string> crumbs)
    {
        var sb = new StringBuilder();
        sb.Append(title).Append('\n');
        sb.Append("When: ").Append(when.ToString("d MMM yyyy HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
        sb.Append("Game: ").Append(device.AppVersion).Append('\n');
        sb.Append("Android: ").Append(device.AndroidVersion).Append('\n');
        sb.Append("Phone: ").Append(device.Device).Append('\n');
        sb.Append("Memory: ").Append(device.Memory).Append('\n');
        sb.Append("Thread: ").Append(device.Thread).Append("\n\n");
        sb.Append("What happened\n").Append(detail.TrimEnd()).Append("\n\n");
        sb.Append("Last steps (oldest first)\n");
        foreach (string crumb in crumbs) sb.Append("  ").Append(crumb).Append('\n');
        sb.Append("\nNothing in this report was sent anywhere. It holds no farm name or save data.\n");
        return sb.ToString();
    }
}

/// <summary>Android keeps a short record of how the last run ended (Android 11 and later). Only the ones that were not a normal exit are worth a report.</summary>
public static class ExitReasons
{
    /// <summary>The list title for an ApplicationExitInfo reason code, or null for a normal exit (swipe away, force stop, exit by the app itself, an update).</summary>
    public static string? Title(int reason) => reason switch
    {
        2 => "Closed by Android · signalled",
        3 => "Closed by Android · low memory",
        4 => "Crash · reported by Android",
        5 => "Crash · native code",
        6 => "Closed by Android · not responding",
        7 => "Closed by Android · failed to start",
        9 => "Closed by Android · too many resources",
        _ => null,
    };
}

/// <summary>The words of the Crash reports screen (SB-36).</summary>
public static class CrashListPresenter
{
    public const string Empty = "No crash reports. That is good news.";
    public const string Privacy = "Nothing is sent anywhere. Share a report only if you want to.";

    public static string Title(CrashSummary s) => s.Title;

    public static string When(CrashSummary s) => s.When.ToString("d MMM yyyy · HH:mm", CultureInfo.InvariantCulture);

    public static string Count(int n) => n == 1 ? "1 report" : $"{n} reports";
}
