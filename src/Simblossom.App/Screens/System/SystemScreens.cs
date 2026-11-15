using Simblossom.App.Controls;
using Simblossom.App.Services;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Infrastructure.Crash;

namespace Simblossom.App.Screens.System;

/// <summary>The pause menu: every secondary screen is one tap from here (Appendix D "Menu").</summary>
public sealed class MenuPanel : GameScreen
{
    private readonly Label _subtitle;
    private readonly UiButton _credits;

    public MenuPanel(ScreenHost host) : base("menu", host, isPanel: true)
    {
        _subtitle = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Menu", 20), _subtitle } }, 0);
        var guide = Ui.Button("menu.guide", "How to play", () => { Host.ClosePanel(); Host.Go("guide:menu"); }, ButtonKind.Option, fontSize: 12.5, icon: null);
        guide.MinimumHeightRequest = 38;
        guide.Margin = new Thickness(0, 0, 8, 0);
        guide.VerticalOptions = LayoutOptions.Center;
        header.Add(guide, 1);
        header.Add(CloseButton("menu.close"), 2);

        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        (string Id, string Title, string Detail, string Icon, string Target)[] rows =
        [
            ("journal", "Journal", "Tasks, order slips, neighbours", "ui/icons/journal", "journal"),
            ("calendar", "Calendar", "Weather and market days", "ui/icons/calendar", "calendar"),
            ("buildings", "Buildings", "Up to 10 levels each", "ui/icons/storage", "upgrades"),
            ("wardrobe", "Wardrobe", "Clothes, hair, hat, item", "ui/icons/friendship", "wardrobe"),
            ("storage", "Storage", "The tool shed", "ui/icons/storage", "storage"),
            ("settings", "Settings", "Sound, text, controls", "ui/icons/settings", "settings"),
        ];
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (i / 2 >= grid.RowDefinitions.Count) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var title = Ui.Text(row.Title, 13.5, Fonts.NunitoExtraBold);
            var detail = Ui.Text(row.Detail, 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            detail.LineBreakMode = LineBreakMode.TailTruncation;
            var content = Row(10, new AssetIcon(row.Icon, 26), new VerticalStackLayout { Spacing = 0, Children = { title, detail } });
            string target = row.Target;
            var button = Ui.Panel($"menu.{row.Id}", content, radius: 16, padding: new Thickness(12, 7));
            button.Shadow = null!;
            button.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    Host.ClosePanel();
                    Host.Go(target);
                }),
            });
            grid.Add(button, i % 2, i / 2);
        }

        var footer = new Grid { ColumnSpacing = 8 };
        footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        footer.Add(Ui.Button("menu.resume", "Resume", () => Host.ClosePanel(), ButtonKind.Main), 0);
        footer.Add(Ui.Button("menu.savequit", "Save & quit", SaveAndQuit), 1);

        _credits = Ui.Button("menu.credits", "Credits", () => { Host.ClosePanel(); Host.Go("credits"); }, ButtonKind.Option, fontSize: 13);
        _credits.MinimumHeightRequest = 36;
        _credits.IsVisible = false; // after an ending
        var note = Ui.Text("Your farm also saves every time you sleep.", 11, Fonts.NunitoSemiBold, Palette.MutedText);
        note.HorizontalTextAlignment = TextAlignment.Center;
        Place(Ui.Panel("menu.panel", new VerticalStackLayout { Spacing = 8, Children = { header, grid, _credits, footer, note } }, padding: new Thickness(20, 14)), 218, 24, 480, 364);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        if (session is null) return;
        var date = session.State.Date;
        _subtitle.Text = $"{session.State.Player.FarmName} · {date.Season}, Day {date.Day}";
        _credits.IsVisible = session.Ending != 0;
    }

    private void SaveAndQuit()
    {
        Host.CloseAllPanels();
        Game.Close();
        Host.Go("title");
    }
}

/// <summary>The Android back button on the farm asks before leaving (SPEC §3.5).</summary>
public sealed class QuitPanel : GameScreen
{
    public QuitPanel(ScreenHost host) : base("quit", host, isPanel: true)
    {
        var content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Heading("Save & quit to the title?", 18),
                Ui.Text("Your farm is saved first. Nothing is lost.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText),
                new HorizontalStackLayout
                {
                    Spacing = 10,
                    HorizontalOptions = LayoutOptions.End,
                    Children =
                    {
                        Ui.Button("quit.stay", "Keep playing", () => Host.ClosePanel(), ButtonKind.Main),
                        Ui.Button("quit.quit", "Save & quit", () =>
                        {
                            Host.CloseAllPanels();
                            Game.Close();
                            Host.Go("title");
                        }),
                    },
                },
            },
        };
        Place(Ui.Panel("quit.panel", content), 262, 130, 390, 150);
    }
}

