using Simblossom.Contracts;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Engine.Tests;

/// <summary>P30.14: which places the building view marks, and in which words. The rules were the floating tags' (FarmScreen.RefreshTags).</summary>
public class BuildingViewPresenterTests
{
    private static readonly FarmLayout Layout = FarmLayoutLoader.Load(DirectoryContentSource.ForRepo());

    private static BuildingViewFacts Facts(bool practice = false, int chapter = 3, int bridge = 1, Func<string, bool>? owned = null, Func<string, bool>? built = null, Func<string, bool>? hasField = null) =>
        new([new FieldSnapshot("field", "Home field", 6, 1, "Plain", true, 120, [])],
            practice, chapter, bridge, hasField ?? (k => k == FarmLayout.HomeField), built ?? (_ => false), owned ?? (_ => false));

    [Fact]
    public void TheHomeField_HasASignMarker_WithAnUpgradeArrowWhenOneIsAvailable()
    {
        var markers = BuildingViewPresenter.Markers(Layout, Facts(), iconsOnly: true);
        var sign = Assert.Single(markers, m => m.Kind == MarkerKind.FieldSign);
        Assert.Equal(new TargetId(TargetId.Sign, "field"), sign.Target);
        Assert.Equal("↑", sign.Tag.Visible);
        Assert.Contains("upgrade available", sign.Tag.Words);
    }

    [Fact]
    public void IconsOnly_HidesTheWords_ButKeepsThemForTheScreenReader()
    {
        var parcel = Layout.Lots.First(l => l.IsParcel && !Layout.AcrossRiver(l));
        var icons = BuildingViewPresenter.Markers(Layout, Facts(), iconsOnly: true).Single(m => m.Id == "buildview.lot." + parcel.Key);
        var words = BuildingViewPresenter.Markers(Layout, Facts(), iconsOnly: false).Single(m => m.Id == "buildview.lot." + parcel.Key);

        Assert.Equal("", icons.Tag.Visible);
        Assert.StartsWith("For sale", icons.Tag.Words);
        Assert.StartsWith("For sale", words.Tag.Visible);
        Assert.Equal(MarkerKind.LotForSale, icons.Kind);
    }

    [Fact]
    public void AnOwnedEmptyLot_OffersBuild()
    {
        var parcel = Layout.Lots.First(l => l.IsParcel && !Layout.AcrossRiver(l));
        var marker = BuildingViewPresenter.Markers(Layout, Facts(owned: k => k == parcel.Key), iconsOnly: false).Single(m => m.Id == "buildview.lot." + parcel.Key);
        Assert.Equal(MarkerKind.LotEmpty, marker.Kind);
        Assert.Equal("+ Build", marker.Tag.Visible);
    }

    [Fact]
    public void ABuiltLot_IsMarkedAsBuilt()
    {
        var parcel = Layout.Lots.First(l => l.IsParcel && !Layout.AcrossRiver(l));
        var marker = BuildingViewPresenter.Markers(Layout, Facts(owned: _ => true, built: k => k == parcel.Key), iconsOnly: false).Single(m => m.Id == "buildview.lot." + parcel.Key);
        Assert.Equal(MarkerKind.LotBuilt, marker.Kind);
    }

    [Fact]
    public void LotsAcrossTheRiver_AreHiddenUntilTheBridgeIsMended()
    {
        var across = Layout.Lots.Where(Layout.AcrossRiver).ToList();
        if (across.Count == 0) return;   // a layout with no river has none
        var hidden = BuildingViewPresenter.Markers(Layout, Facts(bridge: 1), iconsOnly: true);
        var shown = BuildingViewPresenter.Markers(Layout, Facts(bridge: 2), iconsOnly: true);
        foreach (var lot in across)
        {
            Assert.DoesNotContain(hidden, m => m.Id == "buildview.lot." + lot.Key);
            Assert.Contains(shown, m => m.Id == "buildview.lot." + lot.Key);
        }
    }

    [Fact]
    public void ThePracticeFarm_HasNoLotMarkers()
    {
        var markers = BuildingViewPresenter.Markers(Layout, Facts(practice: true), iconsOnly: true);
        Assert.DoesNotContain(markers, m => m.Kind is MarkerKind.LotForSale or MarkerKind.LotEmpty or MarkerKind.LotBuilt);
        Assert.Contains(markers, m => m.Kind == MarkerKind.FieldSign);
    }

