using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.Guide;
using Simblossom.Rendering;

namespace Simblossom.App.Screens.System;

/// <summary>
/// A short tutorial card (content/tips.json), shown the first time a place opens on a farm. A card is marked as read the
/// moment it shows, so it never comes back; everything on it stays readable in the Field guide. Nothing here is timed.
/// </summary>
public sealed class TipPanel : GameScreen
{
    private readonly Label _group = Ui.Text("", 11, Fonts.NunitoExtraBold, Palette.SageDeep);
    private readonly Label _title = Ui.Heading("", 19);
    private readonly Label _text = Ui.Text("", 14, Fonts.NunitoSemiBold);
    private string _tipId = "";

    public TipPanel(ScreenHost host) : base("tip", host, isPanel: true)
    {
        _group.AutomationId = "tip.group";
        _title.AutomationId = "tip.title";
        _text.AutomationId = "tip.text";

        var buttons = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 6, 0, 0) };
        for (int i = 0; i < 3; i++) buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        buttons.Add(Ui.Button("tip.off", "Turn tips off", TurnOff, ButtonKind.Option, fontSize: 12.5), 0);
        buttons.Add(Ui.Button("tip.guide", "Field guide", OpenGuide, ButtonKind.Option, fontSize: 12.5), 1);
        buttons.Add(Ui.Button("tip.gotit", "Got it", () => Host.ClosePanel(), ButtonKind.Main, fontSize: 14), 2);

        Place(Ui.Panel("tip.panel", new VerticalStackLayout { Spacing = 5, Children = { _group, _title, _text, buttons } }, padding: new Thickness(20, 14)), 227, 92, 460);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        var topic = session?.GuideTopics().FirstOrDefault(t => t.Id == argument);
        if (session is null || topic is null)
        {
            Host.ClosePanel();
            return;
        }
        _tipId = topic.Id;
        _group.Text = topic.Group.ToUpperInvariant();
        _title.Text = topic.Title;
        _text.Text = topic.Text;
        SemanticProperties.SetDescription(Surface, $"Tip: {topic.Title}. {topic.Text}");
        session.Execute(new SeeTip(topic.Id));
    }

    private void TurnOff()
    {
        Host.Settings.Tips = false;
        Host.ClosePanel();
        Host.Toast("Tips are off. You can turn them back on in Settings or the Field guide.");
    }

    private void OpenGuide()
    {
        Host.ClosePanel();
        Host.Go("guide:tip." + _tipId);
    }
}

/// <summary>
/// P22.6 (owner): the Field guide, the game's own wiki. On the left a search box and the table of contents, grouped by
/// section with icons; on the right the page, with a fact box, text whose links open other pages, See also, and Back and
/// Forward. The How to play tips are its first section (a ✓ marks the ones seen on this farm). Every page is readable from
/// the start, from the Menu, the title screen, Settings, the tip cards and links elsewhere in the game. Nothing is timed.
/// </summary>
public sealed class GuideScreen : GameScreen
{
    private const double IconSize = 22;

    private readonly Entry _search;
    private readonly VerticalStackLayout _toc = new() { Spacing = 3 };
    private readonly ScrollView _tocScroll;
    private readonly ScrollView _pageScroll;
    private readonly VerticalStackLayout _page = new() { Spacing = 8 };
    private readonly Label _crumb = Ui.Text("", 11, Fonts.NunitoExtraBold, Palette.SageDeep);
    private readonly Border _backButton, _forwardButton;
    private readonly View _back, _heading, _listPanel, _readerPanel;
    private readonly HashSet<string> _open = new(StringComparer.Ordinal);

    private GuideBook _book = new([], []); // built for real each time the guide opens
    private GuideHistory _history = new("");
    private HashSet<string> _seenTips = [];
    private const string WelcomePage = "article.welcome";
    private bool _fromMenu, _leaving, _keepClosed;
    private View? _currentRow;

