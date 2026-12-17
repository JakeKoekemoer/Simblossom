using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// The workshop (Tools / Farm items / Mill tabs) and the mill (Appendix D "Workshop", B16). Every
/// recipe lists what it needs and what you have; a greyed Make still answers and says exactly what is missing.
/// </summary>
public sealed class CraftScreen : GameScreen
{
    private readonly string _place;
    private readonly Label _title, _sub, _coins;
    private readonly VerticalStackLayout _list = new() { Spacing = 8 };
    private readonly HorizontalStackLayout _tabs = new() { Spacing = 6 };
    private readonly Dictionary<string, UiButton> _tabButtons = [];
    // Remembered by the host, not the screen: screens are dropped when left and built again next time (ScreenHost.Memory).
    private string _tab
    {
        get => Remembered("tab") ?? "Tools";
        set => Remember("tab", value);
    }

    public CraftScreen(ScreenHost host, string place) : base(place, host, isPanel: false)
    {
        _place = place;
        Place(Ui.RoundButton($"{place}.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        _title = Ui.Heading("", 21);
        _title.AutomationId = $"{place}.title";
        _sub = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _sub.AutomationId = $"{place}.level";
        Place(new VerticalStackLayout { Spacing = 0, Children = { _title, _sub } }, 72, 12);

        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = $"{place}.coins";
        Place(Ui.Pill($"{place}.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 14);

        if (place == "workshop")
        {
            foreach (string tab in new[] { "Tools", "Farm items", "Mill" })
            {
                string captured = tab;
                var button = Ui.Button($"workshop.tab.{tab.ToLowerInvariant().Replace(' ', '_')}", tab, () =>
                {
                    _tab = captured;
                    Refresh();
                    Host.Report();
                }, fontSize: 13);
                button.MinimumHeightRequest = 38;
                _tabButtons[tab] = button;
                _tabs.Children.Add(button);
            }
            Place(_tabs, 330, 14);
        }

        Place(new ScrollView { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 20, 68, 876, 334);
    }

    public override void OnShown(string? argument)
    {
        if (_place == "workshop" && argument is "tools" or "items" or "mill")
            _tab = argument switch { "items" => "Farm items", "mill" => "Mill", _ => "Tools" };
        Refresh();
    }

    private string DataPlace => _place == "workshop" && _tab == "Mill" ? "mill" : _place;

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var snap = session.BuildWorkshop(DataPlace);

        _title.Text = _place == "workshop" ? "Workshop" : snap.Title;
        _sub.Text = $"{snap.Title} Lv {snap.Level}";
        _coins.Text = $"{snap.Coins:N0}";
        foreach (var (name, button) in _tabButtons) button.Kind = name == _tab ? ButtonKind.Suggested : ButtonKind.Option;

        _list.ClearAndRelease();
        foreach (var job in snap.Jobs)
            _list.Children.Add(Ui.Flat(Ui.Pill($"{_place}.job.{job.RecipeId}", Row(6, new AssetIcon("ui/icons/storage", 18), Ui.Text($"{job.Name} · {job.Status}", 12.5, Fonts.NunitoBold)), height: 32)));

        IEnumerable<RecipeRow> rows = snap.Recipes;
        if (_place == "workshop" && _tab != "Mill")
        {
            var tools = session.Content.Recipes.Values.Where(r => r.Place == "workshop" && CraftingTool(r)).Select(r => r.Id).ToHashSet();
            rows = _tab == "Tools" ? snap.Recipes.Where(r => tools.Contains(r.Id)) : snap.Recipes.Where(r => !tools.Contains(r.Id));
        }

        if (_place == "workshop" && _tab == "Farm items") _list.Children.Add(BayCard(session, snap));

        foreach (var row in rows) _list.Children.Add(Card(session, row));
        if (!rows.Any()) _list.Children.Add(Ui.Text("Nothing to make here yet.", 13, Fonts.NunitoSemiBold, Palette.MutedText));
    }

    private static bool CraftingTool(Simblossom.Domain.Content.RecipeDef r) => r.Effect is not null && r.Effect.StartsWith("tool:", StringComparison.Ordinal);

    private View Card(GameSession session, RecipeRow row)
    {
        var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var n in row.Needs) chips.Children.Add(Chip($"{_place}.need.{row.Id}.{n.ItemId}", ItemArt.Icon(n.ItemId), $"{n.Name} {n.Have} / {n.Need}", n.Have >= n.Need));
        if (row.Coins > 0) chips.Children.Add(Chip($"{_place}.coins.{row.Id}", "ui/icons/coins", $"{row.Coins} coins", session.State.Wallet.Coins >= row.Coins));
        chips.Children.Add(Ui.Flat(Ui.Pill($"{_place}.time.{row.Id}", Ui.Text(row.TimeWords, 11.5, Fonts.NunitoBold, Palette.MutedText), height: 28)));

        string id = row.Id;
        var make = Ui.Button($"{_place}.make.{row.Id}", "Make", () => Make(id, row.Blocker), row.CanStart ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 14);
        make.WidthRequest = 110;

        var name = Ui.Text(row.Name, 15, Fonts.NunitoExtraBold);
        name.AutomationId = $"{_place}.recipe.{row.Id}";
        var text = new VerticalStackLayout { Spacing = 3, Children = { name, Ui.Text(row.Text, 12, Fonts.NunitoSemiBold, Palette.MutedText), chips } };
        if (row.Blocker is not null) text.Children.Add(Ui.Text(row.Blocker, 11.5, Fonts.NunitoBold, Palette.BerryDeep));

        // A sprinkler shows its picture and how many are waiting to be placed.
        string? sprinkler = session.Content.Recipes[row.Id].Effect is { } effect && effect.StartsWith("sprinkler:", StringComparison.Ordinal) ? effect["sprinkler:".Length..] : null;
        if (sprinkler is not null)
        {
            var spare = Ui.Text($"Spare: {Simblossom.Domain.Farming.SprinklerService.Spare(session.State, sprinkler)}", 11.5, Fonts.NunitoExtraBold);
            spare.AutomationId = $"{_place}.spare.{row.Id}";
            text.Children.Add(spare);
        }

        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        if (sprinkler is not null) grid.Add(new AssetIcon("props/" + sprinkler, 52) { VerticalOptions = LayoutOptions.Center }, 0);
        grid.Add(text, 1);
        make.VerticalOptions = LayoutOptions.Center;
        grid.Add(make, 2);
        return Ui.Flat(Ui.Panel($"{_place}.card.{row.Id}", grid, radius: 16, padding: new Thickness(14, 10)));
    }

    private View BayCard(GameSession session, WorkshopSnapshot snap)
    {
        var info = Ui.Text(snap.HasBay
            ? $"Compost bay · {snap.Scraps} crop scraps · 5 make 1 compost in 2 nights"
            : "Build a compost bay below to turn crop scraps into compost.", 12.5, Fonts.NunitoBold);
        info.AutomationId = "workshop.bay.info";
        var feed = Ui.Button("workshop.bay.feed", "Feed the bay", () =>
        {
            var result = session.Execute(new FeedCompostBay());
            if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
            Refresh();
            Host.Report();
        }, snap.HasBay && snap.Scraps >= 5 ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 13);
        var row = new Grid { ColumnSpacing = 10 };
        row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        row.Add(info, 0);
        row.Add(feed, 1);
        return Ui.Flat(Ui.Panel("workshop.bay", row, radius: 16, padding: new Thickness(14, 8)));
    }

    private void Make(string recipeId, string? blocker)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new Craft(recipeId));
        if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
        Refresh();
        Host.Report();
    }

    private static Border Chip(string id, string icon, string text, bool enough)
    {
        var label = Ui.Text(enough ? text : text + " · need more", 11.5, Fonts.NunitoExtraBold, enough ? Palette.Text : Palette.BerryDeep);
        label.VerticalOptions = LayoutOptions.Center;
        var chip = Ui.Flat(Ui.Pill(id, Row(5, new AssetIcon(icon, 16), label), height: 28));
        chip.Margin = new Thickness(0, 4, 6, 0);
        chip.BackgroundColor = enough ? Palette.FreshTint : Palette.WarningTint;
        return chip;
    }
}
