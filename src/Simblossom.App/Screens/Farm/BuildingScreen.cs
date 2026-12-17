using System.Globalization;
using Microsoft.Maui.Graphics;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>
/// P30.15: the building view. The whole farm seen from above, with a marker on each place that can be built on, bought or
/// upgraded: the field signs, the lots (for sale, empty or built) and the broken footbridge. Tapping a marker opens its card;
/// nothing here asks the farmer to walk (the build, buy and upgrade commands do not check where the farmer stands). The farm
/// opens it with an argument ("lot:river", "sign:field", "footbridge") to start on that place. Labels are icons by default;
/// "Show words on labels" in Settings adds the words.
/// </summary>
public sealed class BuildingScreen : GameScreen
{
    // The farm is 2280 x 700; this is the picture's place on the 915 x 412 design.
    private const double PicX = 17, PicY = 64, PicW = 881, PicH = 270.5;
    private const double MarkerHeight = 32;

    private readonly GraphicsView _map;
    private readonly AbsoluteLayout _markerLayer;
    private readonly Border _card;
    private readonly VerticalStackLayout _cardBody = new() { Spacing = 8 };
    private readonly Label _coins;
    private readonly Label _hint;
    private IReadOnlyList<BuildingMarker> _markers = [];
    private string? _selected;   // a marker id

