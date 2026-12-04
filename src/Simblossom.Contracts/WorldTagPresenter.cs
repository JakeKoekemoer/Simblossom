namespace Simblossom.Contracts;

/// <summary>What a world tag shows on the farm and what a screen reader says for it.</summary>
/// <param name="Visible">The text drawn next to the tag's icon; empty when only the icon shows.</param>
/// <param name="Words">The whole meaning in words, for the screen reader (colour and icons are never the only cue).</param>
public readonly record struct WorldTagView(string Visible, string Words)
{
    public bool ShowsText => Visible.Length > 0;
}

/// <summary>
/// SB-6: the tags standing on the farm ("Home Field Lv 1", "For sale · 600", "+ Build") can show only their icon. The choice
/// of what to show lives here, not in the view. The upgrade arrow stays in the icon-only view, so an available upgrade is
/// still seen without reading.
/// </summary>
public static class WorldTagPresenter
{
    public static WorldTagView Present(string words, bool iconsOnly, bool upgrade = false)
    {
        string spoken = upgrade ? $"{words}, upgrade available" : words;
        if (iconsOnly) return new WorldTagView(upgrade ? "↑" : "", spoken);
        return new WorldTagView(upgrade ? $"{words} ↑" : words, spoken);
    }
}
