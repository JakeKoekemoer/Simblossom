using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Village;

/// <summary>"Market stall" (Appendix D): what to sell, and at what price. "Open the stall" runs the market day.</summary>
public sealed class MarketStallScreen : GameScreen
{
    private readonly Label _title, _preference, _priceNote, _upgradeNote, _footer;
    private readonly VerticalStackLayout _spaces = new() { Spacing = 6 };
    private readonly Dictionary<StallPrice, UiButton> _priceButtons = [];
    private readonly UiButton _open;
    private readonly Border _picker;
    private readonly FlexLayout _pickerGrid = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start, Padding = new Thickness(2, 4) };

    public MarketStallScreen(ScreenHost host) : base("marketstall", host, isPanel: false)
    {
        Place(Ui.RoundButton("stall.back", null, () => Host.Go("map"), size: 44, glyph: "‹"), 16, 12);
        _title = Ui.Heading("Market square", 21);
        _title.AutomationId = "stall.title";
        Place(_title, 72, 20);

        _preference = Ui.Text("", 12.5, Fonts.NunitoExtraBold);
        _preference.AutomationId = "stall.preference";
        _preference.VerticalOptions = LayoutOptions.Center;
        // P22.6: the "?" opens the Field guide page on what the crowd wants and where each kind of goods comes from.
        Place(Row(6, Ui.Pill("stall.preferencepill", _preference, height: 32),
            Ui.RoundButton("market.crowd.help", null, () => Host.Go("guide:article.crowd"), size: 32, glyph: "?")), 560, 16);

        var left = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { Ui.Heading("Your stall", 17), new ScrollView { Content = _spaces, HeightRequest = 268, VerticalScrollBarVisibility = ScrollBarVisibility.Never } },
        };
        Place(Ui.Panel("stall.left", left, padding: new Thickness(16, 10)), 20, 62, 440, 336);

        _priceNote = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        _priceNote.AutomationId = "stall.pricenote";
        _upgradeNote = Ui.Text("", 11.5, Fonts.NunitoBold, Palette.MutedText);
        _upgradeNote.AutomationId = "stall.upgradenote";
        _footer = Ui.Text("Unsold produce goes back to the shed", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _footer.HorizontalTextAlignment = TextAlignment.Center;
        _open = Ui.Button("stall.open", "Open the stall", OpenStall, ButtonKind.Main);

        var prices = new HorizontalStackLayout { Spacing = 6 };
        foreach (var setting in new[] { StallPrice.Low, StallPrice.Fair, StallPrice.High })
        {
            var captured = setting;
            var button = Ui.Button($"stall.price.{setting.ToString().ToLowerInvariant()}", setting.ToString(), () => SetPrice(captured), fontSize: 13);
            button.WidthRequest = 76;
            _priceButtons[setting] = button;
            prices.Children.Add(button);
        }

        var right = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Heading("Prices", 17),
                prices,
                _priceNote,
                _upgradeNote,
                Ui.Button("stall.upgrades", "Upgrades", () => Host.Go("upgrades:stall"), fontSize: 13),
                _open,
                _footer,
            },
        };
        Place(Ui.Panel("stall.right", right, padding: new Thickness(16, 10)), 480, 62, 414, 336);

        _picker = Ui.Panel("stall.picker", new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Heading("Put something out", 18),
                Ui.Text("Tap what to put on the stall.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText),
                new ScrollView { Content = _pickerGrid, HeightRequest = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
                Ui.Button("stall.picker.cancel", "Cancel", () => { _picker.IsVisible = false; Host.Report(); }),
            },
        }, padding: new Thickness(18, 12));
        _picker.IsVisible = false;
        Place(_picker, 220, 48, 480, 310);
    }

    public override void OnShown(string? argument)
    {
        _picker.IsVisible = false;
        Refresh();
    }

    public override bool OnBack()
    {
        if (!_picker.IsVisible) return false;
        _picker.IsVisible = false;
        Host.Report();
        return true;
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var stall = session.BuildStall();

        _title.Text = $"Market square · {stall.Weekday}";
        _preference.Text = stall.PreferenceWords;
        _priceNote.Text = stall.PriceNote + (Simblossom.Contracts.CharmPricing.Hint(session.Snapshot.Hud.Charm) is { } charmHint ? "\n" + charmHint : "");
        _upgradeNote.Text = stall.UpgradeNote;
        foreach (var (setting, button) in _priceButtons) button.Kind = setting == stall.Price ? ButtonKind.Suggested : ButtonKind.Option;

        _spaces.Children.Clear();
        for (int i = 0; i < stall.Spaces; i++)
        {
            int fishIndex = i - stall.Stacks.Count;
            if (i >= stall.Stacks.Count && fishIndex < stall.FishList.Count)
            {
                var fish = stall.FishList[fishIndex];
                _spaces.Children.Add(SpaceRow($"stall.space{i}", null, null, $"{fish.Name} · {fish.LengthCm} cm · {fish.MarketPrice} each", "", true,
                    () => Do(new StallTakeFish(fish.Index)), new FishArtView(fish, 24)));
            }
            else if (i < stall.Stacks.Count)
            {
                var stack = stall.Stacks[i];
                _spaces.Children.Add(SpaceRow($"stall.space{i}", ItemArt.Icon(stack.ItemId), ItemArt.QualityIcon(stack.Quality),
                    $"{stack.Name} ×{stack.Quantity} · {stack.SellValue} each", $"{stack.Quality}", true,
                    () => Do(new StallTake(stack.ItemId, stack.Quality))));
            }
            else
            {
                _spaces.Children.Add(SpaceRow($"stall.space{i}", null, null, "Empty space · tap to add", "", false, OpenPicker));
            }
        }

        bool ready = stall.MarketDay && !stall.OpenedToday && stall.Stacks.Count > 0;
        _open.Kind = ready ? ButtonKind.Main : ButtonKind.NotYet;
        _open.Text = stall.OpenedToday ? "Stall closed for today" : "Open the stall";
        Host.Report();
    }

    private static Border SpaceRow(string id, string? icon, string? qualityIcon, string text, string quality, bool filled, Action onTap, View? art = null)
    {
        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition(32));
        row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        if (art is not null) { art.VerticalOptions = LayoutOptions.Center; row.Add(art, 0); }
        else if (icon is not null) row.Add(new AssetIcon(icon, 30) { VerticalOptions = LayoutOptions.Center }, 0);
        else text = "+   " + text;
        var label = Ui.Text(text, 13, filled ? Fonts.NunitoExtraBold : Fonts.NunitoSemiBold, filled ? Palette.Text : Palette.MutedText);
        label.VerticalOptions = LayoutOptions.Center;
        label.LineBreakMode = LineBreakMode.TailTruncation;
        row.Add(label, 1);
        if (qualityIcon is not null)
            row.Add(Row(4, new AssetIcon(qualityIcon, 16), Ui.Text(quality, 11, Fonts.NunitoBold, Palette.MutedText)), 2);

        var border = new Border
        {
            AutomationId = id,
            HeightRequest = 44,
            Padding = new Thickness(10, 0),
            BackgroundColor = filled ? Palette.FreshTint : Palette.Page,
            Stroke = new SolidColorBrush(Palette.OptionBorder),
            StrokeThickness = 1.5,
            StrokeDashArray = filled ? null : new DoubleCollection { 3, 2 },
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = row,
        };
        SemanticProperties.SetDescription(border, text);
        border.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return border;
    }

    private void OpenPicker()
    {
        var session = Game.Session;
        if (session is null) return;

        _pickerGrid.Children.Clear();
        var inv = session.Snapshot.Inventory;
        var stacks = inv.Satchel.Concat(inv.Storage)
            .Where(s => s.Kind is "Produce" or "Gathered" or "Crafted")
            .GroupBy(s => (s.ItemId, s.Quality))
            .Select(g => g.First() with { Quantity = g.Sum(x => x.Quantity) })
            .ToList();
        var fishToPick = inv.FishList.Where(f => f.Where != Simblossom.Contracts.FishWhere.Stall).ToList();
        if (stacks.Count == 0 && fishToPick.Count == 0)
        {
            Host.Toast("You have nothing to sell yet. Harvest something first.");
            return;
        }

        foreach (var stack in stacks)
        {
            var captured = stack;
            _pickerGrid.Children.Add(ItemArt.StackTile($"stall.pick.{stack.ItemId}.{stack.Quality}".ToLowerInvariant(), stack, false, () =>
            {
                _picker.IsVisible = false;
                Do(new StallPut(captured.ItemId, captured.Quality, captured.Quantity));
            }));
        }
        foreach (var fish in fishToPick)
        {
            var captured = fish;
            _pickerGrid.Children.Add(ItemArt.FishTile($"stall.pickfish.{fish.Index}", fish, false, () =>
            {
                _picker.IsVisible = false;
                Do(new StallPutFish(captured.Index));
            }));
        }
        _picker.IsVisible = true;
        Host.Report();
    }

    private void SetPrice(StallPrice price) => Do(new SetStallPrice(price));

    private void Do(ICommand command)
    {
        var result = Game.Session?.Execute(command);
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }

    private void OpenStall()
    {
        var session = Game.Session;
        if (session is null) return;

        MarketReport? report = null;
        void Listen(IGameEvent e)
        {
            if (e is MarketOpened opened) report = opened.Report;
        }

        session.EventRaised += Listen;
        CommandResult result;
        try
        {
            result = session.Execute(new OpenStall());
        }
        finally
        {
            session.EventRaised -= Listen;
        }

        if (!result.Ok)
        {
            Host.Toast(result.Reason ?? "The stall can't open right now.");
            return;
        }
        Game.LastMarket = report;
        Host.Go("marketscene");
    }
}