    public GuideScreen(ScreenHost host) : base("guide", host, isPanel: false)
    {
        // ‹ leaves the guide; ◀ and ▶ (and Android Back) move through the pages read.
        _back = Place(Ui.RoundButton("guide.back", null, Leave, size: 38, glyph: "‹"), 24, 12);
        _heading = Place(Ui.Heading("Field guide", 22), 76, 14);

        // Left: search and the table of contents.
        _search = new Entry
        {
            AutomationId = "guide.search",
            Placeholder = "Search the guide",
            FontFamily = Fonts.NunitoBold,
            FontSize = 14 * Ui.TextScale,
            TextColor = Palette.Text,
            PlaceholderColor = Palette.MutedText,
            BackgroundColor = Colors.Transparent,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
            ReturnType = ReturnType.Search,
            MaxLength = 40,
        };
        _search.TextChanged += (_, _) =>
        {
            RefreshToc();
            _ = _tocScroll.ScrollToAsync(0, 0, false); // the best results are at the top
            Host.Report();
        };
        var searchBox = Ui.Panel("guide.search.box", new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 6,
            Children = { new Label { Text = "⌕", FontSize = 18, TextColor = Palette.MutedText, VerticalTextAlignment = TextAlignment.Center } },
        }, radius: 14, padding: new Thickness(10, 0));
        ((Grid)searchBox.Content!).Add(_search, 1);
        searchBox.Shadow = null!;
        searchBox.BackgroundColor = Color.FromArgb("#FFFBF2");
        searchBox.HeightRequest = 42;

