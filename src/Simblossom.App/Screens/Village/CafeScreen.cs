using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// "Café restoration" and "Old Inn restoration" (Appendix D): picture on the left, a give / need row for each thing on
/// the right. The control ids start with the screen's own id.
/// </summary>
public sealed class CafeScreen : GameScreen
{
    private readonly VerticalStackLayout _bars = new() { Spacing = 7 };
    private readonly Label _story, _state;
    private readonly UiButton _reopen;
    private readonly AssetIcon _picture;

    public const string Cafe = "cafe", Inn = "innrestore";

    private readonly string _id;
    private bool Old => _id == Inn;

    public CafeScreen(ScreenHost host, string id = Cafe) : base(id, host, isPanel: false)
    {
        _id = id;
        Place(Ui.RoundButton($"{_id}.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading(Old ? "Old Inn restoration" : "Café restoration", 21), 72, 20);

        _picture = new AssetIcon(Art(false), Old ? 224 : 300) { HorizontalOptions = LayoutOptions.Center };
        _story = Ui.Text("", 12.5, Fonts.NunitoSemiBold);
        _story.AutomationId = $"{_id}.story";
        _state = Ui.Text("", 12.5, Fonts.NunitoExtraBold, Palette.SageDeep);
        _state.AutomationId = $"{_id}.state";

        var left = new VerticalStackLayout { Spacing = 8, Children = { _picture, _state, _story } };
        Place(Ui.Panel($"{_id}.left", left, padding: new Thickness(14, 10)), 20, 68, 330, 332);

        _reopen = Ui.Button($"{_id}.reopen", Old ? "Reopen the inn" : "Reopen the café", Reopen, ButtonKind.NotYet);
        var right = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Text("Give a little at a time. Nothing is lost, and there is no deadline.", 12, Fonts.NunitoSemiBold, Palette.MutedText), _bars, _reopen },
        };
        Place(Ui.Panel($"{_id}.right", new ScrollView { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(16, 12)), 366, 68, 530, 332);
    }

    private string Art(bool open) => Old
        ? open ? "buildings/inn_lv2_reopened_kitchen" : "buildings/inn_lv1_boarded_up_inn"
        : open ? "buildings/cafe_lv2_reopened" : "buildings/cafe_lv1_closed_up";

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var cafe = Old ? session.BuildInnRestoration() : session.BuildCafe();

        _state.Text = cafe.Open ? "Open for business" : cafe.Unlocked ? "Closed · waiting to be restored" : $"Closed · {cafe.LockedText?.Replace("Opens", "opens").Replace("Needs", "needs")}";
        _story.Text = cafe.Story;
        _picture.Key = Art(cafe.Open);

        _bars.ClearAndRelease();
        foreach (var bar in cafe.Bars)
        {
            string item = bar.Item;
            bool full = bar.Given >= bar.Needed;
            var name = Ui.Text(bar.Name, 13, Fonts.NunitoExtraBold);
            name.AutomationId = $"{_id}.bar.{bar.Item}";
            var words = Ui.Text(cafe.Open ? "Done" : full ? $"{bar.Given} of {bar.Needed} · full" : $"{bar.Given} of {bar.Needed} · you have {bar.Have}", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
            words.AutomationId = $"{_id}.words.{bar.Item}";
            var texts = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { name, words } };

            var give = Ui.Button($"{_id}.give.{bar.Item}", full || cafe.Open ? "Full" : "Give", () => Give(item), full || cafe.Open ? ButtonKind.NotYet : ButtonKind.Main, fontSize: 13);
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

        _reopen.Text = Old ? cafe.Open ? "The inn is open" : "Reopen the inn" : cafe.Open ? "The café is open" : "Reopen the café";
        _reopen.Kind = cafe.AllFull && !cafe.Open ? ButtonKind.Main : ButtonKind.NotYet;
        Host.Report();
    }

    private void Give(string item)
    {
        var result = Game.Session?.Execute(Old ? new GiveToInn(item) : new GiveToCafe(item));
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }

    private void Reopen()
    {
        var result = Game.Session?.Execute(Old ? new ReopenInn() : new ReopenCafe());
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }
}
