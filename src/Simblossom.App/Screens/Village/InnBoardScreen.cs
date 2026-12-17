using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// The Inn board (Appendix D "Inn board", B26): the cards on the left, the picked order slip in the middle, what the
/// Chef pays on the right. While dishes are missing the button reads "Cook it" and opens the Kitchen.
/// </summary>
public sealed class InnBoardScreen : GameScreen
{
    private readonly VerticalStackLayout _list = new() { Spacing = 6 };
    private readonly VerticalStackLayout _slip = new() { Spacing = 8 };
    private readonly VerticalStackLayout _pay = new() { Spacing = 7 };
    private readonly Label _level, _stars, _coins, _empty;
    private readonly View _slipPanel, _payPanel;
    // Remembered by the host, not the screen: screens are dropped when left and built again next time (ScreenHost.Memory).
    private string _selected
    {
        get => Remembered("selected") ?? "";
        set => Remember("selected", value);
    }

    public InnBoardScreen(ScreenHost host) : base("inn", host, isPanel: false)
    {
        Place(Ui.RoundButton("inn.back", null, () => Host.Back(), size: 44, glyph: "‹"), 24, 14);
        var title = Ui.Heading("Inn board", 22);
        title.AutomationId = "inn.title";
        Place(title, 80, 18);
        _level = Ui.Text("", 13, Fonts.NunitoExtraBold, Palette.MutedText);
        _level.AutomationId = "inn.level";
        Place(_level, 205, 27);

        _stars = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _stars.AutomationId = "inn.stars";
        Place(Ui.Pill("inn.starspill", Row(6, new AssetIcon("ui/icons/star", 20), _stars), height: 36), 640, 18);
        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "inn.coins";
        Place(Ui.Pill("inn.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 770, 18);

        Place(new ScrollView { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 24, 68, 220, 332);
        _slipPanel = Ui.Panel("inn.slip", new ScrollView { Content = _slip, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(16, 12));
        Place(_slipPanel, 260, 72, 370, 324);
        _payPanel = Ui.Panel("inn.pay", _pay, padding: new Thickness(14, 10));
        Place(_payPanel, 646, 72, 245, 324);

        _empty = Ui.Text("Nothing on the board. The Chef pins up new requests on Monday.", 14, Fonts.NunitoBold, Palette.MutedText);
        _empty.AutomationId = "inn.empty";
        Place(_empty, 24, 90, 600, 40);
    }

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var board = session.BuildInnBoard();
        _level.Text = $"{board.LevelName} · Lv {board.Level}";
        _stars.Text = board.Stars == 1 ? "1 star" : $"{board.Stars:N0} stars";
        _coins.Text = $"{session.State.Wallet.Coins:N0}";

        var card = board.Cards.FirstOrDefault(c => c.Id == _selected) ?? board.Cards.FirstOrDefault();
        _selected = card?.Id ?? "";
        _empty.IsVisible = card is null;
        _slipPanel.IsVisible = _payPanel.IsVisible = card is not null;

        _list.ClearAndRelease();
        foreach (var row in board.Cards) _list.Children.Add(ListRow(row, row.Id == _selected));
        if (card is not null) ShowCard(card);
    }

    private View ListRow(InnCard card, bool selected)
    {
        var name = Ui.Text(card.Title, 13, Fonts.NunitoExtraBold);
        name.MaxLines = 1;
        name.LineBreakMode = LineBreakMode.TailTruncation;
        var state = Ui.Text(card.State, 11, Fonts.NunitoBold, card.CanSend ? Palette.SageDeep : Palette.MutedText);
        state.MaxLines = 1;
        state.LineBreakMode = LineBreakMode.TailTruncation;
        name.WidthRequest = state.WidthRequest = 150;
        var tile = new Border
        {
            AutomationId = $"inn.card.{card.Id}",
            HeightRequest = 56,
            Padding = new Thickness(10, 2),
            BackgroundColor = selected ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
            StrokeThickness = selected ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = Row(8, new AssetIcon(ItemArt.Icon(card.Dishes[0].ItemId), 34),
                new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, state } }),
        };
        SemanticProperties.SetDescription(tile, $"{card.Title}. {card.State}");
        string id = card.Id;
        tile.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                _selected = id;
                Refresh();
                Host.Report();
            }),
        });
        return tile;
    }

    private void ShowCard(InnCard card)
    {
        _slip.ClearAndRelease();
        var title = Ui.Heading(card.Title, 18);
        title.AutomationId = "inn.card.title";
        _slip.Children.Add(title);
        foreach (var dish in card.Dishes)
        {
            var what = Ui.Text($"{dish.Quantity} × {dish.Name}", 14, Fonts.NunitoSemiBold);
            what.VerticalOptions = LayoutOptions.Center;
            var have = Ui.Text(dish.Have >= dish.Quantity ? $"✓ have {dish.Have}" : $"have {dish.Have} of {dish.Quantity}", 12, Fonts.NunitoExtraBold);
            have.AutomationId = $"inn.have.{dish.DishId}";
            have.VerticalOptions = LayoutOptions.Center;
            var line = new Grid { ColumnSpacing = 10 };
            line.ColumnDefinitions.Add(new ColumnDefinition(34));
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            line.Add(new AssetIcon(ItemArt.Icon(dish.ItemId), 34), 0);
            line.Add(what, 1);
            line.Add(have, 2);
            _slip.Children.Add(line);
        }
        if (card.Condition is not null)
        {
            var words = Ui.Text($"Condition: {card.Condition}", 12.5, Fonts.NunitoExtraBold);
            words.AutomationId = "inn.condition";
            words.VerticalOptions = LayoutOptions.Center;
            var pill = Ui.Flat(Ui.Pill("inn.condition.pill", words, height: 30));
            pill.BackgroundColor = Palette.Butter;
            pill.HorizontalOptions = LayoutOptions.Start;
            _slip.Children.Add(pill);
        }
        var state = Ui.Text(card.State, 12.5, Fonts.NunitoExtraBold, card.CanSend ? Palette.SageDeep : Palette.Text);
        state.AutomationId = "inn.state";
        _slip.Children.Add(state);

        _pay.ClearAndRelease();
        var chef = Ui.Text("Chef", 13, Fonts.NunitoExtraBold, Palette.MutedText);
        chef.VerticalOptions = LayoutOptions.End;
        _pay.Children.Add(Row(8, new AssetIcon("portraits/chef", 80), chef));
        _pay.Children.Add(Ui.Text("Pays", 12, Fonts.NunitoExtraBold, Palette.MutedText));
        var reward = Ui.Text(card.Reward, 14, Fonts.NunitoExtraBold);
        reward.AutomationId = "inn.reward";
        _pay.Children.Add(reward);
        _pay.Children.Add(Ui.Text("Sometimes a little extra comes with it.", 12, Fonts.NunitoBold, Palette.MutedText));

        string cook = card.CookDishId;
        var button = card.CanSend
            ? Ui.Button("inn.send", "Send it over", () => Send(card.Id), ButtonKind.Main)
            : Ui.Button("inn.cook", "Cook it · go home", () => Host.Go($"kitchen:{cook}"), ButtonKind.Option);
        _pay.Children.Add(button);
    }

    private void Send(string id)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new SendInnRequest(id));
        if ((result.Ok ? result.Note : result.Reason) is { } words) Host.Toast(words);
        Refresh();
        Host.Report();
    }
}