        _tocScroll = new ScrollView { Content = _toc, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        var left = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }, RowSpacing = 8 };
        left.Add(searchBox, 0, 0);
        left.Add(_tocScroll, 0, 1);
        _listPanel = Place(Ui.Panel("guide.list", left, padding: new Thickness(10, 10)), 24, 62, 300, 338);

        // Right: Back, Forward, where this page lives, then the page.
        _backButton = Ui.RoundButton("guide.history.back", null, GoBack, size: 34, glyph: "◀");
        _forwardButton = Ui.RoundButton("guide.history.forward", null, GoForward, size: 34, glyph: "▶");
        _crumb.AutomationId = "guide.group";
        _crumb.VerticalOptions = LayoutOptions.Center;
        _crumb.LineBreakMode = LineBreakMode.TailTruncation;
        var crumbTap = new TapGestureRecognizer();
        crumbTap.Tapped += (_, _) => OpenCurrentSection();
        _crumb.GestureRecognizers.Add(crumbTap);
        var bar = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 6,
        };
        bar.Add(_backButton, 0);
        bar.Add(_forwardButton, 1);
        bar.Add(_crumb, 2);

        _pageScroll = new ScrollView { Content = _page, VerticalScrollBarVisibility = ScrollBarVisibility.Default };
        var right = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }, RowSpacing = 8 };
        right.Add(bar, 0, 0);
        right.Add(_pageScroll, 0, 1);
        _readerPanel = Place(Ui.Panel("guide.reader", right, padding: new Thickness(18, 10)), 338, 62, 553, 338);
    }

    protected override bool SupportsPortrait => true;

    /// <summary>Held upright, the contents sit above the page.</summary>
    protected override void ApplyLayout(bool portrait)
    {
        if (portrait)
        {
            Move(_back, 16, 12);
            Move(_heading, 68, 14);
            Move(_listPanel, 16, 62, 380, 300);
            Move(_readerPanel, 16, 374, 380, 526);
        }
        else
        {
            Move(_back, 24, 12);
            Move(_heading, 76, 14);
            Move(_listPanel, 24, 62, 300, 338);
            Move(_readerPanel, 338, 62, 553, 338);
        }
    }

    /// <summary>"menu" (Back returns to the Menu), "menu|crop.sunflower", "crop.sunflower", or nothing (the first page).</summary>
    public override void OnShown(string? argument)
    {
        string arg = argument ?? "";
        _fromMenu = arg == "menu" || arg.StartsWith("menu|", StringComparison.Ordinal);
        string target = arg.StartsWith("menu|", StringComparison.Ordinal) ? arg[5..] : arg == "menu" ? "" : arg;

        var session = Game.Session;
        _book = session?.FieldGuide() ?? FieldGuide.Build(Game.Content);
        _seenTips = session?.GuideTopics().Where(t => t.Seen).Select(t => "tip." + t.Id).ToHashSet(StringComparer.Ordinal) ?? [];

        // With no page asked for, the guide opens on its welcome page with every section closed: a short table of contents.
        string? asked = _book.Resolve(target);
        string first = asked ?? (_book.Find(WelcomePage) is not null ? WelcomePage : _book.Entries.FirstOrDefault()?.Id ?? "");
        _keepClosed = asked is null;
        _history = new GuideHistory(first);
        _open.Clear();
        _search.Text = "";
        ShowPage();
    }

    /// <summary>Android Back walks back through the pages first; then leaves as before (to the Menu when it was opened from there).</summary>
    public override bool OnBack()
    {
        if (_history.CanBack && !_leaving)
        {
            GoBack();
            return true;
        }
        if (!_fromMenu) return false;
        Host.ShowFarm();
        Host.Go("menu");
        return true;
    }

    /// <summary>The ‹ button: leave the guide at once, whatever pages were read.</summary>
    private void Leave()
    {
        _leaving = true;
        try
        {
            Host.Back();
        }
        finally
        {
            _leaving = false;
        }
    }

    private void Open(string target)
    {
        if (_book.Resolve(target) is not { } id) return;
        _history.Visit(id);
        ShowPage();
    }

    private void GoBack()
    {
        if (_history.Back() is null) return;
        ShowPage();
    }

    private void GoForward()
    {
        if (_history.Forward() is null) return;
        ShowPage();
    }

    private void OpenCurrentSection()
    {
        if (_book.Find(_history.Current) is not { } entry) return;
        _search.Text = "";
        _open.Clear();
        _open.Add(entry.Section);
        RefreshToc();
    }

    // ---- The table of contents ----------------------------------------------------------------------------------------

    private void RefreshToc()
    {
        _toc.ClearAndRelease();
        _currentRow = null;
        string query = _search.Text?.Trim() ?? "";
        if (query.Length > 0)
        {
            var hits = _book.Search(query);
            var count = Ui.Text(hits.Count == 0 ? "No pages match. Try another word." : hits.Count == 1 ? "1 page" : $"{hits.Count} pages", 11, Fonts.NunitoExtraBold, Palette.MutedText);
            count.AutomationId = "guide.search.count";
            _toc.Children.Add(count);
            foreach (var hit in hits.Take(60))
                if (_book.Find(hit.EntryId) is { } e) _toc.Children.Add(EntryRow(e, hit.Snippet));
            return;
        }

        foreach (var section in _book.Sections)
        {
            var entries = _book.Entries.Where(e => e.Section == section.Id).ToList();
            if (entries.Count == 0) continue;
            bool open = _open.Contains(section.Id);
            _toc.Children.Add(SectionRow(section, entries.Count, open));
            if (!open) continue;
            string group = "";
            foreach (var entry in entries)
            {
                if (section.Id == "howto" && entry.Group != group && entry.Group.Length > 0)
                {
                    group = entry.Group;
                    var heading = Ui.Text(group.ToUpperInvariant(), 10.5, Fonts.NunitoExtraBold, Palette.MutedText);
                    heading.Margin = new Thickness(30, 4, 0, 0);
                    _toc.Children.Add(heading);
                }
                _toc.Children.Add(EntryRow(entry, null));
            }
        }
    }

    private View SectionRow(GuideSection section, int count, bool open)
    {
        var row = new Grid
        {
            AutomationId = $"guide.section.{section.Id}",
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            Padding = new Thickness(6, 6),
            MinimumHeightRequest = 40,
            BackgroundColor = open ? Palette.PageShade : Colors.Transparent,
        };
        row.Add(new AssetIcon(section.Icon, 24) { VerticalOptions = LayoutOptions.Center }, 0);
        var title = Ui.Text(section.Title, 14, Fonts.NunitoExtraBold);
        title.VerticalOptions = LayoutOptions.Center;
        row.Add(title, 1);
        var count_ = Ui.Text($"{count} {(open ? "▾" : "▸")}", 12, Fonts.NunitoBold, Palette.MutedText);
        count_.VerticalOptions = LayoutOptions.Center;
        row.Add(count_, 2);
        SemanticProperties.SetDescription(row, $"{section.Title}, {count} pages, {(open ? "open" : "closed")}");
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            bool wasOpen = _open.Contains(section.Id);
            _open.Clear(); // one section open at a time, so every heading stays in reach
            if (!wasOpen) _open.Add(section.Id);
            RefreshToc();
            Host.Report();
        };
        row.GestureRecognizers.Add(tap);
        return new Border { Content = row, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 }, Margin = new Thickness(0, 2, 0, 0) };
    }

    private View EntryRow(GuideEntry entry, string? snippet)
    {
        bool current = entry.Id == _history.Current;
        bool tip = entry.Id.StartsWith("tip.", StringComparison.Ordinal);
        bool seen = _seenTips.Contains(entry.Id);
        string title = (current ? "▸ " : "") + (seen ? "✓  " : "") + entry.Title;

        var text = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center };
        var titleLabel = Ui.Text(title, 13, current ? Fonts.NunitoExtraBold : Fonts.NunitoBold);
        titleLabel.LineBreakMode = LineBreakMode.TailTruncation;
        text.Children.Add(titleLabel);
        if (snippet is not null)
        {
            var where = Ui.Text($"{_book.SectionOf(entry)?.Title} · {snippet}", 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            where.MaxLines = 2;
            where.LineBreakMode = LineBreakMode.TailTruncation;
            text.Children.Add(where);
        }

        var row = new Grid
        {
            AutomationId = tip ? $"guide.topic.{entry.Id[4..]}" : $"guide.entry.{entry.Id}",
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8,
            Padding = new Thickness(snippet is null ? 22 : 6, 5, 6, 5),
            MinimumHeightRequest = 38,
        };
        row.Add(new AssetIcon(IconOf(entry), IconSize) { VerticalOptions = LayoutOptions.Center }, 0);
        row.Add(text, 1);
        SemanticProperties.SetDescription(row, $"{entry.Title}{(seen ? ", seen" : "")}{(current ? ", open" : "")}");
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => { Open(entry.Id); Host.Report(); };
        row.GestureRecognizers.Add(tap);
        var border = new Border
        {
            Content = row,
            BackgroundColor = current ? Palette.Butter : Colors.Transparent,
            Stroke = new SolidColorBrush(current ? Palette.Ink : Colors.Transparent),
            StrokeThickness = current ? 1 : 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
        };
        if (current && snippet is null) _currentRow = border;
        return border;
    }

    /// <summary>After the contents are rebuilt: show the open page's row, or the top when no row is open.</summary>
    private void RevealCurrentRow()
    {
        if (!string.IsNullOrWhiteSpace(_search.Text)) return; // search results keep their place
        var row = _currentRow;
        Dispatcher.Dispatch(() =>
        {
            if (row is not null && row.Parent is not null) _ = _tocScroll.ScrollToAsync(row, ScrollToPosition.MakeVisible, false);
            else _ = _tocScroll.ScrollToAsync(0, 0, false);
        });
    }

    /// <summary>The page's own picture, else the picture of the item it is about, else its section's icon.</summary>
    private string IconOf(GuideEntry entry) =>
        entry.Icon ?? (entry.ArtItem is not null ? ItemArt.Icon(entry.ArtItem) : _book.SectionOf(entry)?.Icon ?? "ui/icons/journal");

    // ---- The page -----------------------------------------------------------------------------------------------------

    private void ShowPage()
    {
        var entry = _book.Find(_history.Current);
        if (entry is null) return;
        if (!_keepClosed)
        {
            _open.Clear();
            _open.Add(entry.Section);
        }
        _keepClosed = false;
        RefreshToc();
        RevealCurrentRow();

        _backButton.Opacity = _history.CanBack ? 1 : 0.4;
        _forwardButton.Opacity = _history.CanForward ? 1 : 0.4;
        SemanticProperties.SetDescription(_backButton, _history.CanBack ? "Back to the page before" : "Back: this is the first page you opened");
        SemanticProperties.SetDescription(_forwardButton, _history.CanForward ? "Forward to the next page" : "Forward: there is no page ahead");
        var section = _book.SectionOf(entry);
        _crumb.Text = (section?.Title ?? "").ToUpperInvariant() + (entry.Group.Length > 0 ? " · " + entry.Group.ToUpperInvariant() : "");

        _page.ClearAndRelease();
        var title = Ui.Heading(entry.Title, 21);
        title.AutomationId = "guide.title";
        title.VerticalOptions = LayoutOptions.Center;
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 12 };
        header.Add(new AssetIcon(IconOf(entry), 48) { VerticalOptions = LayoutOptions.Center }, 0);
        header.Add(title, 1);
        _page.Children.Add(header);

        if (entry.Facts.Count > 0) _page.Children.Add(FactBox(entry));

        bool first = true;
        foreach (string line in entry.Body.Split('\n'))
        {
            if (line.Length == 0) continue;
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                var sub = Ui.Text(line[3..], 15, Fonts.FrauncesBold);
                sub.Margin = new Thickness(0, 4, 0, 0);
                _page.Children.Add(sub);
                continue;
            }
            var paragraph = Rich(line, 14);
            if (first)
            {
                paragraph.AutomationId = "guide.text";
                first = false;
            }
            _page.Children.Add(paragraph);
        }

        var seeAlso = entry.SeeAlso.Where(id => id != entry.Id && _book.Find(id) is not null).ToList();
        if (seeAlso.Count > 0)
        {
            var sub = Ui.Text("See also", 15, Fonts.FrauncesBold);
            sub.Margin = new Thickness(0, 4, 0, 0);
            _page.Children.Add(sub);
            var pills = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
            foreach (string id in seeAlso)
            {
                var target = _book.Find(id)!;
                var pill = Ui.Flat(Ui.Pill($"guide.seealso.{id}", Row(6, new AssetIcon(IconOf(target), 18), Ui.Text(target.Title, 12.5, Fonts.NunitoBold)), onTap: () => { Open(id); Host.Report(); }, height: 36));
                pill.Margin = new Thickness(0, 0, 6, 6);
                pills.Children.Add(pill);
            }
            _page.Children.Add(pills);
        }

        if (entry.Section == "howto") AddHowToPlayControls();

        SemanticProperties.SetDescription(_page, $"{entry.Title}. {_book.Plain(entry.Body)}");
        _ = _pageScroll.ScrollToAsync(0, 0, false);
    }

    private View FactBox(GuideEntry entry)
    {
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(new GridLength(1, GridUnitType.Auto)), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
            RowSpacing = 4,
        };
        for (int i = 0; i < entry.Facts.Count; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var label = Ui.Text(entry.Facts[i].Label, 12.5, Fonts.NunitoExtraBold, Palette.MutedText);
            grid.Add(label, 0, i);
            var value = Rich(entry.Facts[i].Value, 13);
            value.AutomationId = $"guide.fact.{i}";
            grid.Add(value, 1, i);
        }
        return new Border
        {
            AutomationId = "guide.facts",
            Content = grid,
            BackgroundColor = Palette.Parchment,
            Stroke = new SolidColorBrush(Palette.PanelBorder),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 8),
        };
    }

    /// <summary>One line of guide text; its links are underlined, bold and green, and open their page when tapped.</summary>
    private Label Rich(string text, double size)
    {
        var formatted = new FormattedString();
        foreach (var part in GuideText.Parse(text))
        {
            switch (part)
            {
                case GuideText.Link link when _book.Resolve(link.Target) is { } id:
                {
                    var span = new Span
                    {
                        Text = _book.LabelOf(link),
                        FontFamily = Fonts.NunitoExtraBold,
                        FontSize = size * Ui.TextScale,
                        TextColor = Palette.SageDeep,
                        TextDecorations = TextDecorations.Underline,
                    };
                    var tap = new TapGestureRecognizer();
                    tap.Tapped += (_, _) => { Open(id); Host.Report(); };
                    span.GestureRecognizers.Add(tap);
                    formatted.Spans.Add(span);
                    break;
                }
                case GuideText.Link link:
                    formatted.Spans.Add(Plain(_book.LabelOf(link), size));
                    break;
                case GuideText.Text t:
                    formatted.Spans.Add(Plain(t.Value, size));
                    break;
            }
        }
        return new Label { FormattedText = formatted, LineBreakMode = LineBreakMode.WordWrap };
    }

    private static Span Plain(string text, double size) => new()
    {
        Text = text,
        FontFamily = Fonts.NunitoSemiBold,
        FontSize = size * Ui.TextScale,
        TextColor = Palette.Text,
    };

    // ---- How to play extras -------------------------------------------------------------------------------------------

    private void AddHowToPlayControls()
    {
        var session = Game.Session;
        if (session is not null)
        {
            var legend = Ui.Text("A ✓ means you have seen that tip.", 11, Fonts.NunitoSemiBold, Palette.MutedText);
            legend.AutomationId = "guide.legend";
            legend.Margin = new Thickness(0, 6, 0, 0);
            _page.Children.Add(legend);
            if (!Game.IsPractice) // the practice belongs to a farm, and is not offered inside itself
                _page.Children.Add(Ui.Button("guide.replay", "Replay the walkthrough", Replay, ButtonKind.Option, fontSize: 13));
        }
        bool on = Host.Settings.Tips;
        _page.Children.Add(Ui.Button("guide.tips", $"Tips while you play: {(on ? "On" : "Off")}", ToggleTips, on ? ButtonKind.Main : ButtonKind.Option, fontSize: 13));
    }

    /// <summary>Starts the guided walkthrough again on this farm and goes to the farm to play it.</summary>
    private void Replay()
    {
        if (Game.Session is null) return;
        Host.Settings.Tips = true; // the walkthrough is part of the tips; asking for it switches them on
        Game.BeginPractice(firstRun: false); // the practice farm, apart from this farm, which waits unchanged
        Host.ShowFarm();
    }

    private void ToggleTips()
    {
        Host.Settings.Tips = !Host.Settings.Tips;
        ShowPage();
        Host.Report();
    }
}
