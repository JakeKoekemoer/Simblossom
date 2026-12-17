using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.State;

namespace Simblossom.App.Screens.Farm;

/// <summary>Icons for items: the produce art for crops, the nearest prop or icon for everything else.</summary>
public static class ItemArt
{
    public static string Icon(string itemId)
    {
        if (Ui.Catalog is not null && Ui.Catalog.Contains("produce/" + itemId)) return "produce/" + itemId;
        if (Ui.Catalog is not null && Ui.Catalog.Contains("dishes/" + itemId)) return "dishes/" + itemId;
        return itemId switch
        {
            "timber" => "props/stump",
            "stone" => "ui/icons/stone",
            "iron" => "ui/icons/iron",
            "mushrooms" => "props/mushrooms",
            "compost" or "crop_scrap" => "props/compost_bays",
            "wicker" => "ui/icons/basket",
            "paint" or "fence_panel" => "props/picket_fence",
            "apple" => "props/apple_tree",
            "honey" or "neighbour_honey" => "props/bee_skep",
            "neighbour_eggs" or "egg" or "duck_egg" => "props/chicken_hutch",
            "neighbour_flowers" => "props/flower_bed",
            "flower_bundle" => "props/flower_bed",
            _ => "ui/icons/satchel",
        };
    }

    public static string QualityIcon(QualityLevel quality) => quality switch
    {
        QualityLevel.Exceptional => "ui/icons/exceptional",
        QualityLevel.Fresh => "ui/icons/fresh",
        _ => "ui/icons/standard",
    };

    /// <summary>A fish tile (SB-11): the fish in its own colours, its name and length; its price in words sits underneath.</summary>
    public static Border FishTile(string id, FishRow fish, bool selected, Action onTap, double width = 76, bool dimmed = false, string? note = null)
    {
        var name = Ui.Text(fish.Name, 9.5, Fonts.NunitoBold, Palette.MutedText);
        name.HorizontalTextAlignment = TextAlignment.Center;
        name.LineBreakMode = LineBreakMode.TailTruncation;
        var length = Ui.Text($"{fish.LengthCm} cm", 12, Fonts.NunitoExtraBold);
        length.HorizontalTextAlignment = TextAlignment.Center;
        var art = new FishArtView(fish, 34) { HorizontalOptions = LayoutOptions.Center };

        var tile = new Border
        {
            AutomationId = id,
            WidthRequest = width,
            HeightRequest = 86,
            Margin = new Thickness(0, 0, 6, 6),
            Padding = new Thickness(3, 4),
            BackgroundColor = selected ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
            StrokeThickness = selected ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new VerticalStackLayout { Spacing = 0, Children = { new Grid { HeightRequest = 40, Children = { art } }, length, name } },
        };
        Dim(tile, dimmed, note, (VerticalStackLayout)tile.Content);
        SemanticProperties.SetDescription(tile, fish.Words);
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return tile;
    }

    /// <summary>
    /// 31.3: a greyed-out tile: paler, with its reason in words under the name (colour is never the only cue). It stays tappable, so tapping can say why.
    /// </summary>
    private static void Dim(Border tile, bool dimmed, string? note, VerticalStackLayout content)
    {
        if (note is not null) content.Children.Add(Ui.Text(note, 9, Fonts.NunitoBold, Palette.MutedText));
        if (!dimmed) return;
        tile.BackgroundColor = Palette.PageShade;
        tile.Opacity = 0.6;
        tile.HeightRequest = 98;
    }

