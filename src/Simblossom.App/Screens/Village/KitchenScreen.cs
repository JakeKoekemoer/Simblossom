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
    private string _selected = "";
    private string? _choice;

    public KitchenScreen(ScreenHost host) : base("kitchen", host, isPanel: false)
    {
        Place(Ui.RoundButton("kitchen.back", null, () => Host.Back(), size: 44, glyph: "‹"), 24, 14);
        var title = Ui.Heading("Kitchen", 22);
        title.AutomationId = "kitchen.title";
        Place(title, 80, 18);
        _level = Ui.Button("kitchen.level", "", () => Host.Go("upgrades:kitchen"), ButtonKind.Option, fontSize: 13);
        Place(_level, 190, 14);

        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "kitchen.coins";
        Place(Ui.Pill("kitchen.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 18);

        Place(new ScrollView { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 24, 72, 300, 326);
        Place(Ui.Panel("kitchen.detail", new ScrollView { Content = _detail, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(18, 12)), 340, 72, 551, 326);
    }

    /// <param name="argument">A dish id to open on ("Cook it" from a request), or nothing.</param>
    public override void OnShown(string? argument)
    {
        if (argument is { Length: > 0 }) _selected = argument;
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

        var dish = kitchen.Dishes.FirstOrDefault(d => d.Id == _selected) ?? kitchen.Dishes[0];
        _selected = dish.Id;

        _list.Children.Clear();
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
        _detail.Children.Clear();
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
            var chip = Ui.Pill($"kitchen.need.{need.ItemId}", Row(5, new AssetIcon(ItemArt.Icon(need.ItemId), 18), label), height: 30);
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

    private void Cook(string dishId, DishOption option, int count)
    {
        var session = Game.Session;
        if (session is null) return;
        if (count > 1 && option.CanCook > 0 && option.CanCook < count) Host.Toast($"Only enough for {option.CanCook}.");
        else
        {
            var result = session.Execute(new Craft(dishId, option.Choice, count));
            if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
        }
        Refresh();
        Host.Report();
    }
}
