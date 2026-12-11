using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Engine;
using Simblossom.Engine.Movement;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// The village map (Appendix D "Village map", D2): tap a building or its name tag, the farmer token walks the paths
/// there, then a card says what is there today ("Here today: …" with a Chat button each) and takes you in.
/// </summary>
public sealed class VillageMapScreen : GameScreen
{
    private sealed record PlaceInfo(string Id, string Name, string Blurb, string? Screen, string GoLabel, string? Building, string? Space = null);

    private static readonly PlaceInfo[] Places =
    [
        new("farm", "Your farm", "Home. The fields, the shed and the cottage are waiting.", "farm", "Go home", null),
        new("workshop", "Workshop", "Craft items and upgrade your tools.", "workshop", "Go to workshop", null),
        new("cafe", "Café", "Closed for now. Bring materials and it can reopen.", "cafe", "Help restore it", null),
        new("store", "General store", "Seeds and supplies, and the shopkeeper's news.", "store", "Go to the store", null),
        new("market", "Market square", "Set up your weekend stall.", "marketstall", "Go to market", null),
        new("bus", "Bus stop", "Saturday visitors arrive here once the bus stop is built. It opens when you build it in Buildings & upgrades.", null, "OK", "bus"),
        new("mill", "Mill", "Grinds corn into flour (and, later, bread). It opens when you restore it in Buildings & upgrades.", "workshop:mill", "Go to the mill", "mill"),
        new("inn", "Old Inn", "Boards on the windows. It was the valley's kitchen once.", "innrestore", "Look inside", "inn"),
        new("depot", "Co-op depot", "Neighbours' goods and bigger orders, once the depot is built. It opens when you build it in Buildings & upgrades.", null, "OK", "depot"),
        // 32.6: the forest, the old quarry and the iron mine are places to walk (Phase 32). Enter goes in; the stock and the tool are read from the rules.
        new("forest", "The forest", "Tall trees and quiet paths. Swing an axe at a tree for timber to build with.", null, "Enter", null, "forest"),
        new("quarry", "The old quarry", "A bowl of pale stone with a cliff behind it. Break rock for stone. The Foreman keeps the tool shed here.", null, "Enter", null, "quarry"),
        new("iron_mine", "The iron mine", "A deep crescent of dark rock. Mine ore for iron.", null, "Enter", null, "iron_mine"),
    ];

    private readonly AssetIcon _inn;
    private readonly Border _token;
    private readonly Label _title;
    private readonly Border _card;
    private readonly VerticalStackLayout _cardBody = new() { Spacing = 6 };
    private readonly Dictionary<string, Border> _tags = [];
    private string _here = "farm";
    private bool _walking;
    private int _walkToken;
    /// <summary>The card a Chat was opened from: closing the conversation brings the map back with this card open again.</summary>
    private PlaceInfo? _chatFrom;

