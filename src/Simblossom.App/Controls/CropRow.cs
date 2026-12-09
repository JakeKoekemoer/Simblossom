using Microsoft.Maui.Controls.Shapes;
using Simblossom.Contracts;

namespace Simblossom.App.Controls;

/// <summary>
/// P30.20: one crop as a row with its status (art, name, stage in words, a growth bar and a water bar, a Ready marker). The Crop overview
/// uses it, and so does the day report. Each bar has an icon and a length, and the words say the state, so colour is never the only cue.
/// </summary>
public static class CropRow
{
    public const double Height = 50;

    public static Border Build(PlotSnapshot plot, CropStatus status, Action? onTap, string idPrefix = "cropoverview.row", bool compact = false)
    {
        var growthColor = status.State == CropState.Ready ? Color.FromRgba(224, 169, 59, 255) : Color.FromRgba(127, 160, 92, 255);
        var waterColor = Color.FromRgba(79, 141, 184, 255);

        var name = Ui.Text($"{plot.CropName} · {plot.Id}", 13, Fonts.NunitoExtraBold);
        name.LineBreakMode = LineBreakMode.TailTruncation;
        string stateWords = status.State switch
        {
            CropState.Ready => "Ready to pick",
            CropState.NeedsWater => $"{plot.StageWords} · needs water",
            CropState.Resting => plot.StageWords,
            _ => $"{plot.StageWords} · watered",
        };
        var words = Ui.Text(stateWords, 11, Fonts.NunitoSemiBold, status.State == CropState.NeedsWater ? Palette.BerryDeep : Palette.MutedText);
        words.LineBreakMode = LineBreakMode.TailTruncation;
        words.AutomationId = $"{idPrefix}.{plot.Id}.words";

        var grid = new Grid { ColumnSpacing = 10, VerticalOptions = LayoutOptions.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition(44));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        double barBlock = compact ? 104 : 172;
        grid.ColumnDefinitions.Add(new ColumnDefinition(barBlock));
        grid.ColumnDefinitions.Add(new ColumnDefinition(barBlock));
        grid.ColumnDefinitions.Add(new ColumnDefinition(compact ? 0 : 70));
        grid.Add(new AssetIcon("produce/" + plot.CropId, 36) { VerticalOptions = LayoutOptions.Center }, 0);
        grid.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, words } }, 1);
        grid.Add(BarBlock("ui/icons/seeds", status.Growth, growthColor, compact ? 72 : 140), 2);
        grid.Add(BarBlock("ui/icons/water", status.Water, waterColor, compact ? 72 : 140), 3);
        if (status.State == CropState.Ready && !compact)
            grid.Add(Ui.Text("★ Ready", 12, Fonts.NunitoExtraBold, Palette.SageDeep), 4);

        var row = new Border
        {
            AutomationId = $"{idPrefix}.{plot.Id}",
            HeightRequest = Height,
            Padding = new Thickness(8, 3),
            BackgroundColor = status.State == CropState.Ready ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(Palette.OptionBorder),
            StrokeThickness = status.State == CropState.Ready ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = grid,
        };
        SemanticProperties.SetDescription(row, status.Words);
        if (onTap is not null) row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return row;
    }

    private static View BarBlock(string icon, float fraction, Color fill, double width) =>
        new HorizontalStackLayout
        {
            Spacing = 6,
            VerticalOptions = LayoutOptions.Center,
            Children = { new AssetIcon(icon, 16) { VerticalOptions = LayoutOptions.Center }, Ui.Bar(fraction, fill, width, 10) },
        };
}
