using System.Numerics;
using Simblossom.App.Debugging;
using Simblossom.App.Services;
using Simblossom.App.World;
using Simblossom.Contracts;
using Simblossom.Engine;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Screens.Farm;

/// <summary>
/// The home screen: the farm you drag and zoom, with the HUD at the edges (Appendix D "Farm").
/// The view turns touches into commands; every rule lives in the Engine and Domain.
/// </summary>
public sealed partial class FarmScreen : Grid
{
    private readonly GameServices _game;
    private GameSession? _session;

    public FarmScreen(GameServices game, AssetCatalog catalog, BitmapCache cache)
    {
        _game = game;
        Controls.Ui.Init(catalog, cache);
        SafeAreaEdges = SafeAreaEdges.None;
        Canvas =new FarmCanvasView(catalog, cache, game.Layout) { AutomationId = "farm.canvas" };
        Children.Add(Canvas);

        Canvas.WorldTapped += OnWorldTapped;
        // The walkthrough waits for the player to look around and zoom: tell the game when they do.
        Canvas.Panned += () => _session?.Signal("pan");
        Canvas.Zoomed += direction => _session?.Signal(direction > 0 ? "zoom.in" : "zoom.out");
        BuildHud();
        game.SessionChanged += () => Attach(game.Session);
        Attach(game.Session);
    }

    public FarmCanvasView Canvas { get; }

    /// <summary>Debug builds: the host adds the controls it draws over the farm (the walkthrough) to the UI probe.</summary>
    public Action? ProbeExtra { get; set; }

    private void Attach(GameSession? session)
    {
        if (_session is not null) _session.EventRaised -= OnGameEvent;
        _session = session;
        if (session is not null) session.FishingReducedEffects = _effects.Reduced;
        if (session is not null) _effects.PlopSeconds = session.Content.Rules.Presentation.PlopMs / 1000f;
        Canvas.Attach(session);
        if (session is not null) session.EventRaised += OnGameEvent;
        RefreshHud();
        if (session?.PendingCatch is not null) ShowCatchCard();
    }

    /// <summary>The player's numbers changed (B30): the camera's steps, the bounce and the HUD follow at once.</summary>
    public void ApplyTuning()
    {
        Canvas.Camera.SetZoomSteps(_game.Layout.ZoomSteps);
        if (_session is not null) _effects.PlopSeconds = _session.Content.Rules.Presentation.PlopMs / 1000f;
        Canvas.Attach(_session);
        RefreshHud();
    }

    /// <summary>A tap on the world: walk to what was tapped; its card opens on arrival (Appendix D2).</summary>
    private void OnWorldTapped(Vector2 world, WorldTarget? target)
    {
        if (_session is null) return;
        // SB-25: any tap on the world stands the farmer up first; the tap is then handled as usual (walk there).
        // A tap on the bench itself only stands up. Chime flowers and visitors take their own taps (later tasks).
        // SB-26: a tap on a bell-flower or a Wind chime tube plays it and does not stand the farmer up.
        if (_session.Farmer.Sitting && ChimeAt(world) is { } chime)
        {
            _lastTapX = world.X;
            Do(new TapChime(chime));
            return;
        }
        // SB-28: a tap on the small visitor makes it react and puts it in the almanac.
        if (_session.Farmer.Sitting && VisitorAt(world))
        {
            Do(new TapVisitor());
            return;
        }
        if (_session.Farmer.Sitting && target is { } here && (here.Id.Kind == TargetId.Bench || (here.Id.Kind == TargetId.Decor && _session.Bench?.BenchId == "garden:" + here.Id.Key)))
        {
            Do(new StandUp());
            return;
        }
        // P30.2: a tap that lands just beside a HUD control (above all the green action button) is a miss of it, not a place to walk to.
        var tapped = Canvas.Camera.WorldToScreen(world);
        if (TapGuard.IsGuarded(tapped.X, tapped.Y, Width, Height, _leftHanded, _satelliteCount))
        {
            UiProbe.Note("farm tap guarded");
            return;
        }
        // P30.16: land for sale, empty lots, field signs and the footbridge open the building view on that place. Nobody has to walk there to build, buy or upgrade.
        if (target is { } place && OpensBuildingView(place.Id))
        {
            CloseCards();
            Navigate?.Invoke("buildview:" + BuildingViewPresenter.Argument(place.Id));
            return;
        }
        _atHand = null; // setting off: what was in front of the farmer is behind them
        if (target is null)
        {
            CloseCards();
            _session.Execute(new WalkToPoint(world.X, world.Y));
        }
        else
        {
            if (target.Id.Kind == TargetId.Plot) SelectPlot(target.Id.Key);
            else if (_cardKind is "plot" or "debris" or "clutter" or "pond") CloseCards();
            _session.Execute(new WalkTo(target.Id));
        }
        UpdateActionHud();
        Canvas.Wake();
    }

