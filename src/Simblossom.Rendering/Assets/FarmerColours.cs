using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Assets;

/// <summary>
/// The colours of the character creator: ten swatches that recolour any piece of clothing or held item, and for each piece which of its
/// colours are the body (the main colour) and which follow it (the shades). Everything else in a piece (its outline, a ribbon, a
/// piece of fruit) keeps the colour it was drawn in, so the approved art is never edited, only drawn in another colour.
/// A recoloured piece is asked for by its asset key with the swatch after an "@": <c>farmer/top_oat@6</c>.
/// </summary>
public static class FarmerColours
{
    /// <summary>How many swatches there are (the look keeps a swatch as 0 to 9, or -1 for the colour the art was drawn in).</summary>
    public const int Count = 10;

    /// <summary>The swatches, in the order the editor shows them. The names are shown too: a colour is never the only thing that says which one it is.</summary>
    public static readonly (string Name, SvgColor Colour)[] Palette =
    [
        ("Red", Hex("#C4553F")), ("Honey", Hex("#E3B23C")), ("Sage", Hex("#8FA88A")), ("Green", Hex("#4F7A4A")), ("Teal", Hex("#4E8F8A")),
        ("Blue", Hex("#5F7FB4")), ("Plum", Hex("#7E6A9A")), ("Pink", Hex("#E8A9A0")), ("Cream", Hex("#F3EAD6")), ("Charcoal", Hex("#4F4C4A")),
    ];

    private static readonly Dictionary<string, SwapRule> Rules = new(StringComparer.Ordinal)
    {
        // Tops
        ["farmer/top_oat"] = Rule("#eadbc0", "#b7ab96", "#c7baa3"),
        ["farmer/top_berry"] = Rule("#b5564a", "#91453b", "#884038"),
        ["farmer/top_sage"] = Rule("#8fa88a", "#647661"),
        ["farmer/top_stripe"] = Rule("#4c5e86"),
        ["farmer/top_plaid"] = Rule("#854937", "#9d5641", "#b9654c"),
        ["farmer/top_honey"] = Rule("#d9a743", "#bf933b", "#a37d32"),
        ["farmer/top_vest"] = Rule("#6f93a3", "#58798a"),
        ["farmer/top_polo"] = Rule("#d98b6b", "#b96f52"),
        ["farmer/top_dots"] = Rule("#c98f5a", "#a8743f"),
        ["farmer/top_bib"] = Rule("#5f7ea8", "#46628a"),
        // Bottoms
        ["farmer/legs_olive"] = Rule("#6f7f5c"),
        ["farmer/legs_denim"] = Rule("#5f6f8a", "#97a1b3"),
        ["farmer/legs_cord"] = Rule("#684b36", "#8a6448"),
        ["farmer/legs_charcoal"] = Rule("#4f4c4a"),
        ["farmer/legs_skirt"] = Rule("#e8a9a0"),
        ["farmer/legs_cargo"] = Rule("#8c8a5a", "#6f6d44"),
        ["farmer/legs_rolled"] = Rule("#6c86a8", "#a9bad2"),
        ["farmer/legs_wide"] = Rule("#b8896b", "#9a6f52"),
        // Shoes
        ["farmer/shoes_boots"] = Rule("#5a4334", "#755744"),
        ["farmer/shoes_wellies"] = Rule("#4f6b56", "#374b3c"),
        ["farmer/shoes_canvas"] = Rule("#f3ead6"),
        ["farmer/shoes_clogs"] = Rule("#d9b25e", "#b2924d"),
        ["farmer/shoes_sandals"] = Rule("#b9654c", "#98533e"),
        ["farmer/shoes_trainers"] = Rule("#dfe6ee", "#aab4c2"),
        // Hats
        ["farmer/hat_knit"] = Rule("#b9654c", "#98533e"),
        ["farmer/hat_straw"] = Rule("#e3c98a"),
        ["farmer/hat_cap"] = Rule("#5f7b66", "#4e6554"),
        ["farmer/hat_flat"] = Rule("#7e5f44", "#654c36"),
        ["farmer/hat_beret"] = Rule("#9a3f4f", "#7a2f3e"),
        ["farmer/hat_bucket"] = Rule("#8fa8b8", "#6f8898"),
        ["farmer/hat_flowers"] = Rule("#6f9a62"),
        // Held items
        ["farmer/item_can"] = Rule("#6e9a94"),
        ["farmer/item_hoe"] = Rule("#a7adb0"),
        ["farmer/item_basket"] = Rule("#e3c98a"),
        ["farmer/item_pot"] = Rule("#b8735a"),
        ["farmer/item_crate"] = Rule("#a9805c", "#73573f"),
        ["farmer/item_rod"] = Rule("#a9814f"),
        ["farmer/item_flowers"] = Rule("#e3c98a", "#c4a864"),
        ["farmer/item_lantern"] = Rule("#5f6772", "#474e58"),
        ["farmer/item_trowel"] = Rule("#a7adb0", "#8a9094"),
        ["farmer/item_seeds"] = Rule("#e0c9a0", "#c4aa7a"),
        ["farmer/item_stick"] = Rule("#8a5a3a"),   // Grandpa's walking stick (Phase 19); not a creator choice
    };

    private static readonly Dictionary<(string, int), IReadOnlyDictionary<SvgColor, SvgColor>> Swaps = [];

    public static bool CanRecolour(string assetKey) => Rules.ContainsKey(assetKey);

    /// <summary>The colour rule of a piece, or null when it is not recoloured (skin, face and hair have their own choices).</summary>
    public static SwapRule? RuleFor(string assetKey) => Rules.GetValueOrDefault(assetKey);

    /// <summary>The key to draw a piece in a swatch: the plain key for the original colour (-1), for a piece that is not recoloured and for anything that is not a swatch.</summary>
    public static string Key(string assetKey, int swatch) =>
        swatch is >= 0 and < Count && CanRecolour(assetKey) ? $"{assetKey}@{swatch}" : assetKey;

    /// <summary>The colours to swap while drawing a piece in a swatch, or null when there is nothing to swap.</summary>
    public static IReadOnlyDictionary<SvgColor, SvgColor>? SwapFor(string assetKey, int swatch)
    {
        if (swatch is < 0 or >= Count || !Rules.TryGetValue(assetKey, out var rule)) return null;
        lock (Swaps)
        {
            if (!Swaps.TryGetValue((assetKey, swatch), out var swap))
            {
                swap = ColourSwap.Build(rule, Palette[swatch].Colour);
                Swaps[(assetKey, swatch)] = swap;
            }
            return swap;
        }
    }

    private static SwapRule Rule(string main, params string[] shades) => new(Hex(main), shades.Select(Hex).ToArray());

    private static SvgColor Hex(string hex) => new(Convert.ToByte(hex[1..3], 16), Convert.ToByte(hex[3..5], 16), Convert.ToByte(hex[5..7], 16));
}
