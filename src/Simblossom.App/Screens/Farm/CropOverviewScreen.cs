using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>
/// P30.20: every crop on the farm in one list, grouped by field and greenhouse, each with its growth and water bars and a Ready marker.
/// Tapping a row opens that plot's details. It shows what the farm shows over the crops, for the whole farm at once and without walking.
/// </summary>
public sealed class CropOverviewScreen : GameScreen
{
    private readonly VerticalStackLayout _list = new() { Spacing = 6 };
    private readonly Label _summary;

    public CropOverviewScreen(ScreenHost host) : base("crops", host, isPanel: false)
    {
        Place(Ui.RoundButton("cropoverview.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("Crop overview", 21), 72, 16);
        _summary = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _summary.AutomationId = "cropoverview.summary";
        Place(_summary, 72, 44);
        Place(new ScrollView { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 16, 66, 884, 340);
    }

    public override void OnShown(string? argument) => Refresh();

    /// <summary>A plot's details panel (water, harvest) was open on top of this: show what changed.</summary>
    public override void OnRevealed() => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        int waterFull = Game.Content.Farming.Water.Full;
        var plots = session.Snapshot.Plots;

        _list.ClearAndRelease();
        int crops = 0, ready = 0, thirsty = 0;
        var groups = new List<(string Name, IEnumerable<PlotSnapshot> Plots)>();
        foreach (var field in session.Snapshot.Fields)
            groups.Add((field.Name, plots.Where(p => p.FieldId == field.Id && !p.Indoor)));
        var indoor = plots.Where(p => p.Indoor).ToList();
        if (indoor.Count > 0) groups.Add(("Greenhouse", indoor));

        foreach (var (name, groupPlots) in groups)
        {
            var rows = new List<(PlotSnapshot Plot, CropStatus Status)>();
            int empty = 0;
            foreach (var plot in groupPlots)
            {
                if (CropStatusPresenter.Present(plot, waterFull) is { } status) rows.Add((plot, status));
                else empty++;
            }
            if (rows.Count == 0 && empty == 0) continue;

            // Ready first, then the ones that need water, then the rest.
            rows.Sort((a, b) => Order(a.Status.State).CompareTo(Order(b.Status.State)));
            crops += rows.Count;
            ready += rows.Count(r => r.Status.State == CropState.Ready);
            thirsty += rows.Count(r => r.Status.State == CropState.NeedsWater);

            var header = Ui.Text(empty > 0 ? $"{name.ToUpperInvariant()} · {rows.Count} growing · {empty} empty" : $"{name.ToUpperInvariant()} · {rows.Count} growing", 11, Fonts.NunitoExtraBold, Palette.MutedText);
            header.AutomationId = "cropoverview.group";
            _list.Children.Add(header);
            foreach (var (plot, status) in rows)
            {
                string id = plot.Id;
                _list.Children.Add(CropRow.Build(plot, status, () => Host.Go($"plotdetails:{id}")));
            }
        }

        if (crops == 0)
        {
            var none = Ui.Text("Nothing is growing yet. Plant some seeds and they show here.", 14, Fonts.NunitoSemiBold, Palette.MutedText);
            none.AutomationId = "cropoverview.none";
            _list.Children.Add(none);
        }
        _summary.Text = crops == 0 ? "No crops yet" : $"{crops} {(crops == 1 ? "crop" : "crops")} · {ready} ready · {thirsty} need water";
        Host.Report();
    }

    private static int Order(CropState state) => state switch { CropState.Ready => 0, CropState.NeedsWater => 1, CropState.Growing => 2, _ => 3 };
}
