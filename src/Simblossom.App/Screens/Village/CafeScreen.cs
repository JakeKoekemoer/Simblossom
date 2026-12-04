using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>"Café restoration" (Appendix D): picture on the left, a give / need row for each thing on the right.</summary>
public sealed class CafeScreen : GameScreen
{
    private readonly VerticalStackLayout _bars = new() { Spacing = 7 };
    private readonly Label _story, _state;
    private readonly UiButton _reopen;
    private readonly AssetIcon _picture;

    public CafeScreen(ScreenHost host) : base("cafe", host, isPanel: false)
    {
        Place(Ui.RoundButton("cafe.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("Café restoration", 21), 72, 20);

        _picture = new AssetIcon("buildings/cafe_lv1_closed_up", 300);
        _story = Ui.Text("", 12.5, Fonts.NunitoSemiBold);
        _story.AutomationId = "cafe.story";
        _state = Ui.Text("", 12.5, Fonts.NunitoExtraBold, Palette.SageDeep);
        _state.AutomationId = "cafe.state";

        var left = new VerticalStackLayout { Spacing = 8, Children = { _picture, _state, _story } };
        Place(Ui.Panel("cafe.left", left, padding: new Thickness(14, 10)), 20, 68, 330, 332);

        _reopen = Ui.Button("cafe.reopen", "Reopen the café", Reopen, ButtonKind.NotYet);
        var right = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Text("Give a little at a time. Nothing is lost, and there is no deadline.", 12, Fonts.NunitoSemiBold, Palette.MutedText), _bars, _reopen },
        };
        Place(Ui.Panel("cafe.right", new ScrollView { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(16, 12)), 366, 68, 530, 332);
    }

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var cafe = session.BuildCafe();

        _state.Text = cafe.Open ? "Open for business" : cafe.Unlocked ? "Closed · waiting to be restored" : "Closed · opens in Chapter 2";
        _story.Text = cafe.Story;
        _picture.Key = cafe.Open ? "buildings/cafe_lv2_reopened" : "buildings/cafe_lv1_closed_up";

        _bars.Children.Clear();
        foreach (var bar in cafe.Bars)
        {
            string item = bar.Item;
            bool full = bar.Given >= bar.Needed;
            var name = Ui.Text(bar.Name, 13, Fonts.NunitoExtraBold);
            name.AutomationId = $"cafe.bar.{bar.Item}";
            var words = Ui.Text(cafe.Open ? "Done" : full ? $"{bar.Given} of {bar.Needed} · full" : $"{bar.Given} of {bar.Needed} · you have {bar.Have}", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
            words.AutomationId = $"cafe.words.{bar.Item}";
            var texts = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { name, words } };

            var give = Ui.Button($"cafe.give.{bar.Item}", full || cafe.Open ? "Full" : "Give", () => Give(item), full || cafe.Open ? ButtonKind.NotYet : ButtonKind.Main, fontSize: 13);
            give.MinimumHeightRequest = 38;
            give.WidthRequest = 84;
            give.VerticalOptions = LayoutOptions.Center;

            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition(34));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(120));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(new AssetIcon(item == "coins" ? "ui/icons/coins" : ItemArt.Icon(item), 28) { VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(texts, 1);
            row.Add(Ui.Bar(bar.Needed == 0 ? 1 : bar.Given / (double)bar.Needed, full || cafe.Open ? Palette.Sage : Palette.Thatch, 110, 10), 2);
            row.Add(give, 3);
            _bars.Children.Add(row);
        }

        _reopen.Text = cafe.Open ? "The café is open" : "Reopen the café";
        _reopen.Kind = cafe.AllFull && !cafe.Open ? ButtonKind.Main : ButtonKind.NotYet;
        Host.Report();
    }

    private void Give(string item)
    {
        var result = Game.Session?.Execute(new GiveToCafe(item));
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }

    private void Reopen()
    {
        var result = Game.Session?.Execute(new ReopenCafe());
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }
}