    /// <summary>A stack tile: the picture, the count, and the quality as an icon with its word underneath.</summary>
    public static Border StackTile(string id, StackSnapshot stack, bool selected, Action onTap, double width = 76, bool dimmed = false, string? note = null)
    {
        var count = Ui.Text($"×{stack.Quantity}", 12, Fonts.NunitoExtraBold);
        count.HorizontalTextAlignment = TextAlignment.Center;
        var name = Ui.Text(stack.Name, 9.5, Fonts.NunitoBold, Palette.MutedText);
        name.HorizontalTextAlignment = TextAlignment.Center;
        name.LineBreakMode = LineBreakMode.TailTruncation;

        var art = new Grid { WidthRequest = 40, HeightRequest = 40, HorizontalOptions = LayoutOptions.Center };
        art.Children.Add(new AssetIcon(Icon(stack.ItemId), 40));
        if (stack.Kind is "Produce" or "Gathered" or "Crafted")
            art.Children.Add(new AssetIcon(QualityIcon(stack.Quality), 16) { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start });

        var tile = new Border
        {
            AutomationId = id,
            WidthRequest = width,
            HeightRequest = 86,
            Margin = new Thickness(0, 0, 6, 6),
            Padding = new Thickness(3, 4),
            BackgroundColor = selected ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
            StrokeThickness = selected ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new VerticalStackLayout { Spacing = 0, Children = { art, count, name } },
        };
        Dim(tile, dimmed, note, (VerticalStackLayout)tile.Content);
        SemanticProperties.SetDescription(tile, $"{stack.Name}, {stack.Quality}, {stack.Quantity}");
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return tile;
    }
}

/// <summary>What is growing on one plot and what it needs (Appendix D "Plot details", D2).</summary>
public sealed class PlotDetailsPanel : GameScreen
{
    private readonly VerticalStackLayout _body = new() { Spacing = 8 };
    private string _plotId = "";

    public PlotDetailsPanel(ScreenHost host) : base("plotdetails", host, isPanel: true)
    {
        Place(Ui.Panel("plotdetails.panel", _body, padding: new Thickness(22, 14)), 228, 40, 460, 336);
    }

    public override void OnShown(string? argument)
    {
        if (argument is not null) _plotId = argument;
        Refresh();
    }

