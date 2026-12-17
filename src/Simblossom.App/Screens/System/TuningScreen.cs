using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.System;

/// <summary>
/// A − or + that repeats while it is held. A tap steps once. The repeat starts only after a moment, so a finger that lands on it while
/// scrolling changes nothing.
/// </summary>
public sealed class HoldButton : Button
{
    private IDispatcherTimer? _timer;
    private bool _repeated;

    public HoldButton(string id, string glyph, string description, Action step, Action done)
    {
        AutomationId = id;
        Text = glyph;
        FontFamily = Fonts.NunitoExtraBold;
        FontSize = 20;
        TextColor = Palette.Text;
        BackgroundColor = Palette.Page;
        BorderColor = Palette.OptionBorder;
        BorderWidth = 2;
        CornerRadius = 20;
        WidthRequest = 40;
        HeightRequest = 40;
        MinimumHeightRequest = 40;
        MinimumWidthRequest = 40;
        Padding = 0;
        SemanticProperties.SetDescription(this, description);

        Pressed += (_, _) =>
        {
            _repeated = false;
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(450);
            _timer.Tick += (_, _) =>
            {
                _repeated = true;
                _timer!.Interval = TimeSpan.FromMilliseconds(120);
                step();
            };
            _timer.Start();
        };
        Released += (_, _) =>
        {
            _timer?.Stop();
            _timer = null;
            if (_repeated) done();
        };
        Clicked += (_, _) =>
        {
            if (_repeated) return;
            step();
            done();
        };
        Unloaded += (_, _) => _timer?.Stop();
    }
}

/// <summary>
/// "Every number" (Appendix B30, D): the groups and a search box on the left, the rows on the right. Each row has its name, its value
/// with − and +, its limits, "changed" in words and Reset. A change takes effect straight away.
/// </summary>
public sealed class TuningScreen : GameScreen
{
    private const int PageSize = 20;

    private readonly VerticalStackLayout _groups = new() { Spacing = 4 };
    private readonly VerticalStackLayout _rows = new() { Spacing = 8 };
    private readonly ScrollView _rowScroll;
    private readonly Label _title = Ui.Heading("", 17);
    private readonly UiButton _resetGroup;
    private readonly Entry _search;
    private readonly View _back, _heading, _listPanel, _readerPanel;
    private readonly List<Action> _refreshers = [];
    private string _group = "";
    private int _shown = PageSize;
    private bool _dirty;

    public TuningScreen(ScreenHost host) : base("everynumber", host, isPanel: false)
    {
        _back = Place(Ui.RoundButton("tuning.back", null, () => OnBack(), size: 38, glyph: "‹"), 24, 12);
        _heading = Place(Ui.Heading("Every number", 22), 76, 14);

        _search = new Entry
        {
            AutomationId = "tuning.search",
            Placeholder = "Search every number",
            FontFamily = Fonts.NunitoBold,
            FontSize = 14 * Ui.TextScale,
            TextColor = Palette.Text,
            PlaceholderColor = Palette.MutedText,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
            ReturnType = ReturnType.Search,
            MaxLength = 40,
        };
        _search.TextChanged += (_, _) =>
        {
            _shown = PageSize;
            RefreshRows();
        };
        var groupScroll = new ScrollView { Content = _groups, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        var left = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }, RowSpacing = 6 };
        left.Add(_search, 0, 0);
        left.Add(groupScroll, 0, 1);
        _listPanel = Place(Ui.Panel("tuning.list", left, padding: new Thickness(10, 8)), 24, 62, 280, 338);

