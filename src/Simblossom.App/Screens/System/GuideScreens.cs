using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.Tips;

namespace Simblossom.App.Screens.System;

/// <summary>
/// A short tutorial card (content/tips.json), shown the first time a place opens on a farm. A card is marked as read the
/// moment it shows, so it never comes back; everything on it stays readable in How to play. Nothing here is timed.
/// </summary>
public sealed class TipPanel : GameScreen
{
    private readonly Label _group = Ui.Text("", 11, Fonts.NunitoExtraBold, Palette.SageDeep);
    private readonly Label _title = Ui.Heading("", 19);
    private readonly Label _text = Ui.Text("", 14, Fonts.NunitoSemiBold);

    public TipPanel(ScreenHost host) : base("tip", host, isPanel: true)
    {
        _group.AutomationId = "tip.group";
        _title.AutomationId = "tip.title";
        _text.AutomationId = "tip.text";

        var buttons = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 6, 0, 0) };
        for (int i = 0; i < 3; i++) buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        buttons.Add(Ui.Button("tip.off", "Turn tips off", TurnOff, ButtonKind.Option, fontSize: 12.5), 0);
        buttons.Add(Ui.Button("tip.guide", "How to play", OpenGuide, ButtonKind.Option, fontSize: 12.5), 1);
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
        Host.Toast("Tips are off. You can turn them back on in Settings or How to play.");
    }

    private void OpenGuide()
    {
        Host.ClosePanel();
        Host.Go("guide");
    }
}

/// <summary>
/// How to play: every tip in one place, in four sections, readable any time (from the Menu, the title screen and the tip
/// cards). A ✓ marks the ones already seen on this farm.
/// </summary>
public sealed class GuideScreen : GameScreen
{
    private readonly VerticalStackLayout _list = new() { Spacing = 4 };
    private readonly Label _group = Ui.Text("", 11, Fonts.NunitoExtraBold, Palette.SageDeep);
    private readonly Label _title = Ui.Heading("", 21);
    private readonly Label _text = Ui.Text("", 15, Fonts.NunitoSemiBold);
    private readonly Label _legend;
    private readonly VerticalStackLayout _reader;
    private readonly UiButton _tips;
    private readonly UiButton _replay;
    private string _selected = "";
    private bool _fromMenu;

    public GuideScreen(ScreenHost host) : base("guide", host, isPanel: false)
    {
        _group.AutomationId = "guide.group";
        _title.AutomationId = "guide.title";
        _text.AutomationId = "guide.text";
        _legend = Ui.Text("A ✓ means you have seen that tip.", 11, Fonts.NunitoSemiBold, Palette.MutedText);
        _legend.AutomationId = "guide.legend";
        _tips = Ui.Button("guide.tips", "", ToggleTips, ButtonKind.Option, fontSize: 13);
        _replay = Ui.Button("guide.replay", "Replay the walkthrough", Replay, ButtonKind.Option, fontSize: 13);

        _back = Place(CloseButton("guide.back", back: true), 24, 14);
        _heading = Place(Ui.Heading("How to play", 22), 76, 12);
        _sub = Place(Ui.Text("Tap a topic to read it. Nothing here is timed.", 12, Fonts.NunitoSemiBold, Palette.MutedText), 78, 42);

        _listScroll = new ScrollView { Content = _list, HeightRequest = 292, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        _listPanel = Place(Ui.Panel("guide.list", _listScroll, padding: new Thickness(12, 10)), 24, 70, 290, 322);

        _reader = new VerticalStackLayout { Spacing = 8, Children = { _group, _title, _text } };
        var tipsRow = new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.End, Children = { _legend, _replay, _tips } };
        var inside = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        inside.Add(_reader, 0, 0);
        inside.Add(tipsRow, 0, 1);
        _readerPanel = Place(Ui.Panel("guide.reader", inside, padding: new Thickness(22, 16)), 328, 70, 562, 322);
    }

