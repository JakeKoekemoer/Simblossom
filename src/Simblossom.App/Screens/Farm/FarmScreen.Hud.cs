using System.Globalization;
using System.Numerics;
using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Debugging;
using Simblossom.App.World;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>The farm's HUD, cards, world tags and toast (Appendix D "Farm", design positions in 915 × 412 units).</summary>
public sealed partial class FarmScreen
{
    private const double DesignWidth = 915, DesignHeight = 412;

    private readonly FarmEffects _effects = new();
    private AbsoluteLayout _hud = null!;
    private AbsoluteLayout _tags = null!;
    private readonly Dictionary<string, Border> _tagViews = new(StringComparer.Ordinal);

    private Label _dateLabel = null!, _weatherLabel = null!, _taskLabel = null!, _coinsLabel = null!, _staminaLabel = null!, _actionLabel = null!, _seedLabel = null!;
    private AssetIcon _weatherIcon = null!, _tomorrowIcon = null!, _actionIcon = null!, _seedIcon = null!;
    private Grid _staminaBarHost = null!;
    private Border _seedChip = null!, _hint = null!, _toast = null!, _card = null!, _sheet = null!, _rest = null!, _overviewPanel = null!;
    private Label _toastLabel = null!, _restLabel = null!, _benchHint = null!, _charmLabel = null!;
    private Grid _restBarHost = null!;
    private readonly Dictionary<Tool, Border> _toolButtons = [];
    private int _toastToken;
    private string? _cardKind;
    private bool _digUpArmed;

    private bool _hudBuiltOnce, _leftHanded, _iconLabels;
    private GraphicsView? _overviewMap;

    /// <summary>Settings changed: effects, outlines and the handed layout apply at once; text size rebuilds the HUD.</summary>
    public void ApplySettings(bool reducedEffects, bool strongOutlines, bool leftHanded, bool rebuild, bool iconLabels = false)
    {
        _effects.Reduced = reducedEffects;
        if (_session is not null) _session.FishingReducedEffects = reducedEffects;
        Canvas.Scene.ReducedEffects = reducedEffects;
        Canvas.Scene.StrongOutlines = strongOutlines;
        bool iconsChanged = iconLabels != _iconLabels;
        _iconLabels = iconLabels;
        if (iconsChanged && !rebuild && leftHanded == _leftHanded)
        {
            // SB-6: only the tags change, so they are drawn again and the rest of the HUD stays.
            foreach (var pill in _tagViews.Values) _tags.Children.Remove(pill);
            _tagViews.Clear();
            RefreshHud();
        }
        if (rebuild || leftHanded != _leftHanded)
        {
            _leftHanded = leftHanded;
            Children.Remove(_hud);
            Children.Remove(_tags);
            _tagViews.Clear();
            _toolButtons.Clear();
            _cardKind = null;
            BuildHud();
            if (Width > 0 && Height > 0) _hud.Scale = Math.Min(Width / DesignWidth, Height / DesignHeight);
            RefreshHud();
        }
        Canvas.Wake();
    }

    /// <summary>Another screen is wanted: "calendar", "journal", "map", "satchel", "menu", "endofday", "plotdetails:A1", "storage", "upgrades", "build:north".</summary>
    public event Action<string>? Navigate;

