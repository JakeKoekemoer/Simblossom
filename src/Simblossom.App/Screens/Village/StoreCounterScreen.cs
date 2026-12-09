using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Village;

/// <summary>"Store counter" (Appendix D): buy seeds and supplies, or sell produce at the wholesale price.</summary>
public sealed class StoreCounterScreen : GameScreen
{
    private readonly FlexLayout _shelf = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start, AlignContent = Microsoft.Maui.Layouts.FlexAlignContent.Start };
    private readonly VerticalStackLayout _basketLines = new() { Spacing = 4 };
    private readonly Label _coins, _total, _hint;
    private readonly UiButton _buy, _buyTab, _sellTab;
    private readonly Dictionary<string, int> _basket = new(StringComparer.Ordinal);
    private bool _selling;
    private bool _produce; // the Buy tab's second side: out-of-season produce

    public StoreCounterScreen(ScreenHost host) : base("counter", host, isPanel: false)
    {
        Place(Ui.RoundButton("counter.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("Store counter", 22), 72, 20);

        _buyTab = Ui.Button("counter.tab.buy", "Buy", () => SetTab(false), fontSize: 13);
        _sellTab = Ui.Button("counter.tab.sell", "Sell", () => SetTab(true), fontSize: 13);
        _buyTab.MinimumHeightRequest = 38;
        _sellTab.MinimumHeightRequest = 38;
        Place(Row(6, _buyTab, _sellTab), 290, 14);

        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "counter.coins";
        Place(Ui.Pill("counter.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 14);

        Place(new ScrollView { Content = _shelf, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 20, 66, 560, 330);

        _hint = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _hint.AutomationId = "counter.hint";
        _total = Ui.Text("Total 0", 14, Fonts.NunitoExtraBold);
        _total.AutomationId = "counter.total";
        _buy = Ui.Button("counter.buy", "Buy", BuyBasket, ButtonKind.NotYet);

        var basket = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Heading("Basket", 18),
                new ScrollView { Content = _basketLines, HeightRequest = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
                _hint,
                _total,
                _buy,
            },
        };
        Place(Ui.Panel("counter.basket", basket, padding: new Thickness(16, 12)), 600, 64, 296, 330);
    }

    public override void OnShown(string? argument)
    {
        _basket.Clear();
        _produce = false;
        _selling = argument == "sell";
        Refresh();
    }

    private void SetTab(bool selling)
    {
        _selling = selling;
        _basket.Clear();
        Refresh();
        Host.Report();
        if (!selling) Game.Session?.Signal("counter.tab.buy"); // the walkthrough may be waiting for the Buy tab
    }

    private IReadOnlyList<BasketEntry> Entries(GameSession session) =>
        _basket.Where(p => p.Value > 0).Select(p => new BasketEntry(p.Key.Split(':')[1], p.Key.StartsWith("seed:", StringComparison.Ordinal), p.Value)).ToList();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;

        _buyTab.Kind = _selling ? ButtonKind.Option : ButtonKind.Suggested;
        _sellTab.Kind = _selling ? ButtonKind.Suggested : ButtonKind.Option;
        _coins.Text = $"{session.State.Wallet.Coins:N0}";
        _shelf.Children.Clear();
        _basketLines.Children.Clear();

        if (_selling) RefreshSell(session);
        else RefreshBuy(session);
        Host.Report();
    }

    private void RefreshBuy(GameSession session)
    {
        var supplies = session.BuildShelf();
        var produce = session.BuildProduceShelf();
        var shelf = _produce ? produce : supplies;

        var sides = new HorizontalStackLayout { Spacing = 6, WidthRequest = 548, Margin = new Thickness(0, 0, 0, 6) };
        sides.Children.Add(SideButton("counter.shelf.seeds", "Seeds & supplies", false));
        sides.Children.Add(SideButton("counter.shelf.produce", "Produce", true));
        _shelf.Children.Add(sides);

        if (_produce && produce.Count == 0)
        {
            var none = Ui.Text("Everything the store stocks is in season, so there is nothing picked to sell. Grow it yourself!", 12, Fonts.NunitoSemiBold, Palette.MutedText);
            none.AutomationId = "counter.noproduce";
            none.WidthRequest = 548;
            _shelf.Children.Add(none);
        }

        // P22.2: the store has no stock to run out of; when the season and the store level leave the seed shelf empty or
        // short, say so, and offer the Field guide page on how the store works.
        if (!_produce && session.ShelfNote() is { } note)
        {
            var text = Ui.Text(note, 12, Fonts.NunitoSemiBold, Palette.MutedText);
            text.AutomationId = "counter.seednote";
            text.VerticalOptions = LayoutOptions.Center;
            var more = Ui.Button("counter.seednote.guide", "How the store works", () => Host.Go("guide:article.store"), ButtonKind.Option, fontSize: 11.5);
            more.MinimumHeightRequest = 34;
            var row = new Grid { ColumnSpacing = 8, WidthRequest = 548, Margin = new Thickness(0, 0, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(text, 0);
            row.Add(more, 1);
            _shelf.Children.Add(row);
        }

        foreach (var item in shelf)
        {
            var captured = item;
            string key = (item.IsSeed ? "seed:" : "item:") + item.Id;
            int inBasket = _basket.GetValueOrDefault(key);
            _shelf.Children.Add(ShelfTile($"counter.item.{(item.IsSeed ? "seed." : "")}{item.Id}", item.Name, $"{item.Price}", item.IsSeed ? "produce/" + item.Id : ItemArt.Icon(item.Id), inBasket, () =>
            {
                _basket[key] = _basket.GetValueOrDefault(key) + 1;
                Refresh();
                session.Signal("counter.added"); // the walkthrough may be waiting for something in the basket
            }));
        }

        // The supplier board (Chapter 3): neighbours' goods at wholesale, bought one at a time, to sell at your stall.
        var supplier = session.BuildSupplier();
        if (supplier.Open && !_produce)
        {
            foreach (var good in supplier.Goods)
            {
                var g = good;
                _shelf.Children.Add(ShelfTile($"counter.supplier.{g.ItemId}", g.Name, $"{g.Price} · {g.Left} left", ItemArt.Icon(g.ItemId), 0, () =>
                {
                    var result = session.Execute(new BuySupplier(g.ItemId, 1));
                    if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                    Refresh();
                }));
            }
        }

        foreach (var (key, count) in _basket.Where(p => p.Value > 0))
        {
            var entry = supplies.Concat(produce).FirstOrDefault(s => (s.IsSeed ? "seed:" : "item:") + s.Id == key);
            if (entry is null) continue;
            string captured = key;
            var line = new Grid { ColumnSpacing = 6 };
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var text = Ui.Text($"{entry.Name} ×{count}", 12.5, Fonts.NunitoBold);
            text.VerticalOptions = LayoutOptions.Center;
            line.Add(text, 0);
            var price = Ui.Text($"{entry.Price * count}", 12.5, Fonts.NunitoExtraBold);
            price.VerticalOptions = LayoutOptions.Center;
            line.Add(price, 1);
            line.Add(Ui.RoundButton($"counter.minus.{entry.Id}", null, () =>
            {
                _basket[captured] = Math.Max(0, _basket[captured] - 1);
                Refresh();
            }, size: 34, glyph: "−"), 2);
            _basketLines.Children.Add(line);
        }

        var entries = Entries(session);
        int total = entries.Count == 0 ? 0 : session.BasketTotal(entries);
        _total.Text = $"Total {total}";
        _hint.Text = entries.Count == 0 ? "Tap an item on the left to add it. Seeds go straight into your satchel." : total > session.State.Wallet.Coins ? "That's more than you have right now." : "";
        _buy.Text = total > 0 ? $"Buy for {total}" : "Buy";
        _buy.Kind = total > 0 && total <= session.State.Wallet.Coins ? ButtonKind.Main : ButtonKind.NotYet;
        _buy.OnTap = () => BuyBasket();
    }

    private void RefreshSell(GameSession session)
    {
        var inv = session.Snapshot.Inventory;
        var stacks = inv.Satchel.Concat(inv.Storage).Concat(inv.CropStacks).Where(s => s.SellValue > 0).ToList();
        var fishes = inv.FishList.Where(f => f.Where == Simblossom.Contracts.FishWhere.Satchel).ToList();
        bool weekday = session.State.Date.IsStoreBuyingDay;
        _hint.Text = StoreCounterPresenter.SellHint(weekday);
        if (Simblossom.Contracts.CharmPricing.Hint(session.Snapshot.Hud.Charm) is { } charmHint) _hint.Text += "\n" + charmHint;
        _total.Text = stacks.Count == 0 && fishes.Count == 0 ? "Nothing to sell" : "Sell a whole stack, or a fish";
        _buy.Text = "Open the stall";
        _buy.Kind = StoreCounterPresenter.StallIsMainAction(weekday) ? ButtonKind.Main : ButtonKind.Option; // at the weekend the stall is the way forward
        _buy.OnTap = () => Host.Go("marketstall");

        foreach (var stack in stacks)
        {
            var captured = stack;
            var tile = ItemArt.StackTile($"counter.sell.{stack.ItemId}.{stack.Quality}".ToLowerInvariant(), stack, false, () => { });
            var sell = Ui.Button($"counter.sellall.{stack.ItemId}.{stack.Quality}".ToLowerInvariant(), $"Sell all · +{stack.SellValue}", () =>
            {
                var result = session.Execute(new SellStack(captured.ItemId, captured.Quality));
                if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                Refresh();
            }, weekday ? ButtonKind.Option : ButtonKind.NotYet, fontSize: 11.5);
            sell.MinimumHeightRequest = 34;
            sell.Padding = new Thickness(6, 2);
            _shelf.Children.Add(new VerticalStackLayout { Spacing = 2, Margin = new Thickness(0, 0, 4, 6), WidthRequest = 100, Children = { tile, sell } });
        }
        foreach (var fish in fishes)
        {
            var captured = fish;
            var tile = ItemArt.FishTile($"counter.fish.{fish.Index}", fish, false, () => { });
            var sell = Ui.Button($"counter.sellfish.{fish.Index}", $"Sell · +{fish.StorePrice}", () =>
            {
                var result = session.Execute(new SellFish(captured.Index));
                if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                Refresh();
            }, weekday ? ButtonKind.Option : ButtonKind.NotYet, fontSize: 11.5);
            sell.MinimumHeightRequest = 34;
            sell.Padding = new Thickness(6, 2);
            _shelf.Children.Add(new VerticalStackLayout { Spacing = 2, Margin = new Thickness(0, 0, 4, 6), WidthRequest = 100, Children = { tile, sell } });
        }
        if (stacks.Count == 0 && fishes.Count == 0) _shelf.Children.Add(Ui.Text("You aren't carrying anything the store buys. The shed's produce counts too once it's in the satchel or the shed.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText));
    }

    private static Border ShelfTile(string id, string name, string price, string icon, int inBasket, Action onTap)
    {
        var art = new Grid { WidthRequest = 44, HeightRequest = 44, HorizontalOptions = LayoutOptions.Center };
        art.Children.Add(new AssetIcon(icon, 44));
        if (inBasket > 0)
        {
            art.Children.Add(new Border
            {
                BackgroundColor = Palette.SageDeep,
                Padding = new Thickness(6, 0),
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = 9 },
                StrokeThickness = 0,
                Content = Ui.Text($"{inBasket}", 11, Fonts.NunitoExtraBold, Palette.Page),
            });
        }
        var label = Ui.Text(name, 10.5, Fonts.NunitoBold);
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.LineBreakMode = LineBreakMode.TailTruncation;
        label.MaxLines = 2;
        var cost = Ui.Text($"{price} coins", 10.5, Fonts.NunitoExtraBold, Palette.SageDeep);
        cost.HorizontalTextAlignment = TextAlignment.Center;

        var tile = new Border
        {
            AutomationId = id,
            WidthRequest = 100,
            HeightRequest = 106,
            Margin = new Thickness(0, 0, 6, 6),
            Padding = new Thickness(4, 5),
            BackgroundColor = inBasket > 0 ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(inBasket > 0 ? Palette.Ink : Palette.OptionBorder),
            StrokeThickness = inBasket > 0 ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new VerticalStackLayout { Spacing = 1, Children = { art, label, cost } },
        };
        SemanticProperties.SetDescription(tile, $"{name}, {price} coins");
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return tile;
    }

    private UiButton SideButton(string id, string text, bool produce)
    {
        bool chosen = _produce == produce;
        var button = Ui.Button(id, chosen ? "✓ " + text : text, () =>
        {
            _produce = produce;
            Refresh();
        }, chosen ? ButtonKind.Suggested : ButtonKind.Option, fontSize: 12);
        button.MinimumHeightRequest = 36;
        return button;
    }

    private void BuyBasket()
    {
        var session = Game.Session;
        if (session is null) return;
        var entries = Entries(session);
        var result = session.Execute(new BuyItems(entries));
        if (!result.Ok)
        {
            Host.Toast(result.Reason ?? "That didn't go through.");
            return;
        }
        _basket.Clear();
        Refresh();
    }
}