    private void Refresh()
    {
        var session = Game.Session;
        var plot = session?.Snapshot.Plot(_plotId);
        _body.ClearAndRelease();
        if (session is null || plot is null) return;

        string title = plot.CropName ?? (plot.Status == PlotStatus.Overgrown ? "Overgrown" : "Empty soil");
        string sub = $"Plot {plot.Id}" + (plot.Regrows ? $" · regrows {plot.RegrowDays} days after harvest" : plot.CropId is not null ? " · one harvest" : "");

        var header = new Grid { ColumnSpacing = 10 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new AssetIcon(plot.CropId is null ? "tiles/tilled_soil" : "produce/" + plot.CropId, 46), 0);
        var heading = Ui.Heading(title, 20);
        heading.AutomationId = "plotdetails.title";
        header.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { heading, Ui.Text(sub, 11.5, Fonts.NunitoSemiBold, Palette.MutedText) } }, 1);
        header.Add(CloseButton("plotdetails.close"), 2);
        _body.Children.Add(header);

        // Status in words, with the quality so far.
        var status = Ui.Text(plot.StageWords, 13, Fonts.NunitoExtraBold);
        status.AutomationId = "plotdetails.status";
        var chips = new HorizontalStackLayout { Spacing = 8 };
        chips.Children.Add(Ui.Pill("plotdetails.stage", status, height: 28));
        if (plot.CropId is not null)
        {
            var quality = Ui.Text($"Quality so far · {plot.QualityWords}", 12, Fonts.NunitoBold);
            chips.Children.Add(Ui.Pill("plotdetails.quality", Row(5, new AssetIcon($"ui/icons/{plot.QualityWords.ToLowerInvariant()}", 16), quality), height: 28));
        }
        _body.Children.Add(chips);
        if (plot.Nibbled) _body.Children.Add(Ui.Text("Nibbled by rabbits: one less at harvest. A rail fence keeps them out.", 11.5, Fonts.NunitoBold, Palette.BerryDeep));

        if (plot.Status != PlotStatus.Overgrown)
        {
            _body.Children.Add(BarRow("Water", plot.Water / 100.0, $"{plot.Water} · {plot.WaterWords.ToLowerInvariant()}", Color.FromArgb("#6E9AA6")));
            _body.Children.Add(BarRow("Soil", plot.Fertility / 100.0, plot.SoilWords.Replace("Soil · ", "") + (plot.RichBonus ? " · +1 next harvest" : ""), Color.FromArgb("#8A6A4E")));
        }
        if (plot.CropId is not null)
        {
            _body.Children.Add(BarRow("Growth", plot.GrowthDays == 0 ? 0 : plot.Progress / (double)plot.GrowthDays, $"{Math.Min(plot.Progress, plot.GrowthDays)}/{plot.GrowthDays}", Palette.Sage));
            _body.Children.Add(Ui.Text(plot.YieldWords, 12, Fonts.NunitoBold, Palette.MutedText));
        }

        // Buttons: greyed ones still answer and say why.
        var buttons = new HorizontalStackLayout { Spacing = 8 };
        if (plot.CropId is not null)
        {
            buttons.Children.Add(Ui.Button("plotdetails.harvest", "Harvest", () => Act(new HarvestPlot(_plotId)), plot.Status == PlotStatus.Ready ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 13));
        }
        if (plot.CropId is null && plot.Status != PlotStatus.Overgrown)
        {
            string? seed = session.State.Tools.SelectedSeed;
            string seedName = seed is not null && session.Content.Crops.TryGetValue(seed, out var crop) ? crop.Name : "a seed";
            buttons.Children.Add(Ui.Button("plotdetails.plant", $"Plant {seedName.ToLowerInvariant()}", () => Act(new PlantSeed(_plotId)), seed is not null ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 13));
        }
        if (plot.Status != PlotStatus.Overgrown)
        {
            buttons.Children.Add(Ui.Button("plotdetails.water", "Water", () => Act(new WaterPlot(_plotId)), plot.Water >= 100 ? ButtonKind.NotYet : ButtonKind.Option, fontSize: 13));
            int compost = session.Snapshot.Inventory.CompostCount;
            buttons.Children.Add(Ui.Button("plotdetails.compost", $"Compost × {compost}", () => Act(new CompostPlot(_plotId)), compost > 0 ? ButtonKind.Option : ButtonKind.NotYet, fontSize: 13));
        }
        else
        {
            buttons.Children.Add(Ui.Button("plotdetails.clear", "Clear the weeds", () => Act(new ClearPlot(_plotId)), ButtonKind.Main, fontSize: 13));
        }
        _body.Children.Add(buttons);
    }

    private static View BarRow(string label, double fraction, string words, Color fill)
    {
        var grid = new Grid { ColumnSpacing = 10, HeightRequest = 22, AutomationId = "plotdetails.bar." + label.ToLowerInvariant() };
        grid.ColumnDefinitions.Add(new ColumnDefinition(64));
        grid.ColumnDefinitions.Add(new ColumnDefinition(170));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var name = Ui.Text(label, 12.5, Fonts.NunitoExtraBold);
        name.VerticalOptions = LayoutOptions.Center;
        grid.Add(name, 0);
        grid.Add(Ui.Bar(fraction, fill, 170, 10), 1);
        var value = Ui.Text(words, 12, Fonts.NunitoBold, Palette.MutedText);
        value.VerticalOptions = LayoutOptions.Center;
        grid.Add(value, 2);
        return grid;
    }

    private void Act(ICommand command)
    {
        var result = Game.Session?.Execute(command);
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
        Host.Report();
    }
}