    private void BuildHud()
    {
        if (!_hudBuiltOnce)
        {
            _hudBuiltOnce = true;
            Canvas.Scene.Effects = _effects;
            Canvas.Scene.DecorDefs = _game.Content.Decor;
            Canvas.AnimateEffects = dt =>
            {
                bool busy = _effects.Advance(dt);
                UpdateFishing();
                UpdateBenchThought();
                TrackVisitor(dt);
                if (VisitorBusy) busy = true;
                return busy;
            };
            Canvas.CameraChanged += PositionTags;
            Canvas.CameraChanged += () =>
            {
                if (_overviewPanel is { IsVisible: true }) _overviewMap?.Invalidate();
            };
        }

        // World tags (field signs, for-sale and build tags) follow the camera; they sit in screen units.
        _tags = new AbsoluteLayout { InputTransparent = true, CascadeInputTransparent = false, SafeAreaEdges = SafeAreaEdges.None };
        Children.Add(_tags);

        // The HUD is laid out in the design's 915 × 412 units and scaled uniformly to the screen (D1).
        _hud = new AbsoluteLayout
        {
            WidthRequest = DesignWidth,
            HeightRequest = DesignHeight,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
            CascadeInputTransparent = false,
            SafeAreaEdges = SafeAreaEdges.None,
        };
        Children.Add(_hud);
        SizeChanged += (_, _) =>
        {
            if (Width > 0 && Height > 0) _hud.Scale = Math.Min(Width / DesignWidth, Height / DesignHeight);
        };

        // Top left: date and weather, then the task chip.
        _weatherIcon = new AssetIcon("ui/icons/sunny", 22) { VerticalOptions = LayoutOptions.Center };
        _dateLabel = Ui.Text("", 14, Fonts.FrauncesBold);
        _tomorrowIcon = new AssetIcon("ui/icons/rain", 18) { VerticalOptions = LayoutOptions.Center };
        _weatherLabel = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        Place(Ui.Pill("farm.hud.date", Row(8, _weatherIcon, _dateLabel, Divider(), _tomorrowIcon, _weatherLabel), onTap: () => Navigate?.Invoke("calendar")), 28, 16);

        _taskLabel = Ui.Text("", 12.5, Fonts.NunitoBold);
        _taskLabel.LineBreakMode = LineBreakMode.TailTruncation;
        _taskLabel.MaximumWidthRequest = 300;
        Place(Ui.Pill("farm.hud.task", Row(6, new AssetIcon("ui/icons/journal", 18) { VerticalOptions = LayoutOptions.Center }, _taskLabel, Ui.Text("›", 14, Fonts.NunitoExtraBold)), onTap: () => Navigate?.Invoke("journal"), height: 32), 28, 60);

        // Top right: coins, stamina, Map, Satchel, Menu.
        _coinsLabel = Ui.Text("", 14, Fonts.FrauncesBold, Palette.Page);
        Place(Ui.Pill("farm.hud.coins", Row(6, new AssetIcon("ui/icons/coins", 20) { VerticalOptions = LayoutOptions.Center }, _coinsLabel), dark: true), 610, 16, 112);

        _staminaLabel = Ui.Text("", 11, Fonts.NunitoBold, Palette.Page);
        _staminaBarHost = new Grid { VerticalOptions = LayoutOptions.Center };
        Place(Ui.Pill("farm.hud.stamina", Row(6, _staminaLabel, _staminaBarHost), dark: true, height: 28), 578, 58);

        // SB-21: the charm pill sits beside the stamina pill and opens the Charm sheet.
        _charmLabel = Ui.Text("", 11.5, Fonts.NunitoBold, Palette.Page);
        Place(Ui.Pill("farm.hud.charm", Row(6, new AssetIcon("ui/icons/seeds", 16) { VerticalOptions = LayoutOptions.Center }, _charmLabel), dark: true, onTap: ShowCharmSheet, height: 36), 420, 54);

        Place(Ui.RoundButton("farm.hud.map", "ui/icons/map", () => Navigate?.Invoke("map")), 735, 12);
        Place(Ui.RoundButton("farm.hud.satchel", "ui/icons/satchel", () => Navigate?.Invoke("satchel")), 787, 12);
        Place(Ui.RoundButton("farm.hud.menu", null, () => Navigate?.Invoke("menu"), glyph: "≡"), 839, 12);

        // Right edge: overview map, zoom in, zoom out.
        Place(Ui.RoundButton("farm.hud.overview", "ui/icons/map", ToggleOverview, size: 40, fill: Palette.Butter), 841, 104);
        Place(Ui.RoundButton("farm.hud.zoomin", null, () => { Canvas.ZoomIn(); ReportProbeSoon(); }, size: 40, glyph: "+"), 841, 152);
        Place(Ui.RoundButton("farm.hud.zoomout", null, () => { Canvas.ZoomOut(); ReportProbeSoon(); }, size: 40, glyph: "−"), 841, 198);
#if DEBUG
        // Debug builds only: the Debug menu (P22.1). Release builds have neither the button nor the panel.
        Place(Ui.RoundButton("farm.hud.debug", null, () => Navigate?.Invoke("debug"), size: 40, glyph: "🐞", fill: Palette.Butter), 841, 244);
#endif

        BuildOverview();

        // Bottom left: the tool dock and the seed chip.
        var dock = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
        foreach (var (tool, icon, id) in new[]
                 {
                     (Tool.WateringCan, "ui/icons/watering_can", "farm.dock.can"), (Tool.Hoe, "ui/icons/hoe", "farm.dock.hoe"),
                     (Tool.Seeds, "ui/icons/seeds", "farm.dock.seeds"), (Tool.Basket, "ui/icons/basket", "farm.dock.basket"),
                 })
        {
            var captured = tool;
            var button = Ui.RoundButton(id, icon, () => Do(new SelectTool(captured)), size: 46);
            button.Shadow = null!;
            _toolButtons[tool] = button;
            dock.Children.Add(button);
        }
        Place(Ui.Panel("farm.dock", dock, radius: 30, padding: new Thickness(8, 6)), _leftHanded ? 665 : 26, 340);

        _seedIcon = new AssetIcon("produce/lettuce", 22) { VerticalOptions = LayoutOptions.Center };
        _seedLabel = Ui.Text("", 12.5, Fonts.NunitoBold);
        _seedChip = Ui.Pill("farm.dock.seedchip", Row(6, _seedIcon, _seedLabel, Ui.Text("›", 14, Fonts.NunitoExtraBold)), onTap: () => Do(new NextSeed()), height: 34);
        Place(_seedChip, _leftHanded ? 700 : 30, 298);

        // Bottom right: the moon and the green action button.
        Place(Ui.RoundButton("farm.moon", "ui/icons/sleep", AskEndOfDay, size: 44, fill: Palette.DarkInk), _leftHanded ? 119 : 752, 350);

        _actionIcon = new AssetIcon("ui/icons/hoe", 30) { HorizontalOptions = LayoutOptions.Center };
        _actionLabel = Ui.Text("Clear", 12.5, Fonts.NunitoExtraBold, Palette.Page);
        _actionLabel.HorizontalTextAlignment = TextAlignment.Center;
        var action = new Border
        {
            AutomationId = "farm.action",
            WidthRequest = 80,
            HeightRequest = 80,
            BackgroundColor = Palette.SageDeep,
            Stroke = new SolidColorBrush(Palette.DarkInk),
            StrokeThickness = 2,
            StrokeShape = new Ellipse(),
            Shadow = Ui.SoftShadow(),
            Content = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { _actionIcon, _actionLabel } },
        };
        action.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(UseAction) });
        _actionButton = action;
        Place(action, _leftHanded ? 29 : 806, 316);

        // Hint, toast, card, sheet, rest overlay: created hidden.
        _hint = Ui.Pill("farm.hint", Ui.Text("Drag to look around · + and − zoom · tap anything", 12, Fonts.NunitoBold, Palette.Page), dark: true, height: 30);
        Place(_hint, 28, 100); // P15.4: it used to sit at (306, 62), over the charm and stamina pills

        BuildFishingHud();

        _toastLabel = Ui.Text("", 13, Fonts.NunitoBold, Palette.Page);
        _toastLabel.LineBreakMode = LineBreakMode.TailTruncation;
        _toastLabel.MaximumWidthRequest = 460;
        _toast = Ui.Pill("farm.toast", Row(8, Ui.Text("✓", 14, Fonts.NunitoExtraBold, Palette.Sage), _toastLabel), dark: true, height: 34);
        _toast.IsVisible = false;
        _toast.HorizontalOptions = LayoutOptions.Center;
        AbsoluteLayout.SetLayoutBounds(_toast, new Rect(0.5, 148, AbsoluteLayout.AutoSize, 34));
        AbsoluteLayout.SetLayoutFlags(_toast, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.XProportional);
        _hud.Children.Add(_toast);

        _card = Ui.Panel("farm.card", new Grid(), radius: 20, padding: new Thickness(14, 8));
        _card.IsVisible = false;
        Place(_card, _leftHanded ? 175 : 262, 344, 478, 56);

        _sheet = Ui.Panel("farm.sheet", new Grid(), radius: 22, padding: new Thickness(16, 12));
        _sheet.IsVisible = false;
        Place(_sheet, 230, 52, 456, 296);

        BuildBenchHud();
    }

    // ---- small layout helpers ----

    private void Place(View view, double x, double y, double width = -1, double height = -1)
    {
        AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, width < 0 ? AbsoluteLayout.AutoSize : width, height < 0 ? AbsoluteLayout.AutoSize : height));
        _hud.Children.Add(view);
    }

    private static HorizontalStackLayout Row(double spacing, params View[] children)
    {
        var row = new HorizontalStackLayout { Spacing = spacing, VerticalOptions = LayoutOptions.Center };
        foreach (var child in children)
        {
            child.VerticalOptions = LayoutOptions.Center;
            row.Children.Add(child);
        }
        return row;
    }

    private static BoxView Divider() => new() { Color = Palette.OptionBorder, WidthRequest = 1.5, HeightRequest = 18 };

    private CommandResult Do(ICommand command)
    {
        Diagnostics.Crumb($"command {command.GetType().Name}"); // the name only: a report holds no save data
        Diagnostics.Crumb($"command {command.GetType().Name}"); // the name only: a report holds no save data
        var result = _session?.Execute(command) ?? CommandResult.Refused("No farm is open.");
        RefreshHud();
        Canvas.Wake();
        return result;
    }

    // ---- refresh ----

    private void RefreshHud()
    {
        if (_hud is null || _session is null) return;
        var snapshot = _session.Snapshot;
        var hud = snapshot.Hud;

        _weatherIcon.Key = hud.WeatherIcon;
        _dateLabel.Text = $"{hud.Weekday[..3]} · {hud.ShortDateText}";
        var tomorrow = _session.State.Forecast.Days[1];
        _tomorrowIcon.Key = Simblossom.Engine.SnapshotBuilder.WeatherIcon(tomorrow);
        _weatherLabel.Text = $"{tomorrow.ToWords()} tomorrow";
        _taskLabel.Text = hud.TaskText;
        _coinsLabel.Text = hud.Coins.ToString("N0", CultureInfo.InvariantCulture);
        _staminaLabel.Text = StaminaPresenter.Words(hud.Stamina, hud.StaminaMax, hud.RestedCharges);
        _charmLabel.Text = CharmPresenter.PillText(hud.Charm);
        _staminaBarHost.Children.Clear();
        _staminaBarHost.Children.Add(Ui.Bar(hud.StaminaMax == 0 ? 0 : hud.Stamina / (double)hud.StaminaMax, Palette.Sage, 36, 7));

        foreach (var (tool, button) in _toolButtons)
        {
            bool selected = tool == hud.SelectedTool;
            button.BackgroundColor = selected ? Palette.Butter : Palette.Page;
            button.Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder);
        }

        _actionLabel.Text = hud.ToolVerb;
        _actionIcon.Key = hud.SelectedTool switch
        {
            Tool.WateringCan => "ui/icons/watering_can",
            Tool.Hoe => "ui/icons/hoe",
            Tool.Seeds => "ui/icons/seeds",
            _ => "ui/icons/basket",
        };

        _seedChip.IsVisible = hud.SelectedTool == Tool.Seeds;
        if (hud.SelectedSeed is not null)
        {
            _seedIcon.Key = "produce/" + hud.SelectedSeed;
            _seedLabel.Text = $"{hud.SelectedSeedName} × {hud.SelectedSeedCount}";
        }
        else
        {
            _seedLabel.Text = "No seeds";
        }

        UpdateBenchHud(_session.Farmer.Sitting, _session.Bench?.Full ?? false, hud.Stamina, hud.StaminaMax);

        if (_cardKind == "plot" && Canvas.Scene.SelectedPlotId is { } plotId) ShowPlotCard(plotId, keepArmed: true);
        RefreshDecorHints();
        RefreshTags(snapshot);
    }

    // ---- the green button, the moon ----

    private void UseAction()
    {
        _hint.IsVisible = false;
        // The tile the player tapped, or else the one the farmer is standing on (SB-4).
        string? plotId = Canvas.Scene.SelectedPlotId ?? _session?.PlotUnderFarmer();
        if (plotId is null)
        {
            ShowToast("Walk onto a plot, or tap one, then use the tool.");
            return;
        }
        if (Canvas.Scene.SelectedPlotId is null) SelectPlot(plotId);
        Do(new UseTool(plotId));
    }

    private void AskEndOfDay()
    {
        if (_session is null) return;
        if (NavigateHandles("endofday"))
        {
            CloseCards();
            Navigate?.Invoke("endofday");
            return;
        }
        var tomorrow = _session.State.Date.Next();
        ShowCard("endofday", "End the day?", "Sleeping moves the farm on to the morning.",
            ("farm.card.sleep", $"Sleep until {tomorrow.Weekday}", ButtonKind.Main, () =>
            {
                CloseCards();
                if (Navigate is not null && NavigateHandles("endofday")) Navigate.Invoke("endofday");
                else Do(new Sleep());
            }),
            ("farm.card.keepworking", "Keep working", ButtonKind.Option, CloseCards));
    }

    /// <summary>Set by the host: which screens exist already. Anything else falls back to a toast or a built-in card.</summary>
    public Func<string, bool> NavigateHandles { get; set; } = _ => false;

    private void Go(string screen)
    {
        if (NavigateHandles(screen.Split(':')[0])) Navigate?.Invoke(screen);
        else ShowToast("That part of the farm opens in a later step.");
    }

    // ---- selection and cards ----

    private void SelectPlot(string plotId)
    {
        _hint.IsVisible = false;
        Canvas.Scene.SelectedPlotId = plotId;
        _digUpArmed = false;
        ShowPlotCard(plotId);
    }

    private void CloseCards()
    {
        bool wasOpen = _card.IsVisible || _sheet.IsVisible;
        _card.IsVisible = false;
        _sheet.IsVisible = false;
        if (_sheetStroke is not null) { _sheet.Stroke = _sheetStroke; _sheet.StrokeThickness = _sheetThickness; }
        _overviewPanel.IsVisible = false;
        _cardKind = null;
        _digUpArmed = false;
        Canvas.Scene.SelectedPlotId = null;
        Canvas.Wake();
        ReportProbeSoon();
        if (wasOpen) _session?.Signal("card.closed"); // the walkthrough waits for the cottage card to be closed
    }

    private void ShowPlotCard(string plotId, bool keepArmed = false)
    {
        var plot = _session?.Snapshot.Plot(plotId);
        if (plot is null) return;
        if (!keepArmed) _digUpArmed = false;

        string title = plot.Status switch
        {
            PlotStatus.Overgrown => $"{plot.Id} · Overgrown",
            PlotStatus.Empty => $"{plot.Id} · Empty soil",
            _ => $"{plot.Id} · {plot.CropName}",
        };
        string detail = plot.Status switch
        {
            PlotStatus.Overgrown => "Weeds: clear it with the hoe",
            PlotStatus.Empty => $"{plot.SoilWords} · {plot.WaterWords.ToLowerInvariant()}",
            _ => $"{plot.StageWords} · {plot.WaterWords.ToLowerInvariant()}" + (plot.Nibbled ? " · nibbled by rabbits" : ""),
        };

        var buttons = new List<(string, string, ButtonKind, Action)>();
        if (plot.Sprinkler is not null)
        {
            title = $"{plot.Id} · {(plot.Sprinkler == Simblossom.Domain.Farming.SprinklerService.Fine ? "Quality sprinkler" : "Sprinkler")}";
            detail = "Waters the plots around it each night";
            buttons.Add(("farm.plotcard.pickup", "Pick up", ButtonKind.Option, () => Sprinkle(plotId, new PickUpSprinkler(plotId))));
        }
        else if (plot.Status == PlotStatus.Empty && !plot.Indoor)
        {
            foreach (var (kind, label) in new[] { (Simblossom.Domain.Farming.SprinklerService.Basic, "Sprinkler"), (Simblossom.Domain.Farming.SprinklerService.Fine, "Quality sprinkler") })
            {
                int spare = Simblossom.Domain.Farming.SprinklerService.Spare(_session!.State, kind);
                if (spare > 0) buttons.Add(($"farm.plotcard.{kind}", $"{label} ({spare})", ButtonKind.Main, () => Sprinkle(plotId, new PlaceSprinkler(plotId, kind))));
            }
        }
        if (plot.CropId is not null)
        {
            buttons.Add(("farm.plotcard.digup", _digUpArmed ? "Tap again to dig up" : "Dig up", _digUpArmed ? ButtonKind.Suggested : ButtonKind.Option, () =>
            {
                if (!_digUpArmed)
                {
                    // First tap asks: the button turns gold. Second tap digs.
                    _digUpArmed = true;
                    ShowPlotCard(plotId, keepArmed: true);
                    return;
                }
                _digUpArmed = false;
                Do(new DigUp(plotId, Confirmed: true));
            }));
        }
        if (plot.Status != PlotStatus.Overgrown) buttons.Add(("farm.plotcard.details", "Details", ButtonKind.Option, () => Go($"plotdetails:{plotId}")));

        ShowCard("plot", title, detail, buttons.ToArray());
    }

    private void Sprinkle(string plotId, ICommand command)
    {
        var result = Do(command);
        if (!result.Ok && result.Reason is not null) ShowToast(result.Reason);
        ShowPlotCard(plotId);
    }

    /// <summary>Automation ids for the next card's title, detail and close button, when it is not the common ones (the pond card).</summary>
    private (string Title, string Detail, string Close)? _cardIds;

    private void ShowCard(string kind, string title, string detail, params (string Id, string Text, ButtonKind Kind, Action OnTap)[] buttons)
    {
        var ids = _cardIds ?? ("farm.card.title", "farm.card.detail", "farm.card.close");
        _cardIds = null;
        _cardKind = kind;
        _sheet.IsVisible = false;

        var grid = new Grid { ColumnSpacing = 8, VerticalOptions = LayoutOptions.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var titleLabel = Ui.Text(title, 14, Fonts.FrauncesBold);
        titleLabel.LineBreakMode = LineBreakMode.TailTruncation;
        titleLabel.AutomationId = ids.Title;
        var detailLabel = Ui.Text(detail, 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
        detailLabel.LineBreakMode = LineBreakMode.TailTruncation;
        detailLabel.AutomationId = ids.Detail;
        grid.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { titleLabel, detailLabel } }, 0);

        int column = 1;
        foreach (var (id, text, buttonKind, onTap) in buttons)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var button = Ui.Button(id, text, onTap, buttonKind, fontSize: 12.5);
            button.MinimumHeightRequest = 38;
            button.Padding = new Thickness(12, 4);
            button.VerticalOptions = LayoutOptions.Center;
            grid.Add(button, column++);
        }
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var close = Ui.RoundButton(ids.Close, null, CloseCards, size: 34, glyph: "×");
        close.Shadow = null!;
        close.VerticalOptions = LayoutOptions.Center;
        grid.Add(close, column);

        _card.Content = grid;
        _card.IsVisible = true;
        ReportProbeSoon();
    }

    /// <summary>The farmer reached what was tapped: open its card or screen.</summary>
    private void OnArrived(TargetId target)
    {
        if (_session is null) return;
        switch (target.Kind)
        {
            case TargetId.Plot:
                Canvas.Scene.SelectedPlotId = target.Key;
                ShowPlotCard(target.Key);
                break;

            case TargetId.Ground:
                // SB-4: nobody has to pick a tile. Walk onto the field and stop, and the tile under the farmer is the one selected.
                if (_session.PlotUnderFarmer() is { } under) SelectPlot(under);
                break;

            case TargetId.Building:
                ShowBuildingCard(target.Key);
                break;

            case TargetId.Lot:
                ShowLotCard(target.Key);
                break;

            case TargetId.Sign:
                ShowFieldSheet(target.Key);
                break;

            case TargetId.Bench:
                Do(new Sit());
                break;

            case TargetId.OrderBox:
                Go("journal:slips");
                break;

            case TargetId.Debris:
                ShowDebrisCard(target.Key);
                break;

            case TargetId.Clutter:
                ShowClutterCard(target.Key);
                break;

            case TargetId.Decor:
                OnDecorSpot(target.Key);
                break;

            case TargetId.Pond:
                ShowPondCard();
                break;

            case TargetId.Footbridge:
                ShowFootbridgeCard();
                break;
        }
    }

    private void ShowDebrisCard(string spotId)
    {
        var spot = _game.Layout.Debris.FirstOrDefault(d => d.Id == spotId);
        if (spot is null || _session!.State.ClearedDebris.Contains(spotId)) return;

        string name = Simblossom.Domain.Construction.DebrisService.Name(spot.Kind);
        bool picking = spot.Kind == "mushrooms";
        ShowCard("debris", name, Simblossom.Domain.Construction.DebrisService.Promise(spot.Kind),
            ("farm.card.clear", picking ? "Pick them" : "Clear it", ButtonKind.Main, () =>
            {
                Do(new ClearDebris(spotId));
                CloseCards();
            }));
    }

    private void ShowClutterCard(string spotId)
    {
        var spot = _game.Layout.ClutterSpots.FirstOrDefault(c => c.Id == spotId);
        if (spot is null || _session is null || !Simblossom.Engine.ClutterField.IsPresent(spot, _session.State)) return;
        if (!_game.Content.Clutter.Kinds.TryGetValue(spot.Kind, out var kind)) return;

        int cost = Simblossom.Domain.Player.StaminaService.Cost(Simblossom.Domain.Player.StaminaAction.ClearClutter, _session.State.Pace, _game.Content);
        ShowCard("clutter", $"{kind.Name} · Clear it ({cost} stamina)", kind.Text,
            ("farm.clutter.clear", "Clear", ButtonKind.Main, () =>
            {
                Do(new ClearClutter(spotId));
                CloseCards();
            }));
    }

    private void ShowBuildingCard(string buildingId)
    {
        if (!_game.Layout.Buildings.TryGetValue(buildingId, out var building)) return;
        int level = _session!.State.Level(buildingId);
        string title = $"{building.Name} · Lv {level}";
        switch (buildingId)
        {
            case "cottage" when _session.KitchenOpen:
                ShowCard("building", title, "Home. A night's sleep fills your stamina, and the hearth is warm.",
                    ("farm.card.bed", "Go to bed", ButtonKind.Main, AskEndOfDay),
                    ("farm.card.kitchen", "Cook", ButtonKind.Option, () => { CloseCards(); Go("kitchen"); }),
                    ("farm.card.upgrades", "Upgrades", ButtonKind.Option, () => Go("upgrades:cottage")));
                break;
            case "cottage":
                ShowCard("building", title, "Home. A night's sleep fills your stamina.",
                    ("farm.card.bed", "Go to bed", ButtonKind.Main, AskEndOfDay),
                    ("farm.card.upgrades", "Upgrades", ButtonKind.Option, () => Go("upgrades:cottage")));
                break;
            case "shed":
                ShowCard("building", title, $"Storage: {_session.Snapshot.Inventory.StorageUsed} of {_session.Snapshot.Inventory.StorageCapacity} spaces used.",
                    ("farm.card.storage", "Open storage", ButtonKind.Main, () => Go("storage")),
                    ("farm.card.upgrades", "Upgrades", ButtonKind.Option, () => Go("upgrades:shed")));
                break;
            case "greenhouse":
                ShowCard("building", title, "Beds under cover grow any crop in any season.",
                    ("farm.card.waterbeds", "Open the beds", ButtonKind.Main, () => { if (Do(new VisitGreenhouse()).Ok) Go("greenhouse"); }),
                    ("farm.card.upgrades", "Upgrades", ButtonKind.Option, () => Go("upgrades:greenhouse")));
                break;
            default:
                ShowCard("building", title, "Visit every day: a hen that is fed lays an egg the next morning.",
                    ("farm.card.eggs", "Collect eggs", ButtonKind.Main, () => { Do(new CollectEggs()); CloseCards(); }),
                    ("farm.card.upgrades", "Upgrades", ButtonKind.Option, () => Go("upgrades:coop")));
                break;
        }
    }

    /// <summary>The broken footbridge: what mending it needs, and the button that books it (B27).</summary>
    private void ShowFootbridgeCard()
    {
        var row = _session!.BuildUpgrades().Rows.First(r => r.Id == TargetId.Footbridge);
        if (row.NextName is null) return;
        string needs = string.Join(" · ", row.Materials.Select(m => $"{m.Name} {m.Have}/{m.Need}").Append($"{row.Coins} coins"));
        string words = row.Status.Length > 0 ? row.Status : row.Locked ?? (row.CanAfford ? "Mend it" : "Not enough yet");
        ShowCard("footbridge", row.LevelName, needs,
            ("farm.card.mend", words, row.CanAfford ? ButtonKind.Main : ButtonKind.NotYet, () =>
            {
                var result = Do(new UpgradeBuilding(TargetId.Footbridge));
                if (result.Ok) CloseCards();
                if ((result.Ok ? result.Note : result.Reason) is { } note) ShowToast(note);
            }));
    }

    private void ShowLotCard(string lotKey)
    {
        var lot = _game.Layout.Lot(lotKey);
        if (lot is null) return;
        int plots = _game.Layout.Fields.TryGetValue(lotKey, out var field) ? field.Plots.Count : 0;
        bool forSale = lot.IsParcel && _session!.State.Flags.GetValueOrDefault($"lot.owned.{lotKey}") == 0;

        string? built = _session!.BuiltOn(lotKey);
        if (built is not null)
        {
            ShowBuiltLotCard(lotKey, built);
            return;
        }

        if (forSale)
        {
            int coins = _session!.State.Wallet.Coins;
            string? blocked = _session.LandBlocker(lotKey);
            bool open = blocked is null;
            bool starsShort = !open && lot.Stars > Simblossom.Domain.Village.InnService.Stars(_session.State) && _session.Chapter >= 2;
            string reason = starsShort ? $"Needs {lot.Stars} ★" : !open ? "Not for sale yet" : coins >= lot.Price ? $"Buy for {lot.Price}" : $"Need {lot.Price - coins} more";
            string detail = starsShort ? blocked! : $"Room for {plots} plots · {lot.Price.ToString("N0", CultureInfo.InvariantCulture)} coins";
            ShowCard("lot", lot.Name, detail,
                ("farm.card.buy", reason, open && coins >= lot.Price ? ButtonKind.Main : ButtonKind.NotYet, () =>
                {
                    var result = Do(new BuyLand(lotKey));
                    if (result.Ok) CloseCards();
                }));
        }
        else
        {
            ShowCard("lot", lot.Name, $"An empty lot with room for {plots} plots or one building.",
                ("farm.card.build", "Build here ›", ButtonKind.Main, () => Go($"build:{lotKey}")));
        }
    }

    /// <summary>What is standing on a lot: its card says what it does and offers its job and "Clear lot".</summary>
    private void ShowBuiltLotCard(string lotKey, string built)
    {
        var item = _game.Layout.BuildMenu.FirstOrDefault(b => b.Key == built);
        string name = item?.Name ?? built;
        var clear = ("farm.card.clearlot", "Clear lot", ButtonKind.Option, (Action)(() => Go($"build:{lotKey}")));
        switch (built)
        {
            case "stand":
                ShowCard("lot", name, $"Holds up to 8 items and sells 4 a night. {Simblossom.Domain.Construction.AnimalService.StandCount(_session!.State)} on the stand now.",
                    ("farm.card.stock", "Stock the stand", ButtonKind.Main, () => Go("stand")), clear);
                break;
            case "hives":
                ShowCard("lot", name, "Bees help nearby crops (+1 yield). A jar of honey every 4 nights.",
                    ("farm.card.honey", "Collect honey", ButtonKind.Main, () => { Do(new CollectHoney()); CloseCards(); }), clear);
                break;
            case "orchard":
                ShowCard("lot", name, "Five fruit trees. Apples in autumn.",
                    ("farm.card.apples", "Pick apples", ButtonKind.Main, () => { Do(new CollectApples()); CloseCards(); }), clear);
                break;
            case "shed":
                ShowCard("lot", name, "Holds 60 more items.",
                    ("farm.card.storage", "Open storage", ButtonKind.Main, () => Go("storage")), clear);
                break;
            case "polytunnel":
                ShowCard("lot", name, "Three sheltered beds. Grows in any weather.",
                    ("farm.card.beds", "Open the beds", ButtonKind.Main, () => Go("greenhouse")), clear);
                break;
            default:
                ShowCard("lot", name, item?.Effect ?? "", clear);
                break;
        }
    }

    /// <summary>Field upgrades: the five fence levels, each with its bonus and price (Appendix B6).</summary>
    private void ShowFieldSheet(string fieldId)
    {
        var field = _session?.Snapshot.Fields.FirstOrDefault(f => f.Id == fieldId);
        if (field is null) return;
        _cardKind = "sheet";
        _card.IsVisible = false;

        var rows = new VerticalStackLayout { Spacing = 4 };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var heading = Ui.Heading($"{field.Name} · fence", 16);
        heading.AutomationId = "farm.sheet.title";
        header.Add(heading, 0);
        var close = Ui.RoundButton("farm.sheet.close", null, CloseCards, size: 32, glyph: "×");
        close.Shadow = null!;
        header.Add(close, 1);
        rows.Children.Add(header);
        rows.Children.Add(Ui.Text($"{field.PlotCount} plots · price = plots × coins per plot", 11, Fonts.NunitoSemiBold, Palette.MutedText));

        foreach (var level in field.Levels)
        {
            var row = new Grid { ColumnSpacing = 8, HeightRequest = 36 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var name = Ui.Text($"Lv {level.Level} · {level.Name}", 12.5, Fonts.NunitoExtraBold);
            var bonus = Ui.Text(level.Bonus, 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
            bonus.LineBreakMode = LineBreakMode.TailTruncation;
            row.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { name, bonus } }, 0);

            UiButton button;
            if (level.Built)
                button = Ui.Button($"farm.sheet.level{level.Level}", "Built", () => ShowToast($"{level.Name} is already built."), ButtonKind.NotYet, fontSize: 11.5);
            else if (level.IsNext)
                button = Ui.Button($"farm.sheet.level{level.Level}", $"Upgrade for {level.Cost}", () =>
                {
                    var result = Do(new UpgradeFence(fieldId));
                    if (result.Ok)
                    {
                        var c = _game.Layout.Fields[fieldId].Centre;
                        _effects.Add(EffectKind.DirtPuff, c.X - 60, c.Y + 20);
                        _effects.Add(EffectKind.DirtPuff, c.X + 60, c.Y + 20);
                        ShowFieldSheet(fieldId);
                    }
                }, ButtonKind.Main, fontSize: 11.5);
            else
                button = Ui.Button($"farm.sheet.level{level.Level}", $"{level.Cost} · needs Lv {level.Level - 1}", () => ShowToast($"Build level {level.Level - 1} first."), ButtonKind.NotYet, fontSize: 11.5);
            button.MinimumHeightRequest = 30;
            button.Padding = new Thickness(10, 2);
            button.VerticalOptions = LayoutOptions.Center;
            row.Add(button, 1);
            rows.Children.Add(row);
        }

        _sheet.Content = rows;
        _sheet.IsVisible = true;
        ReportProbeSoon();
    }

    // ---- the overview map ----

    // The farm's own shape: 2280 × 700.
    private const float OverviewWidth = 270f, OverviewHeight = 83f;

    private void BuildOverview()
    {
        var map = new GraphicsView { WidthRequest = OverviewWidth, HeightRequest = OverviewHeight, AutomationId = "farm.overview.map" };
        map.Drawable = new OverviewDrawable(this);
        map.StartInteraction += (_, e) =>
        {
            if (e.Touches.Length == 0) return;
            // Tap a spot to jump there.
            float wx = e.Touches[0].X / OverviewWidth * _game.Layout.Width, wy = e.Touches[0].Y / OverviewHeight * _game.Layout.Height;
            Canvas.JumpTo(new Vector2(wx, wy));
            map.Invalidate();
        };
        _clutterLegend = Ui.Text("Dark dot: clutter · pale dot: empty decor spot", 10.5, Fonts.NunitoSemiBold, Palette.MutedText);
        _clutterLegend.AutomationId = "farm.overview.legend";
        _clutterLegend.IsVisible = false;
        _overviewPanel = Ui.Panel("farm.overview", new VerticalStackLayout { Spacing = 4, Children = { map, _clutterLegend } }, radius: 14, padding: new Thickness(6));
        _overviewPanel.IsVisible = false;
        Place(_overviewPanel, 546, 104); // clear of the overview button, which closes it again
        _overviewMap = map;
    }

    private void ToggleOverview()
    {
        _hint.IsVisible = false;
        _overviewPanel.IsVisible = !_overviewPanel.IsVisible;
        ReportProbeSoon();
    }

    /// <summary>The whole farm in miniature: gold dots = for sale, cream = empty lots, a frame for the view (DES).</summary>
    private sealed class OverviewDrawable(FarmScreen screen) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            var layout = screen._game.Layout;
            float sx = rect.Width / layout.Width, sy = rect.Height / layout.Height;
            canvas.FillColor = Palette.Meadow;
            canvas.FillRoundedRectangle(rect, 8);
            if (layout.River is { } river)
            {
                var sprites = screen.Canvas.Sprites;
                sprites.DrawFitted(canvas, "scenes/farm_world_map_nobuildings", new RectF(rect.X, rect.Y, river.Map.Rect.X * sx, rect.Height));
                sprites.DrawFitted(canvas, river.Map.Asset, new RectF(rect.X + river.Map.Rect.X * sx, rect.Y, river.Map.Rect.W * sx, rect.Height));
            }
            else screen.Canvas.Sprites.DrawFitted(canvas, "scenes/farm_world_map_nobuildings", rect);

            var session = screen._session;
            if (session is null) return;
            foreach (var lot in layout.Lots)
            {
                if (session.State.Fields.ContainsKey(lot.Key)) continue;
                bool forSale = lot.IsParcel && session.State.Flags.GetValueOrDefault($"lot.owned.{lot.Key}") == 0;
                canvas.FillColor = forSale ? Palette.Thatch : Palette.Page;
                canvas.StrokeColor = Palette.Ink;
                canvas.StrokeSize = 1;
                canvas.FillEllipse(lot.Centre.X * sx - 4, lot.Centre.Y * sy - 4, 8, 8);
                canvas.DrawEllipse(lot.Centre.X * sx - 4, lot.Centre.Y * sy - 4, 8, 8);
            }

            if (screen._showClutterDots)
            {
                canvas.StrokeColor = Palette.Ink;
                canvas.StrokeSize = 0.8f;
                canvas.FillColor = Palette.Ink;
                foreach (var spot in Simblossom.Engine.ClutterField.Present(layout, session.State))
                    canvas.FillEllipse(spot.X * sx - 2.5f, spot.Y * sy - 2.5f, 5, 5);
                canvas.FillColor = Palette.Page;
                foreach (var spot in Simblossom.Engine.DecorField.Present(layout, session.State).Where(s => !session.State.PlacedDecor.ContainsKey(s.Id)))
                {
                    canvas.FillEllipse(spot.X * sx - 2.5f, spot.Y * sy - 2.5f, 5, 5);
                    canvas.DrawEllipse(spot.X * sx - 2.5f, spot.Y * sy - 2.5f, 5, 5);
                }
            }

            var farmer = session.Farmer;
            canvas.FillColor = Palette.Berry;
            canvas.FillEllipse(farmer.X * sx - 3, farmer.Y * sy - 3, 6, 6);

            var view = screen.Canvas.Camera.VisibleWorld;
            canvas.StrokeColor = Palette.Page;
            canvas.StrokeSize = 1.5f;
            canvas.DrawRectangle(Math.Max(0, view.X * sx), Math.Max(0, view.Y * sy),
                Math.Min(rect.Width, view.Right * sx) - Math.Max(0, view.X * sx), Math.Min(rect.Height, view.Bottom * sy) - Math.Max(0, view.Y * sy));
        }
    }

    // ---- world tags ----

    private void RefreshTags(GameSnapshot snapshot)
    {
        var wanted = new Dictionary<string, (WorldTagView Tag, string Icon, Pt At, TargetId Target)>(StringComparer.Ordinal);
        foreach (var field in snapshot.Fields)
        {
            if (_game.Layout.Fields.TryGetValue(field.Id, out var fl))
                wanted[$"farm.tag.sign.{field.Id}"] = (WorldTagPresenter.Present(field.SignText, _iconLabels, field.CanUpgrade), "ui/icons/hoe", fl.Sign, new TargetId(TargetId.Sign, field.Id));
        }
        // The practice farm has no lots for sale.
        bool bridge = _session?.State.Level(FarmLayout.Footbridge) >= 2;
        foreach (var lot in _game.Layout.Lots.Where(l => _session?.IsPractice != true && (bridge || !_game.Layout.AcrossRiver(l))))
        {
            if (_session!.State.Fields.ContainsKey(lot.Key) || _session.State.Flags.GetValueOrDefault($"lot.built.{lot.Key}") != 0) continue;
            bool forSale = lot.IsParcel && _session.State.Flags.GetValueOrDefault($"lot.owned.{lot.Key}") == 0;
            wanted[$"farm.tag.lot.{lot.Key}"] = forSale
                ? (WorldTagPresenter.Present($"For sale · {lot.Price.ToString("N0", CultureInfo.InvariantCulture)}", _iconLabels), "ui/icons/coins", lot.Sign ?? lot.Centre, new TargetId(TargetId.Lot, lot.Key))
                : (WorldTagPresenter.Present("+ Build", _iconLabels), "ui/icons/storage", lot.Centre, new TargetId(TargetId.Lot, lot.Key));
        }

        // From Chapter 2 the broken footbridge says what it is.
        if (_game.Layout.River is { } river && !bridge && _session is { IsPractice: false, Chapter: >= 2 })
            wanted["farm.tag.footbridge"] = (WorldTagPresenter.Present("Broken footbridge", _iconLabels), "ui/icons/hoe",
                new Pt(river.BridgeBox.Centre.X, river.BridgeBox.Y - 6), new TargetId(TargetId.Footbridge));

        foreach (string id in _tagViews.Keys.Where(k => !wanted.ContainsKey(k)).ToList())
        {
            _tags.Children.Remove(_tagViews[id]);
            _tagViews.Remove(id);
        }

        foreach (var (id, tag) in wanted)
        {
            if (_tagViews.TryGetValue(id, out var existing))
            {
                var existingLabel = (Label)((HorizontalStackLayout)existing.Content!).Children[1];
                existingLabel.Text = tag.Tag.Visible;
                existingLabel.IsVisible = tag.Tag.ShowsText;
                SemanticProperties.SetDescription(existing, tag.Tag.Words);
                existing.BindingContext = tag.At;
                continue;
            }
            var target = tag.Target;
            var label = Ui.Text(tag.Tag.Visible, 11.5, Fonts.NunitoExtraBold);
            label.IsVisible = tag.Tag.ShowsText;
            var pill = Ui.Pill(id, Row(5, new AssetIcon(tag.Icon, 15) { VerticalOptions = LayoutOptions.Center }, label), height: TagHeight, onTap: () =>
            {
                if (_session is null) return;
                _hint.IsVisible = false;
                _session.Execute(new WalkTo(target));
                Canvas.Wake();
            });
            pill.Padding = new Thickness(8, 0);
            SemanticProperties.SetDescription(pill, tag.Tag.Words);
            pill.BindingContext = tag.At;
            AbsoluteLayout.SetLayoutBounds(pill, new Rect(0, 0, AbsoluteLayout.AutoSize, TagHeight));
            _tagViews[id] = pill;
            _tags.Children.Add(pill);
        }
        PositionTags();
    }

    private const double TagHeight = 32;

    /// <summary>The HUD's busy areas in the design's 915 x 412 units (the hand-dependent ones follow the Left-handed setting).</summary>
    private IEnumerable<Rect> HudObstacles()
    {
        yield return new Rect(20, 8, 365, 90);
        yield return new Rect(410, 8, 480, 90);
#if DEBUG
        yield return new Rect(830, 98, 60, 196); // the right column, with the Debug button under zoom out
#else
        yield return new Rect(830, 98, 60, 150);
#endif
        yield return _leftHanded ? new Rect(655, 292, 240, 108) : new Rect(20, 292, 235, 108);
        yield return _leftHanded ? new Rect(20, 308, 190, 95) : new Rect(745, 308, 150, 95);
    }

    private void PositionTags()
    {
        var pills = _tagViews.Values.Where(p => p.BindingContext is Pt).ToList();
        var wanted = new List<TagRect>();
        foreach (var pill in pills)
        {
            var at = (Pt)pill.BindingContext!;
            var screen = Canvas.Camera.WorldToScreen(new Vector2(at.X, at.Y));
            double w = pill.Width > 0 ? pill.Width : 90;
            wanted.Add(new TagRect(screen.X - w / 2, screen.Y - TagHeight / 2, w, TagHeight));
        }

        double scale = _hud.Scale > 0 ? _hud.Scale : 1;
        double ox = Width / 2 - DesignWidth * scale / 2, oy = Height / 2 - DesignHeight * scale / 2;
        var obstacles = HudObstacles().Select(r => new TagRect(ox + r.X * scale, oy + r.Y * scale, r.Width * scale, r.Height * scale)).ToList();
        var view = new TagRect(0, 0, Math.Max(Width, 1), Math.Max(Height, 1));
        var placed = TagLayout.Resolve(wanted, obstacles, view);

        for (int i = 0; i < pills.Count; i++)
        {
            var at = (Pt)pills[i].BindingContext!;
            var screen = Canvas.Camera.WorldToScreen(new Vector2(at.X, at.Y));
            pills[i].TranslationX = placed[i].X;
            pills[i].TranslationY = placed[i].Y;
            // Off the screen altogether: hidden (judged by the tag's true place, not its nudged one).
            pills[i].IsVisible = screen.X > -60 && screen.Y > -30 && screen.X < Width + 60 && screen.Y < Height + 30;
        }
    }

    // ---- toast ----

    /// <summary>When the farm sits inside the screen host, toasts go to the host's toast.</summary>
    public Action<string>? ToastOverride { get; set; }

    private void ShowToast(string text)
    {
        if (ToastOverride is not null)
        {
            ToastOverride(text);
            return;
        }
        UiProbe.Toast(text);
        if (_toast is null) return;
        _toastLabel.Text = text;
        _toast.IsVisible = true;
        int token = ++_toastToken;
        // About 2.6 seconds (DES), then it goes; a newer toast keeps the pill up.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(_game.Content.Rules.Presentation.ToastMs), () =>
        {
            if (token == _toastToken) _toast.IsVisible = false;
        });
    }

    // ---- probe ----

    private string[] OpenPanels()
    {
        var open = new List<string>();
        if (_card is { IsVisible: true }) open.Add(_cardKind == "pond" ? "farm.pond.card" : "farm.card." + _cardKind);
        if (_sheet is { IsVisible: true }) open.Add(_cardKind == "catch" ? "farm.catch.card" : "farm.sheet");
        if (_rest is { IsVisible: true }) open.Add("farm.rest");
        if (_session?.Farmer.Sitting == true) open.Add("sitting");
        if (_overviewPanel is { IsVisible: true }) open.Add("farm.overview");
        return open.ToArray();
    }

    private void ReportControls(double density) => UiProbe.Controls(this);

    private void ReportProbeSoon() => Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), ReportProbe);
}
