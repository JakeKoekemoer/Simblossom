using Simblossom.App.Controls;
using Simblossom.App.World;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>The Charm sheet (SB-21): the label in words, the breakdown, what is left to do, and a way to find the clutter.</summary>
public sealed partial class FarmScreen
{
    private Label _clutterLegend = null!;
    private bool _showClutterDots;

    /// <summary>Opens the Charm sheet (the HUD pill, and the Morning summary's shortcut).</summary>
    public void ShowCharmSheet()
    {
        if (_session is null) return;
        var charm = _session.Snapshot.Hud.Charm;
        _cardKind = "charmsheet";
        _card.IsVisible = false;
        _hint.IsVisible = false;

        var rows = new VerticalStackLayout { Spacing = 3 };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var heading = Ui.Heading($"{CharmPresenter.Heading(charm)} · {CharmPresenter.PricesText(charm)}", 15);
        heading.AutomationId = "charm.sheet";
        header.Add(heading, 0);
        var close = Ui.RoundButton("charm.sheet.close", null, CloseCards, size: 32, glyph: "×");
        close.Shadow = null!;
        header.Add(close, 1);
        rows.Children.Add(header);

        // The breakdown, in the engine's order.
        var grid = new Grid { ColumnSpacing = 14, RowSpacing = 1 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var breakdown = CharmPresenter.Rows(charm);
        for (int i = 0; i < breakdown.Count; i++)
        {
            var row = breakdown[i];
            var name = Ui.Text(row.Name, 11.5, Fonts.NunitoSemiBold);
            var value = Ui.Text(row.Value, 11.5, Fonts.NunitoExtraBold);
            name.AutomationId = $"charm.sheet.row.{row.Name.ToLowerInvariant().Replace(' ', '-')}";
            value.AutomationId = name.AutomationId + ".value";
            int column = (i % 2) * 2;
            grid.Add(name, column, i / 2);
            grid.Add(value, column + 1, i / 2);
        }
        rows.Children.Add(grid);

        var next = Ui.Text(CharmPresenter.NextLine(charm), 11.5, Fonts.NunitoBold, Palette.MutedText);
        next.AutomationId = "charm.sheet.next";
        rows.Children.Add(next);

        var buttons = new HorizontalStackLayout { Spacing = 8, Margin = new Thickness(0, 2, 0, 0) };
        var where = Ui.Button("charm.sheet.where", _showClutterDots ? "Hide the clutter" : "Where's the clutter?", () =>
        {
            _showClutterDots = !_showClutterDots;
            _clutterLegend.IsVisible = _showClutterDots;
            _overviewMap?.Invalidate();
            if (_showClutterDots) MarkClutterFor10Seconds();
            ShowCharmSheet();
        }, ButtonKind.Option, fontSize: 11.5);
        where.MinimumHeightRequest = 36;
        where.Padding = new Thickness(10, 2);
        var decorations = Ui.Button("charm.sheet.decorations", "Decorations", () =>
        {
            CloseCards();
            Navigate?.Invoke("satchel");
        }, ButtonKind.Option, fontSize: 11.5);
        decorations.MinimumHeightRequest = 36;
        decorations.Padding = new Thickness(10, 2);
        buttons.Children.Add(where);
        buttons.Children.Add(decorations);
        rows.Children.Add(buttons);

        _sheet.Content = rows;
        _sheet.IsVisible = true;
        ReportProbeSoon();
    }

    /// <summary>Sparkles over every piece of clutter left and every empty decor spot, repeated for about ten seconds.</summary>
    private void MarkClutterFor10Seconds()
    {
        for (int i = 0; i < 5; i++)
        {
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(i * 2000), () =>
            {
                if (_session is null || !_showClutterDots) return;
                foreach (var spot in Simblossom.Engine.ClutterField.Present(_game.Layout, _session.State))
                    _effects.Add(EffectKind.WaterSparkle, spot.X, spot.Y - 14);
                foreach (var spot in Simblossom.Engine.DecorField.Present(_game.Layout, _session.State).Where(s => !_session.State.PlacedDecor.ContainsKey(s.Id)))
                    _effects.Add(EffectKind.WaterSparkle, spot.X, spot.Y - 6);
                Canvas.Wake();
            });
        }
    }
}