/// <summary>What you carry: Produce, Seeds and Tools, with a bar that acts on the selected item (Appendix D "Satchel").</summary>
public sealed class SatchelPanel : GameScreen
{
    private readonly Label _spaces, _selectedTitle, _selectedDetail;
    private readonly FlexLayout _grid = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start };
    private readonly HorizontalStackLayout _actions = new() { Spacing = 8 };
    private readonly Dictionary<string, UiButton> _tabs = [];
    // Remembered by the host, not the screen: screens are dropped when left and built again next time (ScreenHost.Memory).
    private string _tab
    {
        get => Remembered("tab") ?? "Produce";
        set => Remember("tab", value);
    }
    private string? _selected;

    public SatchelPanel(ScreenHost host) : base("satchel", host, isPanel: true)
    {
        _spaces = Ui.Text("", 12, Fonts.NunitoBold, Palette.MutedText);
        _spaces.AutomationId = "satchel.spaces";
        _selectedTitle = Ui.Text("", 13.5, Fonts.NunitoExtraBold);
        _selectedTitle.AutomationId = "satchel.selected";
        _selectedDetail = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Satchel", 20), _spaces } }, 0);
        var tabs = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        foreach (string tab in new[] { "Produce", "Seeds", "Tools" })
        {
            string captured = tab;
            var button = Ui.Button($"satchel.tab.{tab.ToLowerInvariant()}", tab, () =>
            {
                _tab = captured;
                _selected = null;
                Refresh();
                Host.Report();
            }, fontSize: 12.5);
            button.MinimumHeightRequest = 36;
            _tabs[tab] = button;
            tabs.Children.Add(button);
        }
        header.Add(tabs, 1);
        header.Add(CloseButton("satchel.close"), 2);

        var bar = new Grid { ColumnSpacing = 8, HeightRequest = 48 };
        bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        bar.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { _selectedTitle, _selectedDetail } }, 0);
        bar.Add(_actions, 1);

        var content = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { header, new ScrollView { Content = _grid, HeightRequest = 196, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, bar },
        };
        Place(Ui.Panel("satchel.panel", content, padding: new Thickness(20, 12)), 158, 28, 600, 356);
    }

    public override void OnShown(string? argument)
    {
        if (argument is "produce" or "seeds" or "tools") _tab = char.ToUpperInvariant(argument[0]) + argument[1..];
        _selected = null;
        Refresh();
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var inv = session.Snapshot.Inventory;
        _spaces.Text = $"{inv.SatchelUsed} / {inv.SatchelCapacity} spaces";
        foreach (var (tab, button) in _tabs) button.Kind = tab == _tab ? ButtonKind.Suggested : ButtonKind.Option;

        _grid.ClearAndRelease();
        _actions.ClearAndRelease();
        _selectedTitle.Text = "Tap an item";
        _selectedDetail.Text = "";

        switch (_tab)
        {
            case "Produce":
            {
                if (inv.Satchel.Count == 0) _selectedTitle.Text = "Your satchel is empty";
                foreach (var stack in inv.Satchel)
                {
                    string key = $"{stack.ItemId}.{stack.Quality}";
                    var captured = stack;
                    _grid.Children.Add(ItemArt.StackTile($"satchel.item.{key.ToLowerInvariant()}", stack, _selected == key, () =>
                    {
                        _selected = key;
                        Refresh();
                        Host.Report();
                    }));
                    if (_selected != key) continue;

                    _selectedTitle.Text = $"{captured.Name} · {captured.Quality} ×{captured.Quantity}";
                    _selectedDetail.Text = captured.SellValue > 0
                        ? $"About {captured.SellValue / captured.Quantity} coins each at the store"
                        : "A material: the store doesn't buy it";
                    _actions.Children.Add(Small(Ui.Button("satchel.store", "Store", () =>
                    {
                        var result = session.Execute(new MoveStack(true, captured.ItemId, captured.Quality));
                        if (result.Reason is not null) Host.Toast(result.Reason);
                        _selected = null;
                        Refresh();
                        Host.Report();
                    })));
                    if (captured.SellValue > 0)
                        _actions.Children.Add(Small(Ui.Button("satchel.tomarket", "To market", () => { Host.ClosePanel(); Host.Go("marketstall"); }, ButtonKind.Main)));
                }
                foreach (var fish in inv.FishList.Where(f => f.Where == FishWhere.Satchel))
                {
                    string key = $"fish.{fish.Index}";
                    var captured = fish;
                    if (inv.Satchel.Count == 0) _selectedTitle.Text = "Tap an item";
                    _grid.Children.Add(ItemArt.FishTile($"satchel.fish.{fish.Index}", fish, _selected == key, () =>
                    {
                        _selected = key;
                        Refresh();
                        Host.Report();
                    }));
                    if (_selected != key) continue;

                    _selectedTitle.Text = captured.Words;
                    _selectedDetail.Text = $"A fish takes one space · about {captured.MarketPrice} coins at the market";
                    _actions.Children.Add(Small(Ui.Button("satchel.fishstore", "Store", () =>
                    {
                        var result = session.Execute(new MoveFish(captured.Index));
                        if (result.Reason is not null) Host.Toast(result.Reason);
                        _selected = null;
                        Refresh();
                        Host.Report();
                    })));
                    _actions.Children.Add(Small(Ui.Button("satchel.fishsell", "Sell at the store", () => { Host.ClosePanel(); Host.Go("counter:sell"); }, ButtonKind.Main)));
                }
                break;
            }
            case "Seeds":
            {
                if (inv.Seeds.Count == 0) _selectedTitle.Text = "No seeds. Buy them at the store counter.";
                foreach (var seed in inv.Seeds)
                {
                    var captured = seed;
                    var stack = new StackSnapshot(seed.CropId, seed.Name, QualityLevel.Standard, seed.Count, 0, "Seed");
                    _grid.Children.Add(ItemArt.StackTile($"satchel.seed.{seed.CropId}", stack, _selected == seed.CropId, () =>
                    {
                        _selected = captured.CropId;
                        Refresh();
                        Host.Report();
                    }));
                    if (_selected != seed.CropId) continue;

                    _selectedTitle.Text = $"{captured.Name} ×{captured.Count}";
                    _selectedDetail.Text = "Seeds use no satchel space";
                    _actions.Children.Add(Small(Ui.Button("satchel.plant", "Plant on farm", () =>
                    {
                        session.Execute(new SelectSeed(captured.CropId));
                        session.Execute(new SelectTool(Tool.Seeds));
                        Host.ClosePanel();
                    }, ButtonKind.Main)));
                }
                break;
            }
            default:
            {
                foreach (var (id, name, level, icon) in ToolRows(inv, session))
                {
                    string captured = id;
                    var label = Ui.Text($"Lv {level}", 12, Fonts.NunitoExtraBold);
                    label.HorizontalTextAlignment = TextAlignment.Center;
                    var toolName = Ui.Text(name, 9.5, Fonts.NunitoBold, Palette.MutedText);
                    toolName.HorizontalTextAlignment = TextAlignment.Center;
                    bool selected = _selected == id;
                    var tile = new Border
                    {
                        AutomationId = $"satchel.tool.{id}",
                        WidthRequest = 92,
                        HeightRequest = 86,
                        Margin = new Thickness(0, 0, 6, 6),
                        Padding = new Thickness(3, 4),
                        BackgroundColor = selected ? Palette.Butter : Palette.Page,
                        Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
                        StrokeThickness = selected ? 2 : 1.5,
                        StrokeShape = new RoundRectangle { CornerRadius = 12 },
                        Content = new VerticalStackLayout { Spacing = 0, Children = { new AssetIcon(icon, 40) { HorizontalOptions = LayoutOptions.Center }, label, toolName } },
                    };
                    tile.GestureRecognizers.Add(new TapGestureRecognizer
                    {
                        Command = new Command(() =>
                        {
                            _selected = captured;
                            Refresh();
                            Host.Report();
                        }),
                    });
                    _grid.Children.Add(tile);
                    if (!selected) continue;

                    _selectedTitle.Text = $"{name} · Lv {level}";
                    _selectedDetail.Text = "Tools use no satchel space";
                    _actions.Children.Add(Small(Ui.Button("satchel.upgrade", "Upgrade at workshop", () => { Host.ClosePanel(); Host.Go("workshop"); }, ButtonKind.Main)));
                }
                break;
            }
        }
    }

    /// <summary>The tools the satchel lists. The rod (SB-9) shows once it is found; it is used from the green button at the pond, never the tool dock.</summary>
    private static IEnumerable<(string Id, string Name, int Level, string Icon)> ToolRows(InventorySnapshot inv, Simblossom.Engine.GameSession session)
    {
        yield return ("can", "Watering can", inv.Tools.WateringCan, "ui/icons/watering_can");
        yield return ("hoe", "Hoe", inv.Tools.Hoe, "ui/icons/hoe");
        yield return ("basket", "Harvest basket", inv.Tools.Basket, "ui/icons/basket");
        yield return ("satchel", "Satchel", inv.Tools.Satchel, "ui/icons/satchel");
        if (inv.Tools.Rod > 0) yield return ("rod", session.RodName ?? "Fishing rod", inv.Tools.Rod, "ui/icons/rod");
    }

    private static UiButton Small(UiButton button)
    {
        button.MinimumHeightRequest = 40;
        button.VerticalOptions = LayoutOptions.Center;
        return button;
    }
}

