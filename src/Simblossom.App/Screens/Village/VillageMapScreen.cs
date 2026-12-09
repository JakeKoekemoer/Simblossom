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
    private sealed record PlaceInfo(string Id, string Name, string Blurb, string? Screen, string GoLabel, string? Building);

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
    ];

    private readonly AssetIcon _inn;
    private readonly Border _token;
    private readonly Label _title;
    private readonly Border _card;
    private readonly VerticalStackLayout _cardBody = new() { Spacing = 6 };
    private readonly Dictionary<string, Border> _tags = [];
    private readonly Dictionary<string, (Border Tag, string Name)> _gatherTags = [];

    /// <summary>Id, name and centre of each gathering place on the map, in map units.</summary>
    private static readonly (string Id, string Name, double X, double Y)[] GatherSpots =
    [
        ("forest", "The forest", 575, 42),
        ("quarry", "Old quarry", 655, 372),
        ("iron_mine", "Iron mine", 850, 262),
    ];
    private string _here = "farm";
    private bool _walking;
    private int _walkToken;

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

        // P30.33: three places to gather, in the empty parts of the map.
        foreach (var (id, name, x, y) in GatherSpots)
        {
            string gatherId = id;
            var tag = Ui.Pill($"map.gather.{id}", Row(6, new AssetIcon(Screens.Village.GatherPanel.ArtFor(id), 22), Ui.Text(name, 12, Fonts.NunitoExtraBold)), onTap: () => Host.Go($"gather:{gatherId}"), height: 30);
            SemanticProperties.SetDescription(tag, $"{name}. Gather materials.");
            _gatherTags[id] = (tag, name);
            Place(tag, x - 50, y - 15);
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

        BuildBench();
    }

    // ---- the market square bench (SB-30) ----

    /// <summary>Where the bench stands on the map, in map units (beside the market square).</summary>
    private const double BenchX = 540, BenchY = 322;

    private Border _benchTag = null!, _benchBar = null!, _thoughtCard = null!;
    private UiButton _benchGetUp = null!;
    private Label _benchRestLabel = null!, _thoughtLabel = null!;
    private Grid _benchBarHost = null!;
    private Border _robin = null!;
    private AssetIcon _robinIcon = null!;
    private IDispatcherTimer? _benchTimer;
    private DateTime _benchLast;

    private void BuildBench()
    {
        _benchTag = Ui.Pill("village.bench", Row(6, new AssetIcon("props/bench", 22), Ui.Text("Bench", 12, Fonts.NunitoExtraBold)), onTap: SitOnBench, height: 30);
        SemanticProperties.SetDescription(_benchTag, "Bench in the market square. Sit and rest.");
        Place(_benchTag, BenchX - 38, BenchY - 15);

        _benchRestLabel = Ui.Text("Resting", 11.5, Fonts.NunitoBold);
        _benchBarHost = new Grid { VerticalOptions = LayoutOptions.Center };
        _benchBar = Ui.Pill("village.bench.bar", Row(8, _benchRestLabel, _benchBarHost), height: 26);
        _benchBar.IsVisible = false;
        Place(_benchBar, 330, 16);

        _benchGetUp = Ui.Button("village.bench.getup", "Get up", GetUp, ButtonKind.Option);
        _benchGetUp.IsVisible = false;
        Place(_benchGetUp, 392, 352, 132);

        _thoughtLabel = Ui.Text("", 14, Fonts.FrauncesItalic);
        _thoughtLabel.HorizontalTextAlignment = TextAlignment.Center;
        _thoughtCard = Ui.Panel("village.bench.thought", _thoughtLabel, radius: 18, padding: new Thickness(14, 8));
        _thoughtCard.IsVisible = false;
        _thoughtCard.InputTransparent = true;
        Place(_thoughtCard, 300, 250, 320);

        // The robin, the only visitor the square bench gets: tap it and it is written in the Journal's Visitors page.
        _robinIcon = new AssetIcon("props/visitor_robin_a", 40);
        _robin = new Border { AutomationId = "village.bench.visitor", WidthRequest = 44, HeightRequest = 44, BackgroundColor = Colors.Transparent, StrokeThickness = 0, Content = _robinIcon, IsVisible = false };
        _robin.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Game.Session?.Execute(new TapVisitor())) });
        SemanticProperties.SetDescription(_robin, "A robin on the bench. Tap it.");
        Place(_robin, BenchX, BenchY - 50, 44, 44);
    }

    private void SitOnBench()
    {
        var session = Game.Session;
        if (session is null) return;
        _card.IsVisible = false;
        if (!session.Execute(new Sit(Simblossom.Engine.GameSession.VillageBench)).Ok) return;
        _benchLast = DateTime.UtcNow;
        _benchTimer ??= CreateBenchTimer();
        _benchTimer.Start();
        RefreshBench();
    }

    private IDispatcherTimer CreateBenchTimer()
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(50);
        timer.Tick += (_, _) =>
        {
            var session = Game.Session;
            var now = DateTime.UtcNow;
            double dt = Math.Min((now - _benchLast).TotalSeconds, 0.25);
            _benchLast = now;
            if (session is null) return;
            session.Tick(TimeSpan.FromSeconds(dt));
            RefreshBench();
        };
        return timer;
    }

    private void GetUp()
    {
        Game.Session?.Execute(new StandUp());
        RefreshBench();
    }

    /// <summary>Draws the bench scene from the engine's clock: the bar, the thought, the robin; hides the tags while sitting.</summary>
    private void RefreshBench()
    {
        var session = Game.Session;
        var view = session?.Bench;
        bool sitting = view is { BenchId: Simblossom.Engine.GameSession.VillageBench };
        _benchBar.IsVisible = _benchGetUp.IsVisible = sitting;
        foreach (var tag in _tags.Values) tag.IsVisible = !sitting;
        if (!sitting || session is null || view is null)
        {
            _thoughtCard.IsVisible = _robin.IsVisible = false;
            _benchTimer?.Stop();
            return;
        }

        var hud = session.Snapshot.Hud;
        _benchRestLabel.Text = BenchPresenter.RestWords(view.Full);
        _benchBarHost.Children.Clear();
        _benchBarHost.Children.Add(Ui.Bar(hud.Stamina / (double)Math.Max(1, hud.StaminaMax), Palette.Sage, 70, 8));

        if (view.ThoughtText is { } text)
        {
            if (_thoughtLabel.Text != text)
            {
                _thoughtLabel.Text = text;
                _thoughtCard.Opacity = Host.Settings.ReducedEffects ? 1 : 0;
                if (!Host.Settings.ReducedEffects) _thoughtCard.Animate("thoughtfade", d => _thoughtCard.Opacity = d, 0, 1, 16, 300, Easing.Linear);
            }
            _thoughtCard.IsVisible = true;
        }
        else
        {
            _thoughtCard.IsVisible = false;
            _thoughtLabel.Text = "";
        }

        if (view.VisitorId is { } visitor && Game.Layout.BenchPlace is { } place)
        {
            var cottage = Game.Layout.Bench;
            var pose = VisitorMotion.Pose(visitor, place, cottage, cottage, view.VisitorAge, view.VisitorReacting, Host.Settings.ReducedEffects);
            // The same offsets from the seat as at the cottage bench, drawn at this bench.
            double x = BenchX + (pose.X - cottage.X), y = BenchY - 20 + (pose.Y - cottage.Y);
            AbsoluteLayout.SetLayoutBounds(_robin, new Rect(x - 22, y - 40, 44, 44));
            _robinIcon.Key = "props/visitor_" + visitor + (pose.Frame == 0 ? "_a" : "_b");
            _robin.Opacity = pose.Alpha;
            _robin.IsVisible = true;
        }
        else _robin.IsVisible = false;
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
        foreach (var row in session.GatherPlaces())
            if (_gatherTags.TryGetValue(row.Id, out var gatherTag)) SemanticProperties.SetDescription(gatherTag.Tag, GatherPresenter.TagDescription(row));
        _card.IsVisible = false;
        // P20: a token walk that was still going when the map was closed must not finish later and move the token (or open a card) on this visit.
        _walkToken++;
        this.AbortAnimation("mapwalk");
        _walking = false;

        if (argument is { Length: > 0 }) _here = argument;
        RefreshBench();
        MoveTokenTo(_here);
        RefreshTags();
    }

    public override bool OnBack()
    {
        if (Game.Session?.Bench is { BenchId: Simblossom.Engine.GameSession.VillageBench })
        {
            GetUp();
            return true;
        }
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
                var chat = Ui.Button($"map.card.chat.{resident.Id}", resident.ChattedToday ? "Chatted" : "Chat", () => Host.Go($"resident:{resident.Id}"), resident.ChattedToday ? ButtonKind.NotYet : ButtonKind.Option, fontSize: 12);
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
        var go = Ui.Button("map.card.go", goLabel, () =>
        {
            if (screen is null) { _card.IsVisible = false; Host.Report(); }
            else Host.Go(screen);
        }, screen is null ? ButtonKind.Option : ButtonKind.Main);
        _cardBody.Children.Add(go);

        // The card sits on the side away from the place it describes, so the place stays in view.
        AbsoluteLayout.SetLayoutBounds(_card, new Rect(VillagePaths.Position(info.Id).X > 457 ? 24 : 600, 60, 290, 300));
        _card.IsVisible = true;
        Host.Report();
    }
}
