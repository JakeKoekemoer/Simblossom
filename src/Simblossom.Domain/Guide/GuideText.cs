namespace Simblossom.Domain.Guide;

/// <summary>
/// P22.4: the link markup of Field guide text. <c>[[target]]</c> or <c>[[target|label]]</c>, where target is a page id
/// ("item.wicker") or a page title ("Wicker"). Brackets that never close are plain text. A line starting "## " is a
/// subheading; lines are separated by "\n".
/// </summary>
public static class GuideText
{
    public abstract record Segment;

    public sealed record Text(string Value) : Segment;

    /// <param name="Label">The words shown; null shows the linked page's title.</param>
    public sealed record Link(string Target, string? Label) : Segment;

    public static IReadOnlyList<Segment> Parse(string text)
    {
        var parts = new List<Segment>();
        int at = 0;
        while (at < text.Length)
        {
            int open = text.IndexOf("[[", at, StringComparison.Ordinal);
            if (open < 0)
            {
                parts.Add(new Text(text[at..]));
                break;
            }
            int close = text.IndexOf("]]", open + 2, StringComparison.Ordinal);
            if (close < 0)
            {
                if (open > at) parts.Add(new Text(text[at..open]));
                parts.Add(new Text(text[open..]));
                break;
            }
            if (open > at) parts.Add(new Text(text[at..open]));
            string inside = text[(open + 2)..close];
            int bar = inside.IndexOf('|', StringComparison.Ordinal);
            parts.Add(bar < 0 ? new Link(inside.Trim(), null) : new Link(inside[..bar].Trim(), inside[(bar + 1)..].Trim()));
            at = close + 2;
        }
        return parts;
    }

    /// <summary>Every link target in the text, in order.</summary>
    public static IReadOnlyList<string> Links(string text) => Parse(text).OfType<Link>().Select(l => l.Target).ToList();
}