/// <summary>Move produce between the satchel and the shed (Appendix D "Tool shed storage").</summary>
public sealed class StoragePanel : GameScreen
{
    private readonly Label _subtitle, _satchelCount, _shedCount, _cropCount, _satchelWords, _shedWords, _cropWords;
    private readonly FlexLayout _satchel = Flex(), _shed = Flex(), _crops = Flex();
    private readonly Grid _satchelBar = new(), _shedBar = new(), _cropBar = new();
    private readonly UiButton _cropsTab, _goodsTab;
    private readonly View _cropsPane, _goodsPane;
    private bool _showCrops = true;

    public StoragePanel(ScreenHost host) : base("storage", host, isPanel: true)
    {
        _subtitle = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _satchelCount = Ui.Text("", 12, Fonts.NunitoExtraBold);
        _satchelCount.AutomationId = "storage.satchel.count";
        _shedCount = Ui.Text("", 12, Fonts.NunitoExtraBold);
        _shedCount.AutomationId = "storage.shed.count";
        _cropCount = Ui.Text("", 12, Fonts.NunitoExtraBold);
        _cropCount.AutomationId = "storage.crops.count";
        _satchelWords = Words("storage.satchel.words");
        _shedWords = Words("storage.shed.words");
        _cropWords = Words("storage.crops.words");

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Tool shed", 20), _subtitle } }, 0);
        var upgrade = Ui.Button("storage.upgrade", "Upgrade shed", () => { Host.ClosePanel(); Host.Go("upgrades:shed"); }, fontSize: 12.5);
        upgrade.MinimumHeightRequest = 36;
        upgrade.VerticalOptions = LayoutOptions.Center;
        header.Add(upgrade, 1);
        header.Add(CloseButton("storage.close"), 2);

        var columns = new Grid { ColumnSpacing = 14 };
        columns.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        columns.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        columns.Add(Column("In your satchel", _satchelCount, _satchelWords, _satchelBar, _satchel), 0);

        _cropsTab = Ui.Button("storage.tab.crops", "Crop store", () => ShowTab(true), fontSize: 12);
        _goodsTab = Ui.Button("storage.tab.goods", "Goods shed", () => ShowTab(false), fontSize: 12);
        _cropsTab.MinimumHeightRequest = _goodsTab.MinimumHeightRequest = 32;
        _cropsPane = Column("Crops, fruit and flowers", _cropCount, _cropWords, _cropBar, _crops);
        _goodsPane = Column("Goods and materials", _shedCount, _shedWords, _shedBar, _shed);
        var tabs = new HorizontalStackLayout { Spacing = 6, Children = { _cropsTab, _goodsTab } };
        columns.Add(new VerticalStackLayout { Spacing = 6, Children = { tabs, _cropsPane, _goodsPane } }, 1);

        var footer = new Grid { ColumnSpacing = 8 };
        footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var note = Ui.Text("Nothing spoils in the shed. The market can pull from here too.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        note.VerticalOptions = LayoutOptions.Center;
        footer.Add(note, 0);
        footer.Add(Ui.Button("storage.storeall", "Store all produce", StoreAll, ButtonKind.Main, fontSize: 13), 1);

        Place(Ui.Panel("storage.panel", new VerticalStackLayout { Spacing = 8, Children = { header, columns, footer } }, padding: new Thickness(20, 12)), 108, 22, 700, 368);
    }

    private static FlexLayout Flex() => new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start };

