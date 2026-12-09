using System.Globalization;

namespace Simblossom.Contracts;

public enum MarkerKind { FieldSign, LotForSale, LotEmpty, LotBuilt, Footbridge }

/// <summary>One place the building view marks: its id, what it is, where on the farm (world units), its label and the target it stands for.</summary>
public sealed record BuildingMarker(string Id, MarkerKind Kind, TargetId Target, Pt At, WorldTagView Tag, string Icon);

/// <summary>What the presenter needs to know about the game, as plain answers (it reads no state itself).</summary>
public sealed record BuildingViewFacts(
    IReadOnlyList<FieldSnapshot> Fields,
    bool IsPractice,
    int Chapter,
    int BridgeLevel,
    Func<string, bool> LotHasField,
    Func<string, bool> LotBuilt,
    Func<string, bool> LotOwned);

/// <summary>
/// P30.14: the building view's markers. They were the floating tags on the farm (FarmScreen.RefreshTags); the rules carry over:
/// land across the river is hidden until the footbridge is mended, the practice farm has no lots for sale, and from Chapter 2 the
/// broken footbridge says what it is. The label comes from <see cref="WorldTagPresenter"/>, so icons-only still carries its words for
/// the screen reader.
/// </summary>
public static class BuildingViewPresenter
{
    public static IReadOnlyList<BuildingMarker> Markers(FarmLayout layout, BuildingViewFacts facts, bool iconsOnly)
    {
        var markers = new List<BuildingMarker>();

        foreach (var field in facts.Fields)
        {
            if (!layout.Fields.TryGetValue(field.Id, out var fl)) continue;
            markers.Add(new BuildingMarker("buildview.sign." + field.Id, MarkerKind.FieldSign, new TargetId(TargetId.Sign, field.Id), fl.Sign,
                WorldTagPresenter.Present(field.SignText, iconsOnly, field.CanUpgrade), "ui/icons/hoe"));
        }

        bool mended = facts.BridgeLevel >= 2;
        if (!facts.IsPractice)
        {
            foreach (var lot in layout.Lots)
            {
                if (!mended && layout.AcrossRiver(lot)) continue;
                if (facts.LotHasField(lot.Key)) continue;

                var target = new TargetId(TargetId.Lot, lot.Key);
                string id = "buildview.lot." + lot.Key;
                if (facts.LotBuilt(lot.Key))
                {
                    markers.Add(new BuildingMarker(id, MarkerKind.LotBuilt, target, lot.Centre, WorldTagPresenter.Present("Built", iconsOnly), "ui/icons/storage"));
                }
                else if (lot.IsParcel && !facts.LotOwned(lot.Key))
                {
                    markers.Add(new BuildingMarker(id, MarkerKind.LotForSale, target, lot.Sign ?? lot.Centre,
                        WorldTagPresenter.Present($"For sale · {lot.Price.ToString("N0", CultureInfo.InvariantCulture)}", iconsOnly), "ui/icons/coins"));
                }
                else
                {
                    markers.Add(new BuildingMarker(id, MarkerKind.LotEmpty, target, lot.Centre, WorldTagPresenter.Present("+ Build", iconsOnly), "ui/icons/storage"));
                }
            }

            if (layout.River is { } river && !mended && facts.Chapter >= 2)
            {
                markers.Add(new BuildingMarker("buildview.footbridge", MarkerKind.Footbridge, new TargetId(TargetId.Footbridge),
                    new Pt(river.BridgeBox.Centre.X, river.BridgeBox.Y - 6), WorldTagPresenter.Present("Broken footbridge", iconsOnly), "ui/icons/hoe"));
            }
        }

        return markers;
    }

    /// <summary>The picture of a build-menu item standing on a lot, placed so its anchor sits on the lot centre (null when the item has no art).</summary>
    public static PlacedArt? BuiltItemArt(FarmLayout layout, LotLayout lot, string itemKey)
    {
        var item = layout.BuildMenu.FirstOrDefault(b => b.Key == itemKey);
        return item?.Asset is null ? null : new PlacedArt(item.Asset, new Box(lot.Centre.X - item.AnchorX, lot.Centre.Y - item.AnchorY, item.W, item.H));
    }

    /// <summary>
    /// 31.1: what is drawn on each lot: farmland where a field was built, otherwise the building noted on it ("lot.&lt;key&gt;" in the notes).
    /// The farm and the building view both ask here, so a built lot looks the same in both.
    /// </summary>
    public static IReadOnlyList<PlacedArt> LotPictures(FarmLayout layout, IReadOnlyDictionary<string, string> notes, Func<string, bool> lotHasField)
    {
        var pictures = new List<PlacedArt>();
        foreach (var lot in layout.Lots)
        {
            if (lotHasField(lot.Key)) pictures.Add(lot.Farmland);
            else if (notes.TryGetValue("lot." + lot.Key, out string? item) && BuiltItemArt(layout, lot, item) is { } art) pictures.Add(art);
        }
        return pictures;
    }

    /// <summary>True when the open card no longer matches its place: the place is gone, or it has become another kind (an empty lot that was built on).</summary>
    public static bool CardIsStale(BuildingMarker shown, BuildingMarker? now) => now is null || now.Kind != shown.Kind;

    /// <summary>The argument that opens the building view on a place: "lot:river", "sign:field", "footbridge".</summary>
    public static string Argument(TargetId target) => target.Kind == TargetId.Footbridge ? "footbridge" : $"{target.Kind}:{target.Key}";

    /// <summary>The marker an argument names, or null.</summary>
    public static BuildingMarker? Find(IReadOnlyList<BuildingMarker> markers, string? argument)
    {
        if (string.IsNullOrEmpty(argument)) return null;
        foreach (var marker in markers)
            if (Argument(marker.Target) == argument) return marker;
        return null;
    }
}
