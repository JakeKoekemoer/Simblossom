using Simblossom.App.Controls;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>
/// The green button and the tool dock (P26): they show what is in front of the farmer and go away when the farmer
/// moves on. <see cref="FarmActionPresenter"/> says how they look; the Engine does the work.
/// </summary>
public sealed partial class FarmScreen
{
    private Border _dock = null!;
    private TargetId? _atHand;
    private float _atHandX, _atHandY;
    /// <summary>How far the farmer may shuffle before what was reached is no longer at hand (31.5: was 2; the walk now ends further out and a tiny drift must not drop the button).</summary>
    private const float AtHandDrift = 6f;

    /// <summary>The farmer reached a rock, a bit of rubbish or the pond: the green button is now for that.</summary>
    private void ReachFor(TargetId target)
    {
        Canvas.Scene.SelectedPlotId = null;
        _atHand = target;
        _atHandX = _session!.Farmer.X;
        _atHandY = _session.Farmer.Y;
        UpdateActionHud();
    }

    private (AtHandKind Kind, string Id, string? Debris) WhatIsAtHand()
    {
        var session = _session!;
        // Whatever was reached stays at hand until the farmer moves or it is gone.
        if (_atHand is not null && (Math.Abs(session.Farmer.X - _atHandX) > AtHandDrift || Math.Abs(session.Farmer.Y - _atHandY) > AtHandDrift)) _atHand = null;

        if (Canvas.Scene.SelectedPlotId is { } chosen) return (AtHandKind.Plot, chosen, null);
        string key = _atHand?.Key ?? "";
        switch (_atHand?.Kind)
        {
            case TargetId.Debris when _game.Layout.Debris.FirstOrDefault(d => d.Id == key) is { } spot && !session.State.ClearedDebris.Contains(spot.Id):
                return (AtHandKind.Debris, spot.Id, spot.Kind);
            case TargetId.Clutter when _game.Layout.ClutterSpots.FirstOrDefault(c => c.Id == key) is { } clutter && Simblossom.Engine.ClutterField.IsPresent(clutter, session.State):
                return (AtHandKind.Clutter, clutter.Id, null);
            case TargetId.Pond:
                return (AtHandKind.Pond, "", null);
        }
        // SB-4: nobody has to pick a tile; standing on one is enough. Not while walking over the field.
        return !session.IsWalking && session.PlotUnderFarmer() is { } under ? (AtHandKind.Plot, under, null) : (AtHandKind.Nothing, "", null);
    }

    private FarmAction CurrentAction()
    {
        var hud = _session!.Snapshot.Hud;
        var (kind, _, debris) = WhatIsAtHand();
        bool lesson = _session.TutorialStep?.Foci.Any(f => f.StartsWith("hud:farm.dock", StringComparison.Ordinal)) == true;
        return FarmActionPresenter.For(kind, hud.SelectedTool, hud.ToolVerb, debris, _session.RodName is not null, lesson);
    }

    // ---- 31.7: the round button and the icons round it ----

    private const string PrimaryId = "farm.action.primary";
    private List<(string Id, string Text, ButtonKind Kind, Action OnTap)> _cardActions = [];
    private string? _chosenAction;
    private readonly List<View> _satellites = [];
    private string _satelliteKey = "";
    private int _satelliteCount;

    private void SetCardActions((string Id, string Text, ButtonKind Kind, Action OnTap)[] buttons) => _cardActions = [.. buttons];

    /// <summary>What the round button can do now: the thing at hand (the main one), then whatever the open card offered as buttons.</summary>
    private List<ActionChoice> Choices(FarmAction primary)
    {
        var all = new List<ActionChoice>();
        if (primary.ButtonShown) all.Add(new ActionChoice(PrimaryId, primary.Label, primary.Icon, Main: true, primary.Enabled));
        foreach (var (id, text, kind, _) in _cardActions)
            all.Add(new ActionChoice(id, ActionButtonPresenter.LabelFor(id, text), ActionButtonPresenter.IconFor(id), Main: !primary.ButtonShown && kind == ButtonKind.Main));
        return all;
    }

    /// <summary>The task the player picked, or else the one a lesson step points at, so "Press Cook" finds Cook already on the big button.</summary>
    private string? ChosenOrLesson(IReadOnlyList<ActionChoice> all)
    {
        if (_chosenAction is not null) return _chosenAction;
        foreach (string focus in _session?.TutorialStep?.Foci ?? [])
            if (focus.StartsWith("hud:", StringComparison.Ordinal) && all.Any(a => a.Id == focus[4..])) return focus[4..];
        return null;
    }