/// <summary>
/// The market scene (Appendix B10 step 5): a ~30 s playback of the day that has already been worked out. Visitors
/// walk to the stall and buy, with the item and a coin pop; the stacks count down. It never changes the result.
/// </summary>
public sealed class MarketSceneScreen : GameScreen
{
    private int SceneMillis => Game.Content.Rules.Presentation.MarketSceneMs;
    private readonly AbsoluteLayout _stage = new() { WidthRequest = DesignWidth, HeightRequest = DesignHeight, InputTransparent = true };
    private readonly Label _caption = Ui.Text("", 13, Fonts.NunitoExtraBold, Palette.Page);
    private readonly Label _tally = Ui.Text("", 13, Fonts.NunitoExtraBold, Palette.Page);
    private readonly Dictionary<string, Label> _counts = [];
    private readonly HorizontalStackLayout _counters = new() { Spacing = 8 };
    private int _run;
    private int _earned;

    public MarketSceneScreen(ScreenHost host) : base("marketscene", host, isPanel: false)
    {
        var backdrop = new Image
        {
            Source = ImageSource.FromStream(() => Ui.Catalog?.OpenRaster("scenes/market_square") ?? Stream.Null),
            Aspect = Aspect.AspectFill,
            InputTransparent = true,
        };
        Children.Insert(1, backdrop);

        Place(_stage, 0, 0, DesignWidth, DesignHeight);
        Place(Ui.Pill("marketscene.caption", _caption, dark: true, height: 34), 20, 16);
        Place(Ui.Pill("marketscene.tally", Row(6, new AssetIcon("ui/icons/coins", 18), _tally), dark: true, height: 34), 320, 16);
        Place(Ui.Button("marketscene.skip", "Skip", Finish, ButtonKind.Option, fontSize: 14), 786, 12);
        Place(Ui.Panel("marketscene.stall", _counters, padding: new Thickness(14, 8)), 120, 340, 680, 58);
    }

