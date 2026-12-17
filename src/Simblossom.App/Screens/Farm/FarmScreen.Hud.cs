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

    private Label _dateLabel = null!, _weatherLabel = null!, _taskLabel = null!, _coinsLabel = null!, _staminaLabel = null!, _actionLabel = null!, _seedLabel = null!;
    private AssetIcon _weatherIcon = null!, _tomorrowIcon = null!, _actionIcon = null!, _seedIcon = null!;
    private Grid _staminaBarHost = null!;
    private Border _seedChip = null!, _hint = null!, _toast = null!, _card = null!, _sheet = null!, _rest = null!, _overviewPanel = null!;
    private Label _toastLabel = null!, _restLabel = null!, _benchHint = null!, _charmLabel = null!;
    private Grid _restBarHost = null!;
    private readonly Dictionary<Tool, Border> _toolButtons = [];
    private int _toastToken;
    private string? _cardKind;
    private string? _cardTitle;
    private string? _lotCardKey;   // the lot whose card is open, so it can be refreshed when the build panel closes (31.1)
    private bool _digUpArmed;

    private bool _hudBuiltOnce, _leftHanded;
    private GraphicsView? _overviewMap;

    /// <summary>The Debug "Animations off" switch: no puffs, sparkles or plops.</summary>
    public bool EffectsOff
    {
        set => _effects.Off = value;
    }

    /// <summary>Settings changed: effects, outlines and the handed layout apply at once; text size rebuilds the HUD.</summary>
    public void ApplySettings(bool reducedEffects, bool strongOutlines, bool leftHanded, bool rebuild)
    {
        _effects.Reduced = reducedEffects;
        if (_session is not null) _session.FishingReducedEffects = reducedEffects;
        Canvas.Scene.ReducedEffects = reducedEffects;
        Canvas.Scene.StrongOutlines = strongOutlines;
        if (rebuild || leftHanded != _leftHanded)
        {
            _leftHanded = leftHanded;
            Children.Remove(_hud);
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
            Canvas.CameraChanged += () =>
            {
                if (_overviewPanel is { IsVisible: true }) _overviewMap?.Invalidate();
            };
        }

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
        // P30.16: the Build button opens the building view (lots, field upgrades, the footbridge), which replaced the floating tags.
        Place(Ui.RoundButton("farm.hud.build", "ui/icons/storage", () => { _hint.IsVisible = false; Navigate?.Invoke("buildview"); }, size: 40, fill: Palette.Butter), 841, 58);
        // P30.20: the Crop overview, every crop on the farm in one list.
        Place(Ui.RoundButton("farm.hud.crops", "ui/icons/seeds", () => { _hint.IsVisible = false; Navigate?.Invoke("crops"); }, size: 40, fill: Palette.Butter), 789, 60);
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
        _dock = Ui.Panel("farm.dock", dock, radius: 30, padding: new Thickness(8, 6));
        Place(_dock, _leftHanded ? 665 : 26, 340);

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
        Ui.UpdateBar(_staminaBarHost, hud.StaminaMax == 0 ? 0 : hud.Stamina / (double)hud.StaminaMax, Palette.Sage, 36, 7);

        foreach (var (tool, button) in _toolButtons)
        {
            bool selected = tool == hud.SelectedTool;
            button.BackgroundColor = selected ? Palette.Butter : Palette.Page;
            button.Stroke = new SolidColorBrush(selected ? Palette.Ink : Palette.OptionBorder);
        }


        if (hud.SelectedSeed is not null)
        {
            _seedIcon.Key = "produce/" + hud.SelectedSeed;
            _seedLabel.Text = $"{hud.SelectedSeedName} × {hud.SelectedSeedCount}";
        }
        else
        {
            _seedLabel.Text = "No seeds";
        }

        UpdateBenchHud(_session.Farmer.Sitting, _session.Farmer.Sitting && (_session.Bench?.Full ?? false), hud.Stamina, hud.StaminaMax);
        UpdateActionHud();

        if (_cardKind == "plot" && Canvas.Scene.SelectedPlotId is { } plotId) ShowPlotCard(plotId, keepArmed: true);
        RefreshDecorHints();
    }

    // ---- the moon ----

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
        UpdateActionHud();
    }

    /// <summary>
    /// 31.1: a panel closed over the farm. The lot card was built for the old state, so after "Clear lot" or a build it still named
    /// the old building: show what stands there now, or close the card when the lot is empty.
    /// </summary>
    public void OnPanelClosed()
    {
        if (_cardKind != "lot" || _lotCardKey is not { } lot || _session is null) return;
        if (_session.BuiltOn(lot) is { } standing) ShowBuiltLotCard(lot, standing);
        else CloseCards();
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
        _cardTitle = null;
        _chosenAction = null;
        SetCardActions([]);
        Canvas.Scene.SelectedPlotId = null;
        UpdateActionHud();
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
        // 31.7: the card's buttons live on the round action button now. Only the end-of-day question keeps its own, because it asks and answers in place.
        bool inline = kind == "endofday";
        if (kind != _cardKind || title != _cardTitle) _chosenAction = null;
        _cardKind = kind;
        _cardTitle = title;
        SetCardActions(inline ? [] : buttons);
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
        foreach (var (id, text, buttonKind, onTap) in inline ? buttons : [])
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
        UpdateActionHud();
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
                if (_session.BuiltOn(target.Key) is { } standing) ShowBuiltLotCard(target.Key, standing);
                else Navigate?.Invoke("buildview:" + BuildingViewPresenter.Argument(target));
                break;

            case TargetId.Sign:
                Navigate?.Invoke("buildview:" + BuildingViewPresenter.Argument(target));
                break;

            case TargetId.Bench:
                Do(new Sit());
                break;

            case TargetId.OrderBox:
                Go("journal:slips");
                break;

            case TargetId.Debris:
                ReachFor(target);
                ShowDebrisCard(target.Key);
                break;

            case TargetId.Clutter:
                ReachFor(target);
                ShowClutterCard(target.Key);
                break;

            case TargetId.Decor:
                OnDecorSpot(target.Key);
                break;

            case TargetId.Pond:
                ReachFor(target);
                ShowPondCard();
                break;

            case TargetId.Footbridge:
                Navigate?.Invoke("buildview:" + BuildingViewPresenter.Argument(target));
                break;
        }
    }

    private void ShowDebrisCard(string spotId)
    {
        var spot = _game.Layout.Debris.FirstOrDefault(d => d.Id == spotId);
        if (spot is null || _session!.State.ClearedDebris.Contains(spotId)) return;

        string name = Simblossom.Domain.Construction.DebrisService.Name(spot.Kind);
        ShowCard("debris", name, Simblossom.Domain.Construction.DebrisService.Promise(spot.Kind));
    }

    private void ShowClutterCard(string spotId)
    {
        var spot = _game.Layout.ClutterSpots.FirstOrDefault(c => c.Id == spotId);
        if (spot is null || _session is null || !Simblossom.Engine.ClutterField.IsPresent(spot, _session.State)) return;
        if (!_game.Content.Clutter.Kinds.TryGetValue(spot.Kind, out var kind)) return;

        int cost = Simblossom.Domain.Player.StaminaService.Cost(Simblossom.Domain.Player.StaminaAction.ClearClutter, _session.State.Pace, _game.Content);
        ShowCard("clutter", $"{kind.Name} · Clear it ({cost} stamina)", kind.Text);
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

    /// <summary>Whether a tap on this opens the building view instead of walking there (P30.16).</summary>
    private bool OpensBuildingView(TargetId id) => id.Kind switch
    {
        TargetId.Sign or TargetId.Footbridge => true,
        TargetId.Lot => _session is { } s && !s.State.Fields.ContainsKey(id.Key) && s.BuiltOn(id.Key) is null,
        _ => false,
    };

    /// <summary>What is standing on a lot: its card says what it does and offers its job and "Clear lot".</summary>
    private void ShowBuiltLotCard(string lotKey, string built)
    {
        _lotCardKey = lotKey;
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
