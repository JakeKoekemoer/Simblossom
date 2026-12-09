using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// A conversation (Appendix D "General store", D3 "Resident chat"): the portrait, the hearts, what they say, and the
/// choices on the right. The General store is this same screen with the shopkeeper and the shop choices.
/// </summary>
public sealed class ConversationScreen : GameScreen
{
    private readonly bool _isStore;
    private readonly Label _title, _name, _hearts, _line, _where;
    private readonly AssetIcon _portrait;
    private readonly HorizontalStackLayout _heartRow = new() { Spacing = 3 };
    private readonly VerticalStackLayout _choices = new() { Spacing = 8 };
    private readonly Border _giftPicker;
    private readonly FlexLayout _giftGrid = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start, Padding = new Thickness(2, 4) };
    private string _residentId = "shopkeeper";
    private bool _soldHere;

    public ConversationScreen(ScreenHost host, bool isStore) : base(isStore ? "store" : "resident", host, isPanel: false)
    {
        _isStore = isStore;
        _title = Ui.Heading(isStore ? "General store" : "", 22);
        _title.AutomationId = isStore ? "store.title" : "resident.title";
        Place(_title, 28, 18);
        Place(Ui.RoundButton(isStore ? "store.close" : "resident.close", null, Leave, size: 44, glyph: "×"), 851, 12);

        _portrait = new AssetIcon("portraits/shopkeeper", 190);
        var frame = new Border
        {
            AutomationId = "talk.portrait",
            WidthRequest = 200,
            HeightRequest = 210,
            Padding = new Thickness(5),
            BackgroundColor = Palette.Page,
            Stroke = new SolidColorBrush(Palette.PanelBorder),
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            Content = _portrait,
            Shadow = Ui.SoftShadow(),
        };
        Place(frame, 36, 58);

        _name = Ui.Text("", 15, Fonts.NunitoExtraBold);
        _name.AutomationId = "talk.name";
        _hearts = Ui.Text("", 12, Fonts.NunitoBold, Palette.MutedText);
        _hearts.AutomationId = "talk.hearts";
        _where = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        Place(new VerticalStackLayout { Spacing = 2, Children = { _name, _heartRow, _hearts, _where } }, 36, 276, 236);

        _line = Ui.Text("", 15.5, Fonts.NunitoSemiBold);
        _line.AutomationId = "talk.line";
        Place(Ui.Panel("talk.bubble", _line, padding: new Thickness(20, 16)), 282, 62, 330, 190);

        Place(_choices, 640, 62, 240);

        _giftPicker = Ui.Panel("talk.giftpicker", new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Heading("Give a gift", 18),
                Ui.Text("Liked gifts mean more. One gift a week.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText),
                new ScrollView { Content = _giftGrid, HeightRequest = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Never },
                Ui.Button("talk.gift.cancel", "Never mind", () => { _giftPicker.IsVisible = false; Host.Report(); }),
            },
        }, padding: new Thickness(18, 12));
        _giftPicker.IsVisible = false;
        Place(_giftPicker, 240, 52, 440, 300);
    }

    public override void OnShown(string? argument)
    {
        _residentId = _isStore ? "shopkeeper" : argument ?? _residentId;
        _giftPicker.IsVisible = false;
        _soldHere = false;
        var session = Game.Session;
        if (session is null) return;

        session.Execute(new OpenChat(_residentId)); // opening the chat counts as meeting them
        var resident = session.Content.Resident(_residentId);
        Say(FirstLine(session, resident));
        Refresh();
    }

    /// <summary>The shop (or any screen opened from here) was closed: the conversation is as it was, with the same line and nothing said again (31.2).</summary>
    public override void OnReturned()
    {
        if (Game.Session is null) return;
        Refresh();
    }

    public override bool OnBack()
    {
        if (!_giftPicker.IsVisible) return false;
        _giftPicker.IsVisible = false;
        Host.Report();
        return true;
    }

    private static string FirstLine(Simblossom.Engine.GameSession session, Simblossom.Domain.Content.ResidentDef resident)
    {
        var state = session.State.Resident(resident.Id);
        if (Simblossom.Domain.Village.FriendshipService.ChattedToday(state, session.State.Date)) return session.ChatLine(resident.Id);
        return state.Met ? "Hello again." : "Oh, hello. You must be the one with the lettuce.";
    }

    /// <summary>Shows what the resident says, and says it in their voice.</summary>
    private void Say(string text)
    {
        _line.Text = text;
        Host.Audio?.Speak(_residentId, text);
    }

    private void Leave()
    {
        Host.Back();   // 31.2: back to wherever the player came from, without putting this screen on the history again
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var info = session.BuildVillage().Residents.FirstOrDefault(r => r.Id == _residentId);
        var def = session.Content.Resident(_residentId);

        if (!_isStore) _title.Text = def.Name;
        _portrait.Key = def.Portrait;
        _name.Text = def.Name;
        _hearts.Text = info is null ? "" : info.HeartWords;
        _where.Text = def.About;

        _heartRow.Children.Clear();
        int hearts = info?.Hearts ?? 0;
        for (int i = 0; i < 5; i++)
        {
            _heartRow.Children.Add(new Label
            {
                Text = i < hearts ? "♥" : "♡",
                FontSize = 18 * Ui.TextScale,
                TextColor = i < hearts ? Palette.Berry : Palette.MutedText,
            });
        }

        _choices.Children.Clear();
        bool chatted = info?.ChattedToday ?? false;
        _choices.Children.Add(Ui.Button("talk.chat", chatted ? "Chatted today" : "Chat", Chat, chatted ? ButtonKind.NotYet : ButtonKind.Suggested));

        bool gifted = info?.GiftedThisWeek ?? false;
        _choices.Children.Add(Ui.Button("talk.gift", gifted ? "Gift given this week" : "Give a gift ›", OpenGifts, gifted ? ButtonKind.NotYet : ButtonKind.Option));

        if (session.Chapter >= 4 && session.Scene($"ch4_op_{_residentId}") is not null)
            _choices.Children.Add(Ui.Button("talk.opinion", "What do you make of the offer?", () => Host.Go($"scene:ch4_op_{_residentId}"), ButtonKind.Option, fontSize: 13));

        if (_isStore)
        {
            var sellable = session.Snapshot.Inventory.Satchel.Concat(session.Snapshot.Inventory.Storage).Concat(session.Snapshot.Inventory.CropStacks)
                .Where(s => s.SellValue > 0).OrderByDescending(s => s.SellValue).FirstOrDefault();
            if (sellable is not null && !_soldHere)
            {
                var stack = sellable;
                bool weekday = session.State.Date.IsStoreBuyingDay;
                _choices.Children.Add(Ui.Button("store.sell", $"Sell {stack.Quantity} {stack.Name.ToLowerInvariant()} · +{stack.SellValue}", () => Sell(stack),
                    weekday ? ButtonKind.Option : ButtonKind.NotYet, fontSize: 13.5));
            }
            if (!session.IsPractice && Simblossom.Domain.Story.StoryService.Chapter(session.State) == 1 && !Simblossom.Domain.Story.StoryService.IsDone(session.State, "c1g"))
            {
                bool enough = session.State.Wallet.Coins >= 400;
                _choices.Children.Add(Ui.Button("store.lease", "Pay the lease (400)", PayLease, enough ? ButtonKind.Suggested : ButtonKind.NotYet, fontSize: 13.5));
            }
            _choices.Children.Add(Ui.Button("store.seeds", "Buy seeds & supplies", () => Host.Go("counter"), ButtonKind.Main));
            _choices.Children.Add(Ui.Button("store.leave", "Just browsing · leave", Leave));
        }
        else
        {
            if (ResidentActions.ShopFor(_residentId) is { } shop)
                _choices.Children.Add(Ui.Button("talk.shop", ResidentActions.ShopLabel, () => Host.Go(shop), ButtonKind.Main));
            _choices.Children.Add(Ui.Button("talk.leave", "Leave", Leave));
        }
        Host.Report();
    }

    private void Chat()
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new ChatWith(_residentId));
        if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
        Say(session.ChatLine(_residentId));
        Refresh();
    }

    private void Sell(StackSnapshot stack)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new SellStack(stack.ItemId, stack.Quality));
        if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
        else
        {
            _soldHere = true;
            Say("Good produce. I'll have it on the shelf by noon.");
        }
        Refresh();
    }

    private void PayLease()
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new PayLease(400));
        if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
        Refresh();
    }

    private void OpenGifts()
    {
        var session = Game.Session;
        if (session is null) return;
        var def = session.Content.Resident(_residentId);

        _giftGrid.Children.Clear();
        var stacks = session.Snapshot.Inventory.Satchel.Concat(session.Snapshot.Inventory.Storage).Concat(session.Snapshot.Inventory.CropStacks)
            .Where(s => s.Kind is "Produce" or "Gathered" or "Crafted" or "Goods")
            .GroupBy(s => (s.ItemId, s.Quality))
            .Select(g => g.First() with { Quantity = g.Sum(x => x.Quantity) })
            .ToList();
        if (stacks.Count == 0)
        {
            Host.Toast("You have nothing to give yet. A harvest makes a lovely gift.");
            return;
        }

        foreach (var stack in stacks)
        {
            var captured = stack;
            string liked = def.Likes.Contains(stack.ItemId) ? " ♥" : "";
            var tile = ItemArt.StackTile($"talk.gift.{stack.ItemId}.{stack.Quality}".ToLowerInvariant(), stack with { Name = stack.Name + liked }, false, () => Give(captured));
            _giftGrid.Children.Add(tile);
        }
        _giftPicker.IsVisible = true;
        Host.Report();
    }

    private void Give(StackSnapshot stack)
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new GiveGift(_residentId, stack.ItemId, stack.Quality));
        _giftPicker.IsVisible = false;
        if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
        else Say(result.Note?.Split(" +")[0] ?? _line.Text);
        Refresh();
    }
}