    public override void OnShown(string? argument)
    {
        var report = Game.LastMarket;
        int run = ++_run;
        _stage.Children.Clear();
        _counters.Children.Clear();
        _counts.Clear();
        _earned = 0;
        _tally.Text = "0";
        if (report is null)
        {
            Host.Go("marketresults");
            return;
        }

        _caption.Text = $"{report.PreferenceWords} · {report.Visitors} visitors";
        foreach (var row in report.Rows)
        {
            string key = $"{row.ItemId}.{row.Quality}";
            var count = Ui.Text($"×{row.Offered}", 12.5, Fonts.NunitoExtraBold);
            count.AutomationId = $"marketscene.count.{key}".ToLowerInvariant();
            _counts[key] = count;
            _counters.Children.Add(Row(4, new AssetIcon(ItemArt.Icon(row.ItemId), 26), count));
        }

        if (Host.Settings.ReducedEffects || report.Sales.Count == 0)
        {
            // Reduced effects: a quiet summary instead of the walking crowd.
            _tally.Text = $"{report.Takings}";
            _caption.Text = $"{report.Visitors} visitors came by · {report.Sales.Count} sales";
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(report.Sales.Count == 0 ? 1500 : 3000), () =>
            {
                if (run == _run) Finish();
            });
            return;
        }

