using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.Calendar;

namespace Simblossom.App.Screens.Day;

/// <summary>"Call it a day?" (Appendix D "End of day"). Sleeping saves the game.</summary>
public sealed class EndOfDayPanel : GameScreen
{
    private readonly UiButton _sleep;
    private readonly Label _weather, _earned;
    private readonly AssetIcon _weatherIcon;

    public EndOfDayPanel(ScreenHost host) : base("endofday", host, isPanel: true)
    {
        _weatherIcon = new AssetIcon("ui/icons/rain", 18);
        _weather = Ui.Text("", 12, Fonts.NunitoBold);
        _earned = Ui.Text("", 12, Fonts.NunitoBold);
        _sleep = Ui.Button("endofday.sleep", "Sleep", Sleep, ButtonKind.Main, icon: "ui/icons/sleep");

        var content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Heading("Call it a day?", 22),
                Ui.Text("Your farm saves when you sleep. Crops grow overnight and nothing is lost while you rest.", 13, Fonts.NunitoSemiBold, Palette.MutedText),
                Row(8, Ui.Pill("endofday.weather", Row(6, _weatherIcon, _weather), height: 30), Ui.Pill("endofday.earned", Row(6, new AssetIcon("ui/icons/coins", 18), _earned), height: 30)),
                _sleep,
                Ui.Button("endofday.keepworking", "Keep working", () => Host.ClosePanel()),
            },
        };
        Place(Ui.Panel("endofday.panel", content, padding: new Thickness(22, 16)), 248, 78, 420, 256);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        if (session is null) return;
        var tomorrow = session.State.Forecast.Days[1];
        _sleep.Text = $"Sleep until {session.State.Date.Next().Weekday}";
        _weatherIcon.Key = Simblossom.Engine.SnapshotBuilder.WeatherIcon(tomorrow);
        _weather.Text = tomorrow.Kind == WeatherKind.Rain ? "Rain waters crops" : $"{tomorrow.ToWords()} tomorrow";
        _earned.Text = $"+{session.EarnedToday} today";
    }

    private void Sleep()
    {
        Host.ClosePanel();
        // The farm screen hears DayEnded and opens the Morning summary.
        long night = Debugging.Perf.Start();
        Game.Session?.Execute(new Sleep());
        Debugging.Perf.Add("game: sleep until morning", night);
    }
}

/// <summary>"Good morning": what happened overnight, with shortcuts to anything new (Appendix D "Morning summary").</summary>
public sealed class MorningSummaryScreen : GameScreen
{
    private readonly Label _date, _footer;
    private readonly VerticalStackLayout _rows = new() { Spacing = 6 };

    public MorningSummaryScreen(ScreenHost host) : base("morning", host, isPanel: false)
    {
        var backdrop = new Image
        {
            Source = ImageSource.FromStream(() => Ui.Catalog?.OpenRaster("scenes/golden_hour") ?? Stream.Null),
            Aspect = Aspect.AspectFill,
            InputTransparent = true,
        };
        Children.Insert(1, backdrop);

        _date = Ui.Text("", 13, Fonts.NunitoBold, Palette.MutedText);
        _footer = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _footer.HorizontalTextAlignment = TextAlignment.Center;

        var content = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Heading("Good morning", 24),
                _date,
                new ScrollView { Content = _rows, HeightRequest = 178, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
                Ui.Button("morning.start", "Start the day", () => Host.ShowFarm(), ButtonKind.Main),
                _footer,
            },
        };
        Place(Ui.Panel("morning.panel", content, padding: new Thickness(24, 16)), 208, 22, 500, 368);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        var summary = session?.LastMorningSummary;
        if (session is null || summary is null) return;

        var date = session.State.Date;
        _date.Text = $"{date.Weekday} · {date.Season}, Day {date.Day} · {summary.WeatherWords.ToLowerInvariant()}";
        _footer.Text = session.EarnedYesterday > 0 ? $"Saved · yesterday you earned {session.EarnedYesterday} coins" : "Saved";

