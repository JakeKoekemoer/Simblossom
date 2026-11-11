using Microsoft.Maui.Controls.Shapes;
using Simblossom.Domain.State;

namespace Simblossom.App.Controls;

/// <summary>
/// The farmer editor shared by New farm (step 1) and the Wardrobe: Woman / Man / Non-binary, Surprise me, the
/// tabs (Skin · Hair · Top · Bottoms · Shoes · Hat · Item), option tiles and hair colour swatches. Every outfit
/// and hairstyle is open to everyone. It only edits a look value; the screen decides what to do with it.
/// </summary>
public sealed class LookEditor : VerticalStackLayout
{
    private static readonly string[] Tabs = ["Skin", "Hair", "Top", "Bottoms", "Shoes", "Hat", "Item"];

    private readonly string _idPrefix;
    private readonly Dictionary<string, UiButton> _farmerButtons = [];
    private readonly Dictionary<string, UiButton> _tabButtons = [];
    private readonly FlexLayout _tiles = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start };
    private readonly HorizontalStackLayout _swatches = new() { Spacing = 8, HeightRequest = 30 };
    private string _tab = "Skin";
    private FarmerLook _look;
    private ulong _roll = 0x9E3779B97F4A7C15UL;

    public LookEditor(string idPrefix, FarmerLook look)
    {
        _idPrefix = idPrefix;
        _look = look;
        Spacing = 8;

        var farmers = new HorizontalStackLayout { Spacing = 6 };
        foreach (var (face, label) in new[] { ("woman", "Woman"), ("man", "Man"), ("nb", "Non-binary") })
        {
            string captured = face;
            var button = Ui.Button($"{idPrefix}.farmer.{face}", label, () => Set(_look with { Face = captured }), fontSize: 12.5);
            Compact(button);
            _farmerButtons[face] = button;
            farmers.Children.Add(button);
        }
        var surprise = Ui.Button($"{idPrefix}.surprise", "✦ Surprise me", Surprise, ButtonKind.Suggested, fontSize: 12.5);
        Compact(surprise);
        farmers.Children.Add(surprise);
        Children.Add(farmers);

        var tabs = new HorizontalStackLayout { Spacing = 4 };
        foreach (string tab in Tabs)
        {
            string captured = tab;
            var button = Ui.Button($"{idPrefix}.tab.{tab.ToLowerInvariant()}", tab, () =>
            {
                _tab = captured;
                Refresh();
            }, fontSize: 11.5);
            Compact(button, 34, 9);
            _tabButtons[tab] = button;
            tabs.Children.Add(button);
        }
        Children.Add(tabs);
        Children.Add(_swatches);
        Children.Add(_tiles);
        Refresh();
    }

    public event Action<FarmerLook>? Changed;

    public FarmerLook Look
    {
        get => _look;
        set
        {
            _look = value;
            Refresh();
        }
    }

    /// <summary>"she/her", "he/him" or "they/them" for the chosen farmer.</summary>
    public string PronounWords => _look.Face switch { "woman" => "she/her", "man" => "he/him", _ => "they/them" };

    private static void Compact(UiButton button, double height = 38, double sidePadding = 12)
    {
        button.MinimumHeightRequest = height;
        button.Padding = new Thickness(sidePadding, 2);
    }

    private void Set(FarmerLook look)
    {
        _look = look;
        Refresh();
        Changed?.Invoke(look);
    }

    /// <summary>Rolls a random look and keeps the farmer choice. Cosmetic only, so a tiny local generator is fine here.</summary>
    private void Surprise()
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
        });
    }

    private void Refresh()
    {
        foreach (var (face, button) in _farmerButtons) button.Kind = face == _look.Face ? ButtonKind.Main : ButtonKind.Option;
        foreach (var (tab, button) in _tabButtons) button.Kind = tab == _tab ? ButtonKind.Suggested : ButtonKind.Option;

        _swatches.Children.Clear();
        _swatches.IsVisible = _tab == "Hair";
        if (_tab == "Hair")
        {
            for (int i = 0; i < DollLayers.HairColours.Length; i++)
            {
                int colour = i;
                var (name, hex) = DollLayers.HairColours[i];
                var swatch = new Border
                {
                    AutomationId = $"{_idPrefix}.haircolour.{i}",
                    WidthRequest = 30,
                    HeightRequest = 30,
                    BackgroundColor = Color.FromArgb(hex),
                    Stroke = new SolidColorBrush(colour == _look.HairColor ? Palette.DarkInk : Palette.OptionBorder),
                    StrokeThickness = colour == _look.HairColor ? 3 : 1.5,
                    StrokeShape = new Ellipse(),
                };
                SemanticProperties.SetDescription(swatch, name + (colour == _look.HairColor ? ", selected" : ""));
                swatch.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Set(_look with { HairColor = colour })) });
                _swatches.Children.Add(swatch);
            }
            // Never colour alone: the chosen colour is also named.
            var label = Ui.Text(DollLayers.HairColours[Math.Clamp(_look.HairColor, 0, 4)].Name, 12, Fonts.NunitoBold, Palette.MutedText);
            label.VerticalOptions = LayoutOptions.Center;
            _swatches.Children.Add(label);
        }

        _tiles.Children.Clear();
        switch (_tab)
        {
            case "Skin":
                for (int i = 0; i < DollLayers.SkinNames.Length; i++)
                {
                    int skin = i;
                    AddTile($"skin.{i}", DollLayers.SkinNames[i], _look with { Skin = skin }, _look.Skin == skin);
                }
                break;
            case "Hair":
                foreach (var (id, name) in DollLayers.HairStyles) AddTile($"hair.{id}", name, _look with { HairStyle = id }, _look.HairStyle == id);
                break;
            case "Top":
                foreach (var (id, name) in DollLayers.Tops) AddTile($"top.{id}", name, _look with { Top = id }, _look.Top == id);
                break;
            case "Bottoms":
                foreach (var (id, name) in DollLayers.Bottoms) AddTile($"bottoms.{id}", name, _look with { Legs = id }, _look.Legs == id);
                break;
            case "Shoes":
                foreach (var (id, name) in DollLayers.Shoes) AddTile($"shoes.{id}", name, _look with { Shoes = id }, _look.Shoes == id);
                break;
            case "Hat":
                foreach (var (id, name) in DollLayers.Hats) AddTile($"hat.{id ?? "none"}", name, _look with { Hat = id }, _look.Hat == id);
                break;
            default:
                foreach (var (id, name) in DollLayers.Items) AddTile($"item.{id ?? "none"}", name, _look with { Item = id }, _look.Item == id);
                break;
        }
    }

    /// <summary>An option tile: the farmer wearing that piece, with its name underneath.</summary>
    private void AddTile(string id, string name, FarmerLook withPiece, bool selected)
    {
        var label = Ui.Text(name, 10.5, Fonts.NunitoBold);
        label.HorizontalTextAlignment = TextAlignment.Center;
        var tile = new Border
        {
            AutomationId = $"{_idPrefix}.tile.{id}",
            WidthRequest = 66,
            HeightRequest = 84,
            Margin = new Thickness(0, 0, 6, 6),
            BackgroundColor = selected ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
            StrokeThickness = selected ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Padding = new Thickness(2, 3),
                Children = { new DollView(withPiece, 60, 60) { HorizontalOptions = LayoutOptions.Center }, label },
            },
        };
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Set(withPiece)) });
        _tiles.Children.Add(tile);
    }
}