/// <summary>
/// All settings in three groups; every switch takes effect straight away (Appendix D "Settings", D2).
/// The same rows, cut down, make the title screen's quick settings panel.
/// </summary>
public sealed class SettingsScreen : GameScreen
{
    private readonly bool _quick;
    private readonly VerticalStackLayout _rows = new() { Spacing = 6 };

    public SettingsScreen(ScreenHost host, bool quick) : base(quick ? "quicksettings" : "settings", host, isPanel: quick)
    {
        _quick = quick;
        var scroll = new ScrollView { Content = _rows, VerticalScrollBarVisibility = ScrollBarVisibility.Never };

        if (quick)
        {
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            header.Add(Ui.Heading("Settings", 20), 0);
            header.Add(CloseButton("quicksettings.close"), 1);
            scroll.HeightRequest = 200;
            _scroll = scroll;
            _quickBox = Place(Ui.Panel("quicksettings.panel", new VerticalStackLayout
            {
                Spacing = 8,
                Children = { header, scroll, Ui.Button("quicksettings.done", "Done", () => Host.ClosePanel(), ButtonKind.Main) },
            }, padding: new Thickness(20, 14)), 238, 40, 440, 332);
        }
        else
        {
            Place(CloseButton("settings.back", back: true), 24, 14);
            Place(Ui.Heading("Settings", 22), 76, 12);
            Place(Ui.Text("Changes apply straight away", 12, Fonts.NunitoSemiBold, Palette.MutedText), 78, 42);
            Place(Ui.Panel("settings.panel", scroll, padding: new Thickness(18, 10)), 108, 70, 700, 326);
        }
    }

    private Border? _quickBox;
    private ScrollView? _scroll;

    /// <summary>Only the title's short list turns upright; the full Settings is part of the game, and the game is landscape.</summary>
    protected override bool SupportsPortrait => _quick;

    protected override void ApplyLayout(bool portrait)
    {
        if (_quickBox is null || _scroll is null) return;
        _scroll.HeightRequest = portrait ? 232 : 200;
        if (portrait) Move(_quickBox, 16, 240, 380, 364);
        else Move(_quickBox, 238, 40, 440, 332);
    }

    public override void OnShown(string? argument) => Refresh();

    /// <summary>Settings is opened from the Menu, so Back (‹ or the phone's button) puts the Menu back (Appendix D4).</summary>
    public override bool OnBack()
    {
        if (_quick) return false;
        Host.ShowFarm();
        Host.Go("menu");
        return true;
    }

    private string Id(string name) => $"{(_quick ? "quicksettings" : "settings")}.{name}";

    private void Refresh()
    {
        var s = Host.Settings;
        _rows.Children.Clear();

        if (!_quick) _rows.Children.Add(Group("SOUND & DISPLAY"));
        _rows.Children.Add(Switch("music", "Music", "Quiet acoustic tunes", s.Music, v => s.Music = v));
        if (!_quick) _rows.Children.Add(Volume("musicvolume", "Music volume", s.MusicVolume, v => s.MusicVolume = v));
        _rows.Children.Add(Switch("sound", "Sound effects", "Birds, tools, footsteps", s.SoundEffects, v => s.SoundEffects = v));
        if (!_quick) _rows.Children.Add(Volume("soundvolume", "Sound effects volume", s.SoundVolume, v => s.SoundVolume = v));
        if (!_quick) // the title screen's short list stays as it was; voices only matter in dialogue
        {
            _rows.Children.Add(Switch("voices", "Character voices", "Neighbours murmur as they talk", s.Voices, v => s.Voices = v));
            _rows.Children.Add(Volume("voicevolume", "Voices volume", s.VoiceVolume, v => s.VoiceVolume = v));
        }
        _rows.Children.Add(Switch("largetext", "Large text", "Bigger dialogue and labels", s.LargeText, v => s.LargeText = v));
        _rows.Children.Add(Switch("reducedeffects", "Reduced effects", "Less motion and sparkle", s.ReducedEffects, v => s.ReducedEffects = v));
        if (_quick) return;
        _rows.Children.Add(Switch("iconlabels", "Icons instead of words", "Farm tags show only icons", s.IconLabels, v => s.IconLabels = v));

        _rows.Children.Add(Group("CONTROLS"));
        _rows.Children.Add(Switch("haptics", "Haptics", "Small buzz on harvest", s.Haptics, v => s.Haptics = v));
        _rows.Children.Add(Switch("lefthanded", "Left-handed", "Swap the tool dock and action button", s.LeftHanded, v => s.LeftHanded = v));
        _rows.Children.Add(Switch("strongoutlines", "Strong outlines", "Easier to spot tappable things", s.StrongOutlines, v => s.StrongOutlines = v));

        _rows.Children.Add(Group("GAME & SAVE"));
        var session = Game.Session;
        if (session is not null)
        {
            bool relaxed = session.Snapshot.Hud.Pace == PaceSetting.Relaxed;
            _rows.Children.Add(ActionRow("pace", "Pace", relaxed ? "Relaxed · crops never wilt" : "Classic · dry crops lose freshness", "Switch", () =>
            {
                session.Execute(new SetPace(relaxed ? PaceSetting.Classic : PaceSetting.Relaxed));
                Refresh();
                Host.Report();
            }));
        }
        _rows.Children.Add(ActionRow("backup", "Back up my farm", "Saves a copy to your phone's files", "Back up", () => Host.Go("backup")));
        _rows.Children.Add(ActionRow("restore", "Restore a backup", "Pick a backup file to load", "Choose", () => Host.Go("restore")));
        _rows.Children.Add(ActionRow("crashreports", "Crash reports", Diagnostics.Store.Count == 0 ? "None, which is good news" : CrashListPresenter.Count(Diagnostics.Store.Count) + " on this phone", "View", () => Host.Go("crashreports")));
        _rows.Children.Add(ActionRow("credits", "Credits", "Who made the game", "View", () => Host.Go("credits")));

        _rows.Children.Add(Group("HELP"));
        _rows.Children.Add(Switch("tips", "Tips", "A short card the first time you open something", s.Tips, v => s.Tips = v));
        _rows.Children.Add(ActionRow("guide", "How to play", "Every tip in one place", "Read", () => Host.Go("guide")));

        var version = Ui.Text($"Simblossom {AppInfo.Current.VersionString}", 11, Fonts.NunitoSemiBold, Palette.MutedText);
        version.AutomationId = "settings.version";
        version.HorizontalTextAlignment = TextAlignment.Center;
        _rows.Children.Add(version);
    }

