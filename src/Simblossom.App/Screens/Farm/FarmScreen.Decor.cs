using Simblossom.App.Controls;
using Simblossom.App.World;
using Simblossom.Contracts;
using Simblossom.Domain.Charm;

namespace Simblossom.App.Screens.Farm;

/// <summary>Decorations on the farm (SB-19): the sheet that offers what you own, and the card for one that stands.</summary>
public sealed partial class FarmScreen
{
    /// <summary>The decor spot whose decoration is being moved: the next empty spot tapped takes it.</summary>
    private string? _movingFrom;

    /// <summary>Faint dashed circles on empty spots, only when there is something to place or a decoration is being moved.</summary>
    private void RefreshDecorHints()
    {
        bool show = _session is not null && (_movingFrom is not null || Simblossom.Engine.DecorField.OwnsUnplaced(_session.State, _game.Content.Decor));
        if (Canvas.Scene.ShowEmptyDecorSpots != show)
        {
            Canvas.Scene.ShowEmptyDecorSpots = show;
            Canvas.Wake();
        }
    }

    /// <summary>The farmer arrived at a decor spot (or tapped one while moving a decoration).</summary>
    private void OnDecorSpot(string spotId)
    {
        if (_session is null) return;
        var spot = _game.Layout.DecorSpots.FirstOrDefault(s => s.Id == spotId);
        if (spot is null) return;

        bool occupied = _session.State.PlacedDecor.ContainsKey(spotId);
        if (_movingFrom is { } from)
        {
            if (occupied)
            {
                ShowToast("That spot is taken. Tap an empty one.");
                return;
            }
            _movingFrom = null;
            Do(new MoveDecoration(from, spotId));
            RefreshDecorHints();
            CloseCards();
            return;
        }

        if (occupied) ShowDecorCard(spotId);
        else ShowDecorSheet(spotId);
    }

    private void ShowDecorCard(string spotId)
    {
        if (_session is null || !_session.State.PlacedDecor.TryGetValue(spotId, out string? id)) return;
        if (!_game.Content.Decor.Decorations.TryGetValue(id, out var def)) return;
        bool wall = _game.Layout.DecorSpots.FirstOrDefault(s => s.Id == spotId)?.Wall == true;

        var buttons = new List<(string Id, string Text, ButtonKind Kind, Action OnTap)>();
        // SB-30: a Garden bench is somewhere to sit, with the same view, thoughts, visitors and rest as the cottage bench.
        if (id == "garden_bench") buttons.Add(("farm.decor.sit", "Sit", ButtonKind.Main, () =>
        {
            CloseCards();
            Do(new Sit(spotId));
        }));
        if (!wall)
        {
            buttons.Add(("farm.decor.move", "Move", ButtonKind.Option, () =>
            {
                _movingFrom = spotId;
                CloseCards();
                RefreshDecorHints();
                ShowToast("Tap an empty spot to move it there.");
            }));
        }
        buttons.Add(("farm.decor.putaway", "Put away", ButtonKind.Option, () =>
        {
            var result = Do(new PutAwayDecoration(spotId));
            if (result.Reason is not null) ShowToast(result.Reason);
            RefreshDecorHints();
            CloseCards();
        }));
        ShowCard("decor", $"{def.Name} · +{def.Charm} charm", def.Text, buttons.ToArray());
    }

    private void ShowDecorSheet(string spotId)
    {
        if (_session is null) return;
        bool wall = _game.Layout.DecorSpots.FirstOrDefault(s => s.Id == spotId)?.Wall == true;
        var owned = _game.Content.Decor.Decorations.Values
            .Where(d => d.Wall == wall && _session.State.Inventory.CountEverywhere(d.Id) > 0)
            .OrderBy(d => d.Name, StringComparer.Ordinal)
            .ToList();
        if (owned.Count == 0)
        {
            ShowToast(wall ? "Nothing to hang here yet." : "Nothing to place yet. The workshop makes decorations.");
            return;
        }

        _cardKind = "decorsheet";
        _card.IsVisible = false;

        var rows = new VerticalStackLayout { Spacing = 4 };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var heading = Ui.Heading("Place something here", 16);
        heading.AutomationId = "farm.decor.sheet";
        header.Add(heading, 0);
        var close = Ui.RoundButton("farm.decor.close", null, CloseCards, size: 32, glyph: "×");
        close.Shadow = null!;
        header.Add(close, 1);
        rows.Children.Add(header);

        foreach (var def in owned)
        {
            var captured = def;
            var row = new Grid { ColumnSpacing = 8, HeightRequest = 34 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            int count = _session.State.Inventory.CountEverywhere(def.Id);
            string name = count > 1 ? $"{def.Name} ×{count}" : def.Name;
            row.Add(new VerticalStackLayout
            {
                Spacing = 0,
                VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Text(name, 12.5, Fonts.NunitoExtraBold), Ui.Text($"{def.Name} · +{def.Charm} charm", 10.5, Fonts.NunitoSemiBold, Palette.MutedText) },
            }, 0);
            var place = Ui.Button($"farm.decor.place.{def.Id}", "Place", () =>
            {
                var result = Do(new PlaceDecoration(spotId, captured.Id));
                if (result.Reason is not null) ShowToast(result.Reason);
                else _effects.Add(EffectKind.DirtPuff, _game.Layout.DecorSpots.First(s => s.Id == spotId).X, _game.Layout.DecorSpots.First(s => s.Id == spotId).Y);
                RefreshDecorHints();
                CloseCards();
            }, ButtonKind.Main, fontSize: 11.5);
            place.MinimumHeightRequest = 30;
            place.Padding = new Thickness(10, 2);
            place.VerticalOptions = LayoutOptions.Center;
            row.Add(place, 1);
            rows.Children.Add(row);
        }

        _sheet.Content = rows;
        _sheet.IsVisible = true;
        ReportProbeSoon();
    }
}
