using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.App.Screens.Start;

/// <summary>
/// The first screen (Appendix D "Title", D2): three save slots — a filled one continues, an empty one starts a
/// new farm, Delete asks first and keeps a backup — plus the quick settings panel.
/// </summary>
public sealed class TitleScreen : GameScreen
{
    private readonly VerticalStackLayout _slots = new() { Spacing = 8 };

    public TitleScreen(ScreenHost host) : base("title", host, isPanel: false)
    {
        // The farm scene fills the screen behind everything.
        var backdrop = new Image
        {
            Source = ImageSource.FromStream(() => Ui.Catalog?.OpenRaster("scenes/farm_scene") ?? Stream.Null),
            Aspect = Aspect.AspectFill,
            InputTransparent = true,
        };
        Children.Insert(1, backdrop);

        _logo = Place(new Image { Source = "brand_logo.png", Aspect = Aspect.AspectFit, InputTransparent = true }, 30, 18, 304, 72);
        _tagline = Place(Ui.Pill("title.tagline", Ui.Text("a countryside story", 13, Fonts.FrauncesItalic), height: 28), 44, 92);

        Place(_slots, 30, 136, 330, 216);

        _settings = Place(Ui.Button("title.settings", "Settings", () => Host.Go("quicksettings"), icon: "ui/icons/settings"), 30, 356, 150);
        _guide = Place(Ui.Button("title.guide", "Field guide", () => Host.Go("guide"), ButtonKind.Option), 190, 356, 170);
        _offline = Place(Ui.Pill("title.offline", Ui.Text("Offline · saves stay on this phone", 12, Fonts.NunitoBold), height: 30), 640, 366);
    }

    private readonly View _logo, _tagline, _settings, _guide, _offline;

    protected override bool SupportsPortrait => true;

    /// <summary>Held upright the title reads top to bottom: the logo, the three farms, the two buttons, and the offline note at the foot.</summary>
    protected override void ApplyLayout(bool portrait)
    {
        if (portrait)
        {
            Move(_logo, 54, 70, 304, 72);
            Move(_tagline, 68, 146);
            Move(_slots, 26, 214, 360, 216);
            Move(_settings, 26, 460, 170);
            Move(_guide, 206, 460, 180);
            Move(_offline, 76, 840);
        }
        else
        {
            Move(_logo, 30, 18, 304, 72);
            Move(_tagline, 44, 92);
            Move(_slots, 30, 136, 330, 216);
            Move(_settings, 30, 356, 150);
            Move(_guide, 190, 356, 170);
            Move(_offline, 640, 366);
        }
    }

    public override void OnShown(string? argument)
    {
        _slots.Children.Clear();
        for (int slot = 1; slot <= SaveRepository.SlotCount; slot++) _slots.Children.Add(BuildSlot(slot));
    }

    private View BuildSlot(int slot)
    {
        var meta = Game.Saves.ReadMetadata(slot);
        var grid = new Grid { ColumnSpacing = 8, VerticalOptions = LayoutOptions.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        if (meta is null)
        {
            // An empty slot starts a new farm.
            var label = Ui.Text($"Slot {slot} · empty", 12.5, Fonts.NunitoBold, Palette.MutedText);
            label.VerticalOptions = LayoutOptions.Center;
            grid.Add(label, 0);
            var start = Ui.Button($"title.slot{slot}.new", "New farm", () => Host.Go($"newfarm:{slot}"), ButtonKind.Option, fontSize: 13);
            start.MinimumHeightRequest = 40;
            grid.Add(start, 1);
            Grid.SetColumnSpan(start, 2);
        }
        else
        {
            var name = Ui.Text(meta.FarmName, 15, Fonts.FrauncesBold);
            name.LineBreakMode = LineBreakMode.TailTruncation;
            string detail = string.IsNullOrEmpty(meta.DateText) ? "A saved farm" : meta.DateText;
            var sub = Ui.Text(detail, 11, Fonts.NunitoSemiBold, Palette.MutedText);
            sub.LineBreakMode = LineBreakMode.TailTruncation;
            grid.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, sub } }, 0);

            var go = Ui.Button($"title.slot{slot}.continue", "Continue ›", () => Continue(slot), ButtonKind.Main, fontSize: 13);
            go.MinimumHeightRequest = 40;
            grid.Add(go, 1);
            var delete = Ui.RoundButton($"title.slot{slot}.delete", null, () => Host.Go($"deletefarm:{slot}"), size: 36, glyph: "×");
            delete.Shadow = null!;
            delete.VerticalOptions = LayoutOptions.Center;
            SemanticProperties.SetDescription(delete, $"Delete {meta.FarmName}");
            grid.Add(delete, 2);
        }

        return Ui.Flat(Ui.Panel($"title.slot{slot}", grid, radius: 18, padding: new Thickness(14, 8)));
    }

    private void Continue(int slot)
    {
        if (Game.Load(slot))
        {
            Host.Settings.LastSlot = slot;
            Host.ShowFarm();
        }
        else
        {
            Host.Toast(LoadResult.DamagedMessage);
        }
    }
}

/// <summary>"Delete {farm}? A backup copy will be kept." (Appendix D3).</summary>
public sealed class DeleteFarmPanel : GameScreen
{
    private readonly Label _question;
    private int _slot = 1;

    private Border _box = null!;

    protected override bool SupportsPortrait => true;

    protected override void ApplyLayout(bool portrait)
    {
        if (portrait) Move(_box, 16, 330, 380, 170);
        else Move(_box, 262, 126, 390, 160);
    }

    public DeleteFarmPanel(ScreenHost host) : base("deletefarm", host, isPanel: true)
    {
        _question = Ui.Heading("", 17);
        var content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                _question,
                Ui.Text("A backup copy will be kept on this phone, in the game's Backups folder.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText),
                new HorizontalStackLayout
                {
                    Spacing = 10,
                    HorizontalOptions = LayoutOptions.End,
                    Children =
                    {
                        Ui.Button("deletefarm.cancel", "Cancel", () => Host.ClosePanel()),
                        Ui.Button("deletefarm.delete", "Delete", Delete, ButtonKind.Suggested),
                    },
                },
            },
        };
        _box = Place(Ui.Panel("deletefarm.panel", content), 262, 126, 390, 160);
    }

    public override void OnShown(string? argument)
    {
        _slot = int.TryParse(argument, out int slot) ? slot : 1;
        _question.Text = $"Delete {Game.Saves.ReadMetadata(_slot)?.FarmName ?? "this farm"}?";
    }

    private void Delete()
    {
        string stamp = DateTime.Now.ToString("yyyy-MM-dd"); // a file name only; the simulation never sees this clock
        Game.Saves.Delete(_slot, stamp);
        Host.ClosePanel();
        Host.Go("title");
        Host.Toast("Farm deleted. A backup copy was kept.");
    }
}
