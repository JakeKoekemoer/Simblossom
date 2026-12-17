using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Infrastructure.Crash;

namespace Simblossom.App.Screens.System;

/// <summary>
/// "Crash reports" (SB-36): the reports the game wrote on this phone after something went wrong. The player reads one, shares one or all
/// of them through the phone's share sheet, or deletes them. Nothing is sent anywhere by the game. All wording is in
/// <see cref="CrashListPresenter"/> and the report text itself in <see cref="CrashReportFormatter"/>.
/// </summary>
public sealed class CrashReportsPanel : GameScreen
{
    private readonly VerticalStackLayout _body = new() { Spacing = 8 };
    private string? _open;          // the file being read, or null for the list
    private bool _confirmingDelete;
    private bool _confirmingDeleteAll;

    public CrashReportsPanel(ScreenHost host) : base("crashreports", host, isPanel: true)
    {
        Place(Ui.Panel("crashreports.panel", _body, padding: new Thickness(20, 14)), 108, 22, 700);
    }

    private static CrashReportStore Store => Diagnostics.Store;

    public override void OnShown(string? argument)
    {
        _open = argument is { Length: > 0 } && Store.Read(argument) is not null ? argument : null;
        _confirmingDelete = false;
        _confirmingDeleteAll = false;
        Refresh();
    }

    private void Refresh()
    {
        _body.ClearAndRelease();
        if (_open is { } file) ShowReport(file);
        else ShowList();
    }

    private View Header(string title, string subtitle, string closeId)
    {
        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var heading = Ui.Heading(title, 20);
        heading.AutomationId = "crashreports.title";
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { heading, Ui.Text(subtitle, 12, Fonts.NunitoSemiBold, Palette.MutedText) } }, 0);
        header.Add(CloseButton(closeId), 1);
        return header;
    }

    private void ShowList()
    {
        var reports = Store.List();
        _body.Children.Add(Header("Crash reports", reports.Count == 0 ? "Nothing has gone wrong." : CrashListPresenter.Count(reports.Count), "crashreports.close"));

        var privacy = Ui.Text(CrashListPresenter.Privacy, 12, Fonts.NunitoSemiBold, Palette.MutedText);
        privacy.AutomationId = "crashreports.privacy";
        _body.Children.Add(privacy);

        if (reports.Count == 0)
        {
            var empty = Ui.Text(CrashListPresenter.Empty, 15, Fonts.NunitoBold);
            empty.AutomationId = "crashreports.empty";
            empty.Margin = new Thickness(0, 14);
            _body.Children.Add(empty);
            return;
        }

        var rows = new VerticalStackLayout { Spacing = 6 };
        for (int i = 0; i < reports.Count; i++)
        {
            var report = reports[i];
            var line = new VerticalStackLayout
            {
                Spacing = 0,
                VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Text(CrashListPresenter.Title(report), 14, Fonts.NunitoBold), Ui.Text(CrashListPresenter.When(report), 11.5, Fonts.NunitoSemiBold, Palette.MutedText) },
            };
            var tile = new Border
            {
                AutomationId = $"crashreports.item.{i}",
                MinimumHeightRequest = 48,
                Padding = new Thickness(12, 5),
                BackgroundColor = Palette.Page,
                Stroke = new SolidColorBrush(Palette.OptionBorder),
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = line,
            };
            tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _open = report.FileName; _confirmingDelete = false; Refresh(); }) });
            rows.Children.Add(tile);
        }
        _body.Children.Add(new ScrollView { Content = rows, HeightRequest = 168, VerticalScrollBarVisibility = ScrollBarVisibility.Never });

        var actions = new HorizontalStackLayout { Spacing = 10 };
        if (_confirmingDeleteAll)
        {
            actions.Children.Add(Ui.Button("crashreports.deleteall.confirm", "Yes, delete all", () => { foreach (var r in Store.List()) Store.Delete(r.FileName); _confirmingDeleteAll = false; Host.Toast("Crash reports deleted."); Refresh(); }, ButtonKind.Main, fontSize: 13));
            actions.Children.Add(Ui.Button("crashreports.deleteall.keep", "Keep them", () => { _confirmingDeleteAll = false; Refresh(); }, ButtonKind.Option, fontSize: 13));
        }
        else
        {
            actions.Children.Add(Ui.Button("crashreports.shareall", "Share all", () => _ = ShareAll(), ButtonKind.Main, fontSize: 13));
            actions.Children.Add(Ui.Button("crashreports.deleteall", "Delete all", () => { _confirmingDeleteAll = true; Refresh(); }, ButtonKind.Option, fontSize: 13));
        }
        _body.Children.Add(actions);
    }

    private void ShowReport(string file)
    {
        var summary = Store.List().FirstOrDefault(r => r.FileName == file);
        string text = Store.Read(file) ?? "";
        _body.Children.Add(Header(summary is null ? "Crash report" : CrashListPresenter.Title(summary), summary is null ? "" : CrashListPresenter.When(summary), "crashreports.close"));

        var report = Ui.Text(text, 11.5, Fonts.NunitoSemiBold);
        report.AutomationId = "crashreports.text";
        _body.Children.Add(new ScrollView { Content = report, HeightRequest = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Always });

        var actions = new HorizontalStackLayout { Spacing = 10 };
        if (_confirmingDelete)
        {
            var warn = Ui.Text("Delete this report? It cannot be undone.", 12, Fonts.NunitoBold);
            warn.VerticalOptions = LayoutOptions.Center;
            actions.Children.Add(warn);
            actions.Children.Add(Ui.Button("crashreports.delete.confirm", "Yes, delete", () => { Store.Delete(file); _open = null; _confirmingDelete = false; Host.Toast("Report deleted."); Refresh(); }, ButtonKind.Main, fontSize: 13));
            actions.Children.Add(Ui.Button("crashreports.delete.keep", "Keep it", () => { _confirmingDelete = false; Refresh(); }, ButtonKind.Option, fontSize: 13));
        }
        else
        {
            actions.Children.Add(Ui.Button("crashreports.back", "All reports", () => { _open = null; Refresh(); }, ButtonKind.Option, fontSize: 13));
            actions.Children.Add(Ui.Button("crashreports.share", "Share", () => _ = Share(file), ButtonKind.Main, fontSize: 13));
            actions.Children.Add(Ui.Button("crashreports.delete", "Delete", () => { _confirmingDelete = true; Refresh(); }, ButtonKind.Option, fontSize: 13));
        }
        _body.Children.Add(actions);
    }

    private async Task Share(string file)
    {
        string? text = Store.Read(file);
        if (text is null) { Host.Toast("That report is gone."); Refresh(); return; }
        await ShareText(global::System.IO.Path.GetFileNameWithoutExtension(file) + ".txt", text, "SimBlossom crash report");
    }

    private async Task ShareAll()
    {
        string text = Store.Combined();
        if (text.Length == 0) { Host.Toast("There are no reports to share."); return; }
        await ShareText("SimBlossom-crash-reports.txt", text, "SimBlossom crash reports");
    }

    /// <summary>The report goes to a .txt file in the cache and the phone's share sheet offers it; the player decides where it goes.</summary>
    private async Task ShareText(string fileName, string text, string title)
    {
        try
        {
            string path = global::System.IO.Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllTextAsync(path, text);
            Simblossom.App.Debugging.UiProbe.Note("crash-share " + fileName);
            await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareFileRequest(title, new ShareFile(path)));
        }
        catch (Exception e)
        {
            Diagnostics.Error("CrashReports.Share", e);
            Host.Toast("The report could not be shared.");
        }
    }
}