        _rows.Children.Clear();
        for (int i = 0; i < summary.Rows.Count; i++)
        {
            var row = summary.Rows[i];
            var grid = new Grid { ColumnSpacing = 8, MinimumHeightRequest = 40 };
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grid.Add(new AssetIcon(row.Icon, 24) { VerticalOptions = LayoutOptions.Center }, 0);
            var text = Ui.Text(row.Text, 13, Fonts.NunitoBold);
            text.VerticalOptions = LayoutOptions.Center;
            text.AutomationId = $"morning.row{i}";
            grid.Add(text, 1);

            (string? label, string? target) = row.Shortcut switch
            {
                "farm" => ("View the farm", "farm"),
                "field" => ("Field upgrades", "farm"),
                "calendar" => ("Calendar", "calendar"),
                "market" => ("Go to market", "marketstall"),
                "journal" => ("Read it", "journal:slips"),
                "charm" => ("See why", "charm"),
                "" => (null, null),
                var other when other.StartsWith("plot:", StringComparison.Ordinal) => ("View plot", "plotdetails:" + other[5..]),
                var other => ("Go", other),
            };
            if (label is not null && target is not null)
            {
                string destination = target;
                var button = Ui.Button($"morning.row{i}.go", label, () =>
                {
                    if (destination == "charm")
                    {
                        Host.ShowFarm();
                        Host.FarmScreen.ShowCharmSheet();
                        return;
                    }
                    if (destination.StartsWith("plotdetails", StringComparison.Ordinal) || destination == "calendar") Host.ShowFarm();
                    Host.Go(destination);
                }, fontSize: 12);
                button.MinimumHeightRequest = 34;
                button.Padding = new Thickness(12, 2);
                button.VerticalOptions = LayoutOptions.Center;
                grid.Add(button, 2);
            }
            _rows.Children.Add(grid);
        }
    }

    public override bool OnBack()
    {
        Host.ShowFarm();
        return true;
    }
}

/// <summary>This week's weather, market days and events; past days are faded (Appendix D "Calendar").</summary>
public sealed class CalendarPanel : GameScreen
{
    private readonly Label _title, _subtitle, _detailTitle, _detailText;
    private readonly HorizontalStackLayout _days = new() { Spacing = 6 };
    private readonly UiButton _action;
    private CalendarSnapshot? _calendar;
    private int _selected;

    public CalendarPanel(ScreenHost host) : base("calendar", host, isPanel: true)
    {
        _title = Ui.Heading("", 20);
        _subtitle = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        _detailTitle = Ui.Text("", 13.5, Fonts.NunitoExtraBold);
        _detailTitle.AutomationId = "calendar.detail.title";
        _detailText = Ui.Text("", 12.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _action = Ui.Button("calendar.action", "Back to the farm", () => { }, ButtonKind.Main, fontSize: 13);

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { _title, _subtitle } }, 0);
        header.Add(CloseButton("calendar.close"), 1);

        var content = new VerticalStackLayout { Spacing = 10, Children = { header, _days, _detailTitle, _detailText, _action } };
        Place(Ui.Panel("calendar.panel", content, padding: new Thickness(22, 14)), 128, 30, 660, 352);
    }

    public override void OnShown(string? argument)
    {
        if (Game.Session is null) return;
        _calendar = Game.Session.BuildCalendar();
        _selected = _calendar.TodayIndex;
        _title.Text = _calendar.Title;
        _subtitle.Text = _calendar.Subtitle;
        Refresh();
    }

    private void Refresh()
    {
        if (_calendar is null) return;
        _days.Children.Clear();
        for (int i = 0; i < _calendar.Days.Count; i++)
        {
            int index = i;
            var day = _calendar.Days[i];
            var number = Ui.Text(day.Day == 0 ? "–" : day.Day.ToString(), 18, Fonts.FrauncesBold);
            number.HorizontalTextAlignment = TextAlignment.Center;
            var weekday = Ui.Text(day.Weekday, 11.5, Fonts.NunitoExtraBold, Palette.MutedText);
            weekday.HorizontalTextAlignment = TextAlignment.Center;
            var tag = Ui.Text(day.IsPast ? "Past" : day.Tag, 10.5, Fonts.NunitoBold, day.IsToday ? Palette.SageDeep : Palette.MutedText);
            tag.HorizontalTextAlignment = TextAlignment.Center;

            var tile = new Border
            {
                AutomationId = $"calendar.day{i}",
                WidthRequest = 82,
                HeightRequest = 112,
                Padding = new Thickness(4, 6),
                // Today is ringed; the chosen day is butter; past days are faded (and say "Past").
                BackgroundColor = index == _selected ? Palette.Butter : Palette.Page,
                Stroke = new SolidColorBrush(day.IsToday ? Palette.SageDeep : Palette.OptionBorder),
                StrokeThickness = day.IsToday ? 3 : 1.5,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                Opacity = day.IsPast ? 0.5 : 1,
                Content = new VerticalStackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        weekday, number,
                        new AssetIcon(day.WeatherIcon ?? "ui/icons/calendar", 24) { HorizontalOptions = LayoutOptions.Center, Opacity = day.WeatherIcon is null ? 0.35 : 1 },
                        tag,
                    },
                },
            };
            tile.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    _selected = index;
                    Refresh();
                    Host.Report();
                }),
            });
            _days.Children.Add(tile);
        }

        var selected = _calendar.Days[_selected];
        _detailTitle.Text = selected.DetailTitle;
        _detailText.Text = selected.DetailText;
        _action.IsVisible = selected.ActionLabel is not null;
        if (selected.ActionLabel is not null)
        {
            _action.Text = selected.ActionLabel;
            string screen = selected.ActionScreen ?? "farm";
            _action.OnTap = () =>
            {
                Host.ClosePanel();
                if (screen != "farm") Host.Go(screen);
            };
        }
    }
}
