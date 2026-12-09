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

    private void UpdateActionHud()
    {
        if (_dock is null || _session is null || _benchHudOn) return; // sitting down hides the whole HUD
        var action = CurrentAction();
        _dock.IsVisible = action.DockShown;
        _seedChip.IsVisible = action.DockShown && _session.Snapshot.Hud.SelectedTool == Tool.Seeds;
        if (_actionButton is null) return;
        _actionButton.IsVisible = action.ButtonShown && !_fishUiShown;
        _actionButton.BackgroundColor = action.Enabled ? Palette.SageDeep : Palette.MutedText;
        _actionLabel.Text = action.Label;
        _actionIcon.Key = action.Icon;
        SemanticProperties.SetDescription(_actionButton, action.Label);
    }

    private void UseAction()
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