    private void UpdateActionHud()
    {
        if (_dock is null || _session is null || _benchHudOn) return; // sitting down hides the whole HUD
        var action = CurrentAction();
        _dock.IsVisible = action.DockShown;
        _seedChip.IsVisible = action.DockShown && _session.Snapshot.Hud.SelectedTool == Tool.Seeds;
        if (_actionButton is null) return;
        var layout = ActionButtonPresenter.Arrange(Choices(action), ChosenOrLesson(Choices(action)));
        _actionButton.IsVisible = layout is not null && !_fishUiShown;
        if (layout is null) { SetSatellites([], false); return; }
        var current = layout.Current;
        _actionButton.BackgroundColor = current.Enabled ? Palette.SageDeep : Palette.MutedText;
        _actionLabel.Text = current.Label;
        _actionIcon.Key = current.Icon;
        SemanticProperties.SetDescription(_actionButton, current.Label);
        SetSatellites(_fishUiShown ? [] : layout.Others, true);
    }

    /// <summary>The small icons: one per other task, drawn 38 across and answering taps in a 48-unit square.</summary>
    private void SetSatellites(IReadOnlyList<ActionChoice> others, bool show)
    {
        string key = (_leftHanded ? "L" : "R") + string.Join("|", others.Select(o => o.Id + "=" + o.Icon + "=" + o.Label));
        if (key == _satelliteKey) return;
        _satelliteKey = key;
        foreach (var old in _satellites) _hud.Children.Remove(old);
        _satellites.Clear();
        _satelliteCount = show ? others.Count : 0;
        if (!show) return;
        var rects = ActionButtonPresenter.SatelliteRects(others.Count, _leftHanded);
        double pad = (ActionButtonPresenter.SatelliteTap - ActionButtonPresenter.SatelliteSize) / 2;
        for (int i = 0; i < others.Count; i++)
        {
            var choice = others[i];
            var icon = Ui.RoundButton(choice.Id + ".icon", choice.Icon, () => { }, size: ActionButtonPresenter.SatelliteSize, fill: Palette.Page);
            icon.GestureRecognizers.Clear();
            icon.InputTransparent = true;
            var box = new VerticalStackLayout { Spacing = 0, HorizontalOptions = LayoutOptions.Center, Children = { icon } };
            var hit = new Grid
            {
                AutomationId = "farm.action.alt." + choice.Id,
                WidthRequest = ActionButtonPresenter.SatelliteTap,
                HeightRequest = ActionButtonPresenter.SatelliteTap,
                BackgroundColor = Colors.Transparent,
                Children = { box },
            };
            box.VerticalOptions = LayoutOptions.Center;
            SemanticProperties.SetDescription(hit, choice.Label);
            string id = choice.Id;
            hit.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => ChooseAction(id)) });
            var r = rects[i];
            Place(hit, r.X - pad, r.Y - pad, ActionButtonPresenter.SatelliteTap, ActionButtonPresenter.SatelliteTap);
            _satellites.Add(hit);
        }
    }

    /// <summary>A small icon was tapped: that task becomes the big button's. Nothing is done yet.</summary>
    private void ChooseAction(string id)
    {
        _hint.IsVisible = false;
        _chosenAction = id;
        UpdateActionHud();
        ReportProbeSoon();
    }

    /// <summary>The big button: do the current task.</summary>
    private void UseAction()
    {
        if (_session is null) return;
        var layout = ActionButtonPresenter.Arrange(Choices(CurrentAction()), ChosenOrLesson(Choices(CurrentAction())));
        if (layout is null) return;
        if (layout.Current.Id == PrimaryId) { UsePrimary(); return; }
        _hint.IsVisible = false;
        var card = _cardActions.FirstOrDefault(c => c.Id == layout.Current.Id);
        card.OnTap?.Invoke();
        ReportProbeSoon();
    }
    /// <summary>The farmer does what is in front of them (the green button's own job: tool, clear, fish).</summary>
    private void UsePrimary()
    {
        _hint.IsVisible = false;
        if (_session is null) return;
        var (kind, id, _) = WhatIsAtHand();
        switch (kind)
        {
            case AtHandKind.Plot:
                if (Canvas.Scene.SelectedPlotId is null) SelectPlot(id);
                Do(new UseTool(id));
                break;
            case AtHandKind.Debris:
                if (Do(new ClearDebris(id)).Ok) CloseCards();
                break;
            case AtHandKind.Clutter:
                if (Do(new ClearClutter(id)).Ok) CloseCards();
                break;
            case AtHandKind.Pond when _session.RodName is null:
                ShowToast("You need a rod");
                break;
            case AtHandKind.Pond:
                var cast = Do(new CastLine());
                if (cast.Reason is not null) ShowToast(cast.Reason);
                else CloseCards();
                if (!cast.Ok && _session?.PendingCatch is not null) ShowCatchCard();
                break;
        }
        ReportProbeSoon();
    }
}
