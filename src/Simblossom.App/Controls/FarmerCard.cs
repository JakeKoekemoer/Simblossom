using Microsoft.Maui.Controls.Shapes;
using Simblossom.Domain.State;

namespace Simblossom.App.Controls;

/// <summary>
/// The card on the left of the character creator and the Wardrobe: the farmer in a round green backdrop, the name, "Woman · she/her",
/// and either "of {farm}" (New farm, step 2) or a note at the bottom (Wardrobe).
/// </summary>
public sealed class FarmerCard
{
    private readonly DollView _doll;
    private readonly Label _name, _detail, _farm;

    public FarmerCard(string id, FarmerLook look, string? bottomNote = null)
    {
        _doll = new DollView(look, 170, 189) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.End };

        // A soft green disc low in a round frame, like the design's radial backdrop.
        var disc = Color.FromArgb("#E3ECCF");
        var backdrop = new Border
        {
            WidthRequest = 196,
            HeightRequest = 196,
            StrokeShape = new Ellipse(),
            Stroke = new SolidColorBrush(Color.FromArgb("#B8AB97")),
            StrokeThickness = 1.5,
            Background = new RadialGradientBrush(
                [new GradientStop(disc, 0f), new GradientStop(disc, 0.58f), new GradientStop(Palette.Parchment, 0.6f), new GradientStop(Palette.Parchment, 1f)])
            {
                Center = new Point(0.5, 0.7),
                Radius = 0.95,
            },
            Content = _doll,
            HorizontalOptions = LayoutOptions.Center,
            InputTransparent = true,
        };

        _name = Ui.Heading("", 19);
        _name.HorizontalTextAlignment = TextAlignment.Center;
        _name.AutomationId = id + ".name";
        _detail = Ui.Text("", 13, Fonts.NunitoBold, Palette.MutedText);
        _detail.HorizontalTextAlignment = TextAlignment.Center;
        _detail.AutomationId = id + ".detail";
        _farm = Ui.Text("", 13, Fonts.NunitoBold, Palette.MutedText);
        _farm.HorizontalTextAlignment = TextAlignment.Center;
        _farm.AutomationId = id + ".farm";
        _farm.IsVisible = false;

        var grid = new Grid { RowSpacing = 2 };
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        grid.Add(backdrop, 0, 0);
        grid.Add(_name, 0, 1);
        grid.Add(_detail, 0, 2);
        grid.Add(_farm, 0, 3);
        if (bottomNote is not null)
        {
            var note = Ui.Text(bottomNote, 12, Fonts.NunitoBold, Palette.MutedText);
            note.HorizontalTextAlignment = TextAlignment.Center;
            note.VerticalOptions = LayoutOptions.End;
            grid.Add(note, 0, 4);
        }

        Panel = Ui.Panel(id, grid, radius: 22, padding: new Thickness(12, 10));
    }

    /// <summary>The card itself, to place on the screen.</summary>
    public Border Panel { get; }

    public void SetLook(FarmerLook look) => _doll.Look = look;

    /// <summary>The name and the "Woman · she/her" line.</summary>
    public void SetPerson(string name, string genderAndPronouns)
    {
        _name.Text = name;
        _detail.Text = genderAndPronouns;
    }

    /// <summary>"of {farm}" under the name (New farm, step 2); empty hides it.</summary>
    public void SetFarm(string? farm)
    {
        _farm.IsVisible = !string.IsNullOrEmpty(farm);
        _farm.Text = string.IsNullOrEmpty(farm) ? "" : $"of {farm}";
    }
}
