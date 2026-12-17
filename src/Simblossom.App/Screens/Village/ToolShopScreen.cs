using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// 32.2: the Foreman's board. The axe and the pickaxe, what each is for and what it costs; a list first, then Buy.
/// A tool is bought once. The words under each row say why a tool cannot be bought yet, so a greyed button is never a mystery.
/// </summary>
public sealed class ToolShopScreen : GameScreen
{
    private readonly VerticalStackLayout _rows = new() { Spacing = 10 };
    private readonly Label _coins;

    public ToolShopScreen(ScreenHost host) : base("toolshop", host, isPanel: false)
    {
        Place(Ui.RoundButton("toolshop.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("The Foreman's tools", 22), 72, 20);
        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "toolshop.coins";
        Place(Ui.Pill("toolshop.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 14);

        Place(new AssetIcon("portraits/foreman", 150) { InputTransparent = true }, 24, 70, 150, 200);
        Place(Ui.Panel("toolshop.board", new ScrollView { Content = _rows, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(14, 10)), 190, 66, 690, 330);
    }

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        _coins.Text = session.State.Wallet.Coins.ToString("N0");
        _rows.ClearAndRelease();
        _rows.Children.Add(Ui.Text("Axe for the trees, pickaxe for the rock. Each is bought once and kept.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText));
        foreach (var row in session.ToolShopRows())
        {
            var info = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
            var name = Ui.Text(row.Name, 16, Fonts.FrauncesBold);
            name.AutomationId = $"toolshop.name.{row.Id}";
            info.Children.Add(name);
            info.Children.Add(Ui.Text(row.Text, 12, Fonts.NunitoSemiBold, Palette.MutedText));
            if (!row.Owned && row.Reason is not null && !row.CanBuy)
            {
                var why = Ui.Text(row.Reason, 11.5, Fonts.NunitoBold, Palette.MutedText);
                why.AutomationId = $"toolshop.why.{row.Id}";
                info.Children.Add(why);
            }

            string id = row.Id;
            var button = row.Owned
                ? Ui.Button($"toolshop.owned.{row.Id}", "✓ Owned", () => { }, ButtonKind.NotYet, fontSize: 13)
                : Ui.Button($"toolshop.buy.{row.Id}", $"Buy · {row.Price}", () => Buy(id), row.CanBuy ? ButtonKind.Main : ButtonKind.NotYet, fontSize: 13);
            button.MinimumWidthRequest = 120;
            button.VerticalOptions = LayoutOptions.Center;

            var line = new Grid { ColumnSpacing = 12 };
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            line.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            line.Add(info, 0);
            line.Add(button, 1);
            _rows.Children.Add(Ui.Panel($"toolshop.row.{row.Id}", line, radius: 14, padding: new Thickness(12, 8)));
        }
        Host.Report();
    }

    private void Buy(string id)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new BuyTool(id));
        if (!result.Ok) Host.Toast(result.Reason ?? "That didn't go through.");
        else if (result.Note is not null) Host.Toast(result.Note);
        Refresh();
    }
}