    private void OnGameEvent(IGameEvent e)
    {
        // P30.10: a footstep changes nothing the HUD shows. It used to rebuild the whole HUD, 4 to 8 times a second while walking.
        if (e is Footstep) { Canvas.Wake(); return; }
        OnBenchEvent(e);
        OnFishingEvent(e);
        switch (e)
        {
            case Arrived arrived:
                if (Debugging.DebugSwitches.InstantMove && _session is { } moved) Canvas.JumpTo(new Vector2(moved.Farmer.X, moved.Farmer.Y)); // the camera never saw a walk to follow
                OnArrived(arrived.Target);
                break;
            case ToastEvent toast:
                ShowToast(toast.Text);
                break;
            case ErrorEvent error:
                ShowToast(error.Text);
                break;
            case Planted planted:
                _effects.Plop(planted.PlotId);
                PuffAt(planted.PlotId, EffectKind.DirtPuff);
                break;
            case PlotCleared cleared:
                PuffAt(cleared.PlotId, EffectKind.DirtPuff);
                break;
            case DugUp dug:
                PuffAt(dug.PlotId, EffectKind.DirtPuff);
                break;
            case ClutterCleared tidied:
                if (_game.Layout.ClutterSpots.FirstOrDefault(c => c.Id == tidied.SpotId) is { } gone) _effects.Add(EffectKind.DirtPuff, gone.X, gone.Y);
                break;
            case CharmChanged charm:
                ShowToast(charm.Improved
                    ? $"Your farm looks {charm.NewLabel} now, up from {charm.OldLabel}."
                    : $"Your farm looks {charm.NewLabel} now, down from {charm.OldLabel}.");
                break;
            case Watered watered:
                PuffAt(watered.PlotId, EffectKind.WaterSparkle);
                break;
            case Harvested harvested:
                PuffAt(harvested.PlotId, EffectKind.HarvestPop);
                PuffAt(harvested.PlotId, EffectKind.DirtPuff);
                ShowToast($"Picked {harvested.Quantity} {_game.Content.Item(harvested.ItemId).Name.ToLowerInvariant()} · {harvested.Quality}");
                break;
            case DayEnded ended:
                CloseCards();
                if (_showClutterDots) SetClutterHighlight(false);
                // The sprinklers run as the day begins.
                foreach (var head in Simblossom.Domain.Farming.SprinklerService.Placed(_session!.State)) PuffAt(head.PlotId, EffectKind.Spray);
                if (NavigateHandles("morning")) Navigate?.Invoke("morning");
                else ShowToast($"{ended.Summary.DateText} · {ended.Summary.Rows[0].Text}");
                break;
        }
        RefreshHud();
        Canvas.Wake();
    }

    private void PuffAt(string plotId, EffectKind kind)
    {
        if (_game.Layout.FindPlot(plotId) is { } spot) _effects.Add(kind, spot.X, spot.Y);
    }

#if SB_HOOKS
    /// <summary>After the Debug menu changed the farm: the HUD and the canvas show it.</summary>
    public void RefreshAfterDebug()
    {
        RefreshHud();
        Canvas.Wake();
    }
#endif

