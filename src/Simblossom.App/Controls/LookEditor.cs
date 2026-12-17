using Microsoft.Maui.Controls.Shapes;
using Simblossom.Domain.State;
using Simblossom.Rendering.Assets;

namespace Simblossom.App.Controls;

/// <summary>
/// The farmer editor shared by New farm (step 1) and the Wardrobe, as in the character creator design of 12 Nov
/// (design/updates/2026-11-12): icon tabs (Skin · Hair · Top · Bottoms · Shoes · Hat · Item), hair colour swatches on the Hair tab,
/// option tiles in a row that scrolls sideways (two rows when upright), each showing just that piece on the farmer, and a bottom bar with the previous and next category either side
/// of Woman / Man / Non-binary. Every outfit and hairstyle is open to everyone. It only edits a look value; the screen decides
/// what to do with it. On the last category the forward button becomes the Finish button (<see cref="FinishLabel"/>) and raises
/// <see cref="Finished"/>. Surprise me lives in the screen's top bar and calls <see cref="Surprise"/>.
/// </summary>
public sealed class LookEditor : Grid
{
    private static readonly (string Name, string Icon)[] Tabs =
    [
        ("Skin", "ui/icons/creator_tab_skin"), ("Hair", "ui/icons/creator_tab_hair"), ("Top", "ui/icons/creator_tab_top"),
        ("Bottoms", "ui/icons/creator_tab_bottoms"), ("Shoes", "ui/icons/creator_tab_shoes"), ("Hat", "ui/icons/creator_tab_hat"), ("Item", "ui/icons/creator_tab_item"),
    ];

    private static readonly (string Face, string Name, string Pronouns)[] Farmers = [("woman", "Woman", "she/her"), ("man", "Man", "he/him"), ("nb", "Non-binary", "they/them")];

    private readonly string _idPrefix;
    private readonly Action<string> _notify;
    private readonly Grid _tabRow = new() { ColumnSpacing = 4 };
    private readonly HorizontalStackLayout _swatches = new() { Spacing = 8, HeightRequest = 38 };
    private readonly Grid _tiles = new() { ColumnSpacing = 8, RowSpacing = 8 };
    private readonly ScrollView _tilesScroll;
    private int _tileRows = 1, _selectedColumn;
    private bool _scrollToSelected = true;
    private const double TileWidth = 100, PortraitTileWidth = 108;
    private readonly Grid _bar = new() { ColumnSpacing = 12, HorizontalOptions = LayoutOptions.Center };
    private readonly Segmented _farmers;
    private int _tab;
    private FarmerLook _look;
    private ulong _roll = 0x9E3779B97F4A7C15UL;