        _title.AutomationId = "tuning.group.title";
        _title.VerticalOptions = LayoutOptions.Center;
        _resetGroup = Ui.Button("tuning.resetgroup", "Reset group", ResetGroup, fontSize: 12);
        var bar = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 8 };
        bar.Add(_title, 0);
        bar.Add(_resetGroup, 1);
        _rowScroll = new ScrollView { Content = _rows };
        var right = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }, RowSpacing = 8 };
        right.Add(bar, 0, 0);
        right.Add(_rowScroll, 0, 1);
        _readerPanel = Place(Ui.Panel("tuning.rows", right, padding: new Thickness(14, 8)), 318, 62, 573, 338);
    }

    protected override bool SupportsPortrait => true;

    /// <summary>Held upright, the groups sit above the rows.</summary>
    protected override void ApplyLayout(bool portrait)
    {
        if (portrait)
        {
            Move(_back, 16, 12);
            Move(_heading, 68, 14);
            Move(_listPanel, 16, 62, 380, 260);
            Move(_readerPanel, 16, 334, 380, 566);
        }
        else
        {
            Move(_back, 24, 12);
            Move(_heading, 76, 14);
            Move(_listPanel, 24, 62, 280, 338);
            Move(_readerPanel, 318, 62, 573, 338);
        }
    }

    public override void OnShown(string? argument)
    {
        _group = Game.Tuner.Groups.Contains(argument ?? "") ? argument! : Game.Tuner.Groups[0];
        _search.Text = "";
        _shown = PageSize;
        RefreshGroups();
        RefreshRows();
    }

    /// <summary>Back goes to the Tuning tab it was opened from, in the game or on the title screen.</summary>
    public override bool OnBack()
    {
        _search.Unfocus();
        if (Game.Session is not null) Host.Go("settings:tuning");
        else
        {
            Host.Go("title");
            Host.Go("quicksettings:tuning");
        }
        return true;
    }

    private void RefreshGroups()
    {
        var tuner = Game.Tuner;
        _groups.ClearAndRelease();
        foreach (string group in tuner.Groups)
        {
            string captured = group;
            int changed = tuner.Numbers.Count(n => n.Group == group && tuner.IsChanged(n.Key));
            var button = Ui.Button($"tuning.group.{TuningPresenter.RowId(group)}", TuningPresenter.GroupLabel(group, changed), () =>
            {
                _group = captured;
                _shown = PageSize;
                _search.Text = "";
                RefreshGroups();
                RefreshRows();
                _ = _rowScroll.ScrollToAsync(0, 0, false);
            }, group == _group ? ButtonKind.Main : ButtonKind.Option, fontSize: 12.5);
            button.MinimumHeightRequest = 40;
            SemanticProperties.SetDescription(button, group == _group ? $"{group}, selected" : group);
            _groups.Children.Add(button);
        }
    }

    private void RefreshRows()
    {
        var tuner = Game.Tuner;
        var found = TuningPresenter.Filter(tuner.Numbers, _group, _search.Text);
        bool searching = !string.IsNullOrWhiteSpace(_search.Text);
        _title.Text = searching ? $"{found.Count} found" : _group;
        _resetGroup.IsVisible = !searching;

        _rows.ClearAndRelease();
        _refreshers.Clear();
        foreach (var number in found.Take(_shown)) _rows.Children.Add(Row(number));
        if (found.Count > _shown)
            _rows.Children.Add(Ui.Button("tuning.more", $"Show more ({found.Count - _shown} left)", () =>
            {
                _shown += PageSize;
                RefreshRows();
            }, fontSize: 13));
        Host.Report();
    }

    private Grid Row(TunableNumber number)
    {
        var tuner = Game.Tuner;
        string id = TuningPresenter.RowId(number.Key);
        string? dialName = tuner.Dials.FirstOrDefault(d => d.Id == number.Dial)?.Name;

        var name = Ui.Text(number.Name, 13, Fonts.NunitoExtraBold);
        var detail = Ui.Text("", 11, Fonts.NunitoSemiBold, Palette.MutedText);
        var value = Ui.Text("", 15, Fonts.NunitoExtraBold);
        value.AutomationId = $"tuning.value.{id}";
        value.WidthRequest = 62;
        value.HorizontalTextAlignment = TextAlignment.Center;
        value.VerticalOptions = LayoutOptions.Center;
        var reset = Ui.Button($"tuning.reset.{id}", "Reset", () =>
        {
            Tell(Game.Tuner.Reset(number.Key));
            _dirty = true;
            Apply();
        }, fontSize: 11.5);
        reset.WidthRequest = 78;
        reset.Padding = new Thickness(4, 0);

        void Show()
        {
            double now = tuner.Value(number.Key);
            bool edited = tuner.IsChanged(number.Key);
            value.Text = TuningPresenter.Format(now);
            detail.Text = TuningPresenter.Detail(number, now, edited, dialName is null ? 100 : tuner.Dial(number.Dial!), dialName);
            reset.Opacity = edited ? 1 : 0;
            reset.IsEnabled = edited;
        }

        void Step(int direction)
        {
            var result = tuner.Step(number.Key, direction);
            Tell(result);
            if (result.Ok) _dirty = true;
            Show();
        }

        var down = new HoldButton($"tuning.down.{id}", "−", $"Lower {number.Name}", () => Step(-1), Apply);
        var up = new HoldButton($"tuning.up.{id}", "+", $"Raise {number.Name}", () => Step(1), Apply);

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 6,
            MinimumHeightRequest = 44,
        };
        grid.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { name, detail } }, 0);
        grid.Add(down, 1);
        grid.Add(value, 2);
        grid.Add(up, 3);
        grid.Add(reset, 4);
        _refreshers.Add(Show);
        Show();
        return grid;
    }

    private void Tell(CommandResult result)
    {
        if (result is { Ok: false, Reason: { } reason }) Host.Toast(reason);
    }

    private void ResetGroup()
    {
        Tell(Game.Tuner.ResetGroup(_group));
        _dirty = true;
        Apply();
    }

    /// <summary>The finger is up: the farm takes the numbers, and every row shown says what is now in play.</summary>
    private void Apply()
    {
        if (!_dirty) return;
        _dirty = false;
        Game.ApplyTuning();
        foreach (var show in _refreshers) show();
        RefreshGroups();
        Host.Report();
    }
}
