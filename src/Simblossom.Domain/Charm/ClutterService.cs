using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Charm;

/// <summary>An item range that clearing gives (the amount is rolled between Min and Max).</summary>
public sealed record ClutterReward(string Item, int Min, int Max);

/// <summary>One kind of clutter (content/farm-clutter.json "kinds").</summary>
/// <param name="Penalty">The charm it costs while it stands, zero or below.</param>
/// <param name="Tool">"hand" or "hoe": what the card says clears it.</param>
public sealed record ClutterKindDef(string Name, int Penalty, string Tool, IReadOnlyList<ClutterReward> Items, int Coins, string Asset, string Text);

/// <summary>The clutter kinds. Where each spot stands is in the farm layout.</summary>
public sealed record ClutterRules(IReadOnlyDictionary<string, ClutterKindDef> Kinds)
{
    public static readonly ClutterRules Empty = new(new Dictionary<string, ClutterKindDef>());
}

/// <summary>What clearing a spot gave: items and coins.</summary>
public sealed record ClutterGain(IReadOnlyList<(string Item, int Quantity)> Items, int Coins);

/// <summary>SB-18: clearing the clutter the farm starts with.</summary>
public static class ClutterService
{
    /// <summary>Rolls what clearing gives from the "events" stream. A range of one item uses no random number.</summary>
    public static ClutterGain Clear(ClutterKindDef kind, Pcg32 events)
    {
        var items = new List<(string, int)>();
        foreach (var r in kind.Items)
            items.Add((r.Item, r.Max > r.Min ? r.Min + events.NextInt(r.Max - r.Min + 1) : r.Min));
        return new ClutterGain(items, kind.Coins);
    }

    /// <summary>Said on the card and in the toast: "+2 timber", "+4 coins", or nothing for rubbish.</summary>
    public static string GainWords(ClutterGain gain, Func<string, string> itemName)
    {
        var parts = gain.Items.Select(g => $"{g.Quantity} {itemName(g.Item).ToLowerInvariant()}").ToList();
        if (gain.Coins > 0) parts.Add($"{gain.Coins} coins");
        return parts.Count == 0 ? "" : "+" + string.Join(" and ", parts);
    }
}
