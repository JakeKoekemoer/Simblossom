using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.Engine;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Story;

/// <summary>
/// The Journal (Appendix D): Story chapters and tasks, Order slips on paper, and Neighbours with their hearts. Every
/// task has a button that takes you where it can be done.
/// </summary>
public sealed class JournalScreen : GameScreen
{
    private readonly VerticalStackLayout _left = new() { Spacing = 6 };
    private readonly VerticalStackLayout _page = new() { Spacing = 8 };
    private readonly Dictionary<string, UiButton> _tabs = [];
    // Remembered by the host, not the screen: screens are dropped when left and built again next time (ScreenHost.Memory).
    private string _tab
    {
        get => Remembered("tab") ?? "Story";
        set => Remember("tab", value);
    }
    private int _chapter = -1;
    private int _slip = -1;
    private readonly Grid _book = new() { ColumnSpacing = 4, RowSpacing = 4 };
    private readonly Label _bookCount;
    private readonly View _leftView, _pageView, _bookView;
    private readonly View _recordsView;
    private readonly RecordsChart _coinsChart = new() { AutomationId = "journal.records.coins", HeightRequest = 190 };
    private readonly RecordsChart _harvestChart = new() { AutomationId = "journal.records.harvest", HeightRequest = 190 };
    private readonly Label _recordsEmpty, _coinsWords, _harvestWords;
    private RecordsWindow _window = RecordsWindow.Last14;
    private readonly Dictionary<RecordsWindow, UiButton> _windowButtons = [];

    public JournalScreen(ScreenHost host) : base("journal", host, isPanel: false)
    {
        Place(Ui.Heading("Journal", 22), 28, 16);
        Place(Ui.RoundButton("journal.close", null, () => Host.ShowFarm(), size: 44, glyph: "×"), 851, 12);

        var tabs = new HorizontalStackLayout { Spacing = 6 };
        foreach (string tab in new[] { "Story", "Order slips", "Neighbours", "Requests", "Cookbook", "Pond", "Visitors", "Records" })
        {
            string captured = tab;
            var button = Ui.Button(tab == "Pond" ? "journal.pond.tab" : tab == "Visitors" ? "journal.visitors.tab" : $"journal.tab.{tab.ToLowerInvariant().Replace(' ', '_')}", tab, () => SetTab(captured), fontSize: 12.5);
            button.MinimumHeightRequest = 38;
            button.Padding = new Thickness(11, 2);
            _tabs[tab] = button;
            tabs.Children.Add(button);
        }
        Place(new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = tabs }, 138, 14, 706, 46);

        _leftView = new ScrollView { Content = _left, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        _pageView = Ui.Panel("journal.page", new ScrollView { Content = _page, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(20, 14));
        Place(_leftView, 20, 66, 250, 336);
        Place(_pageView, 284, 62, 612, 340);

        // The Cookbook takes the whole width: 23 dishes, six across.
        for (int i = 0; i < 6; i++) _book.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < 4; i++) _book.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        _bookCount = Ui.Text("", 12, Fonts.NunitoExtraBold, Palette.MutedText);
        _bookCount.AutomationId = "journal.cookbook.count";
        var inside = new Grid { RowSpacing = 4 };
        inside.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        inside.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        inside.Add(_bookCount, 0, 0);
        inside.Add(_book, 0, 1);
        _bookView = Ui.Panel("journal.cookbook", inside, padding: new Thickness(10, 8));
        Place(_bookView, 20, 62, 876, 342);

        // P30.28: Records, two charts side by side and a choice of how far back to look.
        var windows = new HorizontalStackLayout { Spacing = 6 };
        foreach (var (w, label, id) in new[] { (RecordsWindow.Last14, "Last 14 days", "last14"), (RecordsWindow.Season, "This season", "season"), (RecordsWindow.All, "All days", "all") })
        {
            var captured = w;
            var button = Ui.Button($"journal.records.{id}", label, () => { _window = captured; Refresh(); }, fontSize: 12);
            button.MinimumHeightRequest = 34;
            _windowButtons[w] = button;
            windows.Children.Add(button);
        }
        _coinsWords = Ui.Text("", 11, Fonts.NunitoSemiBold, Palette.MutedText);
        _coinsWords.AutomationId = "journal.records.coins.words";
        _harvestWords = Ui.Text("", 11, Fonts.NunitoSemiBold, Palette.MutedText);
        _harvestWords.AutomationId = "journal.records.harvest.words";
        _recordsEmpty = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        _recordsEmpty.AutomationId = "journal.records.empty";
        var charts = new Grid { ColumnSpacing = 14 };
        charts.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        charts.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        charts.Add(new VerticalStackLayout { Spacing = 2, Children = { Ui.Text("COINS AT THE END OF EACH DAY", 11, Fonts.NunitoExtraBold, Palette.MutedText), _coinsChart, _coinsWords } }, 0);
        charts.Add(new VerticalStackLayout { Spacing = 2, Children = { Ui.Text("CROPS PICKED EACH DAY", 11, Fonts.NunitoExtraBold, Palette.MutedText), _harvestChart, _harvestWords } }, 1);
        _recordsView = Ui.Panel("journal.records", new VerticalStackLayout { Spacing = 8, Children = { windows, _recordsEmpty, charts } }, padding: new Thickness(14, 10));
        Place(_recordsView, 20, 62, 876, 342);
    }

