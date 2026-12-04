namespace Simblossom.Rendering;

/// <summary>
/// P22.5 (owner): Back and Forward through the Field guide's pages, like a browser. Visiting a page after going back
/// forgets the pages ahead; visiting the page already open changes nothing; at most <see cref="MaxPages"/> are kept.
/// Screen state only: it never touches the game.
/// </summary>
public sealed class GuideHistory
{
    public const int MaxPages = 50;

    private readonly List<string> _pages = [];
    private int _at;

    public GuideHistory(string first) => Restart(first);

    public string Current => _pages[_at];

    public bool CanBack => _at > 0;

    public bool CanForward => _at < _pages.Count - 1;

    /// <summary>Starts again from one page (a deep link from elsewhere in the game).</summary>
    public void Restart(string first)
    {
        _pages.Clear();
        _pages.Add(first);
        _at = 0;
    }

    public void Visit(string page)
    {
        if (page == Current) return;
        _pages.RemoveRange(_at + 1, _pages.Count - _at - 1);
        _pages.Add(page);
        if (_pages.Count > MaxPages) _pages.RemoveRange(0, _pages.Count - MaxPages);
        _at = _pages.Count - 1;
    }

    /// <summary>The page before, now current; null (and nothing changes) when there is none.</summary>
    public string? Back() => CanBack ? _pages[--_at] : null;

    /// <summary>The page after, now current; null when there is none.</summary>
    public string? Forward() => CanForward ? _pages[++_at] : null;
}
