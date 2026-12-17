using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.Construction;

namespace Simblossom.App.Screens.Village;

/// <summary>"Build here" (Appendix B17 build menu): every item with its price, and "Clear lot" when something stands there.</summary>
public sealed class BuildPanel : GameScreen
{
    private readonly VerticalStackLayout _list = new() { Spacing = 6 };
    private readonly Label _title, _sub;
    private string _lot = "north";

    public BuildPanel(ScreenHost host) : base("build", host, isPanel: true)
    {
        _title = Ui.Heading("Build here", 20);
        _title.AutomationId = "build.title";
        _sub = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _sub.AutomationId = "build.sub";

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { _title, _sub } }, 0);
        header.Add(CloseButton("build.close"), 1);

        var content = new VerticalStackLayout { Spacing = 8, Children = { header, new ScrollView { Content = _list, HeightRequest = 250, VerticalScrollBarVisibility = ScrollBarVisibility.Never } } };
        Place(Ui.Panel("build.panel", content, padding: new Thickness(18, 12)), 188, 24, 540, 364);
    }

    public override void OnShown(string? argument)
    {
        if (argument is { Length: > 0 }) _lot = argument;
        Refresh();
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null || session.World is null) return;
        var lot = session.BuildLot(_lot);

        _title.Text = lot.Built is null ? $"Build here · {lot.Name}" : $"{lot.Name}";
        _sub.Text = lot.Built is null
            ? "One building per lot. Clear a lot later for half your coins back."
            : $"{lot.BuiltName} stands here.";
        _list.ClearAndRelease();

        if (lot.Built is not null)
        {
            _list.Children.Add(Ui.Text($"Clearing the lot takes the {lot.BuiltName!.ToLowerInvariant()} down, returns anything inside it, and gives back {lot.RefundCoins} coins.", 12.5, Fonts.NunitoSemiBold));
            _list.Children.Add(Ui.Button("build.clear", $"Clear lot · +{lot.RefundCoins} coins", () =>
            {
                var result = session.Execute(new ClearLot(_lot));
                if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                else Host.ClosePanel();
            }, ButtonKind.Suggested));
            return;
        }

        foreach (var option in lot.Options)
        {
            var captured = option;
            var name = Ui.Text(option.Name, 14.5, Fonts.NunitoExtraBold);
            name.AutomationId = $"build.item.{option.Key}";
            var text = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, Ui.Text(option.Effect, 11.5, Fonts.NunitoSemiBold, Palette.MutedText) } };

            var button = Ui.Button($"build.buy.{option.Key}", option.Reason ?? $"Build · {option.Cost}", () =>
            {
                var result = session.Execute(new BuildOnLot(_lot, captured.Key));
                if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                else Host.ClosePanel();
            }, option.Reason is null ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 12.5);
            button.MinimumHeightRequest = 38;
            button.WidthRequest = 150;
            button.VerticalOptions = LayoutOptions.Center;

            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition(40));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(new AssetIcon(IconFor(option.Key), 34) { VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(text, 1);
            row.Add(button, 2);
            _list.Children.Add(Ui.Flat(Ui.Panel($"build.row.{option.Key}", row, radius: 14, padding: new Thickness(10, 6))));
        }
    }

    private static string IconFor(string key) => key switch
    {
        "farmland" => "tiles/tilled_soil",
        "polytunnel" => "farm/build/polytunnel",
        "hutch" => "farm/build/chicken_hutch",
        "shed" => "farm/build/storage_shed",
        "stand" => "farm/build/farm_stand",
        "orchard" => "farm/build/orchard",
        _ => "farm/build/beehives",
    };
}

