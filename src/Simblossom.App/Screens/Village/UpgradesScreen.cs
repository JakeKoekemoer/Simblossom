using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Village;

/// <summary>
/// "Buildings &amp; upgrades" (Appendix D): pick a building, pick a level, see what it adds, and book the next
/// level. Greyed buttons stay tappable and say why they can't be bought yet.
/// </summary>
public sealed class UpgradesScreen : GameScreen
{
    private readonly VerticalStackLayout _list = new() { Spacing = 5 };
    private readonly VerticalStackLayout _detail = new() { Spacing = 8 };
    private readonly Label _coins;
    // Remembered by the host, not the screen: screens are dropped when left and built again next time (ScreenHost.Memory).
    private string _selected
    {
        get => Remembered("selected") ?? "cottage";
        set => Remember("selected", value);
    }
    private int _preview;

    public UpgradesScreen(ScreenHost host) : base("upgrades", host, isPanel: false)
    {
        Place(Ui.RoundButton("upgrades.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("Buildings & upgrades", 21), 72, 16);
        Place(Ui.Text("5 levels each · farmhouse 10 · bench 3", 11.5, Fonts.NunitoSemiBold, Palette.MutedText), 72, 44);

        _coins = Ui.Text("", 14, Fonts.NunitoExtraBold);
        _coins.AutomationId = "upgrades.coins";
        Place(Ui.Pill("upgrades.coinspill", Row(6, new AssetIcon("ui/icons/coins", 20), _coins), height: 36), 760, 14);

        Place(new ScrollView { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 16, 66, 262, 336);
        Place(Ui.Panel("upgrades.detail", new ScrollView { Content = _detail, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, padding: new Thickness(18, 12)), 292, 62, 604, 340);
    }

    public override void OnShown(string? argument)
    {
        var session = Game.Session;
        if (session is null) return;
        var rows = session.BuildUpgrades().Rows;
        if (argument is { Length: > 0 } && rows.Any(r => r.Id == argument)) _selected = argument;
        _preview = 0;
        Refresh();
    }

    private void Select(string id)
    {
        _selected = id;
        _preview = 0;
        Refresh();
        Host.Report();
        Game.Session?.Signal($"upgrades.picked.{id}"); // the walkthrough may be waiting for the bench to be picked
    }

    private void Refresh()
    {
        var session = Game.Session;
        if (session is null) return;
        var snapshot = session.BuildUpgrades();
        _coins.Text = $"{snapshot.Coins:N0}";

        _list.ClearAndRelease();
        foreach (string group in new[] { "farm", "village" })
        {
            _list.Children.Add(Ui.Text(group == "farm" ? "YOUR FARM" : "VILLAGE", 11, Fonts.NunitoExtraBold, Palette.MutedText));
            foreach (var row in snapshot.Rows.Where(r => r.Kind == group && r.Id != "kitchen" && r.Id != "footbridge")) // the kitchen sits on the Farmhouse page; the bridge has its own card on the farm
            {
                var captured = row;
                bool selected = row.Id == _selected || (row.Id == "cottage" && _selected == "kitchen");
                var text = Ui.Text($"{row.Name} Lv {row.Level} of {row.MaxLevel}", 13, selected ? Fonts.NunitoExtraBold : Fonts.NunitoBold);
                text.VerticalOptions = LayoutOptions.Center;
                var line = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { text } };
                if (row.Status.Length > 0 && row.Status != "Fully upgraded") line.Children.Add(Ui.Text(row.Status, 10.5, Fonts.NunitoSemiBold, Palette.SageDeep));
                var tile = new Border
                {
                    AutomationId = $"upgrades.building.{row.Id}",
                    MinimumHeightRequest = 44,
                    Padding = new Thickness(12, 4),
                    BackgroundColor = selected ? Palette.Butter : Palette.Page,
                    Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder),
                    StrokeThickness = selected ? 2 : 1.5,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Content = line,
                };
                tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Select(captured.Id)) });
                _list.Children.Add(tile);
            }
        }

        var current = snapshot.Rows.FirstOrDefault(r => r.Id == _selected) ?? snapshot.Rows[0];
        var def = session.Content.Building(current.Id);
        int nextLevel = current.NextLevel > 0 ? current.NextLevel : current.Level + 1;
        int previewLevel = _preview == 0 ? Math.Min(nextLevel, current.MaxLevel) : _preview;
        var shown = def.Level(previewLevel);

        _detail.ClearAndRelease();
        if (current.Id == "kitchen")
            _detail.Children.Add(Ui.Button("upgrades.kitchen.back", "‹ Farmhouse", () => { Select("cottage"); }, ButtonKind.Option));
        var title = Ui.Heading($"Lv {previewLevel} {shown.Name}", 20);
        title.AutomationId = "upgrades.title";
        _detail.Children.Add(title);
        var marker = previewLevel == current.Level ? "You are here" : previewLevel < current.Level ? "Built" : previewLevel == nextLevel ? "Next level" : "Later";
        _detail.Children.Add(Ui.Text($"{current.Name} · {marker}", 12, Fonts.NunitoBold, Palette.MutedText));