    private static Label Words(string id)
    {
        var label = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        label.AutomationId = id;
        label.VerticalOptions = LayoutOptions.Center;
        return label;
    }

    private void ShowTab(bool crops)
    {
        _showCrops = crops;
        Refresh();
        Host.Report();
    }

    private static View Column(string title, Label count, Label words, Grid bar, FlexLayout items)
    {
        var head = new Grid { ColumnSpacing = 8 };
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        head.Add(Ui.Text(title, 12.5, Fonts.NunitoExtraBold), 0);
        head.Add(count, 1);
        bar.VerticalOptions = LayoutOptions.Center;
        head.Add(bar, 2);
        return new VerticalStackLayout
        {
            Spacing = 4,
            Children = { head, words, new ScrollView { Content = items, HeightRequest = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Never } },
        };
    }

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var inv = session.Snapshot.Inventory;
        _subtitle.Text = $"Lv {session.State.Level(Buildings.Shed)} · tap a stack to move it across";
        _satchelCount.Text = $"{inv.SatchelUsed} / {inv.SatchelCapacity}";
        _shedCount.Text = $"{inv.StorageUsed} / {inv.StorageCapacity}";
        _cropCount.Text = $"{inv.CropsUsed} / {inv.CropsCapacity}";
        _satchelWords.Text = FullnessPresenter.Words(inv.SatchelUsed, inv.SatchelCapacity);
        _shedWords.Text = FullnessPresenter.Words(inv.StorageUsed, inv.StorageCapacity);
        _cropWords.Text = FullnessPresenter.Words(inv.CropsUsed, inv.CropsCapacity);
        SemanticProperties.SetDescription(_satchelCount, FullnessPresenter.Description("Satchel", inv.SatchelUsed, inv.SatchelCapacity));
        SemanticProperties.SetDescription(_shedCount, FullnessPresenter.Description("Goods shed", inv.StorageUsed, inv.StorageCapacity));
        SemanticProperties.SetDescription(_cropCount, FullnessPresenter.Description("Crop store", inv.CropsUsed, inv.CropsCapacity));
        _cropsTab.Kind = _showCrops ? ButtonKind.Suggested : ButtonKind.Option;
        _goodsTab.Kind = _showCrops ? ButtonKind.Option : ButtonKind.Suggested;
        _cropsPane.IsVisible = _showCrops;
        _goodsPane.IsVisible = !_showCrops;
        SetBar(_cropBar, inv.CropsUsed / (double)Math.Max(1, inv.CropsCapacity));
        SetBar(_satchelBar, inv.SatchelUsed / (double)Math.Max(1, inv.SatchelCapacity));
        SetBar(_shedBar, inv.StorageUsed / (double)Math.Max(1, inv.StorageCapacity));