/// <summary>The farm stand: what is on it and what you can put out (B9 "Stock the stand").</summary>
public sealed class StandPanel : GameScreen
{
    private readonly FlexLayout _onStand = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Padding = new Thickness(2, 4) };
    private readonly FlexLayout _carried = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Padding = new Thickness(2, 4) };
    private readonly Label _count;

    public StandPanel(ScreenHost host) : base("stand", host, isPanel: true)
    {
        _count = Ui.Text("", 12, Fonts.NunitoBold, Palette.MutedText);
        _count.AutomationId = "stand.count";

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Farm stand", 20), _count } }, 0);
        header.Add(CloseButton("stand.close"), 1);

        var content = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                header,
                Ui.Text("On the stand", 11.5, Fonts.NunitoExtraBold, Palette.MutedText),
                new ScrollView { Content = _onStand, HeightRequest = 96, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
                Ui.Button("stand.takeback", "Take everything back", TakeBack, fontSize: 12.5),
                Ui.Text("You carry (tap to put out)", 11.5, Fonts.NunitoExtraBold, Palette.MutedText),
                new ScrollView { Content = _carried, HeightRequest = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
            },
        };
        Place(Ui.Panel("stand.panel", content, padding: new Thickness(18, 12)), 188, 14, 540, 384);
    }

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;

        var stand = AnimalService.Stand(session.State);
        _count.Text = $"{stand.Sum(s => s.Quantity)} of {session.Content.Rules.Animals.StandCapacity} items · sells {session.Content.Rules.Animals.StandSellsPerNight} a night";

        _onStand.ClearAndRelease();
        foreach (var s in stand)
        {
            var item = session.Content.Item(s.ItemId);
            var snap = new StackSnapshot(s.ItemId, item.Name, (QualityLevel)s.Quality, s.Quantity, 0, item.Kind.ToString());
            _onStand.Children.Add(ItemArt.StackTile($"stand.on.{s.ItemId}.{s.Quality}".ToLowerInvariant(), snap, false, () => { }));
        }
        if (stand.Count == 0) _onStand.Children.Add(Ui.Text("Nothing yet.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText));

        _carried.ClearAndRelease();
        var inv = session.Snapshot.Inventory;
        var stacks = inv.Satchel.Concat(inv.Storage).Concat(inv.CropStacks).Where(s => s.SellValue > 0)
            .GroupBy(s => (s.ItemId, s.Quality)).Select(g => g.First() with { Quantity = g.Sum(x => x.Quantity) }).ToList();
        foreach (var stack in stacks)
        {
            var captured = stack;
            _carried.Children.Add(ItemArt.StackTile($"stand.put.{stack.ItemId}.{stack.Quality}".ToLowerInvariant(), stack, false, () =>
            {
                var result = session.Execute(new StockStand(captured.ItemId, captured.Quality, captured.Quantity));
                if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                Refresh();
                Host.Report();
            }));
        }
        if (stacks.Count == 0) _carried.Children.Add(Ui.Text("You aren't carrying anything to sell.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText));
        Host.Report();
    }

    private void TakeBack()
    {
        var result = Game.Session?.Execute(new TakeBackStand());
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }
}

/// <summary>The greenhouse's beds: a tile each, with a word for what it needs; tap one for its details.</summary>
public sealed class GreenhousePanel : GameScreen
{
    private readonly FlexLayout _beds = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Padding = new Thickness(2, 4) };
    private readonly Label _sub;

    public GreenhousePanel(ScreenHost host) : base("greenhouse", host, isPanel: true)
    {
        _sub = Ui.Text("", 12, Fonts.NunitoBold, Palette.MutedText);
        _sub.AutomationId = "greenhouse.sub";
        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Greenhouse beds", 20), _sub } }, 0);
        header.Add(CloseButton("greenhouse.close"), 1);

        var content = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                header,
                new ScrollView { Content = _beds, HeightRequest = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
                Ui.Button("greenhouse.water", "Water every bed", WaterAll, ButtonKind.Main),
            },
        };
        Place(Ui.Panel("greenhouse.panel", content, padding: new Thickness(18, 12)), 188, 30, 540, 352);
    }

    public override void OnShown(string? argument)
    {
        Game.Session?.SyncGreenhouse();
        Refresh();
    }

    /// <summary>Planting, watering or harvesting happens in the bed's details panel on top of this one: show the result when it closes.</summary>
    public override void OnRevealed() => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var beds = session.Snapshot.Plots.Where(p => p.Indoor).ToList();
        _sub.Text = $"{beds.Count} beds · they grow any crop in any season and the rain never reaches them";

        _beds.ClearAndRelease();
        foreach (var bed in beds)
        {
            string id = bed.Id;
            string status = bed.CropName is null ? (bed.Status == PlotStatus.Overgrown ? "Overgrown" : "Empty") : $"{bed.CropName} · {bed.StageWords}";
            var label = Ui.Text(bed.Id, 12, Fonts.NunitoExtraBold);
            var words = Ui.Text(status, 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            words.LineBreakMode = LineBreakMode.TailTruncation;
            words.AutomationId = $"greenhouse.bed.{bed.Id}.status"; // so the UI checks can read what each bed says
            words.MaxLines = 2;
            var art = new AssetIcon(bed.CropId is null ? "tiles/tilled_soil" : "produce/" + bed.CropId, 40) { HorizontalOptions = LayoutOptions.Center };
            var tile = new Border
            {
                AutomationId = $"greenhouse.bed.{bed.Id}",
                WidthRequest = 118,
                HeightRequest = 92,
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(6, 4),
                BackgroundColor = bed.Status == PlotStatus.Ready ? Palette.Butter : Palette.Page,
                Stroke = new SolidColorBrush(Palette.OptionBorder),
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new VerticalStackLayout { Spacing = 1, Children = { art, label, words } },
            };
            SemanticProperties.SetDescription(tile, $"Bed {bed.Id}: {status}");
            tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Host.Go($"plotdetails:{id}")) });
            _beds.Children.Add(tile);
        }
        Host.Report();
    }

    private void WaterAll()
    {
        var session = Game.Session;
        if (session is null) return;
        int watered = 0;
        foreach (var bed in session.Snapshot.Plots.Where(p => p.Indoor && p.Status != PlotStatus.Overgrown && p.Water < 100).ToList())
        {
            var result = session.Execute(new WaterPlot(bed.Id));
            if (!result.Ok)
            {
                if (watered == 0 && result.Reason is not null) Host.Toast(result.Reason);
                break;
            }
            watered++;
        }
        if (watered > 0) Host.Toast($"Watered {watered} {(watered == 1 ? "bed" : "beds")}.");
        else if (!session.Snapshot.Plots.Any(p => p.Indoor && p.Water < 100)) Host.Toast("Every bed is already watered.");
        Refresh();
    }
}