    private static Label Group(string title)
    {
        var label = Ui.Text(title, 11, Fonts.NunitoExtraBold, Palette.MutedText);
        label.Margin = new Thickness(0, 6, 0, 0);
        return label;
    }

    private Grid RowGrid(string title, string detail, View control)
    {
        var grid = new Grid { ColumnSpacing = 10, MinimumHeightRequest = 44 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var name = Ui.Text(title, 13.5, Fonts.NunitoExtraBold);
        var sub = Ui.Text(detail, 11, Fonts.NunitoSemiBold, Palette.MutedText);
        grid.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, sub } }, 0);
        control.VerticalOptions = LayoutOptions.Center;
        grid.Add(control, 1);
        return grid;
    }

    /// <summary>A switch that says On or Off in words, as well as changing colour.</summary>
    private Grid Switch(string id, string title, string detail, bool value, Action<bool> set)
    {
        var button = Ui.Button(Id(id), value ? "On" : "Off", () =>
        {
            set(!value);
            Refresh();
            Host.Report();
        }, value ? ButtonKind.Main : ButtonKind.Option, fontSize: 13);
        button.WidthRequest = 76;
        button.MinimumHeightRequest = 38;
        SemanticProperties.SetDescription(button, $"{title}: {(value ? "on" : "off")}");
        return RowGrid(title, detail, button);
    }

    private Grid ActionRow(string id, string title, string detail, string action, Action onTap)
    {
        var button = Ui.Button(Id(id), action, onTap, fontSize: 13);
        button.WidthRequest = 110;
        button.MinimumHeightRequest = 38;
        return RowGrid(title, detail, button);
    }

    private Grid Volume(string id, string title, int value, Action<int> set)
    {
        var label = Ui.Text($"{value}", 12, Fonts.NunitoBold, Palette.MutedText);
        label.WidthRequest = 30;
        label.VerticalOptions = LayoutOptions.Center;
        var slider = new Slider(0, 100, value)
        {
            AutomationId = Id(id),
            WidthRequest = 200,
            MinimumTrackColor = Palette.SageDeep,
            MaximumTrackColor = Palette.PageShade,
            ThumbColor = Palette.SageDeep,
        };
        slider.ValueChanged += (_, e) =>
        {
            int v = (int)Math.Round(e.NewValue);
            label.Text = $"{v}";
            set(v);
        };
        return RowGrid(title, "", Row(6, slider, label));
    }
}

/// <summary>Applies the settings to the shared styles and the farm when they change.</summary>
public static class SettingsApplier
{
    public static void Apply(AppSettings settings, ScreenHost host)
    {
        bool rebuild = Ui.TextScale != (settings.LargeText ? 1.25 : 1.0) || Ui.StrongOutlines != settings.StrongOutlines;
        Ui.TextScale = settings.LargeText ? 1.25 : 1.0;
        Ui.StrongOutlines = settings.StrongOutlines;
        host.FarmScreen.ApplySettings(settings.ReducedEffects, settings.StrongOutlines, settings.LeftHanded, rebuild, settings.IconLabels);
        if (rebuild) host.RebuildScreens();
    }
}
