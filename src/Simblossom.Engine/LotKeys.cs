using System.Collections.Concurrent;

namespace Simblossom.Engine;

/// <summary>The flag name that says a lot is owned, made once per lot (P30.11: it was a new string for every clutter and decor spot on every frame).</summary>
internal static class LotKeys
{
    private static readonly ConcurrentDictionary<string, string> OwnedKeys = new(StringComparer.Ordinal);

    public static string Owned(string lot) => OwnedKeys.GetOrAdd(lot, static l => "lot.owned." + l);
}
