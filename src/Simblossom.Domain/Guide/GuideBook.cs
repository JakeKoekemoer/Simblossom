using System.Globalization;
using System.Text;

namespace Simblossom.Domain.Guide;

/// <summary>
/// P22.4: the whole Field guide: its sections and pages, finding a page by id or title, and searching every word.
/// Built once by <see cref="FieldGuide.Build"/>; nothing in it changes afterwards.
/// </summary>
public sealed class GuideBook
{
    private readonly Dictionary<string, GuideEntry> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _byTitle = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Title, string Facts, string Body)> _search = new(StringComparer.Ordinal);

    public GuideBook(IReadOnlyList<GuideSection> sections, IReadOnlyList<GuideEntry> entries)
    {
        Sections = sections;
        Entries = entries;
        foreach (var e in entries)
        {
            _byId.TryAdd(e.Id, e);
            _byTitle.TryAdd(Fold(e.Title), e.Id);
        }
        foreach (var e in entries)
            _search[e.Id] = (Fold(e.Title), Fold(string.Join(" ", e.Facts.Select(f => f.Label + " " + Plain(f.Value)))), Fold(Plain(e.Body)));
    }

    public IReadOnlyList<GuideSection> Sections { get; }

    public IReadOnlyList<GuideEntry> Entries { get; }

    public GuideEntry? Find(string id) => _byId.GetValueOrDefault(id);

    public GuideSection? SectionOf(GuideEntry entry) => Sections.FirstOrDefault(s => s.Id == entry.Section);

    /// <summary>The page a link target names (an id, or a title in any case), or null.</summary>
    public string? Resolve(string target)
    {
        if (_byId.ContainsKey(target)) return target;
        return _byTitle.GetValueOrDefault(Fold(target));
    }

    /// <summary>The words a link shows: its label, else the linked page's title, else the target itself.</summary>
    public string LabelOf(GuideText.Link link) =>
        link.Label ?? (Resolve(link.Target) is { } id ? _byId[id].Title : link.Target);

    /// <summary>Text with the markup replaced by the words it shows; subheading marks are dropped.</summary>
    public string Plain(string text)
    {
        var sb = new StringBuilder();
        foreach (var part in GuideText.Parse(text))
            sb.Append(part switch { GuideText.Link l => LabelOf(l), GuideText.Text t => t.Value, _ => "" });
        return sb.ToString().Replace("## ", "", StringComparison.Ordinal);
    }

    /// <summary>The page's title, facts and body as plain words (for tests and reading aloud).</summary>
    public string PlainText(GuideEntry entry) =>
        entry.Title + "\n" + string.Join("\n", entry.Facts.Select(f => $"{f.Label}: {Plain(f.Value)}")) + "\n" + Plain(entry.Body);

    /// <summary>Every page a page links to (facts, body and See also), in order, without repeats.</summary>
    public IReadOnlyList<string> LinksOf(GuideEntry entry)
    {
        var links = new List<string>();
        foreach (var f in entry.Facts) links.AddRange(GuideText.Links(f.Value));
        links.AddRange(GuideText.Links(entry.Body));
        links.AddRange(entry.SeeAlso);
        return links.Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// Pages holding every word of the query (any case, accents ignored). Title matches come first, then fact matches,
    /// then the rest; within each, in table-of-contents order.
    /// </summary>
    public IReadOnlyList<GuideHit> Search(string query)
    {
        var words = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0) return [];

        var hits = new List<(int Rank, int Order, GuideHit Hit)>();
        for (int i = 0; i < Entries.Count; i++)
        {
            var e = Entries[i];
            var (title, facts, body) = _search[e.Id];
            int rank;
            if (words.All(w => title.Contains(w, StringComparison.Ordinal))) rank = 0;
            else if (words.All(w => (title + " " + facts).Contains(w, StringComparison.Ordinal))) rank = 1;
            else if (words.All(w => (title + " " + facts + " " + body).Contains(w, StringComparison.Ordinal))) rank = 2;
            else continue;
            hits.Add((rank, i, new GuideHit(e.Id, Snippet(e, words))));
        }
        return hits.OrderBy(h => h.Rank).ThenBy(h => h.Order).Select(h => h.Hit).ToList();
    }

    private string Snippet(GuideEntry e, string[] words)
    {
        var lines = e.Facts.Select(f => $"{f.Label}: {Plain(f.Value)}")
            .Concat(Plain(e.Body).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();
        string line = lines.FirstOrDefault(l => words.Any(w => Fold(l).Contains(w, StringComparison.Ordinal)))
            ?? lines.FirstOrDefault() ?? "";
        return line.Length <= 110 ? line : line[..107].TrimEnd() + "…";
    }

    /// <summary>Lower case, accents removed: "Café" and "cafe" match.</summary>
    public static string Fold(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
}