    private readonly View _back, _heading, _sub, _listPanel, _readerPanel;
    private readonly ScrollView _listScroll;

    protected override bool SupportsPortrait => true;

    /// <summary>Held upright, the topics are a list across the top and the chosen one is read underneath.</summary>
    protected override void ApplyLayout(bool portrait)
    {
        if (portrait)
        {
            Move(_back, 16, 14);
            Move(_heading, 68, 12);
            Move(_sub, 70, 42);
            _listScroll.HeightRequest = 330;
            Move(_listPanel, 16, 76, 380, 362);
            Move(_readerPanel, 16, 452, 380, 430);
        }
        else
        {
            Move(_back, 24, 14);
            Move(_heading, 76, 12);
            Move(_sub, 78, 42);
            _listScroll.HeightRequest = 292;
            Move(_listPanel, 24, 70, 290, 322);
            Move(_readerPanel, 328, 70, 562, 322);
        }
    }

    public override void OnShown(string? argument)
    {
        _fromMenu = argument == "menu";
        _selected = "";
        Refresh();
    }

    /// <summary>Opened from the Menu, Back puts the Menu back (like Settings).</summary>
    public override bool OnBack()
    {
        if (!_fromMenu) return false;
        Host.ShowFarm();
        Host.Go("menu");
        return true;
    }

    private IReadOnlyList<GuideTopic> Topics() =>
        Game.Session?.GuideTopics() ?? Game.Content.Tips.Select(t => new GuideTopic(t.Id, t.Group, t.Title, t.Text, false)).ToList();

    /// <summary>Starts the guided walkthrough again on this farm and goes to the farm to play it.</summary>
    private void Replay()
    {
        var session = Game.Session;
        if (session is null) return;
        Host.Settings.Tips = true; // the walkthrough is part of the tips; asking for it switches them on
        Game.BeginPractice(firstRun: false); // the practice farm, apart from this farm, which waits unchanged
        Host.ShowFarm();
    }

    private void ToggleTips()
    {
        Host.Settings.Tips = !Host.Settings.Tips;
        Refresh();
        Host.Report();
    }

    private void Select(string id)
    {
        _selected = id;
        Refresh();
        Host.Report();
    }

    private void Refresh()
    {
        var topics = Topics();
        if (topics.Count == 0) return;
        if (topics.All(t => t.Id != _selected)) _selected = topics[0].Id;

        _list.Children.Clear();
        foreach (string group in TipService.Groups)
        {
            var inGroup = topics.Where(t => t.Group == group).ToList();
            if (inGroup.Count == 0) continue;
            var heading = Ui.Text(group.ToUpperInvariant(), 11, Fonts.NunitoExtraBold, Palette.MutedText);
            heading.Margin = new Thickness(2, _list.Children.Count == 0 ? 0 : 8, 0, 0);
            _list.Children.Add(heading);
            foreach (var topic in inGroup)
            {
                string id = topic.Id;
                var button = Ui.Button($"guide.topic.{id}", (topic.Seen ? "✓  " : "") + topic.Title, () => Select(id), id == _selected ? ButtonKind.Suggested : ButtonKind.Option, fontSize: 13);
                button.MinimumHeightRequest = 36;
                SemanticProperties.SetDescription(button, $"{topic.Title}{(topic.Seen ? ", seen" : "")}{(id == _selected ? ", selected" : "")}");
                _list.Children.Add(button);
            }
        }

        var current = topics.First(t => t.Id == _selected);
        _group.Text = current.Group.ToUpperInvariant();
        _title.Text = current.Title;
        _text.Text = current.Text;
        _legend.IsVisible = Game.Session is not null;
        _replay.IsVisible = Game.Session is not null && !Game.IsPractice; // the practice belongs to a farm, and is not offered inside itself
        bool on = Host.Settings.Tips;
        _tips.Text = $"Tips while you play: {(on ? "On" : "Off")}";
        _tips.Kind = on ? ButtonKind.Main : ButtonKind.Option;
    }
}