        int n = report.Sales.Count;
        for (int i = 0; i < n; i++)
        {
            var sale = report.Sales[i];
            int index = i;
            int at = (int)((i + 0.3) / n * SceneMillis);
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(at), () =>
            {
                if (run == _run) Visit(sale, index, run);
            });
        }
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(SceneMillis + 2200), () =>
        {
            if (run == _run) Finish();
        });
    }

    public override bool OnBack()
    {
        Finish();
        return true;
    }

    private void Finish()
    {
        _run++;
        Host.Go("marketresults");
    }

    private static Simblossom.Domain.State.FarmerLook LookFor(int visitor)
    {
        string[] faces = ["woman", "man", "nb"];
        return new FarmerLook(
            Skin: visitor % 5,
            Face: faces[visitor % 3],
            HairStyle: DollLayers.HairStyles[visitor % DollLayers.HairStyles.Length].Id,
            HairColor: (visitor * 2) % DollLayers.HairColours.Length,
            Top: DollLayers.Tops[(visitor * 3) % DollLayers.Tops.Length].Id,
            Legs: DollLayers.Bottoms[visitor % DollLayers.Bottoms.Length].Id,
            Shoes: DollLayers.Shoes[visitor % DollLayers.Shoes.Length].Id,
            Hat: DollLayers.Hats[(visitor * 2) % DollLayers.Hats.Length].Id);
    }

    private async void Visit(MarketSaleRow sale, int index, int run)
    {
        double y = 250 + (index % 3) * 18;
        double stopX = 330 + (index % 5) * 34;
        var doll = new DollView(LookFor(sale.Visitor), 46, 74) { TranslationX = -60, TranslationY = y };
        AbsoluteLayout.SetLayoutBounds(doll, new Rect(0, 0, 46, 74));
        _stage.Children.Add(doll);

        await doll.TranslateToAsync(stopX, y, 1300, Easing.CubicOut);
        if (run != _run) return;

        // The purchase: the item rises with a coin pop, and the stack counts down.
        var pop = new HorizontalStackLayout { Spacing = 3, TranslationX = stopX - 6, TranslationY = y - 26, InputTransparent = true };
        pop.Children.Add(new AssetIcon(ItemArt.Icon(sale.ItemId), 24));
        pop.Children.Add(new Label { Text = $"+{sale.Price}", FontFamily = Fonts.NunitoExtraBold, FontSize = 15 * Ui.TextScale, TextColor = Palette.DarkInk, VerticalOptions = LayoutOptions.Center });
        AbsoluteLayout.SetLayoutBounds(pop, new Rect(0, 0, 90, 30));
        _stage.Children.Add(pop);
        _earned += sale.Price;
        _tally.Text = $"{_earned}";
        if (_counts.TryGetValue($"{sale.ItemId}.{sale.Quality}", out var count) && int.TryParse(count.Text.TrimStart('×'), out int left))
            count.Text = $"×{Math.Max(0, left - 1)}";

        _ = pop.TranslateToAsync(stopX - 6, y - 56, 900, Easing.CubicOut);
        await pop.FadeToAsync(0, 900);
        _stage.Children.Remove(pop);

        await doll.TranslateToAsync(DesignWidth + 60, y, 1800, Easing.CubicIn);
        _stage.Children.Remove(doll);
    }
}

/// <summary>"Market day results" (Appendix D): the takings, where the unsold produce went, and a moment with a regular.</summary>
public sealed class MarketResultsScreen : GameScreen
{
    private readonly Label _title, _subtitle, _total, _wentBack, _best, _quote;
    private readonly VerticalStackLayout _rows = new() { Spacing = 4 };
    private readonly VerticalStackLayout _regular = new() { Spacing = 6 };
    private UiButton? _chat;

