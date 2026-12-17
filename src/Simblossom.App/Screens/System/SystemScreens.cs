using Simblossom.App.Controls;
using Simblossom.App.Services;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Engine;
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
        var guide = Ui.Button("menu.guide", "Field guide", () => { Host.ClosePanel(); Host.Go("guide:menu"); }, ButtonKind.Option, fontSize: 12.5, icon: null);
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
/// P15.1/P15.2: the one Settings menu, in tabs (<see cref="SettingsPresenter"/>). The Menu opens it as a full screen ("settings"); the
/// title screen opens the very same rows in a panel ("quicksettings", which can stand upright). Every switch takes effect straight away
/// (Appendix D "Settings", D2). Rows that need an open farm say so when none is.
/// </summary>
public sealed class SettingsScreen : GameScreen
{
    private readonly bool _quick;
    private readonly VerticalStackLayout _rows = new() { Spacing = 6 };
    // The tabs wrap onto a second line when they do not fit (a phone held upright, large text).
    private readonly FlexLayout _tabs = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Center };
    private string _tab = SettingsPresenter.DefaultTab;

    public SettingsScreen(ScreenHost host, bool quick) : base(quick ? "quicksettings" : "settings", host, isPanel: quick)
    {
        _quick = quick;
        var scroll = new ScrollView { Content = _rows, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        _scroll = scroll;
        var body = new VerticalStackLayout { Spacing = 6, Children = { _tabs, scroll } };

        if (quick)
        {
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            header.Add(Ui.Heading("Settings", 20), 0);
            header.Add(CloseButton("quicksettings.close"), 1);
            scroll.HeightRequest = 220;
            _quickBox = Place(Ui.Panel("quicksettings.panel", new VerticalStackLayout
            {
                Spacing = 8,
                Children = { header, body, Ui.Button("quicksettings.done", "Done", () => Host.ClosePanel(), ButtonKind.Main) },
            }, padding: new Thickness(16, 12)), 150, 6, 615, 400);
        }
        else
        {
            scroll.HeightRequest = 262;
            Place(CloseButton("settings.back", back: true), 24, 14);
            Place(Ui.Heading("Settings", 22), 76, 12);
            Place(Ui.Text("Changes apply straight away", 12, Fonts.NunitoSemiBold, Palette.MutedText), 78, 42);
            Place(Ui.Panel("settings.panel", body, padding: new Thickness(14, 8)), 88, 70, 740, 336);
        }
    }

    private Border? _quickBox;
    private ScrollView? _scroll;

    /// <summary>Only the title's panel turns upright; the full Settings is part of the game, and the game is landscape.</summary>
    protected override bool SupportsPortrait => _quick;

    protected override void ApplyLayout(bool portrait)
    {
        if (_quickBox is null || _scroll is null) return;
        // Upright, the tabs take two lines, so the list under them is shorter.
        _scroll.HeightRequest = portrait ? 350 : 220;
        if (portrait) Move(_quickBox, 12, 150, 388, 600);
        else Move(_quickBox, 150, 6, 615, 400);
    }

    /// <summary>Opens on the first tab; "settings:game" (and so on) opens on that tab.</summary>
    public override void OnShown(string? argument)
    {
        _tab = SettingsPresenter.Normalise(argument);
        _resetArmed = false;
        Refresh();
    }

    /// <summary>Settings is opened from the Menu, so Back (‹ or the phone's button) puts the Menu back (Appendix D4).</summary>
    public override bool OnBack()
    {
        if (_quick) return false;
        Host.ShowFarm();
        Host.Go("menu");
        return true;
    }

    // Both entry points use settings.* ids, so every old id and every check script works from either.
    private static string Id(string name) => $"settings.{name}";

    private void Refresh()
    {
        var s = Host.Settings;
        var session = Game.Session;
        bool farmOpen = session is not null;
        _tab = SettingsPresenter.Normalise(_tab);

        _tabs.ClearAndRelease();
        foreach (var tab in SettingsPresenter.Tabs)
        {
            var captured = tab;
            bool active = tab.Id == _tab;
            var button = Ui.Button(Id($"tab.{tab.Id}"), tab.Title, () =>
            {
                _tab = captured.Id;
                Refresh();
                if (_scroll is not null) _ = _scroll.ScrollToAsync(0, 0, false);
            }, active ? ButtonKind.Main : ButtonKind.Option, fontSize: 12);
            button.MinimumHeightRequest = 40;
            button.Padding = new Thickness(6, 0);
            button.Margin = new Thickness(2, 1);
            SemanticProperties.SetDescription(button, SettingsPresenter.TabDescription(tab, active));
            _tabs.Children.Add(button);
        }

        _rows.ClearAndRelease();
        _resetDetail = null;
        if (_tab == SettingsPresenter.TuningTab)
            foreach (var dial in Game.Tuner.Dials) _rows.Children.Add(DialRow(dial));
        foreach (var row in SettingsPresenter.Rows(_tab))
        {
            View view = row.Id switch
            {
                "music" => Switch(row, s.Music, v => s.Music = v),
                "musicvolume" => Volume(row, s.MusicVolume, v => s.MusicVolume = v),
                "sound" => Switch(row, s.SoundEffects, v => s.SoundEffects = v),
                "soundvolume" => Volume(row, s.SoundVolume, v => s.SoundVolume = v),
                "voices" => Switch(row, s.Voices, v => s.Voices = v),
                "voicevolume" => Volume(row, s.VoiceVolume, v => s.VoiceVolume = v),
                "largetext" => Switch(row, s.LargeText, v => s.LargeText = v),
                "reducedeffects" => Switch(row, s.ReducedEffects, v => s.ReducedEffects = v),
                "iconlabels" => Switch(row, s.ShowLabelWords, v => s.ShowLabelWords = v),
                "cropbars" => Switch(row, s.CropBars, v => s.CropBars = v),
                "strongoutlines" => Switch(row, s.StrongOutlines, v => s.StrongOutlines = v),
                "haptics" => Switch(row, s.Haptics, v => s.Haptics = v),
                "lefthanded" => Switch(row, s.LeftHanded, v => s.LeftHanded = v),
                "tips" => Switch(row, s.Tips, v => s.Tips = v),
                "pace" => PaceRow(row, session),
                "backup" => ActionRow(row, "Back up", () => Host.Go("backup")),
                "restore" => ActionRow(row, "Choose", () => Host.Go("restore")),
                "crashreports" => ActionRow(row, "View", () => Host.Go("crashreports"),
                    Diagnostics.Store.Count == 0 ? "None, which is good news" : CrashListPresenter.Count(Diagnostics.Store.Count) + " on this phone"),
                "credits" => ActionRow(row, "View", () => Host.Go("credits")),
                "everynumber" => ActionRow(row, "Open", () => Host.Go("everynumber")),
                "resettuning" => ResetRow(row),
                _ => ActionRow(row, "Read", () => Host.Go("guide")),
            };
            _rows.Children.Add(view);
        }

        if (_tab == SettingsPresenter.GameTab)
        {
            var version = Ui.Text($"SimBlossom {AppInfo.Current.VersionString}", 11, Fonts.NunitoSemiBold, Palette.MutedText);
            version.AutomationId = "settings.version";
            version.HorizontalTextAlignment = TextAlignment.Center;
            _rows.Children.Add(version);
#if DEBUG
            var debug = Ui.Button("settings.debug", "Debug menu", () => Host.Go("debug"), ButtonKind.Option, fontSize: 12.5);
            debug.HorizontalOptions = LayoutOptions.Center;
            _rows.Children.Add(debug);
#endif
        }
    }

    private bool _resetArmed;
    private (Label Line, SettingsRowDef Row)? _resetDetail;

    private Grid ResetRow(SettingsRowDef row)
    {
        var grid = ActionRow(row, _resetArmed ? "Tap again" : "Reset", ResetTuning);
        var line = (Label)((VerticalStackLayout)grid.Children[0]).Children[1];
        line.AutomationId = Id("resettuning.detail");
        _resetDetail = (line, row);
        ShowResetDetail();
        return grid;
    }

    /// <summary>The line under "Back to standard" says whether there is anything to put back.</summary>
    private void ShowResetDetail()
    {
        if (_resetDetail is not { } reset) return;
        reset.Line.Text = Game.Tuner.Profile.IsStandard ? "Everything is standard now" : reset.Row.Detail;
    }

    /// <summary>Everything back to standard, on the second tap.</summary>
    private void ResetTuning()
    {
        if (Game.Tuner.Profile.IsStandard) return;
        _resetArmed = !_resetArmed;
        if (!_resetArmed)
        {
            Game.Tuner.ResetAll();
            Game.ApplyTuning();
        }
        Refresh();
        Host.Report();
    }

    /// <summary>One dial (B30): its percentage in words, with − and + that move through the nine settings.</summary>
    private Grid DialRow(TuningDial dial)
    {
        var value = Ui.Text(TuningPresenter.DialText(Game.Tuner.Dial(dial.Id)), 12.5, Fonts.NunitoExtraBold);
        value.AutomationId = Id($"dial.{dial.Id}");
        value.WidthRequest = 108;
        value.HorizontalTextAlignment = TextAlignment.Center;
        value.VerticalOptions = LayoutOptions.Center;
        bool dirty = false;
        void Step(int direction)
        {
            int before = Game.Tuner.Dial(dial.Id);
            var result = Game.Tuner.StepDial(dial.Id, direction);
            if (result is { Ok: false, Reason: { } reason }) Host.Toast(reason);
            dirty |= Game.Tuner.Dial(dial.Id) != before;
            value.Text = TuningPresenter.DialText(Game.Tuner.Dial(dial.Id));
        }
        void Done()
        {
            if (!dirty) return;
            dirty = false;
            Game.ApplyTuning();
            ShowResetDetail();
            Host.Report();
        }
        var down = new HoldButton(Id($"dial.{dial.Id}.down"), "−", $"Lower {dial.Name}", () => Step(-1), Done);
        var up = new HoldButton(Id($"dial.{dial.Id}.up"), "+", $"Raise {dial.Name}", () => Step(1), Done);

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 6,
            MinimumHeightRequest = 44,
        };
        var name = Ui.Text(dial.Name, 13.5, Fonts.NunitoExtraBold);
        name.VerticalOptions = LayoutOptions.Center;
        grid.Add(name, 0);
        grid.Add(down, 1);
        grid.Add(value, 2);
        grid.Add(up, 3);
        return grid;
    }

    private Grid PaceRow(SettingsRowDef row, GameSession? session)
    {
        bool relaxed = session?.Snapshot.Hud.Pace == PaceSetting.Relaxed;
        var grid = ActionRow(row, "Switch", () =>
        {
            if (session is null) return;
            session.Execute(new SetPace(relaxed ? PaceSetting.Classic : PaceSetting.Relaxed));
            Refresh();
            Host.Report();
        }, SettingsPresenter.PaceDetail(relaxed));
        return grid;
    }

    private Grid RowGrid(SettingsRowDef row, string detail, View control, bool enabled = true)
    {
        var grid = new Grid { ColumnSpacing = 10, MinimumHeightRequest = 44 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var name = Ui.Text(row.Title, 13.5, Fonts.NunitoExtraBold);
        var sub = Ui.Text(SettingsPresenter.Detail(row, Game.Session is not null, detail), 11, Fonts.NunitoSemiBold, Palette.MutedText);
        grid.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, sub } }, 0);
        control.VerticalOptions = LayoutOptions.Center;
        control.IsEnabled = enabled;
        if (!enabled) control.Opacity = 0.5;
        grid.Add(control, 1);
        return grid;
    }

    /// <summary>A switch that says On or Off in words, as well as changing colour.</summary>
    private Grid Switch(SettingsRowDef row, bool value, Action<bool> set)
    {
        var button = Ui.Button(Id(row.Id), value ? "On" : "Off", () =>
        {
            set(!value);
            Refresh();
            Host.Report();
        }, value ? ButtonKind.Main : ButtonKind.Option, fontSize: 13);
        button.WidthRequest = 76;
        button.MinimumHeightRequest = 38;
        SemanticProperties.SetDescription(button, $"{row.Title}: {(value ? "on" : "off")}");
        return RowGrid(row, row.Detail, button);
    }

    private Grid ActionRow(SettingsRowDef row, string action, Action onTap, string? detail = null)
    {
        var button = Ui.Button(Id(row.Id), action, onTap, fontSize: 13);
        button.WidthRequest = 110;
        button.MinimumHeightRequest = 38;
        bool enabled = !row.NeedsFarm || Game.Session is not null;
        return RowGrid(row, detail ?? row.Detail, button, enabled);
    }

    private Grid Volume(SettingsRowDef row, int value, Action<int> set)
    {
        var label = Ui.Text($"{value}", 12, Fonts.NunitoBold, Palette.MutedText);
        label.WidthRequest = 30;
        label.VerticalOptions = LayoutOptions.Center;
        var slider = new Slider(0, 100, value)
        {
            AutomationId = Id(row.Id),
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
        return RowGrid(row, "", Row(6, slider, label));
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
        host.FarmScreen.ApplySettings(host.Calm, settings.StrongOutlines, settings.LeftHanded, rebuild);
        host.FarmScreen.EffectsOff = Debugging.DebugSwitches.NoAnimations;
        host.FarmScreen.Canvas.Scene.ShowCropBars = settings.CropBars;
        if (rebuild) host.RebuildScreens();
    }
}