        Fill(_satchel, inv.Satchel, fromSatchel: true);
        Fill(_shed, inv.Storage, fromSatchel: false);
        Fill(_crops, inv.CropStacks, fromSatchel: false, "crops");
        AddFish(_satchel, inv.FishList.Where(f => f.Where == FishWhere.Satchel));
        AddFish(_shed, inv.FishList.Where(f => f.Where == FishWhere.Storage));
    }

    private static void SetBar(Grid host, double fraction)
    {
        host.ClearAndRelease();
        host.Children.Add(Ui.Bar(fraction, Palette.Sage, 120, 8));
    }

    private void Fill(FlexLayout layout, IReadOnlyList<StackSnapshot> stacks, bool fromSatchel, string? side = null)
    {
        layout.ClearAndRelease();
        foreach (var stack in stacks)
        {
            var captured = stack;
            string where = side ?? (fromSatchel ? "satchel" : "shed");
            layout.Children.Add(ItemArt.StackTile($"storage.{where}.{stack.ItemId}.{stack.Quality}".ToLowerInvariant(), stack, false, () =>
            {
                var result = Game.Session!.Execute(new MoveStack(fromSatchel, captured.ItemId, captured.Quality));
                if (result.Reason is not null) Host.Toast(result.Reason);
                Refresh();
                Host.Report();
            }, width: 72));
        }
    }

    private void AddFish(FlexLayout layout, IEnumerable<FishRow> fish)
    {
        foreach (var f in fish)
        {
            var captured = f;
            layout.Children.Add(ItemArt.FishTile($"storage.fish.{f.Index}", f, false, () =>
            {
                var result = Game.Session!.Execute(new MoveFish(captured.Index));
                if (result.Reason is not null) Host.Toast(result.Reason);
                Refresh();
                Host.Report();
            }, width: 72));
        }
    }

    private void StoreAll()
    {
        var result = Game.Session?.Execute(new StoreAllProduce());
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
        Host.Report();
    }
}