    public MarketResultsScreen(ScreenHost host) : base("marketresults", host, isPanel: false)
    {
        var backdrop = new Image
        {
            Source = ImageSource.FromStream(() => Ui.Catalog?.OpenRaster("scenes/market_square") ?? Stream.Null),
            Aspect = Aspect.AspectFill,
            Opacity = 0.55,
            InputTransparent = true,
        };
        Children.Insert(1, backdrop);

        _title = Ui.Heading("Market closed", 24);
        _title.AutomationId = "results.title";
        _subtitle = Ui.Text("", 13, Fonts.NunitoBold, Palette.MutedText);
        _subtitle.AutomationId = "results.subtitle";
        _total = Ui.Text("", 16, Fonts.NunitoExtraBold);
        _total.AutomationId = "results.total";
        _wentBack = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        _wentBack.AutomationId = "results.wentback";
        _best = Ui.Text("", 12, Fonts.NunitoBold);
        _best.AutomationId = "results.best";
        _quote = Ui.Text("", 12.5, Fonts.NunitoSemiBold);
        _quote.AutomationId = "results.quote";

        var left = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { _title, _subtitle, new ScrollView { Content = _rows, HeightRequest = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, _total, _wentBack },
        };
        Place(Ui.Panel("results.left", left, padding: new Thickness(20, 14)), 40, 40, 400, 330);

        _regular.Children.Add(_quote);
        var right = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                _regular,
                _best,
                Ui.Button("results.storage", "Open storage", () => Host.Go("storage"), fontSize: 13),
                Ui.Button("results.home", "Head home", () => Host.ShowFarm(), ButtonKind.Main),
                Ui.Button("results.upgrades", "Stall upgrades", () => Host.Go("upgrades:stall"), fontSize: 13),
            },
        };
        Place(Ui.Panel("results.right", right, padding: new Thickness(20, 14)), 460, 40, 410, 330);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        var report = Game.LastMarket;
        if (session is null || report is null) return;

        string busy = report.Visitors >= 24 ? "a busy square" : report.Visitors >= 14 ? "a steady square" : "a quiet square";
        _subtitle.Text = $"{session.State.Date.Weekday} · {session.State.Forecast.Today.ToWords().ToLowerInvariant()} · {busy}";

        _rows.Children.Clear();
        for (int i = 0; i < report.Rows.Count; i++)
        {
            var r = report.Rows[i];
            var grid = new Grid { ColumnSpacing = 6 };
            grid.ColumnDefinitions.Add(new ColumnDefinition(24));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grid.Add(new AssetIcon(ItemArt.Icon(r.ItemId), 22), 0);
            var name = Ui.Text($"{r.Name} {r.Sold} of {r.Offered}", 12.5, Fonts.NunitoBold);
            name.AutomationId = $"results.row{i}";
            name.VerticalOptions = LayoutOptions.Center;
            grid.Add(name, 1);
            var coins = Ui.Text($"+{r.Coins}", 12.5, Fonts.NunitoExtraBold, Palette.SageDeep);
            coins.VerticalOptions = LayoutOptions.Center;
            grid.Add(coins, 2);
            _rows.Children.Add(grid);
        }
        if (report.Rows.Count == 0) _rows.Children.Add(Ui.Text("Nothing was on the stall.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText));
        if (report.Neighbours.Length > 0)
        {
            var theirs = new Grid { ColumnSpacing = 6 };
            theirs.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            theirs.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var words = Ui.Text(report.Neighbours, 12.5, Fonts.NunitoBold, Palette.MutedText);
            words.AutomationId = "results.neighbours";
            theirs.Add(words, 0);
            theirs.Add(Ui.Text($"+{report.Commission} for you", 12.5, Fonts.NunitoExtraBold, Palette.SageDeep), 1);
            _rows.Children.Add(theirs);
        }

        _total.Text = $"Takings +{report.Takings}";
        var went = report.Rows.Where(r => r.Offered > r.Sold).Select(r => $"{r.Offered - r.Sold} {r.Name.ToLowerInvariant()}").ToList();
        _wentBack.Text = went.Count == 0
            ? "Nothing went back. You sold out!"
            : $"{JoinWords(went)} went back to the shed";
        _best.Text = (report.BestSeller.Length > 0 ? $"Best seller: {report.BestSeller.ToLowerInvariant()}. " : "") + report.Feedback + (report.CharmFeedback.Length > 0 ? " " + report.CharmFeedback : "");

        RefreshRegular(session);
    }

    private static string JoinWords(IReadOnlyList<string> parts) =>
        parts.Count <= 1 ? string.Concat(parts) : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1];

    private void RefreshRegular(GameSession session)
    {
        if (_chat is not null) _regular.Children.Remove(_chat);
        _chat = null;
        var regular = session.BuildVillage().Residents.FirstOrDefault(r => r.Id == "market_regular");
        if (regular is null)
        {
            _quote.Text = "The crowd drifts home with full baskets.";
            return;
        }

        _quote.Text = "“" + (regular.ChattedToday ? session.ChatLine("market_regular") : Simblossom.Domain.Village.FriendshipService.LinesFor(session.Content.Resident("market_regular"), session.Chapter)[0]) + "”";
        _chat = Ui.Button("results.chat", regular.ChattedToday ? "Chatted" : "Chat with the regular", () =>
        {
            var result = session.Execute(new ChatWith("market_regular"));
            if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
            RefreshRegular(session);
            Host.Report();
        }, regular.ChattedToday ? ButtonKind.NotYet : ButtonKind.Suggested, fontSize: 13);
        _regular.Children.Add(_chat);
    }
}
