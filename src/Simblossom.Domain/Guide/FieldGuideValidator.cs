using Simblossom.Domain.Content;
using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Guide;

/// <summary>P22.4: checks content/guide.json and every link in the whole Field guide. Each problem is one readable line.</summary>
public static class FieldGuideValidator
{
    public static IReadOnlyList<string> Validate(GameContent content)
    {
        var problems = new List<string>();
        var sections = FieldGuide.Sections.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var a in content.GuideArticles)
        {
            string name = $"guide.json: article '{a.Id}'";
            if (string.IsNullOrWhiteSpace(a.Id)) { problems.Add("guide.json: an article has no id."); continue; }
            if (!seen.Add(a.Id)) problems.Add($"{name} is used twice.");
            if (!a.Id.StartsWith("article.", StringComparison.Ordinal)) problems.Add($"{name}: an article's id starts with \"article.\".");
            if (!sections.Contains(a.Section ?? "")) problems.Add($"{name} is in an unknown section '{a.Section}'.");
            if (string.IsNullOrWhiteSpace(a.Title)) problems.Add($"{name} has no title.");
            if (string.IsNullOrWhiteSpace(a.Text)) problems.Add($"{name} has no text.");
            CheckWords(name, a.Title + " " + a.Text, problems);
        }

        var book = FieldGuide.Build(content);
        foreach (var (id, note) in content.GuideNotes)
        {
            if (book.Find(id) is null) problems.Add($"guide.json: a note is for '{id}', which is not a page.");
            CheckWords($"guide.json: note '{id}'", (note.Get ?? "") + " " + (note.Text ?? ""), problems);
        }

        foreach (var entry in book.Entries)
            foreach (string target in book.LinksOf(entry))
                if (book.Resolve(target) is null) problems.Add($"Field guide: page '{entry.Id}' links to '{target}', which is not a page.");
        return problems;
    }

    private static void CheckWords(string name, string text, List<string> problems)
    {
        foreach (string word in TipValidator.TimedWords)
            if (text.Contains(word, StringComparison.OrdinalIgnoreCase))
                problems.Add($"{name} uses timed language ('{word}'); the game has no clocks or countdowns.");
    }
}
