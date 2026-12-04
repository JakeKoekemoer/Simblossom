using Simblossom.Contracts;
using Simblossom.Domain.Charm;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>Reads what charm needs from the farm's state (SB-17). Charm itself is worked out by <see cref="CharmService"/>.</summary>
public static class CharmReader
{
    public static CharmInput Read(GameState state, GameContent content, FarmLayout? layout)
    {
        var rules = content.Charm;
        int overgrown = 0, flowers = 0;
        foreach (var (_, plot) in state.AllPlots())
        {
            if (plot.State == PlotState.Overgrown) overgrown++;
            else if (rules.FlowerCrop.Length > 0 && plot.Crop is { } crop && crop.CropId == rules.FlowerCrop
                     && content.Crop(crop.CropId).StageFor(crop.Progress) >= rules.FlowerMinStage) flowers++;
        }

        int debris = layout is null ? 0 : layout.Debris.Count(d => !state.ClearedDebris.Contains(d.Id));

        var fences = state.Fields.Values.Where(f => !f.Indoor).Select(f => f.FenceLevel).ToList();
        var lotBuildings = state.Notes.Where(n => n.Key.StartsWith("lot.", StringComparison.Ordinal)).Select(n => n.Value).ToList();
        bool blossom = lotBuildings.Contains("orchard") && state.Date.Season == Domain.Calendar.Season.Spring;

        int clutter = layout is null ? 0 : ClutterField.Present(layout, state).Sum(s => content.Clutter.Kinds.TryGetValue(s.Kind, out var k) ? k.Penalty : 0);

        var (decorations, special) = DecorationService.Values(state.PlacedDecor, content.Decor);

        return new CharmInput(overgrown, debris, clutter, state.BuildingLevels, fences, lotBuildings, flowers, blossom, decorations, special);
    }

    public static CharmSnapshot ToSnapshot(CharmResult r) =>
        new(r.Score, r.Label, r.LabelIndex, r.Percent, r.Lines.Select(l => new CharmLineSnapshot(l.Name, l.Value)).ToList(), r.ToNext, r.NextLabel);
}