    public override void OnShown(string? argument)
    {
        if (argument == "slips") _tab = "Order slips";
        else if (argument == "neighbours") _tab = "Neighbours";
        else if (argument == "story") _tab = "Story";
        else if (argument == "pond") _tab = "Pond";
        else if (argument == "visitors") _tab = "Visitors";
        else if (argument == "requests") _tab = "Requests";
        else if (argument == "cookbook") _tab = "Cookbook";
        else if (argument == "records") _tab = "Records";
        var session = Game.Session;
        if (session is not null)
        {
            _chapter = session.BuildJournal().CurrentChapter;
            _slip = session.BuildSlips().Waiting.FirstOrDefault()?.Id ?? -1;
        }
        Refresh();
    }

    private void SetTab(string tab)
    {
        _tab = tab;
        Refresh();
        Host.Report();
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        foreach (var (name, button) in _tabButtons()) button.Kind = name == _tab ? ButtonKind.Suggested : ButtonKind.Option;

        _left.ClearAndRelease();
        _page.ClearAndRelease();
        _leftView.IsVisible = _pageView.IsVisible = _tab is not ("Cookbook" or "Records");
        _recordsView.IsVisible = _tab == "Records";
        _bookView.IsVisible = _tab == "Cookbook";
        switch (_tab)
        {
            case "Story": StoryTab(session); break;
            case "Order slips": SlipsTab(session); break;
            case "Requests": RequestsTab(session); break;
            case "Cookbook": CookbookTab(session); break;
            case "Pond": PondTab(session); break;
            case "Visitors": VisitorsTab(session); break;
            case "Records": RecordsTab(session); break;
            default: NeighboursTab(session); break;
        }
        Host.Report();
    }

    private void RecordsTab(GameSession session)
    {
        foreach (var (w, button) in _windowButtons) button.Kind = w == _window ? ButtonKind.Suggested : ButtonKind.Option;
        var view = RecordsPresenter.Build(session.BuildRecordPoints(), _window);
        _recordsEmpty.IsVisible = view.IsEmpty;
        _recordsEmpty.Text = view.EmptyMessage;
        _coinsChart.Show(view.Coins, view.SeasonMarks, view.IsEmpty, "", view.StartLabel, view.EndLabel);
        _harvestChart.Show(view.Harvest, view.SeasonMarks, view.IsEmpty, "", view.StartLabel, view.EndLabel);
        _coinsWords.Text = view.IsEmpty ? "" : view.Coins.Description;
        _harvestWords.Text = view.IsEmpty ? "" : view.Harvest.Description;
    }

    private IEnumerable<KeyValuePair<string, UiButton>> _tabButtons() => _tabs;

    // ---- Story ----