    public VillageMapScreen(ScreenHost host) : base("map", host, isPanel: false)
    {
        Place(new AssetIcon("scenes/village_map", 915) { WidthRequest = DesignWidth, HeightRequest = DesignHeight }, 0, 0, DesignWidth, DesignHeight);
        // The Old Inn and its lane lie over the map, boarded up or open.
        _inn = new AssetIcon("scenes/village_inn_closed", 915) { WidthRequest = DesignWidth, HeightRequest = DesignHeight, InputTransparent = true };
        Place(_inn, 0, 0, DesignWidth, DesignHeight);

        _title = Ui.Text("", 13, Fonts.NunitoExtraBold);
        _title.AutomationId = "map.title";
        Place(Ui.Pill("map.titlepill", _title, height: 34), 20, 16);
        Place(Ui.RoundButton("map.close", null, () => Host.ShowFarm(), size: 44, glyph: "×"), 851, 12);
        Place(Ui.Pill("map.hint", Ui.Text("Tap a place to see what's there · walking takes no time", 12, Fonts.NunitoBold, Palette.Page), dark: true, height: 30), 28, 372);

        // Tap areas over the buildings, then the name tags.
        foreach (var place in Places)
        {
            var info = place;
            var box = Boxes.TryGetValue(info.Id, out var b) ? b : null;
            if (box is not null)
            {
                var area = new BoxView { Color = Colors.Transparent, AutomationId = $"map.building.{info.Id}" };
                area.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Visit(info)) });
                Place(area, box[0], box[1], box[2], box[3]);
            }
        }

        foreach (var place in Places)
        {
            var info = place;
            var (lx, ly) = LabelAt(info.Id);
            var name = Ui.Text(info.Name, 12, Fonts.NunitoExtraBold);
            var tag = Ui.Pill($"map.tag.{info.Id}", name, onTap: () => Visit(info), height: 30);
            _tags[info.Id] = tag;
            Place(tag, lx - 40, ly - 15);
        }

        _token = new Border
        {
            AutomationId = "map.token",
            WidthRequest = 30,
            HeightRequest = 30,
            BackgroundColor = Palette.Butter,
            Stroke = new SolidColorBrush(Palette.DarkInk),
            StrokeThickness = 2,
            StrokeShape = new Ellipse(),
            Content = new AssetIcon("portraits/farmer_default", 26) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
            InputTransparent = true,
        };
        SemanticProperties.SetDescription(_token, "You are here");
        Place(_token, 0, 0, 30, 30);

        _card = Ui.Panel("map.card", _cardBody, padding: new Thickness(16, 12));
        _card.IsVisible = false;
        Place(_card, 600, 60, 290, 300);

    }

    private static readonly Dictionary<string, double[]> Boxes = LoadBoxes();

    private static Dictionary<string, double[]> LoadBoxes()
    {
        // The design's building rectangles (content/village-layout.json), in map units.
        return new Dictionary<string, double[]>(StringComparer.Ordinal)
        {
            ["farm"] = [86.2, 137.9, 127.7, 162.1],
            ["workshop"] = [273.0, 94.1, 90.0, 89.9],
            ["cafe"] = [414.8, 48.2, 106.5, 101.8],
            ["store"] = [540.6, 72.1, 106.7, 159.9],
            ["market"] = [398.0, 258.6, 108.1, 85.4],
            ["bus"] = [226.4, 330.2, 71.3, 67.8],
            ["mill"] = [730.0, 60.0, 112.0, 152.0],
            ["depot"] = [757.8, 290.0, 100.3, 86.0],
            ["inn"] = [318.0, 10.0, 100.0, 82.0],
        };
    }

    private static (double X, double Y) LabelAt(string id)
    {
        var p = VillagePaths.Position(id);
        return (p.X, p.Y);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        if (session is null) return;
        var date = session.State.Date;
        _title.Text = $"Village · {date.Weekday.ToString()[..3]}, Day {date.Day}";
        _card.IsVisible = false;
        _chatFrom = null;
        // P20: a token walk that was still going when the map was closed must not finish later and move the token (or open a card) on this visit.
        _walkToken++;
        this.AbortAnimation("mapwalk");
        _walking = false;

        if (argument is { Length: > 0 }) _here = argument;
        MoveTokenTo(_here);
        RefreshTags();
    }

    /// <summary>
    /// Back from a conversation opened with a card's Chat button: the same card opens again, rebuilt (that chat now says Chatted), so the
    /// others there can be talked to without tapping the place each time. Back from anywhere else shows the map afresh, as before.
    /// </summary>
    public override void OnReturned()
    {
        var reopen = _chatFrom;
        OnShown(null);
        if (reopen is not null && reopen.Id == _here) ShowCard(reopen);
    }

    public override bool OnBack()
    {
        if (!_card.IsVisible) return false;
        _card.IsVisible = false;
        Host.Report();
        return true;
    }

    private void RefreshTags()
    {
        var session = Game.Session;
        if (session is null) return;
        _inn.Key = session.State.Level("inn") >= 2 ? "scenes/village_inn_open" : "scenes/village_inn_closed";
        foreach (var info in Places)
        {
            bool closed = info.Building is not null && session.State.Level(info.Building) < 2;
            var tag = _tags[info.Id];
            tag.StrokeDashArray = closed ? new DoubleCollection { 3, 2 } : null;
            tag.BackgroundColor = closed ? Palette.PageShade : Palette.Page;
            if (tag.Content is Label label) label.Text = closed ? $"{info.Name} · {(info.Id == "inn" ? "boarded up" : "closed")}" : info.Name;
        }
    }

    private void MoveTokenTo(string place)
    {
        var p = VillagePaths.Position(place);
        AbsoluteLayout.SetLayoutBounds(_token, new Rect(p.X - 15, p.Y - 44, 30, 30));
    }

    private void Visit(PlaceInfo info)
    {
        if (_walking) return;
        _card.IsVisible = false;
        var route = VillagePaths.Route(_here, info.Id);
        if (route.Count < 2 || Host.Settings.ReducedEffects)
        {
            _here = info.Id;
            MoveTokenTo(_here);
            ShowCard(info);
            return;
        }

        _walking = true;
        int token = ++_walkToken;
        double total = VillagePaths.Length(route);
        int millis = (int)Math.Clamp(total * 2.2, 400, 1600);
        var animation = new Animation(t =>
        {
            double at = t * total, walked = 0;
            for (int i = 1; i < route.Count; i++)
            {
                double seg = VillagePaths.Length([route[i - 1], route[i]]);
                if (walked + seg >= at || i == route.Count - 1)
                {
                    double f = seg <= 0 ? 1 : Math.Clamp((at - walked) / seg, 0, 1);
                    double x = route[i - 1].X + (route[i].X - route[i - 1].X) * f;
                    double y = route[i - 1].Y + (route[i].Y - route[i - 1].Y) * f;
                    AbsoluteLayout.SetLayoutBounds(_token, new Rect(x - 15, y - 44, 30, 30));
                    break;
                }
                walked += seg;
            }
        });
        animation.Commit(this, "mapwalk", 16, (uint)millis, Easing.CubicInOut, (_, _) =>
        {
            if (token != _walkToken) return;
            _walking = false;
            _here = info.Id;
            MoveTokenTo(_here);
            ShowCard(info);
        });
    }

    /// <summary>Enter is the engine's command (it checks the chapter and the practice farm); only when it says yes does the walking screen open.</summary>
    private void EnterSpace(string spaceId)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new Simblossom.Contracts.EnterSpace(spaceId));
        if (!result.Ok)
        {
            Host.Toast(result.Reason ?? "You can't go in just now.");
            return;
        }
        _card.IsVisible = false;
        Host.Go("space:" + spaceId);
    }

    private void ShowCard(PlaceInfo info)
    {
        var session = Game.Session;
        if (session is null) return;

        bool closed = info.Building is not null && session.State.Level(info.Building) < 2;
        _cardBody.Children.Clear();

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var heading = Ui.Heading(info.Name, 19);
        heading.AutomationId = "map.card.title";
        header.Add(heading, 0);
        header.Add(Ui.RoundButton("map.card.close", null, () => { _card.IsVisible = false; Host.Report(); }, size: 34, glyph: "×"), 1);
        _cardBody.Children.Add(header);

        var blurb = Ui.Text(info.Blurb, 12.5, Fonts.NunitoSemiBold, Palette.MutedText);
        blurb.AutomationId = "map.card.text";
        _cardBody.Children.Add(blurb);
        if (info.Id == "cafe" && session.State.Level("cafe") >= 2) blurb.Text = "Open for business. The smell of toast drifts down the lane.";
        if (info.Id == "inn" && !closed) blurb.Text = "The range is lit again. The board by the door has its requests.";
        if (info.Id == "market") blurb.Text = session.State.Date.IsMarketDay ? "The market is open today. Set up your stall." : "The market opens on Saturday and Sunday. You can set up the stall any day.";
        if (info.Id == "store") blurb.Text = session.State.Date.IsStoreBuyingDay ? "Seeds and supplies, and the shopkeeper's news. The store buys produce today." : "Seeds and supplies. The store buys produce on weekdays only.";

        // 32.6: a place to walk: what is left today, what a swing costs, and what it needs.
        GatherRow? walkRow = info.Space is { } walkId ? session.GatherPlaces().FirstOrDefault(r => r.Id == walkId) : null;
        if (walkRow is not null)
        {
            string status = walkRow.Open ? $"{GatherPresenter.LeftWords(walkRow.Left, walkRow.PerDay)} · {GatherPresenter.CostWords(walkRow.Cost)}" : walkRow.Closed ?? "Not open yet.";
            var stock = Ui.Text(status, 12, Fonts.NunitoExtraBold, Palette.SageDeep);
            stock.AutomationId = "map.card.stock";
            _cardBody.Children.Add(stock);
            if (walkRow.Open && session.GatherToolHint(walkRow.Id) is { } needs)
            {
                var hint = Ui.Text(needs, 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
                hint.AutomationId = "map.card.toolhint";
                _cardBody.Children.Add(hint);
            }
        }

        var here = session.BuildVillage().Residents.Where(r => r.HereToday && r.PlaceKey == info.Id).ToList();
        if (here.Count > 0)
        {
            _cardBody.Children.Add(Ui.Text("Here today", 11.5, Fonts.NunitoExtraBold, Palette.SageDeep));
            // A few fit on the card; the whole village (a meeting day) scrolls.
            var list = new VerticalStackLayout { Spacing = 6 };
            _cardBody.Children.Add(here.Count > 3 ? new ScrollView { Content = list, HeightRequest = 104 } : list);
            foreach (var r in here)
            {
                var resident = r;
                var row = new Grid { ColumnSpacing = 8 };
                row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                row.Add(new AssetIcon(resident.Portrait, 30) { VerticalOptions = LayoutOptions.Center }, 0);
                var name = Ui.Text($"{resident.Name} · {resident.HeartWords}", 12, Fonts.NunitoBold);
                name.VerticalOptions = LayoutOptions.Center;
                name.AutomationId = $"map.card.resident.{resident.Id}";
                row.Add(name, 1);
                var chat = Ui.Button($"map.card.chat.{resident.Id}", resident.ChattedToday ? "Chatted" : "Chat", () => { _chatFrom = info; Host.Go($"resident:{resident.Id}"); }, resident.ChattedToday ? ButtonKind.NotYet : ButtonKind.Option, fontSize: 12);
                chat.MinimumHeightRequest = 36;
                row.Add(Ui.Flat(chat), 2);
                list.Children.Add(row);
            }
        }

        // The inn can be looked into while it is still shut: that is where it is restored.
        bool inside = closed && info.Id != "inn";
        string? screen = inside ? null : info.Screen;
        string goLabel = inside ? "OK" : info.GoLabel;
        if (!closed && info.Id == "inn")
        {
            screen = "inn";
            goLabel = "See the board";
        }
        if (!closed && info.Id == "depot")
        {
            // The depot: the Chapter 5 meeting, otherwise just a look.
            if (session.Chapter == 5 && !Simblossom.Domain.Story.StoryService.Seen(session.State, "ch5_meeting"))
            {
                screen = "scene:ch5_meeting";
                goLabel = "Go to the meeting";
                blurb.Text = "The neighbours are waiting at the depot. They have something to tell you.";
            }
            else
            {
                screen = null;
                goLabel = "OK";
                blurb.Text = session.MeetingToday
                    ? "Meeting day at the co-op hall. Everyone is here."
                    : "The depot is open. The village's orders go out from here.";
            }
        }
        Action? enter = null;
        if (walkRow is not null)
        {
            screen = null;
            goLabel = walkRow.Open ? info.GoLabel : "OK";
            if (walkRow.Open) enter = () => EnterSpace(info.Space!);
        }
        var go = Ui.Button("map.card.go", goLabel, () =>
        {
            if (enter is not null) enter();
            else if (screen is null) { _card.IsVisible = false; Host.Report(); }
            else Host.Go(screen);
        }, screen is null && enter is null ? ButtonKind.Option : ButtonKind.Main);
        _cardBody.Children.Add(go);

        // The card sits on the side away from the place it describes, so the place stays in view.
        AbsoluteLayout.SetLayoutBounds(_card, new Rect(VillagePaths.Position(info.Id).X > 457 ? 24 : 600, 60, 290, 300));
        _card.IsVisible = true;
        Host.Report();
    }
}