        // The level strip: 5 (or 10) chips, your level marked "You".
        var strip = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Padding = new Thickness(2) };
        for (int level = 1; level <= current.MaxLevel; level++)
        {
            int n = level;
            bool isYou = level == current.Level, isPreview = level == previewLevel;
            var chip = new Border
            {
                AutomationId = $"upgrades.level.{level}",
                WidthRequest = 44,
                HeightRequest = 44,
                Margin = new Thickness(0, 0, 6, 6),
                BackgroundColor = isPreview ? Palette.Butter : isYou ? Palette.FreshTint : Palette.Page,
                Stroke = new SolidColorBrush(isPreview ? Palette.Ink : Palette.OptionBorder),
                StrokeThickness = isPreview ? 2 : 1.5,
                StrokeDashArray = level > current.Level ? new DoubleCollection { 3, 2 } : null,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    Spacing = -2,
                    Children =
                    {
                        new Label { Text = $"{level}", FontFamily = Fonts.NunitoExtraBold, FontSize = 14 * Ui.TextScale, TextColor = Palette.Text, HorizontalTextAlignment = TextAlignment.Center },
                        new Label { Text = isYou ? "You" : level < current.Level ? "✓" : "", FontFamily = Fonts.NunitoBold, FontSize = 9.5 * Ui.TextScale, TextColor = Palette.MutedText, HorizontalTextAlignment = TextAlignment.Center },
                    },
                },
            };
            SemanticProperties.SetDescription(chip, $"Level {level}{(isYou ? ", you are here" : level < current.Level ? ", built" : "")}");
            chip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _preview = n; Refresh(); Host.Report(); }) });
            strip.Children.Add(chip);
        }
        _detail.Children.Add(strip);

        var effect = Ui.Text(shown.Effect, 13.5, Fonts.NunitoSemiBold);
        effect.AutomationId = "upgrades.effect";
        _detail.Children.Add(effect);

        var kitchen = current.Id == "cottage" ? snapshot.Rows.FirstOrDefault(r => r.Id == "kitchen") : null;
        if (kitchen is not null)
        {
            string next = kitchen.Status.Length > 0 ? kitchen.Status : $"next: {kitchen.NextName}";
            _detail.Children.Add(Ui.Button("upgrades.kitchen", $"Kitchen · {kitchen.LevelName} · Lv {kitchen.Level} of {kitchen.MaxLevel} · {next} ›", () => Select("kitchen"), ButtonKind.Option));
        }

        if (previewLevel != nextLevel || current.NextName is null)
        {
            if (current.NextName is null && previewLevel == current.Level) _detail.Children.Add(Ui.Text("Fully upgraded. Nothing more to build here.", 12.5, Fonts.NunitoBold, Palette.SageDeep));
            return;
        }

        // NEXT UPGRADE: the cost, each material with what you have, and the button.
        _detail.Children.Add(Ui.Text("NEXT UPGRADE", 11, Fonts.NunitoExtraBold, Palette.MutedText));
        var costs = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        if (current.Coins > 0)
            costs.Children.Add(Chip("upgrades.cost.coins", "ui/icons/coins", $"{current.Coins:N0} coins", snapshot.Coins >= current.Coins));
        foreach (var m in current.Materials)
            costs.Children.Add(Chip($"upgrades.cost.{m.ItemId}", ItemArt.Icon(m.ItemId), $"{m.Name} {m.Have} / {m.Need}", m.Have >= m.Need));
        _detail.Children.Add(costs);

        string label;
        ButtonKind kind;
        Action tap;
        if (current.Status.StartsWith("Building", StringComparison.Ordinal))
        {
            label = current.Status;
            kind = ButtonKind.NotYet;
            tap = () => Host.Toast("Work is already under way. It will be ready after you sleep.");
        }
        else if (current.Locked is not null)
        {
            label = current.Locked;
            kind = ButtonKind.NotYet;
            tap = () => Host.Toast(current.Locked.StartsWith("Opens", StringComparison.Ordinal) ? $"{current.Locked}: the story brings this one." : $"{current.Locked}.");
        }
        else
        {
            // The café and the Old Inn are restored piece by piece on their own screens.
            string? restore = current.Level != 1 ? null : current.Id switch { "cafe" => "cafe", "inn" => "innrestore", _ => null };
            label = restore is not null ? current.Id == "inn" ? "Restore it at the inn" : "Restore it at the café" : current.Kind == "farm" ? "Ask the shopkeeper" : "Help fund this upgrade";
            kind = current.CanAfford || restore is not null ? ButtonKind.Main : ButtonKind.NotYet;
            string id = current.Id;
            tap = () =>
            {
                if (restore is not null && Host.Knows(restore)) { Host.Go(restore); return; }
                var result = session.Execute(new UpgradeBuilding(id));
                if (!result.Ok && result.Reason is not null) Host.Toast(result.Reason);
                Refresh();
                Host.Report();
            };
        }
        var button = Ui.Button("upgrades.book", label, tap, kind);
        _detail.Children.Add(button);
        var note = Ui.Text(current.Missing ?? $"Builds over {(session.State.Level("workshop") >= 5 ? "1 night" : "2 days")}.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        note.AutomationId = "upgrades.note";
        _detail.Children.Add(note);
    }

    private static Border Chip(string id, string icon, string text, bool enough)
    {
        var label = Ui.Text(text, 12, Fonts.NunitoExtraBold, enough ? Palette.Text : Palette.BerryDeep);
        label.VerticalOptions = LayoutOptions.Center;
        // Not enough is also said in words, with a "need more" mark, never by colour alone.
        if (!enough) label.Text = text + " · need more";
        var chip = Ui.Flat(Ui.Pill(id, Row(5, new AssetIcon(icon, 18), label), height: 30));
        chip.Margin = new Thickness(0, 0, 6, 6);
        chip.BackgroundColor = enough ? Palette.FreshTint : Palette.WarningTint;
        return chip;
    }
}
