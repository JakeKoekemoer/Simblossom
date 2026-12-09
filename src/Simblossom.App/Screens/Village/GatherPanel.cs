using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// P30.33: the forest, the old quarry and the iron mine. Shows what is left today (in words and as pips), what a gather costs,
/// and one Gather button. The art is a placeholder from the existing set (see docs/BLOCKERS.md).
/// </summary>
public sealed class GatherPanel : GameScreen
{
    private readonly VerticalStackLayout _body = new() { Spacing = 8 };
    private string _placeId = "forest";

    public GatherPanel(ScreenHost host) : base("gather", host, isPanel: true)
    {
        Place(Ui.Panel("gather.panel", _body, padding: new Thickness(22, 14)), 270, 52, 380, 308);
    }

    public override void OnShown(string? argument)
    {
        if (!string.IsNullOrEmpty(argument)) _placeId = argument;
        Refresh();
    }

    /// <summary>The art stands in until the real pictures are drawn.</summary>
    public static string ArtFor(string placeId) => placeId switch
    {
        "forest" => "props/stump",
        "quarry" => "props/rock",
        _ => "buildings/workshop_lv3_timber_yard",
    };

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var row = session.GatherPlaces().FirstOrDefault(r => r.Id == _placeId);
        _body.Children.Clear();
        if (row is null)
        {
            _body.Children.Add(Ui.Text("There is nothing to gather here.", 13, Fonts.NunitoSemiBold));
            _body.Children.Add(CloseRow());
            return;
        }

        var head = new Grid { ColumnSpacing = 10 };
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        head.Add(new AssetIcon(ArtFor(row.Id), 54), 0);
        var title = Ui.Heading(row.Name, 20);
        title.AutomationId = "gather.title";
        head.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { title, Ui.Text($"Gives {row.ItemName.ToLowerInvariant()}", 12, Fonts.NunitoSemiBold, Palette.MutedText) } }, 1);
        head.Add(CloseButton("gather.close"), 2);
        _body.Children.Add(head);

        if (!row.Open)
        {
            var closed = Ui.Text(row.Closed ?? "Not open yet.", 13, Fonts.NunitoSemiBold);
            closed.AutomationId = "gather.closed";
            _body.Children.Add(closed);
            _body.Children.Add(Ui.Button("gather.go", "Gather", () => Host.Toast(row.Closed ?? "Not open yet."), ButtonKind.NotYet, fontSize: 14));
            return;
        }

        var left = Ui.Text(GatherPresenter.LeftWords(row.Left, row.PerDay), 13.5, Fonts.NunitoExtraBold);
        left.AutomationId = "gather.left";
        _body.Children.Add(left);
        _body.Children.Add(PipRow(row));
        var cost = Ui.Text(GatherPresenter.CostWords(row.Cost), 12, Fonts.NunitoSemiBold, Palette.MutedText);
        cost.AutomationId = "gather.cost";
        _body.Children.Add(cost);
        _body.Children.Add(Ui.Text("Each place fills up again overnight. The store still sells materials if you are short.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText));

        string id = row.Id;
        _body.Children.Add(Ui.Button("gather.go", row.Left > 0 ? "Gather" : "Nothing left", () => Gather(id), row.Left > 0 ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 15));
    }

    private static View PipRow(GatherRow row)
    {
        var (lit, total) = GatherPresenter.Pips(row.Left, row.PerDay);
        var pips = new HorizontalStackLayout { Spacing = 5, AutomationId = "gather.pips" };
        for (int i = 0; i < total; i++)
        {
            pips.Children.Add(new Border
            {
                WidthRequest = 16, HeightRequest = 16,
                BackgroundColor = i < lit ? Palette.Sage : Palette.Page,
                Stroke = new SolidColorBrush(i < lit ? Palette.DarkInk : Palette.OptionBorder),
                StrokeThickness = 1.5,
                StrokeShape = new Ellipse(),
            });
        }
        SemanticProperties.SetDescription(pips, GatherPresenter.LeftWords(row.Left, row.PerDay));
        return pips;
    }

    private void Gather(string placeId)
    {
        var result = Game.Session!.Execute(new Gather(placeId));
        string? words = result.Reason ?? result.Note;
        if (words is not null) Host.Toast(words);
        Refresh();
        Host.Report();
    }

    private View CloseRow() => CloseButton("gather.close");
}
