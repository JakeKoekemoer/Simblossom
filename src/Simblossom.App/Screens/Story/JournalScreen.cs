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
    private string _tab = "Story";
    private int _chapter = -1;
    private int _slip = -1;

    public JournalScreen(ScreenHost host) : base("journal", host, isPanel: false)
    {
        Place(Ui.Heading("Journal", 22), 28, 16);
        Place(Ui.RoundButton("journal.close", null, () => Host.ShowFarm(), size: 44, glyph: "×"), 851, 12);

        var tabs = new HorizontalStackLayout { Spacing = 6 };
        foreach (string tab in new[] { "Story", "Order slips", "Neighbours" })
        {
            string captured = tab;
            var button = Ui.Button($"journal.tab.{tab.ToLowerInvariant().Replace(' ', '_')}", tab, () => SetTab(captured), fontSize: 13);
            button.MinimumHeightRequest = 38;
            _tabs[tab] = button;
            tabs.Children.Add(button);
        }
        Place(tabs, 190, 14);

        Place(new ScrollView { Content = _left, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 20, 66, 250, 336);
        Place(Ui.Panel("journal.page", new ScrollView { Content = _page, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(20, 14)), 284, 62, 612, 340);
    }

    public override void OnShown(string? argument)
    {
        if (argument == "slips") _tab = "Order slips";
        else if (argument == "neighbours") _tab = "Neighbours";
        else if (argument == "story") _tab = "Story";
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

        _left.Children.Clear();
        _page.Children.Clear();
        switch (_tab)
        {
            case "Story": StoryTab(session); break;
            case "Order slips": SlipsTab(session); break;
            default: NeighboursTab(session); break;
        }
        Host.Report();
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