    [Fact]
    public void TheFootbridge_IsMarkedFromChapter2_WhileItIsBroken()
    {
        if (Layout.River is null) return;
        Assert.DoesNotContain(BuildingViewPresenter.Markers(Layout, Facts(chapter: 1, bridge: 1), true), m => m.Kind == MarkerKind.Footbridge);
        Assert.Contains(BuildingViewPresenter.Markers(Layout, Facts(chapter: 2, bridge: 1), true), m => m.Kind == MarkerKind.Footbridge);
        Assert.DoesNotContain(BuildingViewPresenter.Markers(Layout, Facts(chapter: 3, bridge: 2), true), m => m.Kind == MarkerKind.Footbridge);
        Assert.DoesNotContain(BuildingViewPresenter.Markers(Layout, Facts(practice: true, chapter: 3, bridge: 1), true), m => m.Kind == MarkerKind.Footbridge);
    }

    // ---- 31.1: what stands on the lots, drawn on the building map and on the farm from the same answer ----

    private static LotLayout FirstParcel => Layout.Lots.First(l => l.IsParcel && !Layout.AcrossRiver(l));

    [Fact]
    public void ABuiltLot_ShowsTheBuildingsArt_AnchoredOnTheLotCentre()
    {
        var lot = FirstParcel;
        var notes = new Dictionary<string, string> { ["lot." + lot.Key] = "hutch" };

        var art = Assert.Single(BuildingViewPresenter.LotPictures(Layout, notes, _ => false));

        var item = Layout.BuildMenu.First(b => b.Key == "hutch");
        Assert.Equal(item.Asset, art.Asset);
        Assert.Equal(new Box(lot.Centre.X - item.AnchorX, lot.Centre.Y - item.AnchorY, item.W, item.H), art.Rect);
    }

    [Fact]
    public void AFieldOnALot_ShowsFarmland_AndNotABuilding()
    {
        var lot = FirstParcel;
        var notes = new Dictionary<string, string> { ["lot." + lot.Key] = "hutch" };

        var art = Assert.Single(BuildingViewPresenter.LotPictures(Layout, notes, k => k == lot.Key));

        Assert.Equal(lot.Farmland, art);
    }

    [Fact]
    public void AnEmptyLot_ShowsNothing() =>
        Assert.Empty(BuildingViewPresenter.LotPictures(Layout, new Dictionary<string, string>(), _ => false));

    [Fact]
    public void AnItemWithNoArt_ShowsNothing()
    {
        var lot = FirstParcel;
        var notes = new Dictionary<string, string> { ["lot." + lot.Key] = "no-such-item" };
        Assert.Empty(BuildingViewPresenter.LotPictures(Layout, notes, _ => false));
        Assert.Null(BuildingViewPresenter.BuiltItemArt(Layout, lot, "no-such-item"));
    }

    [Fact]
    public void ABuiltLot_ChangesTheCardTheViewShows()
    {
        // The card is rebuilt from the marker kind: an empty lot offers Build, a built one the building. A kind change must reach the card.
        var lot = FirstParcel;
        var before = BuildingViewPresenter.Markers(Layout, Facts(owned: _ => true), false).Single(m => m.Id == "buildview.lot." + lot.Key);
        var after = BuildingViewPresenter.Markers(Layout, Facts(owned: _ => true, built: k => k == lot.Key), false).Single(m => m.Id == "buildview.lot." + lot.Key);
        Assert.True(BuildingViewPresenter.CardIsStale(before, after));
        Assert.False(BuildingViewPresenter.CardIsStale(before, before));
        Assert.True(BuildingViewPresenter.CardIsStale(before, null));
    }

    [Theory]
    [InlineData("lot", "river", "lot:river")]
    [InlineData("sign", "field", "sign:field")]
    [InlineData("footbridge", "", "footbridge")]
    public void ThePlaceTheViewOpensOn_IsNamedByTheTarget(string kind, string key, string expected) =>
        Assert.Equal(expected, BuildingViewPresenter.Argument(new TargetId(kind, key)));

    [Fact]
    public void OpeningOn_APlaceThatHasAMarker_FindsIt()
    {
        var markers = BuildingViewPresenter.Markers(Layout, Facts(), iconsOnly: true);
        var sign = markers.First(m => m.Kind == MarkerKind.FieldSign);
        Assert.Equal(sign.Id, BuildingViewPresenter.Find(markers, "sign:field")?.Id);
        Assert.Null(BuildingViewPresenter.Find(markers, "lot:nowhere"));
        Assert.Null(BuildingViewPresenter.Find(markers, null));
    }
}
