using Microsoft.Maui.Controls.Shapes;

namespace Simblossom.App.Controls;

/// <summary>
/// One pill with a few choices in it, the chosen one raised on a cream chip (the design's "radiogroup"): Woman / Man / Non-binary
/// as three icons in the character creator, Relaxed / Classic as words on New farm. Each choice says what it is out loud for
/// screen readers, and the chosen one says "selected".
/// </summary>
public sealed class Segmented : Border
{
    /// <summary>One choice: its automation id, its words or its icon (or both), and what a screen reader says.</summary>
    public sealed record Choice(string Id, string? Text, string? Icon, string Description);

    private readonly List<(Choice Choice, Border Cell, View Content)> _cells = [];

    public Segmented(string id, IReadOnlyList<Choice> choices, double width, double cellHeight, Action<int> onPick, double fontSize = 14)
    {
        AutomationId = id;
        WidthRequest = width;
        BackgroundColor = Color.FromArgb("#EFE2C6");
        StrokeThickness = 0;
        StrokeShape = new RoundRectangle { CornerRadius = 999 };
        Padding = new Thickness(4);

        var grid = new Grid { ColumnSpacing = 4 };
        for (int i = 0; i < choices.Count; i++)
        {
            int index = i;
            var choice = choices[i];
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            View content = choice.Icon is not null
                ? new AssetIcon(choice.Icon, 30) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true }
                : new Label
                {
                    Text = choice.Text ?? "",
                    FontFamily = Fonts.NunitoExtraBold,
                    FontSize = fontSize * Ui.TextScale,
                    TextColor = Palette.Text,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    InputTransparent = true,
                };

            var cell = new Border
            {
                AutomationId = choice.Id,
                MinimumHeightRequest = cellHeight,
                BackgroundColor = Colors.Transparent,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 999 },
                Content = content,
            };
            cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); onPick(index); }) });
            _cells.Add((choice, cell, content));
            grid.Add(cell, i);
        }
        Content = grid;
    }

    /// <summary>Raises the chosen cell and fades the others.</summary>
    public void Select(int index)
    {
        for (int i = 0; i < _cells.Count; i++)
        {
            var (choice, cell, content) = _cells[i];
            bool on = i == index;
            cell.BackgroundColor = on ? Palette.Page : Colors.Transparent;
            cell.Shadow = on ? new Shadow { Brush = new SolidColorBrush(Palette.DarkInk), Opacity = 0.15f, Radius = 3, Offset = new Point(0, 2) } : null!;
            if (content is AssetIcon icon) icon.Opacity = on ? 1 : 0.6;
            SemanticProperties.SetDescription(cell, choice.Description + (on ? ", selected" : ""));
        }
    }
}
