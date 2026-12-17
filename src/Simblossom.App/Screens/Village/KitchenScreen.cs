using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Rendering.Assets;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// The cottage kitchen (Appendix D "Kitchen"): the dishes on the left, the picked one on the right. What can be
/// cooked comes first; an unlearned dish is a silhouette with its name hidden. Greyed buttons say why.
/// </summary>
public sealed class KitchenScreen : GameScreen
{
    private readonly VerticalStackLayout _list = new() { Spacing = 6 };
    private readonly VerticalStackLayout _detail = new() { Spacing = 9 };
    private readonly Label _coins;
    private readonly UiButton _level;
    private readonly View _recipesList;
    private readonly View _recipesDetail;
    private readonly Grid _board = new() { ColumnSpacing = 10, RowSpacing = 10 };
    private readonly UiButton _recipesTab;
    private readonly UiButton _requestsTab;
    // Remembered by the host, not the screen: screens are dropped when left and built again next time (ScreenHost.Memory).
    private string _selected
    {
        get => Remembered("selected") ?? "";
        set => Remember("selected", value);
    }
    private string? _choice;
    private bool _requests;

    public KitchenScreen(ScreenHost host) : base("kitchen", host, isPanel: false)
    {
        Place(Ui.RoundButton("kitchen.back", null, () => Host.Back(), size: 44, glyph: "‹"), 24, 14);
        var title = Ui.Heading("Kitchen", 22);
        title.AutomationId = "kitchen.title";
        Place(title, 80, 18);
        _level = Ui.Button("kitchen.level", "", () => Host.Go("upgrades:kitchen"), ButtonKind.Option, fontSize: 13);
        Place(_level, 190, 14);

        _recipesTab = Ui.Button("kitchen.tab.recipes", "Recipes", () => ShowTab(false), fontSize: 13);
        _requestsTab = Ui.Button("kitchen.tab.requests", "Requests", () => ShowTab(true), fontSize: 13);
        Place(Row(6, _recipesTab, _requestsTab), 470, 14);

        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "kitchen.coins";
        Place(Ui.Pill("kitchen.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 18);

        _recipesList = new ScrollView { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        _recipesDetail = Ui.Panel("kitchen.detail", new ScrollView { Content = _detail, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(18, 12));
        Place(_recipesList, 24, 72, 300, 326);
        Place(_recipesDetail, 340, 72, 551, 326);
        for (int i = 0; i < 2; i++)
        {
            _board.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _board.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        }
        Place(_board, 24, 72, 867, 326);
    }

    private void ShowTab(bool requests)
    {
        _requests = requests;
        Refresh();
        Host.Report();
    }

    /// <param name="argument">"requests" for the board, a dish id to open on, or nothing.</param>
    public override void OnShown(string? argument)
    {
        _requests = argument == "requests";
        if (!_requests && argument is { Length: > 0 }) _selected = argument;
        _choice = null;
        Refresh();
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var kitchen = session.BuildKitchen();
        _coins.Text = $"{kitchen.Coins:N0}";
        _level.Text = $"{kitchen.LevelName} · Lv {kitchen.Level} ›";

        var requests = session.BuildRequests();
        _requestsTab.Text = $"Requests · {requests.Waiting.Count}";
        _recipesTab.Kind = _requests ? ButtonKind.Option : ButtonKind.Suggested;
        _requestsTab.Kind = _requests ? ButtonKind.Suggested : ButtonKind.Option;
        _recipesList.IsVisible = _recipesDetail.IsVisible = !_requests;
        _board.IsVisible = _requests;
        if (_requests) ShowBoard(requests);

        var dish = kitchen.Dishes.FirstOrDefault(d => d.Id == _selected) ?? kitchen.Dishes[0];
        _selected = dish.Id;

        _list.ClearAndRelease();
        foreach (var row in kitchen.Dishes) _list.Children.Add(ListRow(row, row.Id == _selected));
        ShowDetail(kitchen, dish);
    }

    private static string Icon(DishRow row) => row.State == DishState.Locked ? ItemArt.Icon(row.ItemId) + AssetCatalog.ShadowSuffix : ItemArt.Icon(row.ItemId);

    private View ListRow(DishRow row, bool selected)
    {
        var icon = new AssetIcon(Icon(row), 40) { Opacity = row.State == DishState.Locked ? 0.25 : row.State == DishState.Missing ? 0.55 : 1 };
        var name = Ui.Text(row.Name, 14, Fonts.NunitoExtraBold);
        var status = Ui.Text(row.Status, 11.5, Fonts.NunitoBold, Palette.MutedText);
        status.LineBreakMode = LineBreakMode.TailTruncation;
        status.MaxLines = 1;
        status.WidthRequest = 226;
        var text = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, status } };
        var tile = new Border
        {
            AutomationId = $"kitchen.recipe.{row.Id}",
            HeightRequest = 56,
            Padding = new Thickness(10, 2),
            BackgroundColor = selected ? Palette.Butter : Palette.Page,
            Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
            StrokeThickness = selected ? 2 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = Row(10, icon, text),
        };
        SemanticProperties.SetDescription(tile, row.State == DishState.Locked ? "Recipe not learned yet" : $"{row.Name}. {row.Status}");
        string id = row.Id;
        tile.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                _selected = id;
                _choice = null;
                Refresh();
                Host.Report();
            }),
        });
        return tile;
    }

    private void ShowDetail(KitchenSnapshot kitchen, DishRow dish)
    {
        _detail.ClearAndRelease();
        var name = Ui.Heading(dish.Name, 22);
        name.AutomationId = "kitchen.dish";
        var sub = Ui.Text(dish.State == DishState.Locked ? "Not learned yet" : $"Sells for {dish.Wholesale} · {dish.Market} at market · you have {dish.Have}",
            12.5, Fonts.NunitoBold, Palette.MutedText);
        sub.AutomationId = "kitchen.sub";
        var big = new AssetIcon(Icon(dish), 72) { Opacity = dish.State == DishState.Locked ? 0.25 : 1 };
        _detail.Children.Add(Row(14, big, new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, sub } }));

        if (dish.State == DishState.Locked)
        {
            var hint = Ui.Text(dish.Hint, 15, Fonts.NunitoSemiBold);
            hint.AutomationId = "kitchen.hint";
            _detail.Children.Add(hint);
            return;
        }

        // The way to cook it: the one picked, else the one that gives the most.
        var option = dish.Options.FirstOrDefault(o => o.Choice == _choice) ?? dish.Options.OrderByDescending(o => o.CanCook).First();
        if (dish.Options.Count > 1)
        {
            var choices = new HorizontalStackLayout { Spacing = 8 };
            foreach (var o in dish.Options)
            {
                string? choice = o.Choice;
                var button = Ui.Button($"kitchen.choice.{choice}", o == option ? $"✓ {o.Name}" : o.Name, () =>
                {
                    _choice = choice;
                    Refresh();
                    Host.Report();
                }, o == option ? ButtonKind.Suggested : ButtonKind.Option, fontSize: 13);
                choices.Children.Add(button);
            }
            _detail.Children.Add(choices);
        }

        var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var need in option.Needs)
        {
            bool enough = need.Have >= need.Need;
            var label = Ui.Text(enough ? $"{need.Name} {need.Have} / {need.Need}" : $"{need.Name} {need.Have} / {need.Need} · need more",
                12, Fonts.NunitoExtraBold, enough ? Palette.Text : Palette.BerryDeep);
            label.VerticalOptions = LayoutOptions.Center;
            var chip = Ui.Flat(Ui.Pill($"kitchen.need.{need.ItemId}", Row(5, new AssetIcon(ItemArt.Icon(need.ItemId), 18), label), height: 30));
            chip.Margin = new Thickness(0, 0, 6, 6);
            chip.BackgroundColor = enough ? Palette.FreshTint : Palette.WarningTint;
            chips.Children.Add(chip);
        }
        _detail.Children.Add(chips);

        if (option.Blocker is not null)
        {
            var why = Ui.Text(option.Blocker, 12, Fonts.NunitoBold, Palette.BerryDeep);
            why.AutomationId = "kitchen.blocker";
            _detail.Children.Add(why);
        }
        _detail.Children.Add(Ui.Text("Ready at once. Goes to your satchel first, then the shed.", 12, Fonts.NunitoBold, Palette.MutedText));

        var buttons = new HorizontalStackLayout { Spacing = 10 };
        foreach (int batch in kitchen.Batches)
        {
            int count = batch;
            string id = count == 0 ? "kitchen.cookall" : $"kitchen.cook{count}";
            string words = kitchen.Batches.Count == 1 ? "Cook" : count == 0 ? $"Cook all ({option.CanCook})" : $"Cook ×{count}";
            bool can = count <= 1 ? option.CanCook >= 1 : option.CanCook >= count;
            var button = Ui.Button(id, words, () => Cook(dish.Id, option, count), can ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 15);
            button.WidthRequest = 150;
            buttons.Children.Add(button);
        }
        _detail.Children.Add(buttons);
    }

    // ---- the request board (B25) ----

    private void ShowBoard(RequestsSnapshot requests)
    {
        _board.ClearAndRelease();
        if (requests.Waiting.Count == 0)
        {
            var empty = Ui.Text("Nothing pinned up. Neighbours leave a request here overnight.", 14, Fonts.NunitoBold, Palette.MutedText);
            empty.AutomationId = "kitchen.noRequests";
            _board.Add(empty, 0, 0);
            Grid.SetColumnSpan(empty, 2);
            return;
        }
        for (int i = 0; i < requests.Waiting.Count && i < 4; i++) _board.Add(Card(requests.Waiting[i]), i % 2, i / 2);
    }

    private View Card(RequestRow request)
    {
        var who = Ui.Text(request.Who, 12, Fonts.NunitoExtraBold, Palette.MutedText);
        var line = Ui.Text($"“{request.Line}”", 12, Fonts.NunitoSemiBold);
        line.AutomationId = $"kitchen.request.{request.Id}.line";
        line.MaxLines = 2;
        line.LineBreakMode = LineBreakMode.WordWrap;

        var ask = Ui.Text(request.Ask, 15, Fonts.NunitoExtraBold);
        ask.AutomationId = $"kitchen.request.{request.Id}.ask";
        var reward = Ui.Text(request.Reward, 10.5, Fonts.NunitoBold, Palette.MutedText);
        reward.MaxLines = 2;
        reward.WidthRequest = 300;
        var dish = Row(8, new AssetIcon(request.ItemId is null ? "ui/icons/journal" : ItemArt.Icon(request.ItemId), 34),
            new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { ask, reward } });

        var state = Ui.Text(request.State, 12, Fonts.NunitoExtraBold, request.CanSend ? Palette.SageDeep : Palette.Text);
        state.AutomationId = $"kitchen.request.{request.Id}.state";
        state.VerticalOptions = LayoutOptions.Center;
        state.MaxLines = 2;
        var button = request.CanSend
            ? Ui.Button($"kitchen.send.{request.Id}", "Send it over", () => Send(request.Id), ButtonKind.Main, fontSize: 13)
            : Ui.Button($"kitchen.cookit.{request.Id}", "Cook it", () =>
            {
                if (request.DishId is not null) _selected = request.DishId;
                _choice = null;
                ShowTab(false);
            }, ButtonKind.Option, fontSize: 13);
        button.WidthRequest = 124;
        var foot = new Grid { ColumnSpacing = 8 };
        foot.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        foot.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        foot.Add(state, 0);
        foot.Add(button, 1);

        var text = new Grid { RowSpacing = 2 };
        text.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        text.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        text.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        text.Add(new VerticalStackLayout { Spacing = 0, Children = { who, line } }, 0, 0);
        dish.VerticalOptions = LayoutOptions.Center;
        text.Add(dish, 0, 1);
        text.Add(foot, 0, 2);

        var body = new Grid { ColumnSpacing = 8 };
        body.ColumnDefinitions.Add(new ColumnDefinition(50));
        body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        body.Add(new AssetIcon(request.Portrait, 50) { VerticalOptions = LayoutOptions.End }, 0);
        body.Add(text, 1);
        return new Border
        {
            AutomationId = $"kitchen.request.{request.Id}",
            Padding = new Thickness(10, 6),
            BackgroundColor = Palette.Page,
            Stroke = new SolidColorBrush(Palette.OptionBorder),
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Content = body,
        };
    }

    private void Send(string id)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new SendRequest(id));
        if ((result.Ok ? result.Note : result.Reason) is { } words) Host.Toast(words);
        Refresh();
        Host.Report();
    }

    private void Cook(string dishId, DishOption option, int count)
    {
        var session = Game.Session;
        if (session is null) return;
        if (count > 1 && option.CanCook > 0 && option.CanCook < count) Host.Toast($"Only enough for {option.CanCook}.");
        else
        {
            var result = session.Execute(new Craft(dishId, option.Choice, count));
            if ((result.Ok ? result.Note : result.Reason) is { } words) Host.Toast(words);
        }
        Refresh();
        Host.Report();
    }
}