    public BuildingScreen(ScreenHost host) : base("buildview", host, isPanel: false)
    {
        Place(Ui.RoundButton("buildview.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("Build, buy land, upgrade", 21), 72, 16);
        _hint = Ui.Text("Tap a marker to see what you can do there.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        Place(_hint, 72, 44);

        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "buildview.coins";
        Place(Ui.Pill("buildview.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 14);

        _map = new GraphicsView { AutomationId = "buildview.map" };
        _map.Drawable = new FarmPicture(this);
        Place(_map, PicX, PicY, PicW, PicH);

        _markerLayer = new AbsoluteLayout { InputTransparent = true, CascadeInputTransparent = false, SafeAreaEdges = SafeAreaEdges.None };
        Place(_markerLayer, PicX, PicY, PicW, PicH);

        _card = Ui.Panel("buildview.card", new ScrollView { Content = _cardBody, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, radius: 22, padding: new Thickness(16, 12));
        _card.IsVisible = false;
        Place(_card, 215, 74, 485, 322);
    }

    public override void OnShown(string? argument)
    {
        _selected = null;
        _card.IsVisible = false;
        Rebuild();
        if (BuildingViewPresenter.Find(_markers, argument) is { } marker) Select(marker);
        Host.Report();
    }

    /// <summary>
    /// A panel closed over this view (build, clear lot, buy land). The markers are rebuilt, and so is the open card: it was built once for
    /// the old state, so an empty lot that was just built on still said "Build here" (31.1).
    /// </summary>
    public override void OnRevealed()
    {
        var shown = _selected is null ? null : _markers.FirstOrDefault(m => m.Id == _selected);
        Rebuild();
        if (shown is null) return;
        var now = _markers.FirstOrDefault(m => m.Id == shown.Id);
        if (!BuildingViewPresenter.CardIsStale(shown, now)) return;
        if (now is null) CloseCard();
        else ShowCard(now);
        Host.Report();
    }

    public override bool OnBack()
    {
        if (!_card.IsVisible) return false;
        CloseCard();
        return true;
    }

    // ---- the markers ----

    private bool IconsOnly => !Host.Settings.ShowLabelWords;

    private void Rebuild()
    {
        var session = Game.Session;
        if (session is null) return;
        var state = session.State;
        var facts = new BuildingViewFacts(session.Snapshot.Fields, session.IsPractice, session.Chapter, state.Level(FarmLayout.Footbridge),
            lot => state.Fields.ContainsKey(lot), lot => state.Flags.GetValueOrDefault("lot.built." + lot) != 0, lot => state.Flags.GetValueOrDefault("lot.owned." + lot) != 0);
        _markers = BuildingViewPresenter.Markers(Game.Layout, facts, IconsOnly);
        _coins.Text = state.Wallet.Coins.ToString("N0", CultureInfo.InvariantCulture);
        _hint.Text = _markers.Count == 0 ? "Nothing to build or buy here yet." : "Tap a marker to see what you can do there.";

        double sx = PicW / Game.Layout.Width, sy = PicH / Game.Layout.Height;
        var wanted = new List<TagRect>();
        foreach (var marker in _markers)
        {
            double w = IconsOnly ? 36 : 36 + marker.Tag.Visible.Length * 6.5;
            wanted.Add(new TagRect(marker.At.X * sx - w / 2, marker.At.Y * sy - MarkerHeight / 2, w, MarkerHeight));
        }
        var placed = TagLayout.Resolve(wanted, [], new TagRect(0, 0, PicW, PicH));

        _markerLayer.ClearAndRelease();
        for (int i = 0; i < _markers.Count; i++)
        {
            var marker = _markers[i];
            var label = Ui.Text(marker.Tag.Visible, 11.5, Fonts.NunitoExtraBold);
            label.IsVisible = marker.Tag.ShowsText;
            var pill = Ui.Pill(marker.Id, Row(5, new AssetIcon(marker.Icon, 15) { VerticalOptions = LayoutOptions.Center }, label), height: MarkerHeight, onTap: () => Select(marker));
            pill.Padding = new Thickness(8, 0);
            if (marker.Id == _selected) pill.BackgroundColor = Palette.Butter;
            SemanticProperties.SetDescription(pill, marker.Tag.Words);
            AbsoluteLayout.SetLayoutBounds(pill, new Rect(placed[i].X, placed[i].Y, AbsoluteLayout.AutoSize, MarkerHeight));
            _markerLayer.Children.Add(pill);
        }
        _map.Invalidate();
    }

    private void Select(BuildingMarker marker)
    {
        _selected = marker.Id;
        Rebuild();
        ShowCard(marker);
        Host.Report();
    }

    private void CloseCard()
    {
        _selected = null;
        _card.IsVisible = false;
        Rebuild();
        Host.Report();
    }

    // ---- the cards ----

    private void ShowCard(BuildingMarker marker)
    {
        _cardBody.ClearAndRelease();
        switch (marker.Kind)
        {
            case MarkerKind.FieldSign: FieldCard(marker.Target.Key); break;
            case MarkerKind.LotForSale: SaleCard(marker.Target.Key); break;
            case MarkerKind.LotEmpty: EmptyCard(marker.Target.Key); break;
            case MarkerKind.LotBuilt: BuiltCard(marker.Target.Key); break;
            case MarkerKind.Footbridge: BridgeCard(); break;
        }
        _card.IsVisible = true;
    }

    private void Header(string title, string? detail)
    {
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var heading = Ui.Heading(title, 17);
        heading.AutomationId = "buildview.card.title";
        header.Add(heading, 0);
        var close = Ui.RoundButton("buildview.card.close", null, CloseCard, size: 34, glyph: "×");
        close.Shadow = null!;
        header.Add(close, 1);
        _cardBody.Children.Add(header);
        if (!string.IsNullOrEmpty(detail))
        {
            var text = Ui.Text(detail, 12, Fonts.NunitoSemiBold, Palette.MutedText);
            text.AutomationId = "buildview.card.detail";
            _cardBody.Children.Add(text);
        }
    }

    private void Result(CommandResult result)
    {
        if ((result.Ok ? result.Note : result.Reason) is { } note) Host.Toast(note);
    }

    private void SaleCard(string lotKey)
    {
        var session = Game.Session!;
        var lot = Game.Layout.Lot(lotKey)!;
        int plots = Game.Layout.Fields.TryGetValue(lotKey, out var field) ? field.Plots.Count : 0;
        int coins = session.State.Wallet.Coins;
        string? blocked = session.LandBlocker(lotKey);
        bool open = blocked is null;
        bool starsShort = !open && lot.Stars > Simblossom.Domain.Village.InnService.Stars(session.State) && session.Chapter >= 2;
        string reason = starsShort ? $"Needs {lot.Stars} ★" : !open ? "Not for sale yet" : coins >= lot.Price ? $"Buy for {lot.Price}" : $"Need {lot.Price - coins} more";
        string detail = starsShort ? blocked! : $"Room for {plots} plots · {lot.Price.ToString("N0", CultureInfo.InvariantCulture)} coins";
        Header(lot.Name, detail);
        _cardBody.Children.Add(Ui.Button("buildview.card.buy", reason, () =>
        {
            var result = session.Execute(new BuyLand(lotKey));
            Result(result);
            if (result.Ok) { Rebuild(); CloseCard(); }
        }, open && coins >= lot.Price ? ButtonKind.Main : ButtonKind.NotYet));
    }

    private void EmptyCard(string lotKey)
    {
        var lot = Game.Layout.Lot(lotKey)!;
        int plots = Game.Layout.Fields.TryGetValue(lotKey, out var field) ? field.Plots.Count : 0;
        Header(lot.Name, $"An empty lot with room for {plots} plots or one building.");
        _cardBody.Children.Add(Ui.Button("buildview.card.build", "Build here ›", () => Host.Go($"build:{lotKey}"), ButtonKind.Main));
    }

    private void BuiltCard(string lotKey)
    {
        var session = Game.Session!;
        var lot = Game.Layout.Lot(lotKey)!;
        string built = session.BuiltOn(lotKey) ?? "";
        var item = Game.Layout.BuildMenu.FirstOrDefault(b => b.Key == built);
        Header(item?.Name ?? lot.Name, item?.Effect);
        _cardBody.Children.Add(Ui.Button("buildview.card.clearlot", "Clear lot", () => Host.Go($"build:{lotKey}"), ButtonKind.Option));
    }

    private void BridgeCard()
    {
        var session = Game.Session!;
        var row = session.BuildUpgrades().Rows.FirstOrDefault(r => r.Id == TargetId.Footbridge);
        if (row is null || row.NextName is null) { CloseCard(); return; }
        string needs = string.Join(" · ", row.Materials.Select(m => $"{m.Name} {m.Have}/{m.Need}").Append($"{row.Coins} coins"));
        string words = row.Status.Length > 0 ? row.Status : row.Locked ?? (row.CanAfford ? "Mend it" : "Not enough yet");
        Header(row.LevelName, needs);
        _cardBody.Children.Add(Ui.Button("buildview.card.mend", words, () =>
        {
            var result = session.Execute(new UpgradeBuilding(TargetId.Footbridge));
            Result(result);
            if (result.Ok) CloseCard();
        }, row.CanAfford ? ButtonKind.Main : ButtonKind.NotYet));
    }

    /// <summary>Field upgrades: the fence levels, each with its bonus and price (Appendix B6).</summary>
    private void FieldCard(string fieldId)
    {
        var session = Game.Session!;
        var field = session.Snapshot.Fields.FirstOrDefault(f => f.Id == fieldId);
        if (field is null) { CloseCard(); return; }
        Header($"{field.Name} · fence", $"{field.PlotCount} plots · price = plots × coins per plot");

        foreach (var level in field.Levels)
        {
            var row = new Grid { ColumnSpacing = 8, HeightRequest = 38 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var name = Ui.Text($"Lv {level.Level} · {level.Name}", 12.5, Fonts.NunitoExtraBold);
            var bonus = Ui.Text(level.Bonus, 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            bonus.LineBreakMode = LineBreakMode.TailTruncation;
            row.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, bonus } }, 0);

            UiButton button;
            string id = $"buildview.sheet.level{level.Level}";
            if (level.Built)
                button = Ui.Button(id, "Built", () => Host.Toast($"{level.Name} is already built."), ButtonKind.NotYet, fontSize: 11.5);
            else if (level.IsNext)
                button = Ui.Button(id, $"Upgrade for {level.Cost}", () =>
                {
                    var result = session.Execute(new UpgradeFence(fieldId));
                    Result(result);
                    if (result.Ok) { Rebuild(); if (BuildingViewPresenter.Find(_markers, $"sign:{fieldId}") is { } m) ShowCard(m); }
                }, ButtonKind.Main, fontSize: 11.5);
            else
                button = Ui.Button(id, $"{level.Cost} · needs Lv {level.Level - 1}", () => Host.Toast($"Build level {level.Level - 1} first."), ButtonKind.NotYet, fontSize: 11.5);
            button.MinimumHeightRequest = 30;
            button.Padding = new Thickness(10, 2);
            button.VerticalOptions = LayoutOptions.Center;
            row.Add(button, 1);
            _cardBody.Children.Add(row);
        }
    }

    // ---- the picture ----

    /// <summary>The farm from above: the base map, the buildings small, a dashed outline round each lot, the chosen place picked out.</summary>
    private sealed class FarmPicture(BuildingScreen screen) : IDrawable
    {
        private static readonly float[] Dash = [3f, 2.2f];

        public void Draw(ICanvas canvas, RectF rect)
        {
            var layout = screen.Game.Layout;
            var session = screen.Game.Session;
            var sprites = screen.Host.FarmScreen.Canvas.Sprites;
            float sx = rect.Width / layout.Width, sy = rect.Height / layout.Height;

            canvas.FillColor = Palette.Meadow;
            canvas.FillRoundedRectangle(rect, 10);
            if (layout.River is { } river)
            {
                sprites.DrawFitted(canvas, "scenes/farm_world_map_nobuildings", new RectF(rect.X, rect.Y, river.Map.Rect.X * sx, rect.Height));
                sprites.DrawFitted(canvas, river.Map.Asset, new RectF(rect.X + river.Map.Rect.X * sx, rect.Y, river.Map.Rect.W * sx, rect.Height));
            }
            else sprites.DrawFitted(canvas, "scenes/farm_world_map_nobuildings", rect);
            if (session is null) return;

            foreach (var building in layout.Buildings.Values)
            {
                var box = building.HitBox;
                sprites.DrawFitted(canvas, sprites.BuildingKey(building.Id, session.State.Level(building.Id)), new RectF(box.X * sx, box.Y * sy, box.W * sx, box.H * sy));
            }

            // 31.1: farmland and the buildings standing on lots (the base map is the "no buildings" one, so nothing built showed here).
            foreach (var art in BuildingViewPresenter.LotPictures(layout, session.State.Notes, session.State.Fields.ContainsKey))
                sprites.DrawFitted(canvas, art.Asset, new RectF(art.Rect.X * sx, art.Rect.Y * sy, art.Rect.W * sx, art.Rect.H * sy));

            canvas.StrokeDashPattern = Dash;
            canvas.StrokeLineJoin = LineJoin.Round;
            foreach (var lot in layout.Lots)
            {
                if (lot.Polygon.Count < 3) continue;
                bool selected = screen._selected == "buildview.lot." + lot.Key;
                canvas.StrokeColor = selected ? Palette.SageDeep : Palette.Page;
                canvas.StrokeSize = selected ? 3f : 1.8f;
                var path = new PathF();
                for (int i = 0; i < lot.Polygon.Count; i++)
                {
                    float x = lot.Polygon[i].X * sx, y = lot.Polygon[i].Y * sy;
                    if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
                }
                path.Close();
                canvas.DrawPath(path);
            }
            canvas.StrokeDashPattern = null!;
        }
    }
}
