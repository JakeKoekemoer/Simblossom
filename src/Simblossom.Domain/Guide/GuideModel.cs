namespace Simblossom.Domain.Guide;

/// <summary>One chapter of the Field guide's table of contents.</summary>
public sealed record GuideSection(string Id, string Title, string Icon);

/// <summary>One row of a page's fact box. The value may hold link markup (<see cref="GuideText"/>).</summary>
public sealed record GuideFact(string Label, string Value);

/// <summary>
/// One page of the Field guide (P22.4).
/// </summary>
/// <param name="Id">"crop.sunflower", "item.wicker", "fish.pike", "recipe.bread", "building.store", "tip.satchel", "article.crowd".</param>
/// <param name="Group">A finer heading inside the section (a tip group, a place, a kind of item), or "".</param>
/// <param name="Icon">An asset key, or null to let the screen choose (items use their art, otherwise the section's icon).</param>
/// <param name="Body">Text with link markup; "\n" separates lines and "## " starts a subheading.</param>
/// <param name="SeeAlso">Page ids worth reading next.</param>
/// <param name="ArtItem">The item whose picture stands for the page when <paramref name="Icon"/> is null (items and what recipes make).</param>
public sealed record GuideEntry(
    string Id,
    string Section,
    string Group,
    string Title,
    string? Icon,
    IReadOnlyList<GuideFact> Facts,
    string Body,
    IReadOnlyList<string> SeeAlso,
    string? ArtItem = null);

/// <summary>A hand-written page (content/guide.json "articles").</summary>
public sealed record GuideArticleDef(string Id, string Section, string Title, string? Icon, string Text, IReadOnlyList<string>? SeeAlso = null);

/// <summary>Words added to a generated page (content/guide.json "notes"): another way to get it, and/or a closing line.</summary>
public sealed record GuideNoteDef(string? Get, string? Text);

/// <summary>A search result: the page and the line that matched, without link markup.</summary>
public sealed record GuideHit(string EntryId, string Snippet);
