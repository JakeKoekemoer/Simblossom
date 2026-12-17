using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Day;

/// <summary>
/// P30.27: the report behind the End of day and Morning "View" buttons. Left: money in and out with where it came from, and the crops picked
/// and sold. Right: every crop growing, with its growth and water bars (the same rows as the Crop overview). Argument: "today" or "morning".
/// </summary>
public sealed class DayReportScreen : GameScreen
{
    private readonly VerticalStackLayout _money = new() { Spacing = 3 };
    private readonly VerticalStackLayout _crops = new() { Spacing = 6 };
    private readonly Label _title, _subtitle, _summary;
    private DayReportKind _kind = DayReportKind.Morning;

    public DayReportScreen(ScreenHost host) : base("dayreport", host, isPanel: false)
    {
        Place(Ui.RoundButton("dayreport.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        _title = Ui.Heading("Yesterday", 21);
        _title.AutomationId = "dayreport.title";
        Place(_title, 72, 14);
        _subtitle = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _subtitle.AutomationId = "dayreport.subtitle";
        Place(_subtitle, 72, 44);

        Place(Ui.Panel("dayreport.moneypanel", new ScrollView { Content = _money, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(14, 10)), 16, 70, 300, 332);

        _summary = Ui.Text("", 12, Fonts.NunitoExtraBold, Palette.MutedText);
        _summary.AutomationId = "dayreport.summary";
        Place(_summary, 330, 70);
        Place(new ScrollView { Content = _crops, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 330, 92, 570, 310);
    }

    public override void OnShown(string? argument)
    {
        _kind = argument == "today" ? DayReportKind.Today : DayReportKind.Morning;
        Refresh();
    }

    public override void OnRevealed() => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var report = session.BuildDayReport(_kind);
        int waterFull = Game.Content.Farming.Water.Full;

        _title.Text = report.Title;
        _subtitle.Text = report.Subtitle;

        _money.ClearAndRelease();
        _money.Children.Add(Ui.Text("MONEY", 11, Fonts.NunitoExtraBold, Palette.MutedText));
        if (!report.HasRecord)
        {
            _money.Children.Add(Line("dayreport.norecord", "No record of this day yet.", ""));
        }
        else
        {
            _money.Children.Add(Line("dayreport.earned", "Earned", $"+{report.Earned}", strong: true));
            foreach (var l in report.EarnedBy) _money.Children.Add(Line($"dayreport.in.{l.Label}", "   " + l.Label, $"+{l.Amount}"));
            _money.Children.Add(Line("dayreport.spent", "Spent", $"−{report.Spent}", strong: true));
            foreach (var l in report.SpentBy) _money.Children.Add(Line($"dayreport.out.{l.Label}", "   " + l.Label, $"−{l.Amount}"));
            if (report.Earned == 0 && report.Spent == 0) _money.Children.Add(Line("dayreport.quiet", "A quiet day for money.", ""));

            _money.Children.Add(new BoxView { HeightRequest = 6, Color = Colors.Transparent });
            _money.Children.Add(Ui.Text("CROPS PICKED AND SOLD", 11, Fonts.NunitoExtraBold, Palette.MutedText));
            if (report.Crops.Count == 0) _money.Children.Add(Line("dayreport.nocrops", "None picked or sold.", ""));
            foreach (var c in report.Crops)
                _money.Children.Add(Line($"dayreport.crop.{c.CropId}", c.Name, $"picked {c.Harvested} · sold {c.Sold}"));
        }

        _crops.ClearAndRelease();
        int ready = 0, thirsty = 0;
        var rows = new List<(PlotSnapshot Plot, CropStatus Status)>();
        foreach (var plot in report.Growing)
            if (CropStatusPresenter.Present(plot, waterFull) is { } status) rows.Add((plot, status));
        rows.Sort((a, b) => Order(a.Status.State).CompareTo(Order(b.Status.State)));
        foreach (var (plot, status) in rows)
        {
            if (status.State == CropState.Ready) ready++;
            else if (status.State == CropState.NeedsWater) thirsty++;
            string id = plot.Id;
            _crops.Children.Add(CropRow.Build(plot, status, () => Host.Go($"plotdetails:{id}"), "dayreport.row", compact: true));
        }
        if (rows.Count == 0)
        {
            var none = Ui.Text("Nothing is growing right now.", 14, Fonts.NunitoSemiBold, Palette.MutedText);
            none.AutomationId = "dayreport.none";
            _crops.Children.Add(none);
        }
        _summary.Text = rows.Count == 0 ? "GROWING NOW" : $"GROWING NOW · {rows.Count} · {ready} ready · {thirsty} need water";
        Host.Report();
    }

    private static View Line(string id, string left, string right, bool strong = false)
    {
        var grid = new Grid { ColumnSpacing = 6 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var l = Ui.Text(left, strong ? 14 : 12.5, strong ? Fonts.NunitoExtraBold : Fonts.NunitoSemiBold);
        l.LineBreakMode = LineBreakMode.TailTruncation;
        var r = Ui.Text(right, strong ? 14 : 12.5, strong ? Fonts.NunitoExtraBold : Fonts.NunitoSemiBold, Palette.MutedText);
        r.AutomationId = id;
        grid.Add(l, 0);
        grid.Add(r, 1);
        SemanticProperties.SetDescription(grid, $"{left.Trim()} {right}");
        return grid;
    }

    private static int Order(CropState state) => state switch { CropState.Ready => 0, CropState.NeedsWater => 1, CropState.Growing => 2, _ => 3 };
}
