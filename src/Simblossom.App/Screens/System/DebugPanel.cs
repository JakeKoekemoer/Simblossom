#if DEBUG
using Simblossom.App.Controls;
using Simblossom.App.Debugging;
using Simblossom.App.Shell;

namespace Simblossom.App.Screens.System;

/// <summary>
/// The Debug menu (Debug builds only; this whole file is left out of Release). Every button sends a command that the
/// adb debug receiver already understands through <see cref="DebugCommandBus"/>, so the panel holds no game rules.
/// Opened from the 🐞 button on the farm HUD or Settings → Debug menu.
/// </summary>
public sealed class DebugPanel : GameScreen
{
    private readonly Label _status = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
    private readonly Grid _grid = new() { ColumnSpacing = 6, RowSpacing = 6 };
    private int _count;

    public DebugPanel(ScreenHost host) : base("debug", host, isPanel: true)
    {
        _status.AutomationId = "debug.status";
        for (int i = 0; i < 4; i++) _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        Add("coins500", "Coins +500", () => $"coins {Coins() + 500}", "Added 500 coins.");
        Add("coins5000", "Coins +5,000", () => $"coins {Coins() + 5000}", "Added 5,000 coins.");
        Add("sleep1", "Sleep 1 night", () => "day 1", "Slept one night.", close: true);
        Add("sleep7", "Sleep 7 nights", () => "day 7", "Slept seven nights.", close: true);
        for (int chapter = 1; chapter <= 5; chapter++)
        {
            int c = chapter;
            Add($"chapter{c}", $"Chapter {c}", () => $"chapter {c}", $"Now in Chapter {c}.");
        }
        Add("store2", "Store Lv2", () => "level store 2", "The store is Restocked (Lv2).");
        Add("sunflower", "Sunflower seeds ×10", () => "seeds sunflower 10", "Added 10 sunflower seeds.");
        Add("timber", "Timber ×20", () => "item timber 20", "Added 20 timber.");
        Add("stone", "Stone ×20", () => "item stone 20", "Added 20 stone.");
        Add("wicker", "Wicker ×20", () => "item wicker 20", "Added 20 wicker.");
        Add("stamina", "Full stamina", () => "stamina 999", "Stamina is full.");
        Add("grow", "Grow all crops", () => "grow", "Every crop is ready.");
        Add("probe", "Probe report", () => "probe", "Probe written to logcat.");
        Add("gallery", "Asset gallery", () => "screen gallery", "", close: true);
        Add("fishgallery", "Fish gallery", () => "fishgallery", "", close: true);
        Add("report", "3 sample reports", () => "report 3", "Wrote three sample crash reports.");
        Add("crash", "Crash the app", () => "crash", "", close: true);

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout
        {
            Spacing = 0,
            Children = { Ui.Heading("Debug menu", 20), Ui.Text("Debug builds only. Farm commands need a farm open.", 12, Fonts.NunitoSemiBold, Palette.MutedText) },
        }, 0);
        header.Add(CloseButton("debug.close"), 1);

        var scroll = new ScrollView { Content = _grid, HeightRequest = 250 };
        Place(Ui.Panel("debug.panel", new VerticalStackLayout { Spacing = 8, Children = { header, scroll, _status } }, padding: new Thickness(18, 12)), 128, 24, 660);
    }

    public override void OnShown(string? argument) => _status.Text = Game.Session is null ? "No farm is open: only the galleries and reports work." : "";

    private int Coins() => Game.Session?.State.Wallet.Coins ?? 0;

    private void Add(string id, string label, Func<string> command, string done, bool close = false)
    {
        var button = Ui.Button($"debug.{id}", label, () =>
        {
            string text = command();
            if (close) Host.CloseAllPanels();
            DebugCommandBus.Publish(text);
            if (done.Length > 0)
            {
                _status.Text = done;
                Host.Toast(done);
            }
        }, ButtonKind.Option, fontSize: 12);
        button.MinimumHeightRequest = 38;
        int row = _count / 4, column = _count % 4;
        while (_grid.RowDefinitions.Count <= row) _grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        _grid.Add(button, column, row);
        _count++;
    }
}
#endif