/// <summary>Change the farmer's look any time: the same choices as a new farm (Appendix D "Wardrobe").</summary>
public sealed class WardrobeScreen : GameScreen
{
    private readonly FarmerCard _card;
    private readonly LookEditor _editor;
    private FarmerLook _original = new();
    private string _originalPronouns = "they";

    public WardrobeScreen(ScreenHost host) : base("wardrobe", host, isPanel: false)
    {
        // The wardrobe of the character creator design of 12 Nov (design/updates/2026-11-12): the same editor as New farm.
        var title = Ui.Heading("Wardrobe", 24);
        title.AutomationId = "wardrobe.title";
        Place(title, 24, 18);
        var caption = Ui.Text("Changes are free. Shop and market finds appear here too.", 13, Fonts.NunitoBold, Palette.MutedText);
        caption.HorizontalTextAlignment = TextAlignment.End;
        caption.LineBreakMode = LineBreakMode.TailTruncation;
        Place(caption, 250, 26, 450);

        var surprise = Ui.Button("wardrobe.surprise", "✦ Surprise me", () => _editor!.Surprise(), ButtonKind.Option, fontSize: 14);
        surprise.MinimumHeightRequest = 44;
        surprise.Padding = new Thickness(14, 0);
        Place(surprise, 708, 12, 130);
        var close = CloseButton("wardrobe.close");
        close.WidthRequest = 44;
        close.HeightRequest = 44;
        SemanticProperties.SetDescription(close, "Close wardrobe");
        Place(close, 847, 12);

        _card = new FarmerCard("wardrobe.preview", _original, "This is how you look on the farm and in the village.");
        Place(_card.Panel, 24, 66, 230, 330);

        _editor = new LookEditor("wardrobe", _original, text => Host.Toast(text, atTop: true));
        _editor.Changed += Apply;
        // The last category's forward button is Done: one button, back to the farm.
        _editor.FinishLabel = "Done";
        _editor.FinishDescription = "Done: back to the farm";
        _editor.Finished += () => Host.ShowFarm();
        Place(_editor, 270, 66, 621, 276);

        Place(Ui.Button("wardrobe.undo", "Undo changes", Undo, ButtonKind.Option), 270, 352, 150);
    }

    public override void OnShown(string? argument)
    {
        var player = Game.Session?.State.Player;
        if (player is null) return;
        _original = player.Look;
        _originalPronouns = player.Pronouns;
        _editor.Look = player.Look;
        _editor.ShowFirstCategory();
        RefreshPreview();
    }

    public override bool OnBack()
    {
        Host.ShowFarm();
        return true;
    }

    private void Apply(FarmerLook look)
    {
        Game.Session?.Execute(new ChangeLook(new LookChoice(look.Skin, look.Face, look.HairStyle, look.HairColor, look.Top, look.Legs, look.Shoes, look.Hat, look.Item, look.TopColor, look.LegsColor, look.ShoesColor, look.HatColor, look.ItemColor)));
        RefreshPreview();
    }

    /// <summary>Puts back the look you had when you opened the wardrobe.</summary>
    private void Undo()
    {
        var look = _original;
        Game.Session?.Execute(new ChangeLook(new LookChoice(look.Skin, look.Face, look.HairStyle, look.HairColor, look.Top, look.Legs, look.Shoes, look.Hat, look.Item, look.TopColor, look.LegsColor, look.ShoesColor, look.HatColor, look.ItemColor), _originalPronouns));
        _editor.Look = look;
        RefreshPreview();
        Host.Toast("Back to how you looked", atTop: true);
        Host.Report();
    }

    private void RefreshPreview()
    {
        var player = Game.Session?.State.Player;
        if (player is null) return;
        _card.SetLook(player.Look);
        _card.SetPerson(player.Name, $"{_editor.FarmerWord} · {_editor.PronounWords}");
    }
}