    private void StoryTab(GameSession session)
    {
        var journal = session.BuildJournal();
        foreach (var chapter in journal.Chapters)
        {
            int number = chapter.Number;
            bool sealedChapter = chapter.State == "Sealed";
            bool selected = number == _chapter;
            var title = Ui.Text(sealedChapter ? $"{chapter.Label} · sealed" : $"{chapter.Label} · {chapter.Title}", 13, selected ? Fonts.NunitoExtraBold : Fonts.NunitoBold);
            var state = Ui.Text(chapter.State switch { "Done" => "Finished", "Current" => "You are here", _ => "Opens when the chapter before is finished" }, 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            var tile = new Border
            {
                AutomationId = $"journal.chapter.{number}",
                MinimumHeightRequest = 48,
                Padding = new Thickness(12, 5),
                BackgroundColor = selected ? Palette.Butter : sealedChapter ? Palette.PageShade : Palette.Page,
                Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
                StrokeThickness = selected ? 2 : 1.5,
                StrokeDashArray = sealedChapter ? new DoubleCollection { 3, 2 } : null,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { title, state } },
            };
            tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _chapter = number; Refresh(); }) });
            _left.Children.Add(tile);
        }

        var shown = journal.Chapters.FirstOrDefault(c => c.Number == _chapter) ?? journal.Chapters[^1];
        var heading = Ui.Heading(shown.State == "Sealed" ? shown.Label : $"{shown.Label} · {shown.Title}", 20);
        heading.AutomationId = "journal.heading";
        _page.Children.Add(heading);
        if (shown.State == "Sealed")
        {
            _page.Children.Add(Ui.Text("This chapter is sealed. It opens when the one before it is finished.", 13, Fonts.NunitoSemiBold, Palette.MutedText));
            return;
        }
        _page.Children.Add(Ui.Text(shown.Blurb, 13, Fonts.NunitoSemiBold, Palette.MutedText));

        foreach (var o in shown.Objectives)
        {
            var objective = o;
            var text = Ui.Text((o.Optional ? "Extra: " : "") + o.Text + (o.Target > 1 && !o.Done ? $" · {o.Current} of {o.Target}" : ""), 14, Fonts.NunitoExtraBold, o.Done ? Palette.MutedText : Palette.Text);
            text.AutomationId = $"journal.task.{o.Id}";
            if (o.Done) text.TextDecorations = TextDecorations.Strikethrough;
            var hint = Ui.Text(o.Done ? "Done" : o.Hint, 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
            var info = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { text, hint } };

            var row = new Grid { ColumnSpacing = 10, MinimumHeightRequest = 48 };
            row.ColumnDefinitions.Add(new ColumnDefinition(28));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(new Label { Text = o.Done ? "✓" : "○", FontSize = 18 * Ui.TextScale, TextColor = o.Done ? Palette.SageDeep : Palette.MutedText, VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.Center }, 0);
            row.Add(info, 1);
            if (!o.Done && o.GoTo is not null)
            {
                var go = Ui.Button($"journal.go.{o.Id}", "Go", () => Host.Go(objective.GoTo!), ButtonKind.Option, fontSize: 12.5);
                go.MinimumHeightRequest = 36;
                go.VerticalOptions = LayoutOptions.Center;
                row.Add(go, 2);
            }
            _page.Children.Add(row);
        }

        if (journal.CurrentChapter >= 4 && shown.Number == journal.CurrentChapter)
            _page.Children.Add(Ui.Button("journal.offer", "Read the distributor's offer", () => Host.Go("contract"), ButtonKind.Option, fontSize: 13));
        if (session.FinaleReady && shown.Number == 5)
            _page.Children.Add(Ui.Button("journal.decision", "The decision", () => Host.Go("finale"), ButtonKind.Suggested, fontSize: 13));

        if (shown.Number == 0)
            _page.Children.Add(Ui.Button("journal.intro", "Read the beginning again", () => Host.Go("intro:replay"), ButtonKind.Option, fontSize: 13));
    }

    // ---- Pond almanac (SB-13) ----

    private bool _showFishingTips;

    private void PondTab(GameSession session)
    {
        var almanac = session.BuildAlmanac();

        var summary = Ui.Heading("Pond almanac", 17);
        summary.AutomationId = "journal.pond.heading";
        var count = Ui.Text(almanac.Summary, 13, Fonts.NunitoBold, Palette.MutedText);
        count.AutomationId = "journal.pond.summary";
        _left.Children.Add(summary);
        _left.Children.Add(count);
        _left.Children.Add(Ui.Text("Keep a fish to write it in. A fish you let go still counts as seen.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText));
        _left.Children.Add(Ui.Button("journal.pond.tutorial", _showFishingTips ? "Hide how to fish" : "How to fish", () =>
        {
            _showFishingTips = !_showFishingTips;
            Refresh();
        }, ButtonKind.Option, fontSize: 12.5));
        _left.Children.Add(Ui.Button("journal.pond.go", "Go to the pond", () => { Host.ShowFarm(); session.Execute(new WalkTo(new TargetId(TargetId.Pond))); }, ButtonKind.Option, fontSize: 12.5));

        if (_showFishingTips)
        {
            var tips = new VerticalStackLayout { Spacing = 4, Children =
            {
                Ui.Heading("How to fish", 17),
                Ui.Text("Walk to the pond and press the green Fish button. It costs no stamina and never moves the day.", 12.5, Fonts.NunitoSemiBold),
                Ui.Text("Wait for the bobber to dip, then tap the big button before the ripple fades.", 12.5, Fonts.NunitoSemiBold),
                Ui.Text("Hold the button to lift the green zone and keep the fish inside it until the strip fills.", 12.5, Fonts.NunitoSemiBold),
                Ui.Text("On Relaxed pace a fish is never lost. A better rod gives longer bites and finer fish.", 12.5, Fonts.NunitoSemiBold),
            } };
            tips.AutomationId = "journal.pond.tips";
            _page.Children.Add(tips);
            return;
        }

        var grid = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Direction = Microsoft.Maui.Layouts.FlexDirection.Row };
        foreach (var slot in almanac.Slots)
        {
            var s = slot;
            var row = new FishRow(0, s.SpeciesId, s.Name, s.BestLengthCm, s.Hue, s.Saturation, s.Lightness, s.PatternSeed, FishWhere.Satchel, 0, 0, s.Name, s.FixedColours, s.Shape, s.ArtKey);
            var art = new FishArtView(row, 30) { Silhouette = !s.Caught, HorizontalOptions = LayoutOptions.Center };
            string line1 = s.Caught ? s.Name : s.Seen ? $"{s.Name} (seen)" : "?";
            string line2 = s.Caught ? $"Best {s.BestLengthCm} cm · caught {s.TimesCaught}" : s.Resting ? "Seen, not biting this season" : s.Hint;
            var name = Ui.Text(line1, 11.5, Fonts.NunitoExtraBold);
            name.HorizontalTextAlignment = TextAlignment.Center;
            name.LineBreakMode = LineBreakMode.TailTruncation;
            var detail = Ui.Text(line2, 9.5, Fonts.NunitoSemiBold, Palette.MutedText);
            detail.HorizontalTextAlignment = TextAlignment.Center;
            detail.MaxLines = 2;
            detail.LineBreakMode = LineBreakMode.TailTruncation;
            var note = s.Caught ? Ui.Text(s.Note, 9, Fonts.NunitoSemiBold, Palette.MutedText) : null;
            if (note is not null)
            {
                note.HorizontalTextAlignment = TextAlignment.Center;
                note.MaxLines = 3;
                note.LineBreakMode = LineBreakMode.TailTruncation;
            }
            var stack = new VerticalStackLayout { Spacing = 1, Children = { new Grid { HeightRequest = 42, Children = { art } }, name, detail } };
            if (note is not null) stack.Children.Add(note);
            var tile = new Border
            {
                AutomationId = $"journal.pond.slot.{s.SpeciesId}",
                WidthRequest = 138,
                MinimumHeightRequest = 108,
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(4, 4),
                BackgroundColor = s.Caught ? Palette.Page : Palette.PageShade,
                Stroke = new SolidColorBrush(s.Tier == FishTierName.Legendary && s.Caught ? Palette.Thatch : Palette.OptionBorder),
                StrokeThickness = s.Tier >= FishTierName.VeryRare && s.Caught ? 3 : 1.5,
                StrokeDashArray = s.Caught ? null : new DoubleCollection { 3, 2 },
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = stack,
            };
            SemanticProperties.SetDescription(tile, s.Caught ? $"{s.Name}, best {s.BestLengthCm} centimetres, caught {s.TimesCaught} times" : $"Not caught yet. {s.Hint}");
            grid.Children.Add(tile);
        }
        _page.Children.Add(grid);
    }

    // ---- Visitors almanac (SB-28) ----

    private void VisitorsTab(GameSession session)
    {
        var almanac = session.BuildVisitorAlmanac();
        var heading = Ui.Heading("Visitors", 17);
        heading.AutomationId = "journal.visitors.heading";
        var count = Ui.Text(almanac.Summary, 13, Fonts.NunitoBold, Palette.MutedText);
        count.AutomationId = "journal.visitors.summary";
        _left.Children.Add(heading);
        _left.Children.Add(count);
        _left.Children.Add(Ui.Text("Sit on a bench and keep still. Tap a visitor to write it in.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText));

        var grid = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Direction = Microsoft.Maui.Layouts.FlexDirection.Row };
        foreach (var slot in almanac.Slots)
        {
            var s = slot;
            var art = new AssetIcon(s.ArtKey, 52) { HorizontalOptions = LayoutOptions.Center, Opacity = s.Met ? 1 : 0.28 };
            var name = Ui.Text(s.Name, 13, Fonts.NunitoExtraBold);
            name.HorizontalTextAlignment = TextAlignment.Center;
            var when = Ui.Text(s.FirstSeen, 10.5, Fonts.NunitoBold, Palette.MutedText);
            when.HorizontalTextAlignment = TextAlignment.Center;
            var text = Ui.Text(s.Met ? s.Text : s.Hint, 10, Fonts.NunitoSemiBold, Palette.MutedText);
            text.HorizontalTextAlignment = TextAlignment.Center;
            var tile = new Border
            {
                AutomationId = $"journal.visitors.slot.{s.Id}",
                WidthRequest = 190,
                MinimumHeightRequest = 150,
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(8, 6),
                BackgroundColor = s.Met ? Palette.Page : Palette.PageShade,
                Stroke = new SolidColorBrush(Palette.OptionBorder),
                StrokeThickness = 1.5,
                StrokeDashArray = s.Met ? null : new DoubleCollection { 3, 2 },
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new VerticalStackLayout { Spacing = 2, Children = { art, name, when, text } },
            };
            SemanticProperties.SetDescription(tile, s.Met ? $"{s.Name}. {s.FirstSeen}. {s.Text}" : $"Not met yet. {s.Hint}");
            grid.Children.Add(tile);
        }
        _page.Children.Add(grid);
    }

    // ---- Order slips ----

    private void SlipsTab(GameSession session)
    {
        var slips = session.BuildSlips();
        AddLayOut(session);
        if (slips.Waiting.Count == 0)
        {
            _left.Children.Add(Ui.Text("The order box is empty.", 13, Fonts.NunitoBold));
            _page.Children.Add(Ui.Heading("Order slips", 20));
            _page.Children.Add(Ui.Text("Slips arrive in the order box on the farm overnight. They always say no deadline.", 13, Fonts.NunitoSemiBold, Palette.MutedText));
            _page.Children.Add(Ui.Text($"Delivered so far: {slips.Delivered}", 12.5, Fonts.NunitoBold));
            return;
        }

        if (slips.Waiting.All(s => s.Id != _slip)) _slip = slips.Waiting[0].Id;
        foreach (var slip in slips.Waiting)
        {
            int id = slip.Id;
            bool selected = id == _slip;
            var title = Ui.Text($"{slip.Title}", 13, selected ? Fonts.NunitoExtraBold : Fonts.NunitoBold);
            var sub = Ui.Text($"{slip.Addresses.Count} {(slip.Addresses.Count == 1 ? "address" : "addresses")} · tap to read", 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            var tile = new Border
            {
                AutomationId = $"journal.slip.{id}",
                MinimumHeightRequest = 48,
                Padding = new Thickness(12, 5),
                BackgroundColor = selected ? Palette.Butter : Palette.Page,
                Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
                StrokeThickness = selected ? 2 : 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { title, sub } },
            };
            tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _slip = id; Refresh(); }) });
            _left.Children.Add(tile);
        }

        var shown = slips.Waiting.First(s => s.Id == _slip);
        var paper = new VerticalStackLayout { Spacing = 5 };
        var head = Ui.Heading(shown.Title, 20);
        head.AutomationId = "journal.slip.title";
        paper.Children.Add(head);
        foreach (var address in shown.Addresses)
        {
            paper.Children.Add(Ui.Text(address.Name, 12, Fonts.NunitoExtraBold, Palette.SageDeep));
            foreach (var line in address.Lines)
            {
                var text = Ui.Text($"{line.Need} × {line.Name.ToLowerInvariant()} · you have {line.Have}", 13, Fonts.NunitoBold, line.Have >= line.Need ? Palette.Text : Palette.BerryDeep);
                paper.Children.Add(text);
            }
        }
        var note = Ui.Text(shown.Note, 12.5, Fonts.NunitoSemiBold, Palette.MutedText);
        note.AutomationId = "journal.slip.note";
        paper.Children.Add(note);
        paper.Children.Add(Ui.Text(shown.NoDeadline + $" Pays about {shown.RewardCoins} coins.", 12, Fonts.NunitoBold));
        paper.Children.Add(Ui.Button("journal.deliver", "Deliver to list ›", () => Host.Go($"deliver:{shown.Id}"), ButtonKind.Main));

        var sheet = new Border
        {
            AutomationId = "journal.paper",
            Padding = new Thickness(16, 12),
            BackgroundColor = Color.FromArgb("#F9EFCF"),
            Stroke = new SolidColorBrush(Palette.OptionBorder),
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = paper,
        };
        _page.Children.Add(sheet);
    }

    /// <summary>Chapter 5: "Lay them out" shows every delivered slip side by side, once slips #13, #14 and #20 are in.</summary>
    private void AddLayOut(GameSession session)
    {
        if (session.Chapter < 5) return;
        bool ready = new[] { 13, 14, 20 }.All(id => session.State.Flags.GetValueOrDefault(Simblossom.Domain.Story.Stats.SlipDelivered(id)) != 0);
        var button = Ui.Button("journal.layout", "Lay them out ›", () =>
        {
            if (ready) Host.Go("scene:ch5_reveal");
            else Host.Toast("Deliver slips #13, #14 and #20 first, then lay them all out.");
        }, ready ? ButtonKind.Suggested : ButtonKind.NotYet, fontSize: 13);
        _left.Children.Add(button);
    }

    // ---- Requests (B25) ----

    private void RequestsTab(GameSession session)
    {
        var requests = session.BuildRequests();
        _left.Children.Add(Ui.Text("Kitchen requests", 13, Fonts.NunitoExtraBold));
        _left.Children.Add(Ui.Text("Cook what a neighbour fancies and send it over from your kitchen. No deadline.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText));

        var heading = Ui.Heading("Requests", 20);
        heading.AutomationId = "journal.requests.heading";
        _page.Children.Add(heading);
        if (requests.Waiting.Count == 0)
            _page.Children.Add(Ui.Text("Nothing pinned up just now.", 13, Fonts.NunitoSemiBold, Palette.MutedText));

        foreach (var r in requests.Waiting)
        {
            var ask = Ui.Text(r.Ask, 14, Fonts.NunitoExtraBold);
            ask.AutomationId = $"journal.request.{r.Id}";
            var sub = Ui.Text($"{r.Who} · {r.Reward}", 11, Fonts.NunitoBold, Palette.MutedText);
            var state = Ui.Text(r.State, 11.5, Fonts.NunitoExtraBold, r.CanSend ? Palette.SageDeep : Palette.Text);

            var row = new Grid { ColumnSpacing = 10, MinimumHeightRequest = 60 };
            row.ColumnDefinitions.Add(new ColumnDefinition(40));
            row.ColumnDefinitions.Add(new ColumnDefinition(40));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(new AssetIcon(r.Portrait, 40) { VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(new AssetIcon(r.ItemId is null ? "ui/icons/journal" : ItemArt.Icon(r.ItemId), 36) { VerticalOptions = LayoutOptions.Center }, 1);
            row.Add(new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { ask, sub, state } }, 2);
            var go = Ui.Button($"journal.request.go.{r.Id}", "Go", () => Host.Go("kitchen:requests"), ButtonKind.Option, fontSize: 12.5);
            go.MinimumHeightRequest = 40;
            go.WidthRequest = 70;
            go.VerticalOptions = LayoutOptions.Center;
            row.Add(go, 3);
            _page.Children.Add(row);
        }
    }

    // ---- Cookbook ----

    private void CookbookTab(GameSession session)
    {
        var book = session.BuildCookbook();
        _bookCount.Text = $"Cooked {book.Cooked} of {book.Total} · cook all {book.Total} for {book.Reward:N0} coins";
        _book.ClearAndRelease();
        for (int i = 0; i < book.Rows.Count; i++)
        {
            var row = book.Rows[i];
            var name = Ui.Text(row.Name, 11.5, Fonts.NunitoExtraBold);
            name.AutomationId = $"journal.dish.{row.ItemId}";
            var meta = Ui.Text(row.Meta, 10, Fonts.NunitoBold, Palette.MutedText);
            var icon = new AssetIcon(row.Cooked ? ItemArt.Icon(row.ItemId) : ItemArt.Icon(row.ItemId) + Rendering.Assets.AssetCatalog.ShadowSuffix, 32)
            {
                Opacity = row.Cooked ? 1 : 0.25,
                VerticalOptions = LayoutOptions.Center,
            };
            var cell = new Grid { ColumnSpacing = 5, Padding = new Thickness(5, 1), BackgroundColor = Palette.Page };
            cell.ColumnDefinitions.Add(new ColumnDefinition(32));
            cell.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            cell.Add(icon, 0);
            cell.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, meta } }, 1);
            _book.Add(cell, i % 6, i / 6);
        }
    }

    // ---- Neighbours ----

    private void NeighboursTab(GameSession session)
    {
        _left.Children.Add(Ui.Text("People of the village", 13, Fonts.NunitoExtraBold));
        _left.Children.Add(Ui.Text("Chat once a day and give a gift once a week to grow friendships.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText));

        _page.Children.Add(Ui.Heading("Neighbours", 20));
        foreach (var r in session.BuildVillage().Residents)
        {
            var resident = r;
            var def = session.Content.Resident(r.Id);
            var name = Ui.Text($"{r.Name} · {r.HeartWords}", 14, Fonts.NunitoExtraBold);
            name.AutomationId = $"journal.neighbour.{r.Id}";
            var likes = Ui.Text("Likes: " + string.Join(", ", def.Likes.Select(i => session.Content.Items.TryGetValue(i, out var item) ? item.Name.ToLowerInvariant() : i)), 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
            var where = Ui.Text(def.Where, 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
            var info = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { name, likes, where } };

            var row = new Grid { ColumnSpacing = 10, MinimumHeightRequest = 56 };
            row.ColumnDefinitions.Add(new ColumnDefinition(44));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(new AssetIcon(r.Portrait, 40) { VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(info, 1);
            string place = def.Schedule.Values.FirstOrDefault(v => v is not null) ?? "store";
            var show = Ui.Button($"journal.map.{r.Id}", "Show on map", () => Host.Go($"map:{place}"), ButtonKind.Option, fontSize: 12);
            show.MinimumHeightRequest = 36;
            show.VerticalOptions = LayoutOptions.Center;
            row.Add(show, 2);
            _page.Children.Add(row);
        }
    }
}
