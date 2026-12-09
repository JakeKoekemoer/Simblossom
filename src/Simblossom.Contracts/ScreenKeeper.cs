namespace Simblossom.Contracts;

/// <summary>
/// P30.23: which built full screens may be dropped. The farm is never in the list. Besides the current screen and any on the back stack,
/// only the <c>keep</c> most recently used screens stay built; a dropped screen is built again (and shown fresh) the next time it opens.
/// </summary>
public sealed class ScreenKeeper(int keep)
{
    private readonly List<string> _recent = [];   // most recent last

    public void Used(string id)
    {
        _recent.Remove(id);
        _recent.Add(id);
    }

    public void Forget(string id) => _recent.Remove(id);

    public void Clear() => _recent.Clear();

    /// <summary>The screens to drop now.</summary>
    public string[] Evictable(string current, IReadOnlyCollection<string> protectedIds)
    {
        var kept = 0;
        var drop = new List<string>();
        for (int i = _recent.Count - 1; i >= 0; i--)
        {
            string id = _recent[i];
            if (id == current || protectedIds.Contains(id)) continue;
            if (kept < keep) kept++;
            else drop.Add(id);
        }
        drop.Reverse();
        return [.. drop];
    }
}