    /// <param name="idPrefix">"newfarm" or "wardrobe": the start of every automation id.</param>
    /// <param name="notify">Shows a short toast (the hint on the first category).</param>
    public LookEditor(string idPrefix, FarmerLook look, Action<string> notify)
    {
        _idPrefix = idPrefix;
        _look = look;
        _notify = notify;
        RowSpacing = 10;
        for (int i = 0; i < 4; i++) RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        RowDefinitions.Insert(3, new RowDefinition(GridLength.Star));

        for (int i = 0; i < Tabs.Length; i++) _tabRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _farmers = new Segmented($"{idPrefix}.farmers",
            Farmers.Select(f => new Segmented.Choice($"{idPrefix}.farmer.{f.Face}", null, $"ui/icons/creator_gender_{f.Face}", f.Name)).ToList(),
            220, 40, index => Set(_look with { Face = Farmers[index].Face }));

        _bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        this.Add(_tabRow, 0, 0);
        this.Add(_swatches, 0, 1);
        // More options than fit across: the tiles scroll sideways, and the chosen one is brought into view when a tab opens.
        _tilesScroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = _tiles };
        this.Add(_tilesScroll, 0, 2);
        this.Add(_bar, 0, 4);
        Refresh();
    }

    /// <summary>What the forward button says on the last category ("Finish" on New farm, "Done" in the Wardrobe).</summary>
    public string FinishLabel { get; set; } = "Finish";

    /// <summary>What the forward button announces on the last category, for screen readers (where it leads).</summary>
    public string FinishDescription { get; set; } = "Finish";

    /// <summary>The player pressed the Finish button on the last category.</summary>
    public event Action? Finished;

    private bool _portrait;

    /// <summary>
    /// Held upright the editor is 380 wide, not 621: the option tiles run three across in two rows instead of six in one, the tab
    /// names are a little smaller, and the bottom bar is two rows (Woman / Man / Non-binary, then previous and next category).
    /// </summary>
    public void SetPortrait(bool portrait)
    {
        if (_portrait == portrait) return;
        _portrait = portrait;
        _swatches.Spacing = portrait ? 4 : 8;
        _bar.HorizontalOptions = portrait ? LayoutOptions.Fill : LayoutOptions.Center;
        Refresh();
    }

    /// <summary>Lays <paramref name="count"/> tiles out: one row across the editor, or two rows when held upright, filled column by column so scrolling sideways shows the next ones.</summary>
    private void SetTileLayout(int count)
    {
        _tileRows = _portrait ? 2 : 1;
        int columns = Math.Max(1, (count + _tileRows - 1) / _tileRows);
        _tiles.ColumnDefinitions.Clear();
        _tiles.RowDefinitions.Clear();
        for (int i = 0; i < columns; i++) _tiles.ColumnDefinitions.Add(new ColumnDefinition(_portrait ? PortraitTileWidth : TileWidth));
        for (int i = 0; i < _tileRows; i++) _tiles.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
    }

    public event Action<FarmerLook>? Changed;

    public FarmerLook Look
    {
        get => _look;
        set
        {
            _look = value;
            _scrollToSelected = true;
            Refresh();
        }
    }

    /// <summary>"she/her", "he/him" or "they/them" for the chosen farmer.</summary>
    public string PronounWords => Farmers.FirstOrDefault(f => f.Face == _look.Face).Pronouns ?? "they/them";

    /// <summary>"Woman", "Man" or "Non-binary".</summary>
    public string FarmerWord => Farmers.FirstOrDefault(f => f.Face == _look.Face).Name ?? "Non-binary";

    private void Set(FarmerLook look)
    {
        _look = look;
        Refresh();
        Changed?.Invoke(look);
    }

    /// <summary>Rolls a random look, keeping the farmer choice (Woman, Man or Non-binary). Cosmetic only, so a tiny local generator is fine here.</summary>
    public void Surprise()
    {
        int Next(int bound)
        {
            _roll ^= _roll << 13;
            _roll ^= _roll >> 7;
            _roll ^= _roll << 17;
            return (int)(_roll % (ulong)bound);
        }

        Set(_look with
        {
            Skin = Next(5),
            HairStyle = DollLayers.HairStyles[Next(DollLayers.HairStyles.Length)].Id,
            HairColor = Next(5),
            Top = DollLayers.Tops[Next(DollLayers.Tops.Length)].Id,
            Legs = DollLayers.Bottoms[Next(DollLayers.Bottoms.Length)].Id,
            Shoes = DollLayers.Shoes[Next(DollLayers.Shoes.Length)].Id,
            Hat = DollLayers.Hats[Next(DollLayers.Hats.Length)].Id,
            Item = DollLayers.Items[Next(DollLayers.Items.Length)].Id,
            TopColor = Next(FarmerLook.ColourCount + 1) - 1,
            LegsColor = Next(FarmerLook.ColourCount + 1) - 1,
            ShoesColor = Next(FarmerLook.ColourCount + 1) - 1,
            HatColor = Next(FarmerLook.ColourCount + 1) - 1,
            ItemColor = Next(FarmerLook.ColourCount + 1) - 1,
        });
    }

    /// <summary>Back to the first category (Skin), as when the screen opens.</summary>
    public void ShowFirstCategory() => GoToTab(0);

    private void GoToTab(int index)
    {
        _tab = index;
        _scrollToSelected = true;
        Refresh();
    }

    private void Refresh()
    {
        RefreshTabs();
        RefreshSwatches();
        RefreshTiles();
        RefreshBar();
        _farmers.Select(Math.Max(0, Array.FindIndex(Farmers, f => f.Face == _look.Face)));
    }

    // ---- the icon tabs ----

    private void RefreshTabs()
    {
        _tabRow.ClearAndRelease();
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i;
            bool on = i == _tab;
            var (name, icon) = Tabs[i];

            var label = Ui.Text(name, _portrait ? 10.5 : 12.5, Fonts.NunitoExtraBold, on ? Palette.DarkInk : Palette.MutedText);
            label.HorizontalTextAlignment = TextAlignment.Center;
            label.LineBreakMode = LineBreakMode.NoWrap;
            label.InputTransparent = true;
            var picture = new AssetIcon(icon, 24) { HorizontalOptions = LayoutOptions.Center, Opacity = on ? 1 : 0.7, InputTransparent = true };
            var line = new BoxView { HeightRequest = 3, Color = on ? Palette.SageDeep : Colors.Transparent, VerticalOptions = LayoutOptions.End, InputTransparent = true };

            var content = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
            content.Add(new VerticalStackLayout { Spacing = 1, Padding = new Thickness(2, 3, 2, 2), VerticalOptions = LayoutOptions.Center, Children = { picture, label } }, 0, 0);
            content.Add(line, 0, 1);

            var tab = new Border
            {
                AutomationId = $"{_idPrefix}.tab.{name.ToLowerInvariant()}",
                MinimumHeightRequest = 50,
                BackgroundColor = on ? Color.FromRgba(251, 245, 232, 230) : Colors.Transparent,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12, 12, 0, 0) },
                Content = content,
            };
            SemanticProperties.SetDescription(tab, name + (on ? ", selected" : ""));
            tab.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); GoToTab(index); }) });
            _tabRow.Add(tab, i);
        }
    }

    // ---- hair colour ----

    private void RefreshSwatches()
    {
        _swatches.ClearAndRelease();
        string tab = Tabs[_tab].Name;
        _swatches.IsVisible = tab == "Hair" || PieceHasColours(tab);
        if (!_swatches.IsVisible) return;
        if (tab != "Hair")
        {
            AddPieceSwatches(tab);
            return;
        }
        _swatches.Spacing = _portrait ? 4 : 8;

        var caption = Ui.Text("Hair colour", 13, Fonts.NunitoExtraBold);
        caption.WidthRequest = _portrait ? 66 : 72;
        caption.VerticalOptions = LayoutOptions.Center;
        _swatches.Children.Add(caption);

        for (int i = 0; i < DollLayers.HairColours.Length; i++)
        {
            int colour = i;
            bool on = colour == _look.HairColor;
            var (name, hex) = DollLayers.HairColours[i];
            var disc = new Border
            {
                AutomationId = $"{_idPrefix}.haircolour.{i}",
                WidthRequest = 32,
                HeightRequest = 32,
                BackgroundColor = Color.FromArgb(hex),
                Stroke = new SolidColorBrush(on ? Palette.DarkInk : Palette.OptionBorder),
                StrokeThickness = on ? 3 : 1.5,
                StrokeShape = new Ellipse(),
            };
            SemanticProperties.SetDescription(disc, name + (on ? ", selected" : ""));
            disc.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); Set(_look with { HairColor = colour }); }) });
            // The chosen one has a gold ring round it as well as the dark edge.
            var halo = new Border
            {
                WidthRequest = 38,
                HeightRequest = 38,
                BackgroundColor = Colors.Transparent,
                Stroke = new SolidColorBrush(on ? Color.FromArgb("#D9B25E") : Colors.Transparent),
                StrokeThickness = 2,
                StrokeShape = new Ellipse(),
                Content = disc,
                Padding = new Thickness(2),
            };
            _swatches.Children.Add(halo);
        }

        // Never colour alone: the chosen colour is named as well.
        var chosen = Ui.Text(DollLayers.HairColours[Math.Clamp(_look.HairColor, 0, 4)].Name, 13, Fonts.NunitoBold, Palette.MutedText);
        chosen.VerticalOptions = LayoutOptions.Center;
        _swatches.Children.Add(chosen);
    }

    // ---- the colour of a piece of clothing or a held item ----

    /// <summary>Tops, bottoms and shoes always have a colour to choose; a hat or a held item only when one is chosen (no hat has no colour).</summary>
    private bool PieceHasColours(string tab) => tab switch
    {
        "Top" or "Bottoms" or "Shoes" => true,
        "Hat" => _look.Hat is not null,
        "Item" => _look.Item is not null,
        _ => false,
    };

    private int PieceColour(string tab) => tab switch
    {
        "Top" => _look.TopColor,
        "Bottoms" => _look.LegsColor,
        "Shoes" => _look.ShoesColor,
        "Hat" => _look.HatColor,
        _ => _look.ItemColor,
    };

    private FarmerLook WithPieceColour(string tab, int swatch) => tab switch
    {
        "Top" => _look with { TopColor = swatch },
        "Bottoms" => _look with { LegsColor = swatch },
        "Shoes" => _look with { ShoesColor = swatch },
        "Hat" => _look with { HatColor = swatch },
        _ => _look with { ItemColor = swatch },
    };

    /// <summary>
    /// The swatch row of a clothing tab: the colour it is wearing named at the left (never colour alone), a disc with a cross for the
    /// colour the art was drawn in, then the ten swatches. Choosing one recolours every tile on the tab as well as the farmer.
    /// </summary>
    private void AddPieceSwatches(string tab)
    {
        int current = PieceColour(tab);
        _swatches.Spacing = _portrait ? 1 : 8; // eleven discs and a name have to fit the 380 of an upright phone
        var caption = Ui.Text(current < 0 ? "Original" : FarmerColours.Palette[current].Name, _portrait ? 11 : 12, Fonts.NunitoExtraBold);
        caption.WidthRequest = _portrait ? 50 : 72;
        caption.VerticalOptions = LayoutOptions.Center;
        caption.LineBreakMode = LineBreakMode.NoWrap;
        caption.AutomationId = $"{_idPrefix}.colour.name";
        _swatches.Children.Add(caption);

        double size = _portrait ? 24 : 32, halo = size + 4;
        for (int i = -1; i < FarmerColours.Count; i++)
        {
            int swatch = i;
            bool on = swatch == current;
            string name = i < 0 ? "Original colour" : FarmerColours.Palette[i].Name;
            View inside = i < 0 ? Ui.Text("\u00d7", _portrait ? 13 : 16, Fonts.NunitoExtraBold, Palette.MutedText) : new BoxView { Color = Colors.Transparent };
            if (inside is Label cross)
            {
                cross.HorizontalOptions = LayoutOptions.Center;
                cross.VerticalOptions = LayoutOptions.Center;
                cross.InputTransparent = true;
            }
            var disc = new Border
            {
                AutomationId = $"{_idPrefix}.colour.{(i < 0 ? "original" : i.ToString())}",
                WidthRequest = size,
                HeightRequest = size,
                BackgroundColor = i < 0 ? Color.FromArgb("#FFFBF2") : Color.FromRgb(FarmerColours.Palette[i].Colour.R, FarmerColours.Palette[i].Colour.G, FarmerColours.Palette[i].Colour.B),
                Stroke = new SolidColorBrush(on ? Palette.DarkInk : Palette.OptionBorder),
                StrokeThickness = on ? 3 : 1.5,
                StrokeShape = new Ellipse(),
                Content = inside,
            };
            SemanticProperties.SetDescription(disc, name + (on ? ", selected" : ""));
            disc.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); Set(WithPieceColour(tab, swatch)); }) });
            _swatches.Children.Add(new Border
            {
                WidthRequest = halo,
                HeightRequest = halo,
                BackgroundColor = Colors.Transparent,
                Stroke = new SolidColorBrush(on ? Color.FromArgb("#D9B25E") : Colors.Transparent),
                StrokeThickness = 2,
                StrokeShape = new Ellipse(),
                Content = disc,
                Padding = new Thickness(2),
            });
        }
    }

    // ---- the option tiles ----

    private void RefreshTiles()
    {
        _tiles.ClearAndRelease();
        SetTileLayout(Tabs[_tab].Name switch
        {
            "Skin" => DollLayers.SkinNames.Length,
            "Hair" => DollLayers.HairStyles.Length,
            "Top" => DollLayers.Tops.Length,
            "Bottoms" => DollLayers.Bottoms.Length,
            "Shoes" => DollLayers.Shoes.Length,
            "Hat" => DollLayers.Hats.Length,
            _ => DollLayers.Items.Length,
        });
        _selectedColumn = 0;
        var head = DollLayers.Head(_look).ToArray();
        int column = 0;
        void Tile(string id, string name, IEnumerable<string> pieces, float fx, float fy, float zoom, FarmerLook change, bool selected) =>
            AddTile(column++, id, name, pieces, fx, fy, zoom, change, selected);

        switch (Tabs[_tab].Name)
        {
            case "Skin":
                for (int i = 0; i < DollLayers.SkinNames.Length; i++)
                    Tile($"skin.{i}", DollLayers.SkinNames[i], [$"farmer/skin_{i}", $"farmer/face_{_look.Face}"], 54, 50, 1.25f, _look with { Skin = i }, _look.Skin == i);
                break;
            case "Hair":
                foreach (var (id, name) in DollLayers.HairStyles)
                    Tile($"hair.{id}", name, DollLayers.HairBack(id, _look.HairColor).Concat(head).Append(DollLayers.HairFront(id, _look.HairColor)), 54, 52, 1.2f, _look with { HairStyle = id }, _look.HairStyle == id);
                break;
            case "Top":
                foreach (var (id, name) in DollLayers.Tops) Tile($"top.{id}", name, [FarmerColours.Key($"farmer/top_{id}", _look.TopColor)], 54, 82, 1.45f, _look with { Top = id }, _look.Top == id);
                break;
            case "Bottoms":
                foreach (var (id, name) in DollLayers.Bottoms) Tile($"bottoms.{id}", name, [FarmerColours.Key($"farmer/legs_{id}", _look.LegsColor)], 54, 102, 2.0f, _look with { Legs = id }, _look.Legs == id);
                break;
            case "Shoes":
                foreach (var (id, name) in DollLayers.Shoes) Tile($"shoes.{id}", name, [FarmerColours.Key($"farmer/shoes_{id}", _look.ShoesColor)], 54, 108, 2.6f, _look with { Shoes = id }, _look.Shoes == id);
                break;
            case "Hat":
                foreach (var (id, name) in DollLayers.Hats)
                    Tile($"hat.{id ?? "none"}", name, id is null ? head.Append(DollLayers.HairFront(_look.HairStyle, _look.HairColor)) : head.Append(FarmerColours.Key($"farmer/hat_{id}", _look.HatColor)), 54, 46, 1.15f, _look with { Hat = id }, _look.Hat == id);
                break;
            default:
                foreach (var (id, name) in DollLayers.Items)
                {
                    // The tall things (hoe, rod, trowel) are shown further back so the whole of them is in the window.
                    bool tall = id is "hoe" or "rod";
                    float fx = id == "hoe" ? 78 : id == "rod" ? 90 : id == "crate" ? 72 : 76, fy = id == "hoe" ? 70 : id == "rod" ? 58 : id == "trowel" ? 78 : 90;
                    float zoom = tall ? 0.8f : id == "crate" ? 1.15f : id == "trowel" ? 1.1f : 1.35f;
                    Tile($"item.{id ?? "none"}", name, id is null ? [] : [FarmerColours.Key($"farmer/item_{id}", _look.ItemColor)], fx, fy, zoom, _look with { Item = id }, _look.Item == id);
                }
                break;
        }
        ScrollToSelected();
    }

    /// <summary>An option tile: a zoomed picture of just that piece on the farmer, with its name underneath.</summary>
    private void AddTile(int column, string id, string name, IEnumerable<string> pieces, float fx, float fy, float zoom, FarmerLook withPiece, bool selected)
    {
        var keys = pieces.ToArray();
        View picture = new DollThumb(keys, fx, fy, zoom) { HorizontalOptions = LayoutOptions.Center };
        if (keys.Length == 0)
        {
            // "Empty hands": a plain window with a dash, so it reads as a choice and not a gap.
            var dash = Ui.Text("—", 22, Fonts.NunitoSemiBold, Color.FromArgb("#B9A88E"));
            dash.HorizontalOptions = LayoutOptions.Center;
            dash.VerticalOptions = LayoutOptions.Center;
            var window = new Grid { WidthRequest = 80, HeightRequest = 60, HorizontalOptions = LayoutOptions.Center };
            window.Add(picture);
            window.Add(dash);
            picture = window;
        }

        var label = Ui.Text(name, 11.5, Fonts.NunitoExtraBold);
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.LineBreakMode = LineBreakMode.TailTruncation;
        label.MaxLines = 1;

        var tile = new Border
        {
            AutomationId = $"{_idPrefix}.tile.{id}",
            BackgroundColor = selected ? Color.FromArgb("#FFFBF2") : Palette.Page,
            Stroke = new SolidColorBrush(selected ? Palette.DarkInk : Color.FromRgba(90, 67, 52, 90)),
            StrokeThickness = selected ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(2, 4, 2, 5),
            Content = new VerticalStackLayout { Spacing = 2, Children = { picture, label } },
        };
        SemanticProperties.SetDescription(tile, name + (selected ? ", selected" : ""));
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); Set(withPiece); }) });

        // The chosen tile has a pale gold ring round it as well as the dark edge.
        var ring = new Border { BackgroundColor = selected ? Color.FromArgb("#F6E3AE") : Colors.Transparent, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 19 }, Padding = new Thickness(3), Content = tile };
        if (selected) _selectedColumn = column / _tileRows;
        _tiles.Add(ring, column / _tileRows, column % _tileRows);
    }

    /// <summary>When a tab opens, brings the chosen tile into view (it may be one of the later ones now that the row scrolls).</summary>
    private void ScrollToSelected()
    {
        if (!_scrollToSelected) return;
        _scrollToSelected = false;
        // Only as far as needed: a chosen tile that is already in view leaves the row where it is (at the first tile).
        double width = _portrait ? PortraitTileWidth : TileWidth;
        double viewport = _tilesScroll.Width;
        double right = _selectedColumn * (width + _tiles.ColumnSpacing) + width;
        double x = viewport > 0 && right > viewport ? right - viewport + 12 : 0;
        Dispatcher.Dispatch(async () => await _tilesScroll.ScrollToAsync(x, 0, false));
    }

    // ---- the bottom bar ----

    private void RefreshBar()
    {
        _bar.ClearAndRelease();
        _bar.ColumnDefinitions.Clear();
        _bar.RowDefinitions.Clear();
        bool first = _tab == 0, last = _tab == Tabs.Length - 1;
        double buttonWidth = _portrait ? 184 : 128;

        var previous = CategoryButton($"{_idPrefix}.category.prev", previous: true, first ? "Back" : Tabs[_tab - 1].Name, Tabs[Math.Max(_tab - 1, 0)].Icon, first,
            first ? "Previous category (you are on the first one)" : $"Previous category: {Tabs[_tab - 1].Name}",
            () =>
            {
                if (_tab > 0) GoToTab(_tab - 1);
                else _notify("This is the first category");
            }, buttonWidth);
        // On the last category the forward button is the Finish button: one button, not a greyed Next beside a separate Finish.
        var next = CategoryButton($"{_idPrefix}.category.next", previous: false, last ? FinishLabel : Tabs[_tab + 1].Name, Tabs[Math.Min(_tab + 1, Tabs.Length - 1)].Icon, atEnd: false,
            last ? FinishDescription : $"Next category: {Tabs[_tab + 1].Name}",
            () =>
            {
                if (_tab < Tabs.Length - 1) GoToTab(_tab + 1);
                else Finished?.Invoke();
            }, buttonWidth, finish: last);

        if (_portrait)
        {
            // Two rows: who the farmer is, then back and forward through the categories.
            _bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _bar.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _bar.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _bar.RowSpacing = 10;
            _farmers.HorizontalOptions = LayoutOptions.Center;
            _bar.Add(_farmers, 0, 0);
            Grid.SetColumnSpan(_farmers, 2);
            previous.HorizontalOptions = LayoutOptions.Start;
            next.HorizontalOptions = LayoutOptions.End;
            _bar.Add(previous, 0, 1);
            _bar.Add(next, 1, 1);
            return;
        }

        _bar.RowSpacing = 0;
        Grid.SetColumnSpan(_farmers, 1);
        for (int i = 0; i < 3; i++) _bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        previous.HorizontalOptions = LayoutOptions.Fill;
        next.HorizontalOptions = LayoutOptions.Fill;
        _bar.Add(previous, 0);
        _bar.Add(_farmers, 1);
        _bar.Add(next, 2);
    }

    /// <summary>"‹ Hair" or "Shoes ›": a button that says where it goes, greyed (but still tappable, with a hint) at the ends.</summary>
    private static Border CategoryButton(string id, bool previous, string name, string icon, bool atEnd, string description, Action onTap, double width = 128, bool finish = false)
    {
        var colour = finish ? Palette.Page : atEnd ? Color.FromArgb("#9C8B78") : Palette.Text;
        var arrow = Ui.Text(previous ? "‹" : "›", 18, Fonts.NunitoExtraBold, colour);
        arrow.InputTransparent = true;
        var label = Ui.Text(name, 14, Fonts.NunitoExtraBold, colour);
        label.InputTransparent = true;
        label.AutomationId = id + ".name"; // the checks read where the button goes
        label.LineBreakMode = LineBreakMode.NoWrap;
        var picture = new AssetIcon(icon, 22) { Opacity = atEnd || finish ? 0 : 1, InputTransparent = true };
        if (finish) picture.IsVisible = false;

        var row = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        foreach (var part in previous ? new View[] { arrow, picture, label } : new View[] { label, picture, arrow })
        {
            part.VerticalOptions = LayoutOptions.Center;
            row.Children.Add(part);
        }

        var button = new Border
        {
            AutomationId = id,
            WidthRequest = width,
            MinimumHeightRequest = 44,
            BackgroundColor = finish ? Palette.SageDeep : atEnd ? Color.FromArgb("#EFE7D6") : Palette.Page,
            Stroke = new SolidColorBrush(finish ? Palette.DarkInk : Palette.OptionBorder),
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(10, 0),
            Content = row,
        };
        SemanticProperties.SetDescription(button, description);
        button.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); onTap(); }) });
        return button;
    }
}