    /// <summary>Debug set-up commands for the farm (Debug builds only reach here).</summary>
    public void OnDebugCommand(string[] words)
    {
        if (_session is null) return;
        switch (words[0])
        {
            case "zoom" when words.Length > 1 && int.TryParse(words[1], out int step):
                while (Canvas.Camera.ZoomIndex < step - 1) Canvas.ZoomIn();
                while (Canvas.Camera.ZoomIndex > step - 1) Canvas.ZoomOut();
                break;
#if SB_HOOKS
            case "charm" when words.Length > 1 && int.TryParse(words[1], out int forcedCharm):
                _session.DebugCharmScore = forcedCharm;
                _session.Touch();
                RefreshHud();
                break;
#endif
            case "nav":
                Canvas.Scene.ShowNavOverlay = words.Length < 2 || words[1] != "off";
                break;
            case "look" when words.Length > 2 && float.TryParse(words[1], out float x) && float.TryParse(words[2], out float y):
                Canvas.JumpTo(new Vector2(x, y));
                break;
            case "teleport" when words.Length > 1:
            {
                var stand = _session.World?.StandPoint(TargetId.Parse(words[1]), _session.State);
                if (stand is not null) _session.PlaceFarmer(stand.Value.X, stand.Value.Y);
                Canvas.JumpTo(new Vector2(_session.Farmer.X, _session.Farmer.Y));
                break;
            }
            case "walk" when words.Length > 1:
                _session.Execute(new WalkTo(TargetId.Parse(words[1])));
                break;
            case "goto" when words.Length > 2 && float.TryParse(words[1], global::System.Globalization.CultureInfo.InvariantCulture, out float gx) && float.TryParse(words[2], global::System.Globalization.CultureInfo.InvariantCulture, out float gy):
                _session.Execute(new WalkToPoint(gx, gy));
                break;
            case "coins" when words.Length > 1 && int.TryParse(words[1], out int coins):
                _session.State.Wallet.Coins = coins;
                _session.Touch();
                break;
            case "rested" when words.Length > 1 && int.TryParse(words[1], out int charges):
                _session.State.Player.Stamina.RestedCharges = Math.Clamp(charges, 0, 9);
                _session.Touch();
                break;
            case "stand":
                if (_session.Farmer.Sitting) _session.Execute(new StandUp());
                break;
            case "sit":
                // Debug: go to the cottage bench and sit at once (for screenshots and the sweep).
                if (!_session.Farmer.Sitting)
                {
                    var bench = _session.World?.StandPoint(new TargetId(TargetId.Bench), _session.State);
                    if (bench is not null) _session.PlaceFarmer(bench.Value.X, bench.Value.Y);
                    _session.Execute(new Sit());
                }
                break;
            case "decor" when words.Length > 2:
                // Debug: put a decoration on a decor spot without owning it (the sweep and the check scripts).
                if (words[2] == "none") _session.State.PlacedDecor.Remove(words[1]);
                else _session.State.PlacedDecor[words[1]] = words[2];
                _session.World?.Rebuild(_session.State);
                _session.Touch();
                break;
            case "visitor" when words.Length > 1:
                // Debug: go to the cottage bench, sit and have this visitor come at once (for screenshots).
                if (!_session.Farmer.Sitting)
                {
                    var seat = _session.World?.StandPoint(new TargetId(TargetId.Bench), _session.State);
                    if (seat is not null) _session.PlaceFarmer(seat.Value.X, seat.Value.Y);
                    _session.Execute(new Sit());
                }
                _session.DebugVisitor(words[1]);
                break;
            case "catch" when words.Length > 1:
                _session.DebugCatch(words[1]);
                break;
            case "item" when words.Length > 2 && words[1] == "rod" && int.TryParse(words[2], out int rodLevel):
                _session.State.Tools.RodLevel = Math.Clamp(rodLevel, 0, 3);
                _session.Touch();
                break;
            case "item" when words.Length > 2 && int.TryParse(words[2], out int n):
                Simblossom.Domain.Inventory.InventoryService.Add(_session.State.Inventory, words[1], Simblossom.Domain.Content.Quality.Standard, n);
                _session.Touch();
                break;
            case "seeds" when words.Length > 2 && int.TryParse(words[2], out int seeds):
                Simblossom.Domain.Inventory.InventoryService.AddSeeds(_session.State.Inventory, words[1], seeds);
                _session.Touch();
                break;
            case "day" when words.Length > 1 && int.TryParse(words[1], out int days):
                for (int i = 0; i < days; i++) _session.Execute(new Sleep());
                break;
            case "storage" when words.Length > 1 && int.TryParse(words[1], out int spaces):
                _session.State.Inventory.Storage.Capacity = spaces;
                _session.Touch();
                break;
            case "satchelspaces" when words.Length > 1 && int.TryParse(words[1], out int pockets):
                _session.State.Inventory.Satchel.Capacity = pockets;
                _session.Touch();
                break;
            case "greenhouse":
                _session.SyncGreenhouse();
                break;
            case "hens":
                _session.State.Flags["hens.arrived"] = 1;
                _session.Touch();
                break;
            case "flag" when words.Length > 2 && int.TryParse(words[2], out int flagValue):
                _session.State.Flags[words[1]] = flagValue;
                _session.Touch();
                break;
            case "date" when words.Length > 1 && int.TryParse(words[1], out int dayIndex):
                _session.State.Date = Simblossom.Domain.Calendar.GameDate.Start.AddDays(Math.Max(0, dayIndex));
                _session.Touch();
                break;
            case "chapter" when words.Length > 1 && int.TryParse(words[1], out int chapter):
                _session.State.Flags[GameSession.ChapterFlag] = chapter;
                _session.Touch();
                break;
            case "stall" when words.Length > 3 && int.TryParse(words[3], out int onStall):
                _session.State.Inventory.Storage.AddUpTo(words[1], Enum.Parse<Simblossom.Domain.Content.Quality>(words[2], true), onStall);
                _session.Touch();
                break;
            case "buildlot" when words.Length > 2: // P15.5: stand a build-menu item on a lot without paying (owned, built, nav rebuilt); "none" takes it away
                _session.State.Flags[$"lot.owned.{words[1]}"] = 1;
                if (words[2] == "none") { _session.State.Notes.Remove($"lot.{words[1]}"); _session.State.Flags[$"lot.built.{words[1]}"] = 0; }
                else { _session.State.Notes[$"lot.{words[1]}"] = words[2]; _session.State.Flags[$"lot.built.{words[1]}"] = 1; }
                _session.World?.Rebuild(_session.State);
                _session.Touch();
                break;
            case "level" when words.Length > 2 && int.TryParse(words[2], out int level):
                _session.State.BuildingLevels[words[1]] = level;
                _session.World?.Rebuild(_session.State);
                _session.Touch();
                break;
            case "fence" when words.Length > 2 && int.TryParse(words[2], out int fence):
                if (_session.State.Fields.TryGetValue(words[1], out var field)) field.FenceLevel = Math.Clamp(fence, 1, 5);
                _session.World?.Rebuild(_session.State);
                _session.Touch();
                break;
            case "till" when words.Length > 1: // P23.17: make a plot empty cleared soil (for P23-sprinkler.ps1)
                if (_session.State.FindPlot(words[1], out _) is { } tilled)
                {
                    tilled.State = Simblossom.Domain.Farming.PlotState.Empty;
                    tilled.Crop = null;
                    tilled.Water = 0;
                    _session.Touch();
                }
                break;
            case "grow":
                foreach (var (_, plot) in _session.State.AllPlots())
                    if (plot.Crop is not null) plot.Crop.Progress = _game.Content.Crop(plot.Crop.CropId).GrowthDays;
                _session.Touch();
                break;
            case "stamina" when words.Length > 1 && int.TryParse(words[1], out int stamina):
                _session.State.Player.Stamina.Current = stamina;
                _session.Touch();
                break;
            case "tutorial" when words.Length > 1:
                // tutorial start | skip | <step number>
                if (words[1] == "start") _session.Execute(new TutorialStart());
                else if (words[1] is "skip" or "off") _session.Execute(new TutorialSkip());
                else if (int.TryParse(words[1], out int step)) _session.TutorialJumpTo(step);
                break;
            case "draworder": // P15.5: the sorted draw list of the next frame, as a probe note (for P15-zorder.ps1)
                Canvas.Scene.RecordOrder = true;
                Canvas.Wake();
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(500), () => UiProbe.Note("draworder " + Canvas.Scene.LastOrder));
                break;
            case "where": // P20: where the farmer stands, as a probe note (for P20-playtest.ps1)
                UiProbe.Note(FormattableString.Invariant($"farmer x={_session.Farmer.X:0.0} y={_session.Farmer.Y:0.0} sitting={_session.State.Player.Sitting}"));
                break;
            case "probe":
                ReportProbe();
                break;
        }
        RefreshHud();
        Canvas.Wake();
    }

    /// <summary>Writes the farm's controls and world targets to logcat for the UI scripts (device pixels).</summary>
    public void ReportProbe()
    {
        UiProbe.Screen("farm", OpenPanels());
        double density = DeviceDisplay.MainDisplayInfo.Density;
        ReportControls(density);
        ProbeExtra?.Invoke();
        if (_session is null) return;
        ReportBenchProbe(density);
        foreach (var target in _session.Targets)
        {
            var a = Canvas.Camera.WorldToScreen(new Vector2(target.Bounds.X, target.Bounds.Y));
            var b = Canvas.Camera.WorldToScreen(new Vector2(target.Bounds.Right, target.Bounds.Bottom));
            if (b.X < 0 || b.Y < 0 || a.X > Canvas.Width || a.Y > Canvas.Height) continue;
            UiProbe.Control($"farm.world.{target.Id}", a.X * density, a.Y * density, (b.X - a.X) * density, (b.Y - a.Y) * density, true, target.Label);
        }
    }
}
