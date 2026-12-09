using Simblossom.Contracts;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

public enum TidyMarkKind { Clutter, EmptyDecor }

/// <summary>One thing the Tidy sheet's "Show the clutter" points at: where it is on the farm and what kind of thing it is.</summary>
public readonly record struct TidyMark(float X, float Y, TidyMarkKind Kind);

/// <summary>31.6: what "Show the clutter" marks: the clutter still on the farm and the decor spots with nothing on them (the things that cost or earn charm).</summary>
public static class TidyMarks
{
    public static IReadOnlyList<TidyMark> Of(FarmLayout layout, GameState state)
    {
        var marks = new List<TidyMark>();
        foreach (var spot in ClutterField.Present(layout, state))
            marks.Add(new TidyMark(spot.X, spot.Y, TidyMarkKind.Clutter));
        foreach (var spot in DecorField.Present(layout, state))
            if (!state.PlacedDecor.ContainsKey(spot.Id)) marks.Add(new TidyMark(spot.X, spot.Y, TidyMarkKind.EmptyDecor));
        return marks;
    }
}
