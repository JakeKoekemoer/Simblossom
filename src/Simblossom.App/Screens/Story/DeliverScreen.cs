using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.Engine;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Story;

/// <summary>"Deliver order slip" (Appendix D): pack a crate for each address, then set off with the cart; with the mill estate, send the flour wagon instead.</summary>
public sealed class DeliverScreen : GameScreen
{
    private readonly VerticalStackLayout _crates = new() { Spacing = 8 };
    private readonly Label _title, _counter, _note;
    private readonly UiButton _go;
    private int _slip;

    public DeliverScreen(ScreenHost host) : base("deliver", host, isPanel: false)
    {
        Place(Ui.RoundButton("deliver.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        _title = Ui.Heading("Deliver order slip", 21);
        _title.AutomationId = "deliver.title";
        Place(_title, 72, 20);

        _counter = Ui.Text("", 13, Fonts.NunitoExtraBold);
        _counter.AutomationId = "deliver.counter";
        Place(Ui.Pill("deliver.counterpill", _counter, height: 34), 700, 16);

        Place(new ScrollView { Content = _crates, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 20, 66, 876, 260);

        _note = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        _note.AutomationId = "deliver.note";
        _go = Ui.Button("deliver.go", "Set off with the cart", SetOff, ButtonKind.NotYet);
        Place(new VerticalStackLayout { Spacing = 6, Children = { _go, _note } }, 20, 336, 876);
    }

    public override void OnShown(string? argument)
    {
        if (int.TryParse(argument, out int id)) _slip = id;
        Refresh();
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var slip = session.BuildSlips().Waiting.FirstOrDefault(s => s.Id == _slip);
        if (slip is null)
        {
            Host.Back();
            return;
        }

        _title.Text = $"Deliver {slip.Title.ToLowerInvariant()}";
        _counter.Text = slip.ByWagon ? "No packing needed" : $"{slip.PackedCount} of {slip.Addresses.Count} crates packed";
        _note.Text = $"{slip.NoDeadline} It pays {slip.RewardCoins} coins, and a little friendship at every address.";
        _go.Text = slip.ByWagon ? "Send the flour wagon" : "Set off with the cart";
        _go.Kind = slip.CanSend ? ButtonKind.Main : ButtonKind.NotYet;

        _crates.ClearAndRelease();
        foreach (var address in slip.Addresses)
        {
            var captured = address;
            var name = Ui.Text(address.Name, 14.5, Fonts.NunitoExtraBold);
            name.AutomationId = $"deliver.address.{address.ResidentId}";
            var lines = new VerticalStackLayout { Spacing = 1 };
            foreach (var l in address.Lines)
                lines.Children.Add(Ui.Text($"{l.Need} × {l.Name.ToLowerInvariant()} · you have {l.Have}", 12.5, Fonts.NunitoBold, l.Have >= l.Need ? Palette.Text : Palette.BerryDeep));

            var pack = Ui.Button($"deliver.pack.{address.ResidentId}", address.Packed ? "Packed · tap to unpack" : "Pack crate", () => Pack(captured.ResidentId),
                address.Packed ? ButtonKind.Suggested : ButtonKind.Option, fontSize: 13);
            pack.WidthRequest = 190;
            pack.VerticalOptions = LayoutOptions.Center;

            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new ColumnDefinition(52));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.Add(new AssetIcon(address.Portrait, 46) { VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, lines } }, 1);
            if (!slip.ByWagon) row.Add(pack, 2);
            _crates.Children.Add(Ui.Flat(Ui.Panel($"deliver.crate.{address.ResidentId}", row, radius: 16, padding: new Thickness(14, 8))));
        }
        Host.Report();
    }

    private void Pack(string address)
    {
        var result = Game.Session?.Execute(new PackCrate(_slip, address));
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        Refresh();
    }

    private void SetOff()
    {
        var session = Game.Session;
        if (session is null) return;
        var result = session.Execute(new SetOffCart(_slip));
        if (!result.Ok)
        {
            if (result.Reason is not null) Host.Toast(result.Reason);
            return;
        }
        Host.Back();
        Host.SceneFinished(); // a clue card or a hen may be waiting
    }
}
